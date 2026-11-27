using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Administra la conexion al servidor WebSocket, salas multijugador,
/// sincronizacion de jugadores remotos, gemas y marcador en vivo.
/// </summary>
public class MultiplayerManager : MonoBehaviour
{
    public static MultiplayerManager Instance { get; private set; }

    public static readonly Color[] PlayerColors =
    {
        Color.white,
        new Color(0.45f, 0.88f, 1f),
        new Color(1f, 0.58f, 0.78f),
        new Color(0.62f, 1f, 0.68f)
    };

    private static readonly Vector2[] SpawnOffsets =
    {
        new Vector2(-2.5f, 1.8f),
        new Vector2(2.5f, 1.8f),
        new Vector2(-2.5f, -1.8f),
        new Vector2(2.5f, -1.8f)
    };

    private WebSocketClient socket;
    private string pendingActionJson;

    public const string DefaultServerUrl = "wss://recolector-de-gemas.onrender.com";

    public string ServerUrl { get; private set; } = DefaultServerUrl;
    public string LocalPlayerId { get; private set; }
    public string LocalPlayerName { get; private set; } = "Jugador";
    public string RoomCode { get; private set; }
    public string HostId { get; private set; }
    public string SelectedScene { get; private set; } = "Nivel1";
    public bool IsInRoom => !string.IsNullOrEmpty(RoomCode);
    public bool IsHost => !string.IsNullOrEmpty(LocalPlayerId) && LocalPlayerId == HostId;
    public bool IsInMatch { get; private set; }
    public bool IsConnected => socket != null && socket.IsConnected;

    public List<NetPlayerData> RoomPlayers { get; } = new List<NetPlayerData>();
    private readonly Dictionary<string, RemotePlayer> remotePlayers = new Dictionary<string, RemotePlayer>();
    private readonly HashSet<string> initialCollectedItems = new HashSet<string>();

    private PlayerMovement localPlayer;
    private PlayerScore localScore;
    private float sendMoveTimer;
    private const float SendInterval = 1f / 15f;

    public event Action OnRoomUpdated;
    public event Action<string> OnStatusMessage;

    #region DTOs
    [Serializable]
    public class NetPlayerData
    {
        public string id;
        public string name;
        public int colorIndex;
        public int score;
        public float x;
        public float y;
        public float moveX;
        public float moveY;
        public float lastX;
        public float lastY;
        public bool isMoving;
        public bool isHost;
    }

    [Serializable]
    private class ServerMessage
    {
        public string type;
        public string playerId;
        public string id;
        public string code;
        public string sceneName;
        public string hostId;
        public string itemId;
        public string message;
        public bool started;
        public int timeLeft;
        public int delta;
        public int newScore;
        public float x;
        public float y;
        public float moveX;
        public float moveY;
        public float lastX;
        public float lastY;
        public bool isMoving;
        public NetPlayerData[] players;
        public NetPlayerData[] ranking;
        public string[] collectedItems;
    }

    [Serializable]
    private class ClientRoomRequest
    {
        public string type;
        public string name;
        public string code;
        public string sceneName;
    }

    [Serializable]
    private class ClientMoveRequest
    {
        public string type = "move";
        public float x;
        public float y;
        public float moveX;
        public float moveY;
        public float lastX;
        public float lastY;
        public bool isMoving;
    }

    [Serializable]
    private class ClientCollectRequest
    {
        public string type = "collect_item";
        public string itemId;
        public int delta;
    }

    [Serializable]
    private class SimpleTypeRequest
    {
        public string type;
        public string sceneName;
    }
    #endregion

    public static MultiplayerManager EnsureExists()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("MultiplayerManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<MultiplayerManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        string savedUrl = PlayerPrefs.GetString("ServerUrl", DefaultServerUrl);
        if (string.IsNullOrWhiteSpace(savedUrl) || savedUrl == "ws://localhost:8080")
        {
            savedUrl = DefaultServerUrl;
        }
        ServerUrl = savedUrl;
        LocalPlayerName = PlayerPrefs.GetString("PlayerName", "Jugador" + UnityEngine.Random.Range(10, 99));

        socket = gameObject.AddComponent<WebSocketClient>();
        socket.OnConnected += HandleConnected;
        socket.OnMessage += HandleMessage;
        socket.OnError += HandleError;
        socket.OnDisconnected += HandleDisconnected;
    }

    public void ConnectAndSend(string url, string playerName, string actionType, string roomCode = "", string sceneName = "Nivel1")
    {
        ServerUrl = NormalizeWebSocketUrl(url);
        LocalPlayerName = string.IsNullOrWhiteSpace(playerName) ? "Jugador" : playerName.Trim();

        PlayerPrefs.SetString("ServerUrl", ServerUrl);
        PlayerPrefs.SetString("PlayerName", LocalPlayerName);
        PlayerPrefs.Save();

        var req = new ClientRoomRequest
        {
            type = actionType,
            name = LocalPlayerName,
            code = roomCode,
            sceneName = sceneName
        };
        pendingActionJson = JsonUtility.ToJson(req);

        if (socket.IsConnected)
        {
            socket.SendText(pendingActionJson);
            pendingActionJson = null;
        }
        else
        {
            OnStatusMessage?.Invoke("Conectando al servidor...");
            socket.Connect(ServerUrl);
        }
    }

    public void SetRoomScene(string sceneName)
    {
        if (!IsHost || !socket.IsConnected) return;
        socket.SendText(JsonUtility.ToJson(new SimpleTypeRequest { type = "set_scene", sceneName = sceneName }));
    }

    public void StartMatch()
    {
        if (!IsHost || !socket.IsConnected) return;
        socket.SendText("{\"type\":\"start_match\"}");
    }

    public void LeaveRoom()
    {
        IsInMatch = false;
        RoomCode = null;
        HostId = null;
        RoomPlayers.Clear();
        ClearRemotePlayers();

        if (socket != null && socket.IsConnected)
        {
            socket.SendText("{\"type\":\"leave_room\"}");
        }
    }

    public void NotifyItemCollected(string itemId, int delta)
    {
        if (!IsInMatch || !socket.IsConnected) return;
        var req = new ClientCollectRequest { itemId = itemId, delta = delta };
        socket.SendText(JsonUtility.ToJson(req));
    }

    public void OnGameplaySceneReady()
    {
        remotePlayers.Clear();
        localPlayer = FindAnyObjectByType<PlayerMovement>();
        localScore = FindAnyObjectByType<PlayerScore>();

        if (localPlayer != null)
        {
            localPlayer.InputBlocked = false;
            var myData = RoomPlayers.Find(p => p.id == LocalPlayerId);
            if (myData != null)
            {
                Color c = GetColor(myData.colorIndex);
                localPlayer.SetBaseColor(c);
                RemotePlayer.AttachNameTag(localPlayer.transform, myData.name + " (Tu)", c);
                Vector2 offset = SpawnOffsets[Mathf.Abs(myData.colorIndex) % SpawnOffsets.Length];
                localPlayer.transform.position += new Vector3(offset.x, offset.y, 0f);
            }
        }

        if (localScore != null) localScore.SetScore(0);

        foreach (string itemId in initialCollectedItems)
        {
            GameManager.Instance?.MarkItemCollectedRemote(itemId);
        }

        SpawnMissingRemotePlayers();
        RefreshLeaderboardHUD();
    }

    private void Update()
    {
        if (!IsInMatch || !socket.IsConnected || localPlayer == null) return;

        sendMoveTimer += Time.deltaTime;
        if (sendMoveTimer >= SendInterval)
        {
            sendMoveTimer = 0f;
            Vector3 pos = localPlayer.transform.position;
            var req = new ClientMoveRequest
            {
                x = pos.x,
                y = pos.y,
                moveX = localPlayer.Movement.x,
                moveY = localPlayer.Movement.y,
                lastX = localPlayer.LastMoveDirection.x,
                lastY = localPlayer.LastMoveDirection.y,
                isMoving = localPlayer.IsMoving
            };
            socket.SendText(JsonUtility.ToJson(req));
        }
    }

    private void HandleConnected()
    {
        OnStatusMessage?.Invoke("Conectado al servidor.");
        if (!string.IsNullOrEmpty(pendingActionJson))
        {
            socket.SendText(pendingActionJson);
            pendingActionJson = null;
        }
    }

    private void HandleError(string err)
    {
        OnStatusMessage?.Invoke("Error: " + err);
    }

    private void HandleDisconnected()
    {
        if (IsInRoom)
        {
            OnStatusMessage?.Invoke("Desconectado del servidor.");
        }
        IsInMatch = false;
        RoomCode = null;
        OnRoomUpdated?.Invoke();
    }

    private void HandleMessage(string raw)
    {
        ServerMessage msg;
        try
        {
            msg = JsonUtility.FromJson<ServerMessage>(raw);
        }
        catch
        {
            return;
        }
        if (msg == null) return;

        switch (msg.type)
        {
            case "welcome":
                LocalPlayerId = msg.playerId;
                break;

            case "joined_room":
            case "room_state":
                if (!string.IsNullOrEmpty(msg.playerId)) LocalPlayerId = msg.playerId;
                RoomCode = msg.code;
                HostId = msg.hostId;
                SelectedScene = string.IsNullOrEmpty(msg.sceneName) ? "Nivel1" : msg.sceneName;

                RoomPlayers.Clear();
                if (msg.players != null) RoomPlayers.AddRange(msg.players);

                initialCollectedItems.Clear();
                if (msg.collectedItems != null)
                {
                    foreach (string id in msg.collectedItems) initialCollectedItems.Add(id);
                }

                if (msg.started && !IsInMatch)
                {
                    IsInMatch = true;
                    SceneManager.LoadScene(SelectedScene);
                }
                else if (IsInMatch)
                {
                    SyncRemotePlayersList();
                    RefreshLeaderboardHUD();
                }

                OnRoomUpdated?.Invoke();
                break;

            case "match_started":
                IsInMatch = true;
                SelectedScene = string.IsNullOrEmpty(msg.sceneName) ? "Nivel1" : msg.sceneName;
                foreach (var p in RoomPlayers) p.score = 0;
                SceneManager.LoadScene(SelectedScene);
                break;

            case "timer_tick":
                GameHUD.Instance?.UpdateMultiplayerTimer(msg.timeLeft);
                break;

            case "player_moved":
                if (remotePlayers.TryGetValue(msg.id, out RemotePlayer rp))
                {
                    rp.ApplyNetworkState(msg.x, msg.y, msg.moveX, msg.moveY, msg.lastX, msg.lastY, msg.isMoving);
                }
                break;

            case "item_collected":
                GameManager.Instance?.MarkItemCollectedRemote(msg.itemId);
                var collector = RoomPlayers.Find(p => p.id == msg.playerId);
                if (collector != null) collector.score = msg.newScore;

                if (msg.playerId == LocalPlayerId && localScore != null)
                {
                    localScore.SetScore(msg.newScore);
                    GameHUD.Instance?.ShowToast(
                        msg.delta > 0 ? $"+{msg.delta} Gema!" : $"{msg.delta} Trampa!",
                        msg.delta > 0 ? new Color(0.3f, 1f, 0.6f) : new Color(1f, 0.4f, 0.4f));
                }
                else if (collector != null)
                {
                    string action = msg.delta > 0 ? $"+{msg.delta} gema" : $"{msg.delta} trampa";
                    GameHUD.Instance?.ShowToast($"{collector.name}: {action}", new Color(0.95f, 0.82f, 0.45f), 1.3f);
                }
                RefreshLeaderboardHUD();
                break;

            case "respawn_items":
                GameManager.Instance?.RespawnAllItems();
                break;

            case "match_ended":
                SoundFX.EnsureExists();
                SoundFX.Instance?.PlayWin();
                if (localPlayer != null) localPlayer.InputBlocked = true;

                List<string> lines = new List<string>();
                if (msg.ranking != null)
                {
                    for (int i = 0; i < msg.ranking.Length; i++)
                    {
                        var r = msg.ranking[i];
                        lines.Add($"{i + 1}. {r.name} - {r.score} pts");
                    }
                }
                string winner = (msg.ranking != null && msg.ranking.Length > 0) ? msg.ranking[0].name : "Empate";
                GameHUD.Instance?.ShowEndScreen($"GANADOR: {winner}", string.Join("\n", lines));
                break;

            case "error":
                OnStatusMessage?.Invoke(msg.message);
                break;
        }
    }

    private void SpawnMissingRemotePlayers()
    {
        GameObject template = localPlayer != null ? localPlayer.gameObject : null;
        foreach (NetPlayerData p in RoomPlayers)
        {
            if (p.id == LocalPlayerId) continue;
            if (!remotePlayers.ContainsKey(p.id))
            {
                RemotePlayer rp = RemotePlayer.Spawn(p.id, p.name, GetColor(p.colorIndex), template);
                remotePlayers[p.id] = rp;
            }
        }
    }

    private void SyncRemotePlayersList()
    {
        HashSet<string> activeIds = new HashSet<string>();
        foreach (var p in RoomPlayers) activeIds.Add(p.id);

        List<string> toRemove = new List<string>();
        foreach (var kv in remotePlayers)
        {
            if (!activeIds.Contains(kv.Key))
            {
                if (kv.Value != null) Destroy(kv.Value.gameObject);
                toRemove.Add(kv.Key);
            }
        }
        foreach (string id in toRemove) remotePlayers.Remove(id);

        SpawnMissingRemotePlayers();
    }

    private void ClearRemotePlayers()
    {
        foreach (var kv in remotePlayers)
        {
            if (kv.Value != null) Destroy(kv.Value.gameObject);
        }
        remotePlayers.Clear();
    }

    private void RefreshLeaderboardHUD()
    {
        if (GameHUD.Instance == null) return;
        List<NetPlayerData> sorted = new List<NetPlayerData>(RoomPlayers);
        sorted.Sort((a, b) => b.score.CompareTo(a.score));

        List<string> lines = new List<string>();
        foreach (var p in sorted)
        {
            string tag = p.id == LocalPlayerId ? " (Tu)" : "";
            lines.Add($"{p.name}{tag}: {p.score} pts");
        }
        GameHUD.Instance.UpdateLeaderboard(lines, true);
    }

    private static Color GetColor(int idx)
    {
        return PlayerColors[Mathf.Abs(idx) % PlayerColors.Length];
    }

    private static string NormalizeWebSocketUrl(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return DefaultServerUrl;
        string u = raw.Trim();
        u = u.Replace("ws://http://", "ws://").Replace("ws://https://", "wss://");
        u = u.Replace("ws://http//", "ws://").Replace("ws://https//", "wss://");
        if (u.StartsWith("https://")) u = "wss://" + u.Substring(8);
        else if (u.StartsWith("http://")) u = "ws://" + u.Substring(7);
        else if (!u.StartsWith("ws://") && !u.StartsWith("wss://")) u = "ws://" + u;
        return u;
    }
}
