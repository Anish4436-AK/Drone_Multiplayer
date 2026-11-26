using UnityEngine;
using UnityEngine.UI;

public class DroneSelectionManager : MonoBehaviour
{
    public static DroneSelectionManager Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] public GameObject mainMenuPanel;
    [SerializeField] public GameObject droneSelectionPanel;
    [SerializeField] public GameObject platformSelectionPanel;


    [Header("Drone Buttons")]
    [SerializeField] private Button drone1Button;
    [SerializeField] private Button drone2Button;
    [SerializeField] private Button drone3Button;

    [Header("Join")]
    [SerializeField] private Button joinButton;

    private int selectedDrone = -1;

    public static bool OpenDroneSelectionOnLoad = false;

    public int SelectedDrone => selectedDrone;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (OpenDroneSelectionOnLoad)
        {
            OpenDroneSelectionOnLoad = false;

            mainMenuPanel.SetActive(false);
            platformSelectionPanel.SetActive(false);
            droneSelectionPanel.SetActive(true);

            selectedDrone = -1;
            joinButton.interactable = false;

            Debug.Log("Returned to Drone Selection after session ended.");
        }
        else
        {
            droneSelectionPanel.SetActive(false);
            platformSelectionPanel.SetActive(false);
            mainMenuPanel.SetActive(true);

            joinButton.interactable = false;
        }
    }

    // Called by the MAIN MENU Join Session button
    public void OpenDroneSelection()
    {
        mainMenuPanel.SetActive(false);
        platformSelectionPanel.SetActive(true);

        selectedDrone = -1;
        joinButton.interactable = false;

        Debug.Log("Drone Selection Opened");
    }

    public void SelectDrone(int droneIndex)
    {
        selectedDrone = droneIndex;

        joinButton.interactable = true;

        Debug.Log($"Drone {selectedDrone + 1} Selected");
    }

    // Called by the FINAL Join button
    public void JoinSession()
    {
        if (selectedDrone < 0)
        {
            Debug.LogWarning("Please select a drone first.");
            return;
        }

        Debug.Log($"Joining Session with Drone {selectedDrone + 1}");

        ConnectionManager.Instance.JoinSession(selectedDrone);
    }

    public void DroneSelectionBack()
    {
        droneSelectionPanel.SetActive(false);
        platformSelectionPanel.SetActive(true);
    }

    public void PlatformSelectionBack()
    {
        platformSelectionPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
    }
}