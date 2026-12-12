using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

using System;
using System.Collections;
using System.Collections.Generic;

using TMPro;

using Fusion;
using Fusion.Addons.Physics;
using Fusion.Sockets;

[RequireComponent(typeof(PlayerLocalInput))]
public class SessionLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkObject playerPrefab;
    [SerializeField] private Transform player1Spawn;
    [SerializeField] private Transform player2Spawn;

    [Space(10), Header("User Interface")]
    [SerializeField] private TMP_InputField sessionInput;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private GameObject sessionPanel;


    private readonly Dictionary<PlayerRef, NetworkObject> connectedPlayers = new ();
    private readonly Dictionary<PlayerRef, int> playerSlots = new ();

    private NetworkRunner runner;
    private bool attempted = false;
    private bool busy =  false;

    private PlayerLocalInput localInput;

    private void Awake()
    {
        Application.runInBackground = true;

        localInput = GetComponent<PlayerLocalInput>();

        hostButton.onClick.AddListener(() => StartSession(GameMode.Host));
        joinButton.onClick.AddListener(() => StartSession(GameMode.Client));
        leaveButton.onClick.AddListener(() => LeaveSession());
        quitButton.onClick.AddListener(() => 
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
 #else
            Application.Quit();      
#endif
        });

        menuButton.onClick.AddListener(() =>
                SceneManager.LoadScene("MainMenu"));

        ShowSessionControls(true);
        
    }

#region Session Control Methods
    private async void StartSession(GameMode mode)
    {
        if (attempted || busy) return;

        string sessionName = sessionInput.text.Trim();
        int sceneIndex = SceneManager.GetActiveScene().buildIndex;

        if(playerPrefab == null || sessionName.Length == 0 || sceneIndex < 0)
        {
            statusText.text = "Assign player prefab, enter session name, or add scene to build list.";
            return;
        }

        attempted = true;
        busy = true;

        statusText.text = mode == GameMode.Host ? "Starting Host..." : "Joining session...";

        GameObject runnerObject = new ("Session Runner");

        runnerObject.AddComponent<RunnerSimulatePhysics>();

        runner = runnerObject.AddComponent<NetworkRunner>();
        runner.ProvideInput = true; //Clients DO provide input
        runner.AddCallbacks(this); //THIS object will respond to runner events.

        INetworkSceneManager sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();
        NetworkSceneInfo sceneInfo = new ();
        sceneInfo.AddSceneRef(SceneRef.FromIndex(sceneIndex), LoadSceneMode.Additive);

        try
        {
            StartGameResult result = await runner.StartGame(
                new StartGameArgs
                {
                    GameMode = mode,
                    SessionName = sessionName,
                    PlayerCount = 2,
                    Scene = mode == GameMode.Host ? sceneInfo : null,
                    SceneManager = sceneManager
                }
            );

            statusText.text = result.Ok ?
                $"Connected as {mode} to {sessionName}" :
                $"Could not connect to {sessionName}: {result.ShutdownReason}";
            
            ShowSessionControls(!result.Ok);
        }
        catch(Exception exception)
        {
            statusText.text = "Session start failed.";
            Debug.LogException(exception);
            if(runner != null)
                await runner.Shutdown();
        }
        finally
        {
            busy = false;
        }
    }

    private async void LeaveSession()
    {
        if (busy || runner == null || !runner.IsRunning) return;

        busy = true;

        statusText.text = "Leaving session... ";

        try
        {
            await runner.Shutdown();
        }
        catch (Exception exception)
        {
            statusText.text = "Shutdown failed.";
            Debug.LogException(exception);
        }
        finally
        {
            busy = false;
        }
    }
    private void ShowSessionControls(bool show)
    {
        sessionPanel.SetActive(show);
        leaveButton.gameObject.SetActive(!show);
    }
#endregion

#region Network Runner Callbacks
    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        input.Set(localInput.ReadInput());
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer || connectedPlayers.ContainsKey(player)) return;

        int slot = 0;
        while (playerSlots.ContainsValue(slot))
            slot++;

        Vector3 position = slot == 0 ? player1Spawn.position : player2Spawn.position;
        NetworkObject avatar = runner.Spawn(playerPrefab, position, Quaternion.identity, player);

        runner.SetPlayerObject(player, avatar);

        connectedPlayers.Add(player, avatar);
        playerSlots.Add(player, slot);

        Debug.Log($"Spawned {player} in slot {slot}");
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer) return;
        if (connectedPlayers.TryGetValue(player, out NetworkObject avatar))
        {
            runner.Despawn(avatar);

            connectedPlayers.Remove(player);
            playerSlots.Remove(player);

            Debug.Log($"Removed {player}");
        }
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
        request.Accept();
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        statusText.text = $"Connection Failed: {reason}";
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        statusText.text = $"Disconnected from Server: {reason}";
    }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        statusText.text = $"Session ended: {shutdownReason}";
        ShowSessionControls(true);

        attempted = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        connectedPlayers.Clear();
        playerSlots.Clear();
    }

#region Unused Callbacks
    public void OnConnectedToServer(NetworkRunner runner)
    {
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
    {
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
    }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
    }


#endregion
#endregion
}
