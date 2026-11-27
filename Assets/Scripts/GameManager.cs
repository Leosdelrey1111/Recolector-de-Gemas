using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Administra el flujo de partida (Solo y Multijugador) en las escenas de juego.
/// Se inicializa automaticamente al cargar cualquier nivel jugable.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private readonly Dictionary<string, CollectibleItem> itemsById = new Dictionary<string, CollectibleItem>();
    private int totalGems;
    private int collectedGems;
    private float soloElapsedTime;
    private bool soloFinished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Nivel1" || scene.name == "BosqueNinja")
        {
            if (Instance == null)
            {
                GameObject go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }
        }
    }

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
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        SoundFX.EnsureExists();
        GameHUD hud = GameHUD.Create();
        LevelBeautifier.EnsureActive();
        RegisterSceneItems();

        if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsInMatch)
        {
            hud.SetModeLabel($"SALA: {MultiplayerManager.Instance.RoomCode}");
            MultiplayerManager.Instance.OnGameplaySceneReady();
            hud.ShowToast("Partida multijugador iniciada!", new Color(0.4f, 0.9f, 1f), 2.2f);
        }
        else
        {
            hud.SetModeLabel($"MODO SOLO ({SceneManager.GetActiveScene().name})");
            hud.UpdateSinglePlayerProgress(0, totalGems, 0f);
            hud.ShowToast($"Recoge las {totalGems} gemas! (Shift/Dash para correr)", new Color(1f, 0.9f, 0.4f), 2.5f);
        }
    }

    private void Update()
    {
        if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsInMatch) return;
        if (soloFinished) return;
        if (GameHUD.Instance != null && GameHUD.Instance.IsPaused) return;

        soloElapsedTime += Time.deltaTime;
        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.UpdateSinglePlayerProgress(collectedGems, totalGems, soloElapsedTime);
        }
    }

    private void RegisterSceneItems()
    {
        itemsById.Clear();
        totalGems = 0;
        collectedGems = 0;

        GameObject[] gems = GameObject.FindGameObjectsWithTag("Puntos");
        foreach (GameObject g in gems)
        {
            RegisterItem(g, false);
            totalGems++;
        }

        GameObject[] traps = GameObject.FindGameObjectsWithTag("Trampa");
        foreach (GameObject t in traps)
        {
            RegisterItem(t, true);
        }
    }

    private void RegisterItem(GameObject go, bool isTrap)
    {
        CollectibleItem item = go.GetComponent<CollectibleItem>();
        if (item == null) item = go.AddComponent<CollectibleItem>();
        Vector3 p = go.transform.position;
        string id = $"{(isTrap ? "T" : "G")}_{Mathf.RoundToInt(p.x * 10)}_{Mathf.RoundToInt(p.y * 10)}";
        if (itemsById.ContainsKey(id))
        {
            id += "_" + itemsById.Count;
        }
        item.Initialize(id, isTrap);
        itemsById[id] = item;
    }

    public void OnSinglePlayerScoreChanged(int newScore, bool wasGem)
    {
        if (wasGem) collectedGems++;

        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.UpdateSinglePlayerProgress(collectedGems, totalGems, soloElapsedTime);
        }

        if (totalGems > 0 && collectedGems >= totalGems && !soloFinished)
        {
            soloFinished = true;
            SoundFX.Instance?.PlayWin();

            PlayerMovement pm = Object.FindAnyObjectByType<PlayerMovement>();
            if (pm != null) pm.InputBlocked = true;

            int mins = Mathf.FloorToInt(soloElapsedTime / 60f);
            int secs = Mathf.FloorToInt(soloElapsedTime % 60f);
            string nextScene = SceneManager.GetActiveScene().name == "Nivel1" ? "BosqueNinja" : null;

            GameHUD.Instance?.ShowEndScreen(
                "NIVEL COMPLETADO!",
                $"Recolectaste todas las gemas ({collectedGems}/{totalGems})\n\n" +
                $"Puntaje Final: {newScore}\n" +
                $"Tiempo: {mins:00}:{secs:00}",
                nextScene
            );
        }
    }

    public void MarkItemCollectedRemote(string itemId)
    {
        if (itemsById.TryGetValue(itemId, out CollectibleItem item))
        {
            item.SetCollected(true);
        }
    }

    public void RespawnAllItems()
    {
        foreach (CollectibleItem item in itemsById.Values)
        {
            if (item != null) item.SetCollected(false);
        }
        GameHUD.Instance?.ShowToast("Nuevas gemas aparecieron!", new Color(0.4f, 0.9f, 1f), 2f);
    }

    public void RestartOrRematch()
    {
        if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsInMatch)
        {
            if (MultiplayerManager.Instance.IsHost)
                MultiplayerManager.Instance.StartMatch();
            else
                GameHUD.Instance?.ShowToast("Esperando a que el anfitrion reinicie...", Color.yellow);
        }
        else
        {
            RestartCurrentLevel();
        }
    }

    public void LoadNextLevel(string nextSceneName)
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    public void RestartCurrentLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        if (MultiplayerManager.Instance != null)
        {
            MultiplayerManager.Instance.LeaveRoom();
        }

        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            SceneManager.LoadScene("MainMenu");
        else
            RestartCurrentLevel();
    }
}
