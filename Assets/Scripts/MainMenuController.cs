using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu Principal Kawaii con paleta pastel, decoracion animada, selector de niveles,
/// lobby multijugador y guia de controles.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private static readonly Color TextDark = new Color(0.29f, 0.21f, 0.33f);
    private static readonly Color CardCream = new Color(1f, 0.98f, 0.96f, 0.98f);
    private static readonly Color BorderPink = new Color(1f, 0.71f, 0.81f, 1f);
    private static readonly Color BtnPink = new Color(1f, 0.48f, 0.65f);
    private static readonly Color BtnMint = new Color(0.41f, 0.82f, 0.64f);
    private static readonly Color BtnSky = new Color(0.44f, 0.76f, 0.96f);
    private static readonly Color BtnPeach = new Color(1f, 0.72f, 0.48f);
    private static readonly Color BtnLilac = new Color(0.71f, 0.62f, 0.92f);

    private Canvas canvas;
    private GameObject homePanel;
    private GameObject soloPanel;
    private GameObject multiPanel;
    private GameObject roomLobbyPanel;
    private GameObject creditsPanel;

    private RectTransform titleContainer;
    private readonly List<FloatingDeco> floatingDecos = new List<FloatingDeco>();

    private InputField nameInput;
    private InputField serverInput;
    private InputField roomCodeInput;
    private Text multiStatusText;

    private Text roomTitleText;
    private Text roomPlayersText;
    private Text roomMapText;
    private Button startMatchBtn;
    private Button mapNivel1Btn;
    private Button mapBosqueBtn;

    private struct FloatingDeco
    {
        public RectTransform rt;
        public float speed;
        public float phase;
        public float startX;
    }

    private void Start()
    {
        SoundFX.EnsureExists();
        MultiplayerManager mp = MultiplayerManager.EnsureExists();
        mp.OnRoomUpdated += RefreshRoomUI;
        mp.OnStatusMessage += UpdateStatus;

        BuildMenuUI();
        ShowPanel(homePanel);
    }

    private void OnDestroy()
    {
        if (MultiplayerManager.Instance != null)
        {
            MultiplayerManager.Instance.OnRoomUpdated -= RefreshRoomUI;
            MultiplayerManager.Instance.OnStatusMessage -= UpdateStatus;
        }
    }

    private void Update()
    {
        if (titleContainer != null)
        {
            float bob = Mathf.Sin(Time.time * 2.2f) * 6f;
            titleContainer.anchoredPosition = new Vector2(0f, -34f + bob);
        }

        for (int i = 0; i < floatingDecos.Count; i++)
        {
            var d = floatingDecos[i];
            if (d.rt == null) continue;
            Vector2 p = d.rt.anchoredPosition;
            p.y += d.speed * Time.deltaTime;
            p.x = d.startX + Mathf.Sin(Time.time * 1.4f + d.phase) * 18f;
            if (p.y > 410f) p.y = -410f;
            d.rt.anchoredPosition = p;
            d.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f + d.phase) * 12f);
        }
    }

    private void BuildMenuUI()
    {
        canvas = UIHelper.CreateCanvas("MainMenuCanvas", 10);
        canvas.transform.SetParent(transform, false);

        // Fondo pastel calido con franjas suaves estilo kawaii
        RectTransform bg = UIHelper.CreatePanel(canvas.transform, "Background", new Color(1f, 0.92f, 0.95f, 1f), false);
        UIHelper.StretchFull(bg);

        RectTransform topSky = UIHelper.CreatePanel(bg, "TopSky", new Color(0.87f, 0.96f, 0.99f, 0.9f), false);
        UIHelper.SetAnchored(topSky, new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UIHelper.StretchFull(topSky);

        RectTransform meadow = UIHelper.CreatePanel(bg, "Meadow", new Color(0.76f, 0.94f, 0.83f, 1f), false);
        UIHelper.SetAnchored(meadow, new Vector2(0f, 0f), new Vector2(1f, 0.25f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);

        SpawnFloatingDecorations(bg);

        // Banner de Titulo
        GameObject titleGo = new GameObject("TitleBanner", typeof(RectTransform));
        titleGo.transform.SetParent(bg, false);
        titleContainer = titleGo.GetComponent<RectTransform>();
        UIHelper.SetAnchored(titleContainer, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(780f, 96f));

        RectTransform pill = UIHelper.CreatePanel(titleContainer, "TitlePill", CardCream, true);
        UIHelper.StretchFull(pill);

        Image leftGem = UIHelper.CreateIcon(titleContainer, "LeftGem", UIHelper.GemIconSprite, new Color(1f, 0.55f, 0.78f));
        UIHelper.SetAnchored(leftGem.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(46f, 0f), new Vector2(48f, 48f));

        Image rightGem = UIHelper.CreateIcon(titleContainer, "RightGem", UIHelper.GemIconSprite, new Color(0.45f, 0.85f, 1f));
        UIHelper.SetAnchored(rightGem.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-46f, 0f), new Vector2(48f, 48f));

        Text title = UIHelper.CreateText(titleContainer, "GameTitle", "RECOLECTOR DE GEMAS", 42, new Color(0.95f, 0.36f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(620f, 48f));

        Text sub = UIHelper.CreateText(titleContainer, "SubTitle", "~ Aventura Cozy 2D  •  Joystick  •  Multijugador ~", 17, TextDark, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(600f, 26f));

        BuildHomePanel(bg);
        BuildSoloPanel(bg);
        BuildMultiplayerPanel(bg);
        BuildRoomLobbyPanel(bg);
        BuildCreditsPanel(bg);
    }

    private void SpawnFloatingDecorations(Transform parent)
    {
        Color[] colors =
        {
            new Color(1f, 0.65f, 0.8f, 0.65f),
            new Color(0.55f, 0.88f, 1f, 0.65f),
            new Color(1f, 0.86f, 0.52f, 0.7f),
            new Color(0.65f, 0.94f, 0.78f, 0.7f)
        };

        for (int i = 0; i < 14; i++)
        {
            bool isGem = i % 2 == 0;
            Image img = UIHelper.CreateIcon(parent, "Deco_" + i, isGem ? UIHelper.GemIconSprite : UIHelper.CircleSprite, colors[i % colors.Length]);
            float x = Random.Range(-580f, 580f);
            float y = Random.Range(-360f, 360f);
            float s = isGem ? Random.Range(24f, 38f) : Random.Range(14f, 26f);
            UIHelper.SetAnchored(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(s, s));

            floatingDecos.Add(new FloatingDeco
            {
                rt = img.rectTransform,
                speed = Random.Range(16f, 34f),
                phase = Random.Range(0f, 6.28f),
                startX = x
            });
        }
    }

    private void BuildHomePanel(Transform parent)
    {
        RectTransform cardRoot = UIHelper.CreateKawaiiCard(parent, "HomeCard", CardCream, BorderPink, new Vector2(430f, 355f), new Vector2(0f, -45f));
        homePanel = cardRoot.gameObject;
        Transform card = cardRoot.Find("HomeCard_Border/HomeCard");

        Button soloBtn = UIHelper.CreateButton(card, "SoloBtn", "JUGAR SOLO", BtnMint, Color.white, 23, () => ShowPanel(soloPanel));
        UIHelper.SetAnchored(soloBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(335f, 60f));

        Button multiBtn = UIHelper.CreateButton(card, "MultiBtn", "MULTIJUGADOR", BtnSky, Color.white, 23, () => ShowPanel(multiPanel));
        UIHelper.SetAnchored(multiBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(335f, 60f));

        Button credBtn = UIHelper.CreateButton(card, "CreditsBtn", "CONTROLES Y CREDITOS", BtnLilac, Color.white, 19, () => ShowPanel(creditsPanel));
        UIHelper.SetAnchored(credBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -174f), new Vector2(335f, 56f));

        Button quitBtn = UIHelper.CreateButton(card, "QuitBtn", "SALIR", BtnPink, Color.white, 20, () =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
        UIHelper.SetAnchored(quitBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -246f), new Vector2(335f, 54f));
    }

    private void BuildSoloPanel(Transform parent)
    {
        RectTransform cardRoot = UIHelper.CreateKawaiiCard(parent, "SoloCard", CardCream, BorderPink, new Vector2(490f, 345f), new Vector2(0f, -45f));
        soloPanel = cardRoot.gameObject;
        Transform card = cardRoot.Find("SoloCard_Border/SoloCard");

        Text header = UIHelper.CreateText(card, "Header", "ELIGE TU AVENTURA", 27, new Color(0.95f, 0.36f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(420f, 38f));

        Button n1 = UIHelper.CreateButton(card, "Nivel1Btn", "Nivel 1: La Granja", BtnMint, Color.white, 22, () =>
        {
            MultiplayerManager.Instance?.LeaveRoom();
            SceneManager.LoadScene("Nivel1");
        });
        UIHelper.SetAnchored(n1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(360f, 62f));

        Button n2 = UIHelper.CreateButton(card, "BosqueBtn", "Nivel 2: Bosque Ninja", BtnSky, Color.white, 22, () =>
        {
            MultiplayerManager.Instance?.LeaveRoom();
            SceneManager.LoadScene("BosqueNinja");
        });
        UIHelper.SetAnchored(n2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -166f), new Vector2(360f, 62f));

        Button back = UIHelper.CreateButton(card, "BackBtn", "Volver", BtnPeach, Color.white, 19, () => ShowPanel(homePanel));
        UIHelper.SetAnchored(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(220f, 48f));
    }

    private void BuildMultiplayerPanel(Transform parent)
    {
        RectTransform cardRoot = UIHelper.CreateKawaiiCard(parent, "MultiCard", CardCream, BorderPink, new Vector2(560f, 445f), new Vector2(0f, -45f));
        multiPanel = cardRoot.gameObject;
        Transform card = cardRoot.Find("MultiCard_Border/MultiCard");

        Text header = UIHelper.CreateText(card, "Header", "MULTIJUGADOR ONLINE", 26, new Color(0.28f, 0.62f, 0.88f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(480f, 36f));

        Text nameLbl = UIHelper.CreateText(card, "NameLbl", "Tu Nombre:", 16, TextDark, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIHelper.SetAnchored(nameLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -60f), new Vector2(180f, 24f));
        nameInput = UIHelper.CreateInputField(card, "NameInput", "Jugador", MultiplayerManager.Instance.LocalPlayerName);
        UIHelper.SetAnchored(nameInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-72f, 40f));

        Text srvLbl = UIHelper.CreateText(card, "SrvLbl", "URL del Servidor (ws:// o wss://):", 16, TextDark, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIHelper.SetAnchored(srvLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -134f), new Vector2(380f, 24f));
        serverInput = UIHelper.CreateInputField(card, "ServerInput", MultiplayerManager.DefaultServerUrl, MultiplayerManager.Instance.ServerUrl);
        UIHelper.SetAnchored(serverInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(-72f, 40f));

        Button createBtn = UIHelper.CreateButton(card, "CreateRoomBtn", "Crear Sala", BtnMint, Color.white, 20, () =>
        {
            MultiplayerManager.Instance.ConnectAndSend(serverInput.text, nameInput.text, "create_room", "", "Nivel1");
        });
        UIHelper.SetAnchored(createBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -216f), new Vector2(232f, 48f));

        Button quickBtn = UIHelper.CreateButton(card, "QuickMatchBtn", "Partida Rapida", BtnSky, Color.white, 20, () =>
        {
            MultiplayerManager.Instance.ConnectAndSend(serverInput.text, nameInput.text, "quick_match", "", "Nivel1");
        });
        UIHelper.SetAnchored(quickBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -216f), new Vector2(232f, 48f));

        roomCodeInput = UIHelper.CreateInputField(card, "RoomCodeInput", "Codigo (ej. ABCD)", "");
        roomCodeInput.characterLimit = 6;
        UIHelper.SetAnchored(roomCodeInput.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -280f), new Vector2(232f, 44f));

        Button joinBtn = UIHelper.CreateButton(card, "JoinRoomBtn", "Unirse a Sala", BtnPeach, Color.white, 20, () =>
        {
            MultiplayerManager.Instance.ConnectAndSend(serverInput.text, nameInput.text, "join_room", roomCodeInput.text.ToUpper());
        });
        UIHelper.SetAnchored(joinBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -280f), new Vector2(232f, 46f));

        multiStatusText = UIHelper.CreateText(card, "StatusText", "Listo para conectar!", 16, new Color(0.85f, 0.35f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(multiStatusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(490f, 26f));

        Button back = UIHelper.CreateButton(card, "BackBtn", "Volver", BtnLilac, Color.white, 19, () => ShowPanel(homePanel));
        UIHelper.SetAnchored(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(220f, 44f));
    }

    private void BuildRoomLobbyPanel(Transform parent)
    {
        RectTransform cardRoot = UIHelper.CreateKawaiiCard(parent, "LobbyCard", CardCream, BorderPink, new Vector2(560f, 440f), new Vector2(0f, -45f));
        roomLobbyPanel = cardRoot.gameObject;
        Transform card = cardRoot.Find("LobbyCard_Border/LobbyCard");

        roomTitleText = UIHelper.CreateText(card, "RoomTitle", "SALA: ----", 28, new Color(0.95f, 0.36f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(roomTitleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(480f, 38f));

        roomMapText = UIHelper.CreateText(card, "RoomMap", "Mapa: Nivel1", 17, TextDark, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(roomMapText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(480f, 26f));

        mapNivel1Btn = UIHelper.CreateButton(card, "MapN1", "Mapa: La Granja", BtnMint, Color.white, 16, () => MultiplayerManager.Instance.SetRoomScene("Nivel1"));
        UIHelper.SetAnchored(mapNivel1Btn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -92f), new Vector2(215f, 40f));

        mapBosqueBtn = UIHelper.CreateButton(card, "MapN2", "Mapa: Bosque Ninja", BtnSky, Color.white, 16, () => MultiplayerManager.Instance.SetRoomScene("BosqueNinja"));
        UIHelper.SetAnchored(mapBosqueBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -92f), new Vector2(215f, 40f));

        RectTransform listBox = UIHelper.CreatePanel(card, "PlayersBox", new Color(1f, 0.94f, 0.96f, 1f), true);
        UIHelper.SetAnchored(listBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(460f, 156f));
        roomPlayersText = UIHelper.CreateText(listBox, "PlayersText", "", 18, TextDark, TextAnchor.UpperLeft);
        UIHelper.StretchFull(roomPlayersText.rectTransform, 16f, 12f);

        startMatchBtn = UIHelper.CreateButton(card, "StartMatchBtn", "INICIAR PARTIDA", BtnMint, Color.white, 21, () => MultiplayerManager.Instance.StartMatch());
        UIHelper.SetAnchored(startMatchBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(320f, 48f));

        Button leaveBtn = UIHelper.CreateButton(card, "LeaveBtn", "Salir de Sala", BtnPink, Color.white, 18, () =>
        {
            MultiplayerManager.Instance.LeaveRoom();
            ShowPanel(multiPanel);
        });
        UIHelper.SetAnchored(leaveBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(240f, 42f));
    }

    private void BuildCreditsPanel(Transform parent)
    {
        RectTransform cardRoot = UIHelper.CreateKawaiiCard(parent, "CreditsCard", CardCream, BorderPink, new Vector2(620f, 400f), new Vector2(0f, -45f));
        creditsPanel = cardRoot.gameObject;
        Transform card = cardRoot.Find("CreditsCard_Border/CreditsCard");

        Text header = UIHelper.CreateText(card, "Header", "CONTROLES Y CREDITOS", 26, new Color(0.95f, 0.36f, 0.58f), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.SetAnchored(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(560f, 36f));

        string info =
            "<b>Controles:</b>\n" +
            "• Teclado: WASD o Flechas  |  Dash: Shift o Espacio\n" +
            "• Tactil / Mouse: Joystick Virtual + Boton DASH\n" +
            "• Pausa: Tecla ESC o boton Pausa\n\n" +
            "<b>Como se juega:</b>\n" +
            "• Recoge gemas (+10 pts) y logra combos de 3+ (+5 bonus).\n" +
            "• Evita las trampas (-5 pts y reinician tu combo).\n" +
            "• En Solo completa los 2 niveles; en Multijugador gana quien sume mas puntos en 90s.\n\n" +
            "<b>Assets:</b> Sprout Lands (Cup Nooble) & Sunny Land (Ansimuz).";

        Text body = UIHelper.CreateText(card, "Body", info, 17, TextDark, TextAnchor.UpperLeft);
        UIHelper.SetAnchored(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(550f, 245f));

        Button back = UIHelper.CreateButton(card, "BackBtn", "Volver", BtnPeach, Color.white, 19, () => ShowPanel(homePanel));
        UIHelper.SetAnchored(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(220f, 44f));
    }

    private void ShowPanel(GameObject target)
    {
        if (homePanel != null) homePanel.SetActive(target == homePanel);
        if (soloPanel != null) soloPanel.SetActive(target == soloPanel);
        if (multiPanel != null) multiPanel.SetActive(target == multiPanel);
        if (roomLobbyPanel != null) roomLobbyPanel.SetActive(target == roomLobbyPanel);
        if (creditsPanel != null) creditsPanel.SetActive(target == creditsPanel);
    }

    private void UpdateStatus(string msg)
    {
        if (multiStatusText != null) multiStatusText.text = msg;
    }

    private void RefreshRoomUI()
    {
        var mp = MultiplayerManager.Instance;
        if (mp == null || !mp.IsInRoom)
        {
            if (roomLobbyPanel != null && roomLobbyPanel.activeSelf) ShowPanel(multiPanel);
            return;
        }

        if (!mp.IsInMatch) ShowPanel(roomLobbyPanel);

        roomTitleText.text = $"SALA: {mp.RoomCode}";
        roomMapText.text = $"Mapa seleccionado: {mp.SelectedScene}";

        List<string> lines = new List<string>();
        foreach (var p in mp.RoomPlayers)
        {
            string hostBadge = p.isHost ? " [Anfitrion]" : "";
            string meBadge = p.id == mp.LocalPlayerId ? " (Tu)" : "";
            lines.Add($"• {p.name}{meBadge}{hostBadge}");
        }
        roomPlayersText.text = "<b>Jugadores conectados (" + mp.RoomPlayers.Count + "/4):</b>\n" + string.Join("\n", lines);

        bool isHost = mp.IsHost;
        startMatchBtn.gameObject.SetActive(isHost);
        mapNivel1Btn.gameObject.SetActive(isHost);
        mapBosqueBtn.gameObject.SetActive(isHost);
    }
}
