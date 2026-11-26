
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ObstacleCourseManager : MonoBehaviour
{
    public static ObstacleCourseManager Instance { get; private set; }

    [Header("Obstacle Prefab")]
    [SerializeField] private GameObject obstaclePrefab;

    [Header("Course Layout")]
    [SerializeField] private float startDistance = 25f;
    [SerializeField] private float spacing = 30f;

    [SerializeField]
    private float[] lanes = { -10f, -20f, 0f, 10f, 20f };

    [SerializeField]
    private float[] heights = { 0f, 3f, 6f, 10f };

    [Header("Hard Mode")]
    [SerializeField] private int hardObstacleCount = 10;

    // Names must match the Unity Project Settings layers.
    private static readonly string[] CourseLayerNames =
    {
        "Course_Trainee1",
        "Course_Trainee2",
        "Course_Trainee3",
        "Course_Trainee4"
    };

    private class CourseProgress
    {
        public Vector3 origin;
        public Vector3 forward;
        public Vector3 right;

        public int passedCount;
        public int nextSpawnIndex;
        public int layer;
    }

    // One independent course for every trainee.
    private readonly Dictionary<ulong, CourseProgress> courses = new();

    // Maps each trainee Client ID to their Unity Layer.
    private readonly Dictionary<ulong, int> courseLayers = new();

    private ulong? instructorViewedClientId;

    private bool IsServer =>
        NetworkManager.Singleton != null &&
        NetworkManager.Singleton.IsServer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // =====================================================
    // CREATE COURSES
    // =====================================================

    public void CreateCoursesForAllTrainees()
    {
        if (!IsServer)
            return;

        if (obstaclePrefab == null)
        {
            Debug.LogError("[ObstacleCourseManager] Obstacle prefab missing!");
            return;
        }

        if (SessionManager.Instance == null ||
            SpawnManager.Instance == null)
        {
            Debug.LogError(
                "[ObstacleCourseManager] SessionManager or SpawnManager missing!"
            );
            return;
        }

        List<PlayerData> trainees =
            SessionManager.Instance.GetTrainees();

        if (trainees.Count == 0)
        {
            Debug.LogWarning("No trainees available to create courses.");
            return;
        }

        // Clear previous session data.
        courses.Clear();
        courseLayers.Clear();

        instructorViewedClientId = trainees[0].ClientId;

        Debug.Log(
            $"[ObstacleCourseManager] Creating courses for {trainees.Count} trainees."
        );

        for (int i = 0; i < trainees.Count; i++)
        {
            PlayerData trainee = trainees[i];

            // Maximum four independently filtered courses.
            if (i >= CourseLayerNames.Length)
            {
                Debug.LogError(
                    "Maximum supported trainees for course filtering is 4."
                );
                break;
            }

            // Get the assigned Unity Layer.
            string layerName = CourseLayerNames[i];

            int courseLayer = LayerMask.NameToLayer(layerName);

            if (courseLayer == -1)
            {
                Debug.LogError(
                    $"Unity Layer not found: {layerName}. Check Tags and Layers."
                );
                continue;
            }

            NetworkObject drone =
                SpawnManager.Instance.GetDrone(trainee.ClientId);

            if (drone == null)
            {
                Debug.LogError(
                    $"No drone found for Client {trainee.ClientId}"
                );
                continue;
            }

            CourseProgress course = new CourseProgress
            {
                origin = drone.transform.position,
                forward = drone.transform.forward,
                right = drone.transform.right,
                passedCount = 0,
                nextSpawnIndex = 0,
                layer = courseLayer
            };

            courses[trainee.ClientId] = course;
            courseLayers[trainee.ClientId] = courseLayer;

            Debug.Log(
                $"[ObstacleCourseManager] Client {trainee.ClientId} " +
                $"assigned Layer {layerName}"
            );

            DroneTelemetry telemetry =
                drone.GetComponent<DroneTelemetry>();

            int total;

            if (SessionManager.Instance.SelectedDifficulty ==
                SessionManager.Difficulty.Easy)
            {
                total =
                    SessionManager.Instance.S1ObstacleCount +
                    SessionManager.Instance.S2ObstacleCount +
                    SessionManager.Instance.S3ObstacleCount;

                if (telemetry != null)
                    telemetry.SetCourseTotalServer(total);

                // Start Stage 1.
                SpawnStage(
                    trainee.ClientId,
                    course,
                    SessionManager.Instance.S1ObstacleCount,
                    1
                );
            }
            else
            {
                total = hardObstacleCount;

                if (telemetry != null)
                    telemetry.SetCourseTotalServer(total);

                // Hard Mode starts with one obstacle.
                if (total > 0)
                {
                    SpawnStage(
                        trainee.ClientId,
                        course,
                        1,
                        4
                    );
                }
            }
        }

        Debug.Log(
            $"[ObstacleCourseManager] Created {courses.Count} independent courses."
        );
    }

    // =====================================================
    // SPAWN STAGES
    // =====================================================

    private void SpawnStage(
        ulong traineeId,
        CourseProgress course,
        int count,
        int stage)
    {
        for (int i = 0; i < count; i++)
        {
            SpawnObstacle(traineeId, course, stage);
        }
    }

    // =====================================================
    // SPAWN INDIVIDUAL OBSTACLE
    // =====================================================

    private void SpawnObstacle(
        ulong traineeId,
        CourseProgress course,
        int stage)
    {
        if (!IsServer)
            return;

        float lane = 0f;
        float height = 0f;

        // S1: Straight course.
        // S2: Horizontal lane changes.
        // S3: Horizontal and vertical changes.
        // Hard: Horizontal and vertical changes.

        if (stage == 2)
        {
            lane = lanes[Random.Range(0, lanes.Length)];
        }
        else if (stage == 3 || stage == 4)
        {
            lane = lanes[Random.Range(0, lanes.Length)];

            height = heights[
                Random.Range(0, heights.Length)
            ];
        }

        float distance =
            startDistance + course.nextSpawnIndex * spacing;

        Vector3 position =
            course.origin +
            course.forward * distance +
            course.right * lane +
            Vector3.up * height;

        GameObject obstacle = Instantiate(
            obstaclePrefab,
            position,
            Quaternion.LookRotation(course.forward, Vector3.up)
        );

        // Assign the trainee-specific layer recursively.
        SetLayerRecursively(
            obstacle,
            course.layer
        );

        NetworkObject networkObject =
            obstacle.GetComponent<NetworkObject>();

        ObstacleCounter counter =
            obstacle.GetComponent<ObstacleCounter>();

        if (networkObject == null || counter == null)
        {
            Debug.LogError(
                "Obstacle prefab needs NetworkObject and ObstacleCounter on its root."
            );

            Destroy(obstacle);
            return;
        }

        // Assign this obstacle to its trainee.
        counter.Initialize(traineeId);

        // Only the assigned trainee receives this obstacle.
        // Instructor is the Host and retains its local objects.
        networkObject.CheckObjectVisibility =
            clientId => clientId == traineeId;

        // Spawn the network object.
        networkObject.Spawn();

        course.nextSpawnIndex++;

        Debug.Log(
            $"[ObstacleCourseManager] Obstacle spawned for Client {traineeId} " +
            $"at {position} | Layer: {LayerMask.LayerToName(course.layer)}"
        );
    }

    // =====================================================
    // ASSIGN LAYER TO ALL CHILD OBJECTS
    // =====================================================

    private void SetLayerRecursively(
        GameObject obj,
        int layer)
    {
        obj.layer = layer;

        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(
                child.gameObject,
                layer
            );
        }
    }

    // =====================================================
    // OBSTACLE PROGRESSION AND SCORING
    // =====================================================

    public void RegisterObstaclePassed(ulong traineeId)
    {
        if (!IsServer)
            return;

        if (!courses.TryGetValue(
            traineeId,
            out CourseProgress course))
        {
            Debug.LogWarning(
                $"No obstacle course found for Client {traineeId}"
            );
            return;
        }

        course.passedCount++;

        NetworkObject drone =
            SpawnManager.Instance.GetDrone(traineeId);

        if (drone != null)
        {
            DroneTelemetry telemetry =
                drone.GetComponent<DroneTelemetry>();

            if (telemetry != null)
            {
                telemetry.AddObstacleScoreServer();
            }
        }

        if (SessionManager.Instance.SelectedDifficulty ==
            SessionManager.Difficulty.Easy)
        {
            int s1 = SessionManager.Instance.S1ObstacleCount;
            int s2 = SessionManager.Instance.S2ObstacleCount;

            // S1 completed: spawn S2.
            if (course.passedCount == s1)
            {
                Debug.Log(
                    $"Client {traineeId} completed S1. Starting S2."
                );

                SpawnStage(
                    traineeId,
                    course,
                    SessionManager.Instance.S2ObstacleCount,
                    2
                );
            }

            // S2 completed: spawn S3.
            else if (course.passedCount == s1 + s2)
            {
                Debug.Log(
                    $"Client {traineeId} completed S2. Starting S3."
                );

                SpawnStage(
                    traineeId,
                    course,
                    SessionManager.Instance.S3ObstacleCount,
                    3
                );
            }
        }
        else
        {
            // Hard mode: spawn next obstacle after each pass.
            if (course.passedCount < hardObstacleCount)
            {
                SpawnStage(
                    traineeId,
                    course,
                    1,
                    4
                );
            }
        }

        Debug.Log(
            $"Client {traineeId} Score: {course.passedCount}"
        );
    }

    // =====================================================
    // INSTRUCTOR TRAINEE SELECTION
    // =====================================================

    public void SetInstructorViewedTrainee(ulong traineeId)
    {
        if (!IsServer)
            return;

        if (!courseLayers.ContainsKey(traineeId))
        {
            Debug.LogWarning(
                $"No course found for selected Client {traineeId}"
            );
            return;
        }

        instructorViewedClientId = traineeId;

        Debug.Log(
            $"Instructor selected Client {traineeId}"
        );
    }

    // =====================================================
    // CAMERA-SPECIFIC COURSE VISIBILITY
    // =====================================================

    public void ConfigureCameraForTrainee(
        Camera cam,
        ulong traineeId)
    {
        if (cam == null)
        {
            Debug.LogError(
                "[ObstacleCourseManager] Camera reference is NULL!"
            );
            return;
        }

        if (!courseLayers.TryGetValue(
            traineeId,
            out int selectedLayer))
        {
            Debug.LogError(
                $"No obstacle course layer found for Client {traineeId}"
            );
            return;
        }

        // Build a mask containing all trainee course layers.
        int allCourseLayersMask = 0;

        foreach (int layer in courseLayers.Values)
        {
            allCourseLayersMask |= 1 << layer;
        }

        // Keep normal camera layers.
        // Remove every course layer.
        // Add only the selected trainee's course layer.
        cam.cullingMask =
            (cam.cullingMask & ~allCourseLayersMask) |
            (1 << selectedLayer);

        Debug.Log(
            $"[ObstacleCourseManager] Camera {cam.name} displays " +
            $"Client {traineeId}'s course. Layer: " +
            LayerMask.LayerToName(selectedLayer)
        );
    }

    // =====================================================
    // GET COURSE LAYER
    // =====================================================

    public int GetCourseLayer(ulong traineeId)
    {
        if (courseLayers.TryGetValue(
            traineeId,
            out int layer))
        {
            return layer;
        }

        return -1;
    }

    // =====================================================
    // CLEANUP
    // =====================================================

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
