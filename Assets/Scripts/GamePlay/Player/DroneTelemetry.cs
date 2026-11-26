using Unity.Netcode;
using UnityEngine;

public class DroneTelemetry : NetworkBehaviour
{
    private Rigidbody rb;
    private DroneMotor droneMotor;

    public NetworkVariable<float> Altitude =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

    public NetworkVariable<float> Speed =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

    // Individual score for this drone
    public NetworkVariable<int> Score =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

    // Total possible obstacles for this drone
    public NetworkVariable<int> TotalObstacles =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        droneMotor = GetComponent<DroneMotor>();
    }


    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        Score.Value = 0;
        TotalObstacles.Value = 0;
    }


    private void Update()
    {
        if (!IsOwner)
            return;

        Altitude.Value = transform.position.y;

        if (rb != null)
        {
            Speed.Value = rb.velocity.magnitude;
        }
    }

    public void SetCourseTotalServer(int total)
    {
        if (!IsServer)
            return;

        TotalObstacles.Value = Mathf.Max(0, total);
    }

    public void AddObstacleScoreServer()
    {
        if (!IsServer)
            return;

        if (Score.Value < TotalObstacles.Value)
        {
            Score.Value++;

            Debug.Log(
                $"Drone {OwnerClientId} Score: {Score.Value}/{TotalObstacles.Value}"
            );
        }
    }


    public bool IsArmed()
    {
        if (droneMotor == null)
            return false;

        return droneMotor.isArmed.Value;
    }
}