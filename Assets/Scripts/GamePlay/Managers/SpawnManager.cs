
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public static SpawnManager Instance { get; private set; }

    public static event Action OnAllDronesSpawned;

    [Header("Drone Prefabs")]
    [SerializeField] private NetworkObject q6DronePrefab;
    [SerializeField] private NetworkObject gaudaDronePrefab;

    [Header("Spawn Points")]
    [SerializeField] private Transform[] spawnPoints;

    private readonly Dictionary<ulong, NetworkObject> spawnedDrones = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[SpawnManager] Duplicate instance found!");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Debug.Log("[SpawnManager] Initialized.");
    }

    public void SpawnAllPlayers()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        if (networkManager == null || !networkManager.IsServer)
        {
            Debug.LogWarning("[SpawnManager] Not running on server.");
            return;
        }

        if (SessionManager.Instance == null)
        {
            Debug.LogError("[SpawnManager] SessionManager is NULL!");
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogError("[SpawnManager] No spawn points assigned!");
            return;
        }

        List<PlayerData> trainees = SessionManager.Instance.GetTrainees();

        Debug.Log($"[SpawnManager] Trainees found: {trainees.Count}");

        if (trainees.Count == 0)
        {
            Debug.LogError("[SpawnManager] No trainees found in SessionManager!");
            OnAllDronesSpawned?.Invoke();
            return;
        }

        spawnedDrones.Clear();

        for (int i = 0; i < trainees.Count; i++)
        {
            PlayerData trainee = trainees[i];

            if (!networkManager.ConnectedClients.ContainsKey(trainee.ClientId))
            {
                Debug.LogError(
                    $"[SpawnManager] Client {trainee.ClientId} is not connected!"
                );
                continue;
            }

            if (i >= spawnPoints.Length || spawnPoints[i] == null)
            {
                Debug.LogError($"[SpawnManager] Spawn point {i} is missing!");
                break;
            }

            NetworkObject selectedDronePrefab =
                GetDronePrefab(trainee.DroneSelected);

            if (selectedDronePrefab == null)
            {
                Debug.LogError(
                    $"[SpawnManager] Invalid drone selection: " +
                    $"{trainee.DroneSelected} for Client {trainee.ClientId}"
                );
                continue;
            }

            Debug.Log(
                $"[SpawnManager] Spawning Client {trainee.ClientId}, " +
                $"Drone {trainee.DroneSelected}, " +
                $"at {spawnPoints[i].position}"
            );

            NetworkObject drone = Instantiate(
                selectedDronePrefab,
                spawnPoints[i].position,
                spawnPoints[i].rotation
            );

            drone.SpawnWithOwnership(trainee.ClientId);

            if (!drone.IsSpawned)
            {
                Debug.LogError(
                    $"[SpawnManager] Drone failed to spawn for Client {trainee.ClientId}"
                );

                Destroy(drone.gameObject);
                continue;
            }

            spawnedDrones[trainee.ClientId] = drone;

            Debug.Log(
                $"[SpawnManager] SUCCESS: Client {trainee.ClientId} " +
                $"Drone spawned. NetworkObjectId: {drone.NetworkObjectId}"
            );
        }

        Debug.Log(
            $"[SpawnManager] Finished spawning. Total drones: {spawnedDrones.Count}"
        );

        OnAllDronesSpawned?.Invoke();
    }

    private NetworkObject GetDronePrefab(int droneSelected)
    {
        switch (droneSelected)
        {
            case 0:
                return q6DronePrefab;

            case 1:
                return gaudaDronePrefab;

            default:
                return null;
        }
    }

    public NetworkObject GetDrone(ulong clientId)
    {
        spawnedDrones.TryGetValue(clientId, out NetworkObject drone);

        return drone;
    }

    public List<NetworkObject> GetAllDrones()
    {
        return new List<NetworkObject>(spawnedDrones.Values);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
