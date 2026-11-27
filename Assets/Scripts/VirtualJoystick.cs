using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Joystick virtual en pantalla compatible con mouse (PC/WebGL) y tactil (movil).
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public static VirtualJoystick Active { get; private set; }

    [Header("Componentes UI")]
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform handle;
    [SerializeField] private float handleRange = 55f;
    [SerializeField] private float deadZone = 0.1f;

    public Vector2 Direction { get; private set; }

    private Canvas parentCanvas;
    private Camera uiCamera;

    public void Initialize(RectTransform bg, RectTransform knob, float range = 55f)
    {
        background = bg;
        handle = knob;
        handleRange = range;
    }

    private void Awake()
    {
        Active = this;
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = parentCanvas.worldCamera;
        }
    }

    private void OnEnable()
    {
        Active = this;
    }

    private void OnDisable()
    {
        Direction = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
        if (Active == this) Active = null;
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
        if (!visible) Direction = Vector2.zero;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (background == null || handle == null) return;

        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background, eventData.position, uiCamera, out localPoint))
        {
            Vector2 normalized = localPoint / handleRange;
            if (normalized.magnitude > 1f)
            {
                normalized = normalized.normalized;
            }

            handle.anchoredPosition = normalized * handleRange;
            Direction = normalized.magnitude < deadZone ? Vector2.zero : normalized;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Direction = Vector2.zero;
        if (handle != null)
        {
            handle.anchoredPosition = Vector2.zero;
        }
    }
}
