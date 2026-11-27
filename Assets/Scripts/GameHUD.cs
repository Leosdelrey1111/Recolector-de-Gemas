using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// HUD completo en tiempo de ejecucion: Puntaje, Tiempo, Joystick Virtual,
/// Marcador Multijugador, Menu de Pausa y Pantalla de Resultados.
/// </summary>
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    private Canvas canvas;
    private Text scoreText;
    private Text timerText;
    private Text modeText;
    private Text toastText;
    private float toastTimer;

    private Text leaderboardText;
    private GameObject leaderboardCard;

    private VirtualJoystick joystick;
    private Button joystickToggleBtn;
    private Text joystickToggleLabel;
    private Button muteBtn;
    private Text muteLabel;

    private GameObject pausePanel;
    private GameObject endPanel;
    private Text endTitleText;
    private Text endBodyText;
    private Button nextLevelBtn;
    private string nextLevelScene;

    private Button dashBtn;
    private Image dashBtnImg;
    private Text dashBtnLabel;
    private PlayerMovement cachedPlayer;

    private bool joystickVisible = true;
    public bool IsPaused { get; private set; }

    public static GameHUD Create()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("GameHUD");
        return go.AddComponent<GameHUD>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f && toastText != null)
            {
                toastText.gameObject.SetActive(false);
            }
        }

        bool escPressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            escPressed = true;
        }
#endif
        if (!escPressed)
        {
            try { if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true; } catch { }
        }

        if (escPressed && (endPanel == null || !endPanel.activeSelf))
        {
            TogglePause();
        }

        if (dashBtnImg != null)
        {
            if (cachedPlayer == null) cachedPlayer = Object.FindAnyObjectByType<PlayerMovement>();
            bool ready = cachedPlayer == null || cachedPlayer.CanDash;
            dashBtnImg.color = ready ? new Color(0.44f, 0.76f, 0.96f, 0.92f) : new Color(0.85f, 0.8f, 0.86f, 0.55f);
            if (dashBtnLabel != null)
                dashBtnLabel.text = ready ? "DASH" : "...";
        }
    }

    private void BuildUI()
    {
        canvas = UIHelper.CreateCanvas("GameHUDCanvas", 20);
        canvas.transform.SetParent(transform, false);

        // --- Panel Superior Izquierdo: Puntuacion y Tiempo (estilo kawaii) ---
        RectTransform topLeft = UIHelper.CreatePanel(canvas.transform, "TopLeftCard", new Color(1f, 0.97f, 0.98f, 0.92f), true);
        UIHelper.SetAnchored(topLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(315f, 108f));

        Image gemBadge = UIHelper.CreateIcon(topLeft, "GemBadge", UIHelper.GemIconSprite, new Color(0.55f, 0.9f, 1f));
        UIHelper.SetAnchored(gemBadge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(28f, -26f), new Vector2(28f, 28f));

        scoreText = UIHelper.CreateText(topLeft, "ScoreText", "Puntos: 0", 24, new Color(0.92f, 0.35f, 0.58f), TextAnchor.MiddleLeft, FontStyle.Bold);
        UIHelper.SetAnchored(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(18f, -8f), new Vector2(-62f, 34f));

        timerText = UIHelper.CreateText(topLeft, "TimerText", "Gemas: 0/0", 19, new Color(0.28f, 0.2f, 0.32f), TextAnchor.MiddleLeft, FontStyle.Bold);
        UIHelper.SetAnchored(timerText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(-28f, 28f));

        modeText = UIHelper.CreateText(topLeft, "ModeText", "MODO SOLO", 15, new Color(0.32f, 0.62f, 0.85f), TextAnchor.MiddleLeft, FontStyle.Bold);
        UIHelper.SetAnchored(modeText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(-28f, 24f));

        // --- Toast central superior ---
        toastText = UIHelper.CreateText(canvas.transform, "ToastText", "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(460f, 44f));
        toastText.gameObject.SetActive(false);

        // --- Botones Superiores Derechos ---
        Button pauseBtn = UIHelper.CreateButton(canvas.transform, "PauseBtn", "|| Pausa", new Color(1f, 0.48f, 0.65f), Color.white, 17, TogglePause);
        UIHelper.SetAnchored(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(115f, 44f));

        joystickToggleBtn = UIHelper.CreateButton(canvas.transform, "JoystickBtn", "Joy: ON", new Color(0.41f, 0.82f, 0.64f), Color.white, 16, ToggleJoystick);
        UIHelper.SetAnchored(joystickToggleBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-143f, -18f), new Vector2(105f, 44f));
        joystickToggleLabel = joystickToggleBtn.GetComponentInChildren<Text>();

        muteBtn = UIHelper.CreateButton(canvas.transform, "MuteBtn", "Audio: ON", new Color(0.44f, 0.76f, 0.96f), Color.white, 16, ToggleMute);
        UIHelper.SetAnchored(muteBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-258f, -18f), new Vector2(110f, 44f));
        muteLabel = muteBtn.GetComponentInChildren<Text>();
        RefreshMuteLabel();

        // --- Marcador Multijugador (bajo botones derechos) ---
        RectTransform lbRect = UIHelper.CreatePanel(canvas.transform, "LeaderboardCard", new Color(1f, 0.97f, 0.98f, 0.92f), true);
        UIHelper.SetAnchored(lbRect, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -72f), new Vector2(260f, 150f));
        leaderboardText = UIHelper.CreateText(lbRect, "LeaderboardText", "", 17, new Color(0.28f, 0.2f, 0.32f), TextAnchor.UpperLeft);
        UIHelper.StretchFull(leaderboardText.rectTransform, 12f, 10f);
        leaderboardCard = lbRect.gameObject;
        leaderboardCard.SetActive(false);

        // --- Joystick Virtual (Inferior Izquierdo) y Boton Dash (Inferior Derecho) ---
        BuildVirtualJoystick();
        BuildDashButton();

        // --- Menu de Pausa ---
        BuildPausePanel();

        // --- Panel de Fin de Partida ---
        BuildEndPanel();
    }

    private void BuildVirtualJoystick()
    {
        GameObject bgGo = new GameObject("VirtualJoystick", typeof(RectTransform), typeof(Image), typeof(VirtualJoystick));
        bgGo.transform.SetParent(canvas.transform, false);

        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        UIHelper.SetAnchored(bgRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(120f, 120f), new Vector2(170f, 170f));

        Image bgImg = bgGo.GetComponent<Image>();
        bgImg.sprite = UIHelper.CircleSprite;
        bgImg.color = new Color(1f, 0.85f, 0.92f, 0.45f);

        GameObject ringGo = new GameObject("InnerRing", typeof(RectTransform), typeof(Image));
        ringGo.transform.SetParent(bgGo.transform, false);
        RectTransform ringRt = ringGo.GetComponent<RectTransform>();
        UIHelper.SetAnchored(ringRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(138f, 138f));
        Image ringImg = ringGo.GetComponent<Image>();
        ringImg.sprite = UIHelper.CircleSprite;
        ringImg.color = new Color(1f, 0.98f, 0.99f, 0.55f);
        ringImg.raycastTarget = false;

        GameObject knobGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        knobGo.transform.SetParent(bgGo.transform, false);
        RectTransform knobRt = knobGo.GetComponent<RectTransform>();
        UIHelper.SetAnchored(knobRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
        Image knobImg = knobGo.GetComponent<Image>();
        knobImg.sprite = UIHelper.CircleSprite;
        knobImg.color = new Color(1f, 0.48f, 0.65f, 0.9f);
        knobImg.raycastTarget = false;

        joystick = bgGo.GetComponent<VirtualJoystick>();
        joystick.Initialize(bgRt, knobRt, 58f);
    }

    private void BuildDashButton()
    {
        dashBtn = UIHelper.CreateButton(canvas.transform, "DashBtn", "DASH", new Color(0.22f, 0.7f, 0.95f, 0.85f), Color.white, 20, () =>
        {
            if (cachedPlayer == null) cachedPlayer = Object.FindAnyObjectByType<PlayerMovement>();
            cachedPlayer?.TriggerDash();
        });
        RectTransform rt = dashBtn.GetComponent<RectTransform>();
        UIHelper.SetAnchored(rt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-105f, 105f), new Vector2(105f, 105f));
        dashBtnImg = dashBtn.GetComponent<Image>();
        dashBtnImg.sprite = UIHelper.CircleSprite;
        dashBtnLabel = dashBtn.GetComponentInChildren<Text>();
    }

    private void BuildPausePanel()
    {
        RectTransform overlay = UIHelper.CreatePanel(canvas.transform, "PauseOverlay", new Color(0.18f, 0.12f, 0.22f, 0.55f), false);
        UIHelper.StretchFull(overlay);
        pausePanel = overlay.gameObject;

        RectTransform boxRoot = UIHelper.CreateKawaiiCard(overlay, "PauseBox", new Color(1f, 0.98f, 0.96f, 0.99f), new Color(1f, 0.71f, 0.81f), new Vector2(390f, 355f), Vector2.zero);
        Transform box = boxRoot.Find("PauseBox_Border/PauseBox");

        Text title = UIHelper.CreateText(box, "Title", "PAUSA", 32, new Color(0.95f, 0.36f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(320f, 44f));

        Button resumeBtn = UIHelper.CreateButton(box, "ResumeBtn", "Continuar", new Color(0.41f, 0.82f, 0.64f), Color.white, 22, TogglePause);
        UIHelper.SetAnchored(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(280f, 52f));

        Button restartBtn = UIHelper.CreateButton(box, "RestartBtn", "Reiniciar Nivel", new Color(0.44f, 0.76f, 0.96f), Color.white, 20, () =>
        {
            SetPaused(false);
            GameManager.Instance?.RestartCurrentLevel();
        });
        UIHelper.SetAnchored(restartBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(280f, 52f));

        Button menuBtn = UIHelper.CreateButton(box, "MenuBtn", "Menu Principal", new Color(1f, 0.48f, 0.65f), Color.white, 20, () =>
        {
            SetPaused(false);
            GameManager.Instance?.ReturnToMainMenu();
        });
        UIHelper.SetAnchored(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(280f, 52f));

        Text hint = UIHelper.CreateText(box, "Hint", "Controles: WASD / Joystick / Dash (Shift)", 14, new Color(0.35f, 0.25f, 0.4f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(340f, 26f));

        pausePanel.SetActive(false);
    }

    private void BuildEndPanel()
    {
        RectTransform overlay = UIHelper.CreatePanel(canvas.transform, "EndOverlay", new Color(0.18f, 0.12f, 0.22f, 0.62f), false);
        UIHelper.StretchFull(overlay);
        endPanel = overlay.gameObject;

        RectTransform boxRoot = UIHelper.CreateKawaiiCard(overlay, "EndBox", new Color(1f, 0.98f, 0.96f, 0.99f), new Color(1f, 0.71f, 0.81f), new Vector2(465f, 425f), Vector2.zero);
        Transform box = boxRoot.Find("EndBox_Border/EndBox");

        endTitleText = UIHelper.CreateText(box, "EndTitle", "NIVEL COMPLETADO!", 30, new Color(0.95f, 0.36f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(endTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(420f, 44f));

        endBodyText = UIHelper.CreateText(box, "EndBody", "", 19, new Color(0.29f, 0.21f, 0.33f), TextAnchor.UpperCenter, FontStyle.Bold);
        UIHelper.SetAnchored(endBodyText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(400f, 140f));

        nextLevelBtn = UIHelper.CreateButton(box, "NextLevelBtn", "Siguiente Nivel", new Color(1f, 0.72f, 0.48f), Color.white, 20, () =>
        {
            endPanel.SetActive(false);
            GameManager.Instance?.LoadNextLevel(nextLevelScene);
        });
        UIHelper.SetAnchored(nextLevelBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 136f), new Vector2(300f, 46f));
        nextLevelBtn.gameObject.SetActive(false);

        Button replayBtn = UIHelper.CreateButton(box, "ReplayBtn", "Jugar de Nuevo", new Color(0.41f, 0.82f, 0.64f), Color.white, 20, () =>
        {
            endPanel.SetActive(false);
            GameManager.Instance?.RestartOrRematch();
        });
        UIHelper.SetAnchored(replayBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 78f), new Vector2(300f, 46f));

        Button menuBtn = UIHelper.CreateButton(box, "MenuBtn", "Menu Principal", new Color(0.44f, 0.76f, 0.96f), Color.white, 20, () =>
        {
            endPanel.SetActive(false);
            GameManager.Instance?.ReturnToMainMenu();
        });
        UIHelper.SetAnchored(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(300f, 46f));

        endPanel.SetActive(false);
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null) scoreText.text = $"Puntos: {score}";
    }

    public void UpdateSinglePlayerProgress(int collectedGems, int totalGems, float elapsedSec)
    {
        if (timerText != null)
        {
            int mins = Mathf.FloorToInt(elapsedSec / 60f);
            int secs = Mathf.FloorToInt(elapsedSec % 60f);
            timerText.text = $"Gemas: {collectedGems}/{totalGems}  |  {mins:00}:{secs:00}";
        }
    }

    public void UpdateMultiplayerTimer(int timeLeftSec)
    {
        if (timerText != null)
        {
            int mins = Mathf.Max(0, timeLeftSec) / 60;
            int secs = Mathf.Max(0, timeLeftSec) % 60;
            timerText.text = $"Tiempo: {mins:00}:{secs:00}";
        }
    }

    public void SetModeLabel(string text)
    {
        if (modeText != null) modeText.text = text;
    }

    public void UpdateLeaderboard(List<string> lines, bool show)
    {
        if (leaderboardCard != null) leaderboardCard.SetActive(show);
        if (leaderboardText != null && show)
        {
            leaderboardText.text = "<b>MARCADOR</b>\n" + string.Join("\n", lines);
        }
    }

    public void ShowToast(string message, Color color, float duration = 1.6f)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastText.color = color;
        toastText.gameObject.SetActive(true);
        toastTimer = duration;
    }

    public void ShowEndScreen(string title, string body, string nextScene = null)
    {
        if (endPanel == null) return;
        endTitleText.text = title;
        endBodyText.text = body;
        nextLevelScene = nextScene;
        if (nextLevelBtn != null)
        {
            nextLevelBtn.gameObject.SetActive(!string.IsNullOrEmpty(nextScene));
        }
        endPanel.SetActive(true);
    }

    public void TogglePause()
    {
        SetPaused(!IsPaused);
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        if (pausePanel != null) pausePanel.SetActive(paused);

        PlayerMovement localPlayer = Object.FindAnyObjectByType<PlayerMovement>();
        if (localPlayer != null)
        {
            localPlayer.InputBlocked = paused;
        }
    }

    public void ToggleJoystick()
    {
        joystickVisible = !joystickVisible;
        if (joystick != null) joystick.SetVisible(joystickVisible);
        if (joystickToggleLabel != null) joystickToggleLabel.text = joystickVisible ? "Joy: ON" : "Joy: OFF";
    }

    public void ToggleMute()
    {
        SoundFX.EnsureExists();
        SoundFX.Instance.ToggleMute();
        RefreshMuteLabel();
    }

    private void RefreshMuteLabel()
    {
        if (muteLabel == null) return;
        bool muted = SoundFX.Instance != null && SoundFX.Instance.IsMuted;
        muteLabel.text = muted ? "Audio: OFF" : "Audio: ON";
    }
}
