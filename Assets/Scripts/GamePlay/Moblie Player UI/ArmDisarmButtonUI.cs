
using UnityEngine;
using TMPro;
using Unity.Netcode;

public class ArmDisarmButtonUI : MonoBehaviour
{
    [SerializeField] private TMP_Text buttonText;

    private DroneMotor ownedDrone;

    private void Update()
    {
        // Find this trainee's owned drone after it spawns.
        if (ownedDrone == null)
        {
            DroneMotor[] drones = FindObjectsOfType<DroneMotor>();

            foreach (DroneMotor drone in drones)
            {
                if (drone.IsSpawned && drone.IsOwner)
                {
                    ownedDrone = drone;
                    break;
                }
            }
        }

        if (buttonText != null && ownedDrone != null)
        {
            buttonText.text = ownedDrone.IsArmed ? "DISARM" : "ARM";
        }
    }

    public void OnArmDisarmButtonPressed()
    {
        if (ownedDrone == null)
        {
            Debug.LogWarning("Your drone has not spawned yet.");
            return;
        }

        ownedDrone.ToggleArmDisarm();
    }
}
