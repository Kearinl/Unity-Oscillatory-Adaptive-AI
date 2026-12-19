using UnityEngine;
using Unity.MLAgents.Sensors;

/// <summary>
/// Plug-and-play QCST Adaptation Module for Unity ML-Agents.
/// Attach to any Agent GameObject and call ResetState(), AppendObservations(), and TickQCST().
/// </summary>
public class QCSTModule : MonoBehaviour
{
    [Header("QCST Cognitive Parameters")]
    [Tooltip("Toggle oscillatory & threshold dynamics on/off for A/B testing.")]
    public bool enableQCST = true;

    [Range(0.1f, 2.0f)]
    public float quantumSuperpositionStrength = 0.5f;

    [Tooltip("Baseline frequency (7.83 Hz) vs. high-alert frequency (40.0 Hz).")]
    public float baselineFrequency = 7.83f;
    public float alertFrequency = 40.0f;

    [Range(0.2f, 2.0f)]
    public float objectiveReductionThreshold = 0.85f;

    public float CurrentFrequency { get; private set; }
    public float NeuralState { get; private set; }
    public int ReductionEvents { get; private set; }

    private float phaseTimer = 0f;

    public void ResetState()
    {
        NeuralState = 0f;
        CurrentFrequency = baselineFrequency;
    }

    /// <summary>
    /// Call inside OnActionReceived(). Pass action magnitude and whether a threat is nearby.
    /// Returns true on the exact frame an Orch-OR threshold reset occurs.
    /// </summary>
    public bool TickQCST(float actionIntensity, bool highAlertThreat)
    {
        if (!enableQCST) return false;

        CurrentFrequency = highAlertThreat ? alertFrequency : baselineFrequency;
        phaseTimer += Time.deltaTime;

        float wave = Mathf.Abs(Mathf.Sin(phaseTimer * CurrentFrequency));
        NeuralState += actionIntensity * quantumSuperpositionStrength * wave * Time.deltaTime;

        if (NeuralState >= objectiveReductionThreshold)
        {
            NeuralState = 0f;
            ReductionEvents++;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Call inside CollectObservations() — adds 2 floats (add +2 to Vector Observation Space Size).
    /// </summary>
    public void AppendObservations(VectorSensor sensor)
    {
        if (enableQCST)
        {
            sensor.AddObservation(NeuralState);
            sensor.AddObservation(Mathf.Sin(phaseTimer * CurrentFrequency));
        }
        else
        {
            sensor.AddObservation(0f);
            sensor.AddObservation(0f);
        }
    }
}