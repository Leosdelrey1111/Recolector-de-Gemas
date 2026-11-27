using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Utilidades compartidas para construir UI kawaii con bordes redondeados,
/// sombras suaves y sprites procedurales.
/// </summary>
public static class UIHelper
{
    private static Sprite cachedCircleSprite;
    private static Sprite cachedRoundedSprite;
    private static Sprite cachedGemSprite;
    private static Font cachedFont;

    public static Font DefaultFont
    {
        get
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (cachedFont == null)
                {
                    cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
                }
            }
            return cachedFont;
        }
    }

    public static Sprite CircleSprite
    {
        get
        {
            if (cachedCircleSprite == null)
            {
                const int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float radius = size * 0.47f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                        float alpha = Mathf.Clamp01(radius - dist);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            }
            return cachedCircleSprite;
        }
    }

    public static Sprite RoundedRectSprite
    {
        get
        {
            if (cachedRoundedSprite == null)
            {
                const int size = 64;
                const int radius = 18;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0);
                        int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0);
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = (dx > 0 && dy > 0) ? Mathf.Clamp01(radius + 0.5f - dist) : 1f;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                cachedRoundedSprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, size, size),
                    new Vector2(0.5f, 0.5f),
                    100f,
                    0,
                    SpriteMeshType.FullRect,
                    new Vector4(radius, radius, radius, radius)
                );
            }
            return cachedRoundedSprite;
        }
    }

    public static Sprite GemIconSprite
    {
        get
        {
            if (cachedGemSprite == null)
            {
                const int size = 32;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                Color clear = new Color(0, 0, 0, 0);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        tex.SetPixel(x, y, clear);

                float cx = 15.5f, cy = 15.5f;
                for (int y = 2; y < size - 2; y++)
                {
                    for (int x = 2; x < size - 2; x++)
                    {
                        float nx = Mathf.Abs(x - cx) / 11f;
                        float ny = (y - cy) / 12f;
                        bool inside = (ny >= 0f)
                            ? (nx + ny * 0.85f <= 1f && ny <= 0.72f)
                            : (nx * 1.05f - ny * 0.95f <= 1f);
                        if (!inside) continue;

                        bool border = (ny >= 0f)
                            ? (nx + ny * 0.85f > 0.84f || ny > 0.58f)
                            : (nx * 1.05f - ny * 0.95f > 0.85f);

                        if (border)
                            tex.SetPixel(x, y, new Color(0.28f, 0.22f, 0.36f, 1f));
                        else if (x < cx - 1 && y > cy)
                            tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.95f));
                        else if (y > cy + 1)
                            tex.SetPixel(x, y, new Color(0.65f, 0.95f, 1f, 1f));
                        else
                            tex.SetPixel(x, y, new Color(0.35f, 0.82f, 0.98f, 1f));
                    }
                }
                tex.Apply();
                cachedGemSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            }
            return cachedGemSprite;
        }
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    public static Canvas CreateCanvas(string name, int sortOrder = 10)
    {
        EnsureEventSystem();
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreatePanel(Transform parent, string name, Color color, bool rounded = true)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        if (rounded)
        {
            img.sprite = RoundedRectSprite;
            img.type = Image.Type.Sliced;
        }
        return go.GetComponent<RectTransform>();
    }

    public static RectTransform CreateKawaiiCard(Transform parent, string name, Color bgColor, Color borderColor, Vector2 size, Vector2 pos)
    {
        RectTransform shadow = CreatePanel(parent, name + "_Shadow", new Color(0.28f, 0.18f, 0.28f, 0.18f), true);
        SetAnchored(shadow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(0f, -7f), size + new Vector2(10f, 10f));

        RectTransform border = CreatePanel(shadow, name + "_Border", borderColor, true);
        StretchFull(border);
        border.offsetMin = new Vector2(0f, 7f);
        border.offsetMax = new Vector2(0f, 7f);

        RectTransform inner = CreatePanel(border, name, bgColor, true);
        StretchFull(inner, 5f, 5f);
        return shadow;
    }

    public static Text CreateText(
        Transform parent,
        string name,
        string content,
        int fontSize,
        Color color,
        TextAnchor alignment = TextAnchor.MiddleCenter,
        FontStyle style = FontStyle.Normal)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text txt = go.GetComponent<Text>();
        txt.font = DefaultFont;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.alignment = alignment;
        txt.fontStyle = style;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        return txt;
    }

    public static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Color bgColor,
        Color textColor,
        int fontSize = 22,
        UnityEngine.Events.UnityAction onClick = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        // Borde inferior tipo boton 3D kawaii
        Image lip = go.GetComponent<Image>();
        lip.sprite = RoundedRectSprite;
        lip.type = Image.Type.Sliced;
        lip.color = Color.Lerp(bgColor, new Color(0.25f, 0.16f, 0.25f), 0.35f);

        RectTransform face = CreatePanel(go.transform, "Face", bgColor, true);
        StretchFull(face);
        face.offsetMin = new Vector2(0f, 5f);
        face.offsetMax = new Vector2(0f, 0f);
        face.GetComponent<Image>().raycastTarget = false;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = face.GetComponent<Image>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        btn.colors = colors;

        if (onClick != null)
        {
            btn.onClick.AddListener(() =>
            {
                SoundFX.EnsureExists();
                SoundFX.Instance.PlayClick();
                onClick.Invoke();
            });
        }

        Text txt = CreateText(face, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
        StretchFull(txt.rectTransform);
        return btn;
    }

    public static InputField CreateInputField(Transform parent, string name, string placeholderText, string initialText = "")
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
        go.transform.SetParent(parent, false);

        Image img = go.GetComponent<Image>();
        img.sprite = RoundedRectSprite;
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 0.96f, 0.98f, 1f);

        Text placeholder = CreateText(go.transform, "Placeholder", placeholderText, 19, new Color(0.65f, 0.55f, 0.65f, 0.8f), TextAnchor.MiddleLeft);
        StretchFull(placeholder.rectTransform, 14f, 6f);

        Text textComp = CreateText(go.transform, "Text", initialText, 19, new Color(0.28f, 0.2f, 0.3f), TextAnchor.MiddleLeft, FontStyle.Bold);
        StretchFull(textComp.rectTransform, 14f, 6f);
        textComp.supportRichText = false;

        InputField input = go.GetComponent<InputField>();
        input.textComponent = textComp;
        input.placeholder = placeholder;
        input.text = initialText;
        return input;
    }

    public static Image CreateIcon(Transform parent, string name, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    public static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
    }
}
