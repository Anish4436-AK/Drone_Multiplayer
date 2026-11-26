using UnityEngine;

public class MainMenuUI : MonoBehaviour
{
    public static MainMenuUI Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void OnCreateSessionClicked()
    {
        if (ConnectionManager.Instance == null)
        {
            Debug.LogError("ConnectionManager Instance is missing!");
            return;
        }

        if (LobbyManager.Instance == null)
        {
            Debug.LogError("LobbyManager Instance is missing!");
            return;
        }

        // Start hosting the session
        ConnectionManager.Instance.CreateSession();

        // Switch instructor panels
        LobbyManager.Instance.InstructorCreatePanel.SetActive(false);
        LobbyManager.Instance.InstructorStartPanel.SetActive(true);

        Debug.Log("Create Session button clicked successfully.");
    }
}
