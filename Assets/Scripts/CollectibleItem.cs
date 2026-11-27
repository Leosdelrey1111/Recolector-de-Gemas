using UnityEngine;

/// <summary>
/// Controla un coleccionable o trampa con ID determinista para sincronizacion multijugador,
/// flotacion suave y animacion pop-in al reaparecer.
/// </summary>
public class CollectibleItem : MonoBehaviour
{
    public string ItemId { get; private set; }
    public bool IsCollected { get; private set; }
    public bool IsTrap { get; private set; }

    private Vector3 startPos;
    private Vector3 baseScale;
    private float bobOffset;
    private float popTimer;
    private Collider2D col;
    private SpriteRenderer sr;

    public void Initialize(string id, bool isTrap)
    {
        ItemId = id;
        IsTrap = isTrap;
        startPos = transform.position;
        baseScale = transform.localScale;
        bobOffset = Mathf.Abs(id.GetHashCode() % 100) * 0.06f;
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    private void Awake()
    {
        startPos = transform.position;
        baseScale = transform.localScale;
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        if (string.IsNullOrEmpty(ItemId))
        {
            ItemId = $"{gameObject.tag}_{Mathf.RoundToInt(startPos.x * 10)}_{Mathf.RoundToInt(startPos.y * 10)}";
            IsTrap = CompareTag("Trampa");
        }
    }

    private void Update()
    {
        if (IsCollected) return;

        float y = Mathf.Sin(Time.time * 3.2f + bobOffset) * 0.09f;
        transform.position = new Vector3(startPos.x, startPos.y + y, startPos.z);

        if (popTimer > 0f)
        {
            popTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(popTimer / 0.35f);
            float s = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f;
            if (t > 0.8f) s = Mathf.Lerp(1.15f, 1f, (t - 0.8f) / 0.2f);
            transform.localScale = baseScale * s;
        }
        else if (!IsTrap)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 4f + bobOffset) * 0.06f;
            transform.localScale = baseScale * pulse;
        }
    }

    public void SetCollected(bool collected)
    {
        bool wasCollected = IsCollected;
        IsCollected = collected;
        if (col != null) col.enabled = !collected;
        if (sr != null) sr.enabled = !collected;

        if (!collected && wasCollected)
        {
            popTimer = 0.35f;
            transform.localScale = Vector3.zero;
        }
    }
}
