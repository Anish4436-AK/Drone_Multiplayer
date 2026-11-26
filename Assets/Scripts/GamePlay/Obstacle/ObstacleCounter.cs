//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;
////using static UnityEditor.Experimental.AssetDatabaseExperimental.AssetDatabaseCounters;

//public class ObstacleCounter : MonoBehaviour
//{
//   public bool Triggered = false;


//    void OnTriggerEnter(Collider other)
//    {
//        if (Triggered)
//        {
//            return;
//        }

//        if (other.gameObject.tag == "Player")
//        {
//            ObstacleManagerCounter Counter = GetComponentInParent<ObstacleManagerCounter>();

//            DroneTelemetry droneTelemetry = other.GetComponentInParent<DroneTelemetry>();

//            if (droneTelemetry != null && droneTelemetry.IsOwner)
//            {
//                droneTelemetry.RegisterObstaclePassed();
//            }

//            if (Counter != null)
//            {
//                Counter.obstacleCount++;
//                if (SessionManager.Instance.SelectedDifficulty==SessionManager.Difficulty.Hard)
//                {
//                    Counter.isDifficult = true;
//                    Counter.obstacleSpawn.ObstacleSpawner();
//                }
//            //Debug.Log("Obstacle Count: " + Counter.obstacleCount);                
//            }
//            Counter.isDifficult = false;
//            Triggered = true;
//        }

//    }
//}


using Unity.Netcode;
using UnityEngine;

public class ObstacleCounter : NetworkBehaviour
{
    private ulong targetClientId;
    private bool alreadyPassed;

    private Renderer[] obstacleRenderers;

    private void Awake()
    {
        obstacleRenderers =
            GetComponentsInChildren<Renderer>(true);
    }

    // Called by ObstacleCourseManager before NetworkObject.Spawn().
    public void Initialize(ulong traineeId)
    {
        targetClientId = traineeId;
    }

    private void OnTriggerEnter(Collider other)
    {
        // The trainee's client detects its own drone passing the obstacle.
        // The Host/Server does not submit a second request.
        if (!IsClient || IsServer)
            return;

        DroneTelemetry telemetry =
            other.GetComponentInParent<DroneTelemetry>();

        if (telemetry == null || !telemetry.IsOwner)
            return;

        RequestObstaclePassedServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestObstaclePassedServerRpc(
        ServerRpcParams rpcParams = default)
    {
        if (!IsServer || alreadyPassed)
            return;

        ulong senderId =
            rpcParams.Receive.SenderClientId;

        // Only the trainee assigned to this obstacle can score it.
        if (senderId != targetClientId)
        {
            Debug.LogWarning(
                $"Rejected obstacle pass from Client {senderId}."
            );
            return;
        }

        alreadyPassed = true;

        if (ObstacleCourseManager.Instance != null)
        {
            ObstacleCourseManager.Instance
                .RegisterObstaclePassed(targetClientId);
        }
    }

    // This controls only the instructor's local visual display.
    // It does not disable colliders or affect other clients.
    public void SetInstructorVisible(bool visible)
    {
        if (obstacleRenderers == null)
            return;

        foreach (Renderer obstacleRenderer in obstacleRenderers)
        {
            if (obstacleRenderer != null)
                obstacleRenderer.enabled = visible;
        }
    }
}
