using Unity.Netcode;
using System.Collections;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ConnectionManager : MonoBehaviour
{
    public static ConnectionManager Instance { get; private set; }

    [Header("LAN Settings")]
    [SerializeField] private ushort port = 7777;
    private int pendingSelectedDrone = -1;
    private bool isEndingSession = false;
    private bool callbacksRegistered = false;
    private bool waitingForHost = false;
    private bool hasJoinedSession = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (LANDiscovery.Instance != null)
        {
            LANDiscovery.Instance.OnHostFound += OnHostFound;
        }
    }

    // =========================================================
    // CREATE SESSION - INSTRUCTOR
    // =========================================================

    public void CreateSession()
    {
        Debug.Log("Create Session Requested");

        RegisterCallbacks();

        SetupConnectionApproval();

        UnityTransport transport =
            NetworkManager.Singleton
                .GetComponent<UnityTransport>();

        transport.SetConnectionData(
            "0.0.0.0",
            port,
            "0.0.0.0");

        bool success =
            NetworkManager.Singleton.StartHost();

        Debug.Log($"StartHost : {success}");

        if (!success)
        {
            Debug.LogError("Failed to start Host.");
            return;
        }


        if (LANDiscovery.Instance != null)
            LANDiscovery.Instance.StartHostDiscovery();

        LobbyManager.Instance.InstructorCreatePanel.SetActive(false);
        LobbyManager.Instance.InstructorStartPanel.SetActive(true);

    }
    public void OnInstructorClick()
    {
        
        SessionManager.Instance.SetHost(true);
        SceneManager.LoadScene("Lobby");


    }

    // =========================================================
    // JOIN SESSION - TRAINEE
    // =========================================================

    public void JoinSession(int selectedDrone)
    {
        Debug.Log(
            $"Join Session Requested - Drone: {selectedDrone}");

        // Store the selection so it survives until
        // LAN discovery finds the Host.
        pendingSelectedDrone = selectedDrone;
        hasJoinedSession = false;


        // Make sure the selection is valid.
        if (pendingSelectedDrone < 0)
        {
            Debug.LogError(
                "Join cancelled: No drone has been selected.");

            return;
        }

        SessionManager.Instance.SetSelectedDrone(
            pendingSelectedDrone);

        RegisterCallbacks();

        if (LANDiscovery.Instance == null)
        {
            Debug.LogError("LANDiscovery Instance is NULL!");
            return;
        }

        waitingForHost = true;

        Debug.Log(
            $"Searching for Instructor... " +
            $"Selected Drone = {pendingSelectedDrone}");

        LANDiscovery.Instance.StartClientDiscovery();
    }

    // =========================================================
    // HOST FOUND
    // =========================================================

    private void OnHostFound(string hostIP)
    {
        if (!waitingForHost)
            return;

        waitingForHost = false;

        Debug.Log(
            $"Instructor found automatically at {hostIP}");

        if (pendingSelectedDrone < 0)
        {
            Debug.LogError(
                "Cannot connect because selected drone is -1.");

            return;
        }

        // -------------------------------------------------
        // SEND DRONE SELECTION TO HOST
        // -------------------------------------------------

        NetworkManager.Singleton.NetworkConfig.ConnectionData =
            System.Text.Encoding.UTF8.GetBytes(
                pendingSelectedDrone.ToString());

        Debug.Log(
            $"Sending Drone Selection to Host: " +
            $"{pendingSelectedDrone}");

        // -------------------------------------------------
        // CONFIGURE UNITY TRANSPORT
        // -------------------------------------------------

        Unity.Netcode.Transports.UTP.UnityTransport transport =
            NetworkManager.Singleton
                .GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();

        transport.SetConnectionData(
            hostIP,
            port);

        Debug.Log(
            $"Connecting to Instructor: {hostIP}:{port}");

        // -------------------------------------------------
        // START CLIENT
        // -------------------------------------------------

        bool success =
            NetworkManager.Singleton.StartClient();

        Debug.Log(
            $"StartClient : {success}");

        if (!success)
        {
            Debug.LogError(
                "Failed to start Client.");

            waitingForHost = false;
        }
    }

    // =========================================================
    // CALLBACKS
    // =========================================================

    private void RegisterCallbacks()
    {
        if (callbacksRegistered)
            return;

        NetworkManager.Singleton.OnClientConnectedCallback +=
            OnClientConnected;

        NetworkManager.Singleton.OnClientDisconnectCallback +=
            OnClientDisconnected;

        callbacksRegistered = true;

        Debug.Log("Network Callbacks Registered");
    }


    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"Client Connected : {clientId}");

        if (NetworkManager.Singleton.IsHost &&
            clientId == NetworkManager.Singleton.LocalClientId)
        {
            SessionManager.Instance.RegisterPlayer(
                clientId,
                PlayerRole.Instructor,
                -1);
        }

        if (!NetworkManager.Singleton.IsHost &&
            clientId == NetworkManager.Singleton.LocalClientId)
        {
            hasJoinedSession = true;

            Debug.Log("Trainee successfully joined the session.");
        }
    }



   private void OnClientDisconnected(ulong clientId)
   {
        Debug.Log($"Client Disconnected: {clientId}");

        if (SessionManager.Instance != null)
            SessionManager.Instance.RemovePlayer(clientId);

        if (NetworkManager.Singleton == null)
            return;

        bool isLocalClient =
            clientId == NetworkManager.Singleton.LocalClientId;

        bool isHost = NetworkManager.Singleton.IsHost;

        Debug.Log(
            $"Disconnect Check | LocalClient: {isLocalClient} | " +
            $"IsHost: {isHost} | HasJoined: {hasJoinedSession} | " +
            $"ClientID: {clientId} | LocalID: {NetworkManager.Singleton.LocalClientId}");

        if (!isHost && isLocalClient && hasJoinedSession)
        {
            Debug.Log("Instructor ended session. Returning trainee to Drone Selection.");

            hasJoinedSession = false;
            waitingForHost = false;
            pendingSelectedDrone = -1;

            SessionManager.Instance.EndSession();

            DroneSelectionManager.OpenDroneSelectionOnLoad = true;

            StartCoroutine(ReturnToDroneSelection());
        }
   }

    private IEnumerator ReturnToDroneSelection()
    {
        while (NetworkManager.Singleton != null &&
               NetworkManager.Singleton.IsListening)
        {
            yield return null;
        }

        SceneManager.LoadScene("Main Menu");
    }


    public void EndSessionAndReturn()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.IsHost)
        {
            Debug.LogWarning("Only the instructor can end the session.");
            return;
        }

        if (isEndingSession)
            return;

        isEndingSession = true;

        Debug.Log("Instructor is ending the session.");

        StartCoroutine(ShutdownAndReturn());
    }

    private IEnumerator ShutdownAndReturn()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        // Stop the host and disconnect all trainees.
        networkManager.Shutdown();

        // Wait until NGO has stopped listening.
        while (networkManager != null && networkManager.IsListening)
        {
            yield return null;
        }

        Debug.Log("Network session has stopped.");

        // Clear the session data after shutdown.
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.EndSession();
        }

        SceneManager.LoadScene("Lobby");

        isEndingSession = false;
    }


    private void OnDestroy()
    {
        if (LANDiscovery.Instance != null)
        {
            LANDiscovery.Instance.OnHostFound -=
                OnHostFound;
        }

        if (!callbacksRegistered)
            return;

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -=
                OnClientConnected;

            NetworkManager.Singleton.OnClientDisconnectCallback -=
                OnClientDisconnected;
        }

        callbacksRegistered = false;
    }

    private void SetupConnectionApproval()
    {
        NetworkManager.Singleton.ConnectionApprovalCallback =
            ApprovalCheck;
    }

    private void ApprovalCheck(
      NetworkManager.ConnectionApprovalRequest request,
      NetworkManager.ConnectionApprovalResponse response)
    {
        // Host does not need a drone.
        if (request.ClientNetworkId ==
            NetworkManager.Singleton.LocalClientId)
        {
            response.Approved = true;
            response.CreatePlayerObject = false;
            response.Pending = false;

            Debug.Log(
                "Connection Approval: Host connection approved.");

            return;
        }

        int selectedDrone = -1;

        if (request.Payload != null &&
            request.Payload.Length > 0)
        {
            string droneData =
                System.Text.Encoding.UTF8.GetString(
                    request.Payload);

            int.TryParse(
                droneData,
                out selectedDrone);
        }

        Debug.Log(
            $"Connection Approval - " +
            $"Client {request.ClientNetworkId} " +
            $"Drone: {selectedDrone}");

        if (selectedDrone < 0 || selectedDrone > 1)
        {
            response.Approved = false;
            response.CreatePlayerObject = false;
            response.Pending = false;
            response.Reason = "Invalid drone selection.";

            Debug.LogError(
                $"Invalid drone selection for Client " +
                $"{request.ClientNetworkId}: {selectedDrone}");

            return;
        }

        SessionManager.Instance.RegisterPlayer(
            request.ClientNetworkId,
            PlayerRole.Trainee,
            selectedDrone);

        response.Approved = true;
        response.CreatePlayerObject = false;
        response.Pending = false;

        Debug.Log(
            $"Client {request.ClientNetworkId} " +
            $"approved with Drone {selectedDrone}");
    }
}