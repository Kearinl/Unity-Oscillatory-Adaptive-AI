using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using System.IO;

public class RaycastBenchmarkAgent : Agent
{
    [Header("Experiment Toggle")]
    public bool useQCST = false;

    [Header("Arena References")]
    public Transform target;
    public Transform patrolHazard;
    public Transform centerWall;
    public float moveSpeed = 6.5f;
    private Rigidbody rb;
    private float previousDistance;

    [Header("QCST Parameters")]
    public float quantumSuperpositionStrength = 0.6f;
    public float vibrationFrequency = 7.83f;
    public float objectiveReductionThreshold = 0.85f;
    private float neuralState = 0f;
    private float phaseTimer = 0f;
    private int reductionCount = 0;

    // Tracking
    private int episodeCount = 0;
    private int winCount = 0;
    private int recentWins = 0;
    private float last20WinRate = 0f;
    private float overallWinRate = 0f;
    private bool isFlipped = false;
    private string logPath;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        string mode = useQCST ? "QCST" : "Standard";
        logPath = Application.dataPath + $"/Bench2_Raycast_{mode}.csv";
        File.WriteAllText(logPath, "Episode,TotalWins,OverallWinRate,Last20WinRate\n");
    }

    public override void OnEpisodeBegin()
    {
        episodeCount++;
        transform.localPosition = new Vector3(0f, 0.5f, -4.0f);
        rb.linearVelocity = Vector3.zero;
        neuralState = 0f;

        // Flip maze layout every 300 episodes
        isFlipped = (episodeCount / 300) % 2 == 1;
        float xOffset = isFlipped ? 3.2f : -3.2f;
        target.localPosition = new Vector3(xOffset, 0.5f, 4.0f);

        // Narrower center cover wall (2.0 units wide) so agents can steer cleanly around either side
        centerWall.localScale = new Vector3(2.0f, 1.5f, 0.6f);
        centerWall.localPosition = new Vector3(xOffset * 0.5f, 0.75f, 0.5f);

        previousDistance = Vector3.Distance(transform.localPosition, target.localPosition);
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // NO exact target coordinates! Relies on 15-ray 3D Raycast vision cone
        float distNorm = Vector3.Distance(transform.localPosition, target.localPosition) / 12f;
        sensor.AddObservation(distNorm);
        sensor.AddObservation(transform.localPosition.x / 5f);

        if (useQCST)
        {
            sensor.AddObservation(neuralState);
            sensor.AddObservation(Mathf.Sin(phaseTimer * vibrationFrequency));
        }
        else
        {
            sensor.AddObservation(0f);
            sensor.AddObservation(0f);
        }
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        float moveX = actions.ContinuousActions[0];
        float moveZ = actions.ContinuousActions[1];

        Vector3 moveDir = new Vector3(moveX, 0f, moveZ);
        if (moveDir.sqrMagnitude > 0.01f)
        {
            transform.forward = moveDir.normalized;
        }
        transform.Translate(moveDir * moveSpeed * Time.deltaTime, Space.World);

        // Slower patrol hazard sweep so both agents have a fair window to time their pass
        float patrolX = Mathf.Sin(Time.time * 1.1f) * 3.2f;
        patrolHazard.localPosition = new Vector3(patrolX, 0.5f, -1.2f);

        if (useQCST)
        {
            float distToHazard = Vector3.Distance(transform.localPosition, patrolHazard.localPosition);
            vibrationFrequency = distToHazard < 2.8f ? 40.0f : 7.83f;

            phaseTimer += Time.deltaTime;
            float wave = Mathf.Abs(Mathf.Sin(phaseTimer * vibrationFrequency));
            neuralState += (Mathf.Abs(moveX) + Mathf.Abs(moveZ)) * quantumSuperpositionStrength * wave * Time.deltaTime;

            if (neuralState >= objectiveReductionThreshold)
            {
                neuralState = 0f;
                reductionCount++;
            }
        }

        // Gentle distance shaping (0.04f) so steering sideways around the wall isn't penalized
        float currentDistance = Vector3.Distance(transform.localPosition, target.localPosition);
        AddReward((previousDistance - currentDistance) * 0.04f);
        previousDistance = currentDistance;
        AddReward(-0.002f);

        if (StepCount >= 450)
        {
            FinishEpisode(false);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            AddReward(-0.015f);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform == target)
        {
            AddReward(2.0f);
            FinishEpisode(true);
        }
        else if (other.transform == patrolHazard)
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
        float xPos = useQCST ? Screen.width - 340f : 20f;
        string title = useQCST ? "BENCH 2: QCST RAYCAST AI" : "BENCH 2: STANDARD RAYCAST AI";
        string stats = $"<b>{title}</b>\n" +
                       $"Episode: {episodeCount} (Next Flip: {((episodeCount / 300) + 1) * 300})\n" +
                       $"Total Wins: {winCount} ({overallWinRate:F1}%)\n" +
                       $"Last 20 Win Rate: <b>{last20WinRate:F1}%</b>";
        if (useQCST)
        {
            stats += $"\nFreq: {vibrationFrequency:F2} Hz | Resets: {reductionCount}";
        }
        GUI.Box(new Rect(xPos, 20f, 320f, useQCST ? 150f : 125f), stats, style);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var ca = actionsOut.ContinuousActions;
        ca[0] = Input.GetAxis("Horizontal");
        ca[1] = Input.GetAxis("Vertical");
    }
}
