
using TMPro;
using UnityEngine;

public class SplitTelemetryUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text droneNameText;
    [SerializeField] private TMP_Text altitudeText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text scoreText;

    private DroneTelemetry targetDrone;
    private int droneNumber;

    private void Update()
    {
        if (targetDrone == null)
            return;

        UpdateTelemetry();
    }

    private void UpdateTelemetry()
    {
        if (altitudeText != null)
        {
            altitudeText.text =
                $"Altitude: {targetDrone.Altitude.Value:F1} m";
        }

        if (speedText != null)
        {
            speedText.text =
                $"Speed: {targetDrone.Speed.Value:F1} m/s";
        }

        if (statusText != null)
        {
            statusText.text = targetDrone.IsArmed()
                ? "Status: ARMED"
                : "Status: DISARMED";
        }

        if (scoreText != null)
        {
            scoreText.text =
                $"Score: {targetDrone.Score.Value} / " +
                $"{targetDrone.TotalObstacles.Value}";
        }
    }

    public void SetTargetDrone(DroneTelemetry drone, int number)
    {
        targetDrone = drone;
        droneNumber = number;

        if (droneNameText != null)
            droneNameText.text = $"Drone {droneNumber}";

        if (targetDrone != null)
            UpdateTelemetry();
    }
}
