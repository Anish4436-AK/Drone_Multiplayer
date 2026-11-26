
using UnityEngine;

public class MobileControlsUI : MonoBehaviour
{
    [SerializeField] private GameObject mobileControls;

    private void Start()
    {
        if (ControlModeManager.Instance == null)
        {
            Debug.LogError("ControlModeManager not found!");
            return;
        }

        bool isMobile =
            ControlModeManager.Instance.SelectedMode
            == DroneControlMode.Mobile;

        mobileControls.SetActive(isMobile);
    }
}
