using UnityEngine;

public enum DroneControlMode
{
    PC,
    Mobile
}

public class ControlModeManager : MonoBehaviour
{
    public static ControlModeManager Instance { get; private set; }

    public DroneControlMode SelectedMode { get; private set; }
        = DroneControlMode.PC;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SelectPC()
    {
        SelectedMode = DroneControlMode.PC;
        DroneSelectionManager.Instance.droneSelectionPanel.SetActive(true);
        DroneSelectionManager.Instance.platformSelectionPanel.SetActive(false);
    }

    public void SelectMobile()
    {
        SelectedMode = DroneControlMode.Mobile;
        DroneSelectionManager.Instance.droneSelectionPanel.SetActive(true);
        DroneSelectionManager.Instance.platformSelectionPanel.SetActive(false);
    }
}
