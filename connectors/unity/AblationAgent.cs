using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System.IO;

public class AblationAgent : Agent
{
    public enum ControlMode { DummyClock, FullQCST }

    [Header("Experiment Mode")]
    public ControlMode mode = ControlMode.DummyClock;

    [Header("Arena References")]
    public Transform target;
    public Transform hazard;
    public float moveSpeed = 6f;
    private Rigidbody rb;
    private float previousDistance;

    [Header("QCST Parameters")]
    public float quantumSuperpositionStrength = 0.5f;
    public float vibrationFrequency = 7.83f;
    public float objectiveReductionThreshold = 0.85f;
    private float neuralState = 0f;
    private float phaseTimer = 0f;

    // Tracking
    private int episodeCount = 0;
    private int winCount = 0;
    private int recentWins = 0;
    private float last20WinRate = 0f;
    private float overallWinRate = 0f;
    private string logPath;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        logPath = Application.dataPath + $"/Ablation_{mode}.csv";
        File.WriteAllText(logPath, "Episode,TotalWins,OverallWinRate,Last20WinRate\n");
    }

    public override void OnEpisodeBegin()
    {
        episodeCount++;
        transform.localPosition = new Vector3(0f, 0.5f, -3.5f);
        rb.linearVelocity = Vector3.zero;
        neuralState = 0f;

        bool flipSide = (episodeCount / 250) % 2 == 1;
        float xOffset = flipSide ? 2.5f : -2.5f;
        target.localPosition = new Vector3(xOffset, 0.5f, 3.5f);
        hazard.localPosition = new Vector3(xOffset * 0.8f, 0.5f, 0f);

        previousDistance = Vector3.Distance(transform.localPosition, target.localPosition);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.localPosition / 5f);
        sensor.AddObservation((target.localPosition - transform.localPosition) / 5f);

        if (mode == ControlMode.FullQCST)
        {
            sensor.AddObservation(neuralState);
            sensor.AddObservation(Mathf.Sin(phaseTimer * vibrationFrequency));
        }
        else
        {
            // DummyClock control: constant 10Hz wave, NO threat shift, NO threshold reset
            sensor.AddObservation(Mathf.Cos(phaseTimer * 10.0f));
            sensor.AddObservation(Mathf.Sin(phaseTimer * 10.0f));
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        float moveX = actions.ContinuousActions[0];
        float moveZ = actions.ContinuousActions[1];

        Vector3 move = new Vector3(moveX, 0f, moveZ) * moveSpeed * Time.deltaTime;
        transform.Translate(move);

        Vector3 clampedPos = transform.localPosition;
        clampedPos.x = Mathf.Clamp(clampedPos.x, -4.5f, 4.5f);
        clampedPos.z = Mathf.Clamp(clampedPos.z, -4.5f, 4.5f);
        transform.localPosition = clampedPos;

        phaseTimer += Time.deltaTime;

        if (mode == ControlMode.FullQCST)
        {
            float distToHazard = Vector3.Distance(transform.localPosition, hazard.localPosition);
            vibrationFrequency = distToHazard < 2.5f ? 40.0f : 7.83f;

            float wave = Mathf.Abs(Mathf.Sin(phaseTimer * vibrationFrequency));
            neuralState += (Mathf.Abs(moveX) + Mathf.Abs(moveZ)) * quantumSuperpositionStrength * wave * Time.deltaTime;

            if (neuralState >= objectiveReductionThreshold)
            {
                neuralState = 0f;
            }
        }

        float currentDistance = Vector3.Distance(transform.localPosition, target.localPosition);
        AddReward((previousDistance - currentDistance) * 0.1f);
        previousDistance = currentDistance;
        AddReward(-0.002f);

        if (StepCount >= 400)
        {
            FinishEpisode(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform == target)
        {
            AddReward(1.0f);
            FinishEpisode(true);
        }
        else if (other.transform == hazard)
        {
            AddReward(-1.0f);
            FinishEpisode(false);
        }
    }

    private void FinishEpisode(bool won)
    {
        if (won) { winCount++; recentWins++; }

        if (episodeCount % 20 == 0)
        {
            overallWinRate = (float)winCount / episodeCount * 100f;
            last20WinRate = (float)recentWins / 20f * 100f;
            File.AppendAllText(logPath, $"{episodeCount},{winCount},{overallWinRate:F1},{last20WinRate:F1}\n");
            recentWins = 0;
        }
        EndEpisode();
    }

    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box) { fontSize = 15, alignment = TextAnchor.UpperLeft };
        style.normal.textColor = Color.white;
        float xPos = (mode == ControlMode.FullQCST) ? Screen.width - 330f : 20f;
        GUI.Box(new Rect(xPos, 20f, 310f, 125f),
            $"<b>ABLATION: {mode}</b>\nEpisode: {episodeCount}\nTotal Wins: {winCount} ({overallWinRate:F1}%)\nLast 20 Win Rate: <b>{last20WinRate:F1}%</b>", style);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var continuousActions = actionsOut.ContinuousActions;
        continuousActions[0] = Input.GetAxis("Horizontal");
        continuousActions[1] = Input.GetAxis("Vertical");
    }
}
