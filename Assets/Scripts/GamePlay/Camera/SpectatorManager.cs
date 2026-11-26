
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class SpectatorManager : MonoBehaviour
{
    public static SpectatorManager Instance;

    [Header("References")]
    [SerializeField] private Camera spectatorCamera;
    [SerializeField] private TMP_Dropdown playerDropdown;
    [SerializeField] private GameObject instructorPanel;
    [SerializeField] private TelemetryUI telemetryUI;

    private readonly List<ulong> traineeIds = new();

    private Transform currentTarget;
    private bool isHost;

    private void Awake()
    {
        Instance = this;
    }

    private void OnEnable()
    {
        SpawnManager.OnAllDronesSpawned += PopulateDropdown;
    }

    private void Start()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("[SpectatorManager] NetworkManager is NULL!");
            return;
        }

        isHost = NetworkManager.Singleton.IsHost;

        if (spectatorCamera != null)
            spectatorCamera.gameObject.SetActive(isHost);

        if (instructorPanel != null)
            instructorPanel.SetActive(isHost);

        if (!isHost)
            return;

        if (playerDropdown == null)
        {
            Debug.LogError(
                "[SpectatorManager] Player Dropdown is not assigned in Inspector!"
            );
            return;
        }

        playerDropdown.onValueChanged.AddListener(OnPlayerSelected);

        Debug.Log("[SpectatorManager] Instructor spectator system initialized.");

        // Handles cases where drones spawned before Start().
        PopulateDropdown();
    }

    private void LateUpdate()
    {
        if (currentTarget == null || spectatorCamera == null)
            return;

        spectatorCamera.transform.SetPositionAndRotation(
            currentTarget.position,
            currentTarget.rotation
        );
    }

    public void PopulateDropdown()
    {
        if (!isHost)
            return;

        if (playerDropdown == null)
        {
            Debug.LogError("[SpectatorManager] Player Dropdown reference is missing!");
            return;
        }

        if (SessionManager.Instance == null)
        {
            Debug.LogError("[SpectatorManager] SessionManager is NULL!");
            return;
        }

        playerDropdown.ClearOptions();
        traineeIds.Clear();

        List<string> options = new();

        List<PlayerData> trainees =
            SessionManager.Instance.GetTrainees();

        Debug.Log(
            $"[SpectatorManager] Populating dropdown. Trainees: {trainees.Count}"
        );

        foreach (PlayerData trainee in trainees)
        {
            traineeIds.Add(trainee.ClientId);
            options.Add($"Client {trainee.ClientId}");
        }

        playerDropdown.AddOptions(options);

        playerDropdown.interactable = options.Count > 0;

        if (options.Count > 0)
        {
            playerDropdown.SetValueWithoutNotify(0);
            OnPlayerSelected(0);
        }
        else
        {
            Debug.LogWarning("[SpectatorManager] No trainees available for dropdown.");
        }

        Debug.Log(
            $"[SpectatorManager] Dropdown populated with {options.Count} clients."
        );
    }

    private void OnPlayerSelected(int index)
    {
        if (!isHost)
            return;

        if (index < 0 || index >= traineeIds.Count)
            return;

        ulong clientId = traineeIds[index];

        Debug.Log($"[SpectatorManager] Selected Client {clientId}");

        if (SpawnManager.Instance == null)
        {
            Debug.LogError("[SpectatorManager] SpawnManager is NULL!");
            return;
        }

        NetworkObject drone = SpawnManager.Instance.GetDrone(clientId);

        if (drone == null)
        {
            Debug.LogError(
                $"[SpectatorManager] No spawned drone found for Client {clientId}"
            );
            return;
        }

        DroneCameraTarget target =
            drone.GetComponent<DroneCameraTarget>();

        if (target == null || target.FollowTarget == null)
        {
            Debug.LogError(
                $"[SpectatorManager] DroneCameraTarget/FollowTarget missing " +
                $"on Client {clientId}'s drone."
            );
            return;
        }

        currentTarget = target.FollowTarget;

        ObstacleCourseManager.Instance.SetInstructorViewedTrainee(clientId);

        ObstacleCourseManager.Instance.ConfigureCameraForTrainee(
            spectatorCamera,
            clientId
        );

        DroneTelemetry droneTelemetry =
            drone.GetComponent<DroneTelemetry>();

        if (droneTelemetry != null && telemetryUI != null)
        {
            telemetryUI.SetTargetDrone(droneTelemetry);
        }

        // Show only the selected trainee's obstacle course to the instructor.
        if (ObstacleCourseManager.Instance != null)
        {
            ObstacleCourseManager.Instance
                .SetInstructorViewedTrainee(clientId);
        }

        Debug.Log(
            $"[SpectatorManager] Now following Client {clientId}"
        );
    }

    private void OnDisable()
    {
        SpawnManager.OnAllDronesSpawned -= PopulateDropdown;

        if (playerDropdown != null)
            playerDropdown.onValueChanged.RemoveListener(OnPlayerSelected);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
