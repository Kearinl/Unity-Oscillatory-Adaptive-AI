using UnityEngine;
using UnityEditor;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Policies;
using System.Collections.Generic;

public class QCSTSceneBuilder : EditorWindow
{
    [MenuItem("QCST Benchmark/Build Test 1 Arenas")]
    public static void BuildTest1Arenas()
    {
        ClearOldArenas();
        Shader s = GetLitShader();
        CreateMazeArena("Arena_Standard", Vector3.zero, false, false, "StandardBrain", new Material(s){color=Color.green}, new Material(s){color=Color.red}, new Material(s){color=Color.cyan});
        CreateMazeArena("Arena_QCST", new Vector3(15f, 0f, 0f), true, false, "QCSTBrain", new Material(s){color=Color.green}, new Material(s){color=Color.red}, new Material(s){color=Color.magenta});
        PositionCamera();
    }

    [MenuItem("QCST Benchmark/Build Test 2 (Raycast + Walls)")]
    public static void BuildTest2Arenas()
    {
        ClearOldArenas();
        Shader s = GetLitShader();
        Material g = new Material(s){color=Color.green}, r = new Material(s){color=Color.red}, w = new Material(s){color=Color.gray};
        CreateTest2Arena("Arena_Standard", Vector3.zero, false, "StandardRaycastBrain", g, r, w, new Material(s){color=Color.cyan});
        CreateTest2Arena("Arena_QCST", new Vector3(16f, 0f, 0f), true, "QCSTRaycastBrain", g, r, w, new Material(s){color=Color.magenta});
        PositionCamera();
    }

    [MenuItem("QCST Benchmark/Build Test 3 (Dummy Wave Ablation)")]
    public static void BuildTest3AblationArenas()
    {
        ClearOldArenas();
        Shader s = GetLitShader();
        CreateMazeArena("Arena_Standard", Vector3.zero, false, true, "DummyClockBrain", new Material(s){color=Color.green}, new Material(s){color=Color.red}, new Material(s){color=Color.yellow});
        CreateMazeArena("Arena_QCST", new Vector3(15f, 0f, 0f), true, true, "FullQCSTBrain", new Material(s){color=Color.green}, new Material(s){color=Color.red}, new Material(s){color=Color.magenta});
        PositionCamera();
    }

    private static void ClearOldArenas()
    {
        var a1 = GameObject.Find("Arena_Standard"); if (a1) DestroyImmediate(a1);
        var a2 = GameObject.Find("Arena_QCST"); if (a2) DestroyImmediate(a2);
    }

    private static Shader GetLitShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        return s != null ? s : Shader.Find("Standard");
    }

    private static void PositionCamera()
    {
        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(7.5f, 15f, -10.5f);
            Camera.main.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
        }
    }

    private static void CreateMazeArena(string name, Vector3 offset, bool useQCST, bool isAblation, string brainName, Material tMat, Material hMat, Material aMat)
    {
        GameObject arena = new GameObject(name);
        arena.transform.position = offset;
        GameObject.CreatePrimitive(PrimitiveType.Plane).transform.SetParent(arena.transform, false);

        GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
        target.name = "Target";
        target.transform.SetParent(arena.transform, false);
        target.transform.localPosition = new Vector3(-2.5f, 0.5f, 3.5f);
        target.GetComponent<BoxCollider>().isTrigger = true;
        target.GetComponent<Renderer>().sharedMaterial = tMat;

        GameObject hazard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hazard.name = "Hazard";
        hazard.transform.SetParent(arena.transform, false);
        hazard.transform.localPosition = new Vector3(-2f, 0.5f, 0f);
        hazard.transform.localScale = new Vector3(2.5f, 1f, 1f);
        hazard.GetComponent<BoxCollider>().isTrigger = true;
        hazard.GetComponent<Renderer>().sharedMaterial = hMat;

        GameObject agentObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        agentObj.name = useQCST ? "QCSTAgent" : "StandardAgent";
        agentObj.transform.SetParent(arena.transform, false);
        agentObj.transform.localPosition = new Vector3(0f, 0.5f, -3.5f);
        agentObj.GetComponent<Renderer>().sharedMaterial = aMat;

        agentObj.AddComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotation;

        if (isAblation)
        {
            var ab = agentObj.AddComponent<AblationAgent>();
            ab.mode = useQCST ? AblationAgent.ControlMode.FullQCST : AblationAgent.ControlMode.DummyClock;
            ab.target = target.transform;
            ab.hazard = hazard.transform;
        }
        else
        {
            var ba = agentObj.AddComponent<BenchmarkAgent>();
            ba.useQCST = useQCST;
            ba.target = target.transform;
            ba.hazard = hazard.transform;
        }

        var bp = agentObj.GetComponent<BehaviorParameters>();
        bp.BehaviorName = brainName;
        bp.BehaviorType = BehaviorType.Default;
        bp.BrainParameters.VectorObservationSize = 8;
        bp.BrainParameters.ActionSpec = Unity.MLAgents.Actuators.ActionSpec.MakeContinuous(2);
        agentObj.AddComponent<DecisionRequester>().DecisionPeriod = 5;
    }

    private static void CreateTest2Arena(string name, Vector3 offset, bool useQCST, string brainName, Material tMat, Material hMat, Material wMat, Material aMat)
    {
        GameObject arena = new GameObject(name);
        arena.transform.position = offset;
        GameObject.CreatePrimitive(PrimitiveType.Plane).transform.SetParent(arena.transform, false);

        CreateWall(arena.transform, "NorthWall", new Vector3(0f, 0.75f, 5.25f), new Vector3(11f, 1.5f, 0.5f), wMat);
        CreateWall(arena.transform, "SouthWall", new Vector3(0f, 0.75f, -5.25f), new Vector3(11f, 1.5f, 0.5f), wMat);
        CreateWall(arena.transform, "EastWall", new Vector3(5.25f, 0.75f, 0f), new Vector3(0.5f, 1.5f, 11f), wMat);
        CreateWall(arena.transform, "WestWall", new Vector3(-5.25f, 0.75f, 0f), new Vector3(0.5f, 1.5f, 11f), wMat);
        GameObject centerWall = CreateWall(arena.transform, "CenterWall", new Vector3(-1.6f, 0.75f, 0.5f), new Vector3(2.0f, 1.5f, 0.6f), wMat);

        GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
        target.name = "Target"; target.tag = "Target";
        target.transform.SetParent(arena.transform, false);
        target.transform.localPosition = new Vector3(-3.2f, 0.5f, 4.0f);
        target.GetComponent<BoxCollider>().isTrigger = true;
        target.GetComponent<Renderer>().sharedMaterial = tMat;

        GameObject hazard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hazard.name = "PatrolHazard"; hazard.tag = "Hazard";
        hazard.transform.SetParent(arena.transform, false);
        hazard.transform.localPosition = new Vector3(0f, 0.5f, -1.2f);
        hazard.transform.localScale = new Vector3(1.5f, 1f, 1f);
        hazard.GetComponent<BoxCollider>().isTrigger = true;
        hazard.GetComponent<Renderer>().sharedMaterial = hMat;

        GameObject agentObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        agentObj.name = useQCST ? "QCSTAgent" : "StandardAgent";
        agentObj.transform.SetParent(arena.transform, false);
        agentObj.transform.localPosition = new Vector3(0f, 0.5f, -4.0f);
        agentObj.GetComponent<Renderer>().sharedMaterial = aMat;

        agentObj.AddComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        var agent = agentObj.AddComponent<RaycastBenchmarkAgent>();
        agent.useQCST = useQCST;
        agent.target = target.transform;
        agent.patrolHazard = hazard.transform;
        agent.centerWall = centerWall.transform;

        var raySensor = agentObj.AddComponent<RayPerceptionSensorComponent3D>();
        raySensor.SensorName = "VisionRays";
        raySensor.RaysPerDirection = 7;
        raySensor.MaxRayDegrees = 75f;
        raySensor.RayLength = 12f;
        raySensor.DetectableTags = new List<string> { "Target", "Hazard", "Wall" };

        var bp = agentObj.GetComponent<BehaviorParameters>();
        bp.BehaviorName = brainName;
        bp.BehaviorType = BehaviorType.Default;
        bp.BrainParameters.VectorObservationSize = 4;
        bp.BrainParameters.ActionSpec = Unity.MLAgents.Actuators.ActionSpec.MakeContinuous(2);
        agentObj.AddComponent<DecisionRequester>().DecisionPeriod = 5;
    }

    private static GameObject CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name; wall.tag = "Wall";
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = pos;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = mat;
        return wall;
    }
}
