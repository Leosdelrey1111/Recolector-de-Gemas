using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Representa a un jugador remoto en la escena multijugador con interpolacion suave,
/// animaciones en 4 direcciones y etiqueta de nombre flotante.
/// </summary>
public class RemotePlayer : MonoBehaviour
{
    private Vector3 targetPos;
    private Animator animator;
    private SpriteRenderer sr;
    private Text nameLabel;

    public string PlayerId { get; private set; }

    public static RemotePlayer Spawn(string id, string playerName, Color tint, GameObject templatePlayer)
    {
        GameObject go = new GameObject($"RemotePlayer_{id}");
        RemotePlayer rp = go.AddComponent<RemotePlayer>();
        rp.Initialize(id, playerName, tint, templatePlayer);
        return rp;
    }

    private void Initialize(string id, string playerName, Color tint, GameObject templatePlayer)
    {
        PlayerId = id;
        sr = gameObject.AddComponent<SpriteRenderer>();
        animator = gameObject.AddComponent<Animator>();
        YSort ySort = gameObject.AddComponent<YSort>();
        ySort.Configurar(true);

        if (templatePlayer != null)
        {
            transform.position = templatePlayer.transform.position;
            transform.localScale = templatePlayer.transform.localScale;

            SpriteRenderer tplSr = templatePlayer.GetComponent<SpriteRenderer>();
            if (tplSr != null)
            {
                sr.sprite = tplSr.sprite;
                sr.sortingLayerID = tplSr.sortingLayerID;
                sr.sortingOrder = tplSr.sortingOrder;
            }

            Animator tplAnim = templatePlayer.GetComponent<Animator>();
            if (tplAnim != null)
            {
                animator.runtimeAnimatorController = tplAnim.runtimeAnimatorController;
            }
        }

        sr.color = tint;
        targetPos = transform.position;
        CreateNameTag(playerName, tint);
    }

    private void CreateNameTag(string playerName, Color tint)
    {
        AttachNameTag(transform, playerName, tint);
    }

    public static void AttachNameTag(Transform target, string playerName, Color tint)
    {
        if (target == null || target.Find("NameTagCanvas") != null) return;

        GameObject canvasGo = new GameObject("NameTagCanvas");
        canvasGo.transform.SetParent(target, false);
        canvasGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);

        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        c.sortingOrder = 5000;

        RectTransform rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(200f, 44f);
        rt.localScale = Vector3.one * 0.015f;

        Text label = UIHelper.CreateText(canvasGo.transform, "Name", playerName, 24, tint, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIHelper.StretchFull(label.rectTransform);
    }

    public void ApplyNetworkState(float x, float y, float moveX, float moveY, float lastX, float lastY, bool isMoving)
    {
        targetPos = new Vector3(x, y, 0f);
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetBool("IsMoving", isMoving);
            animator.SetFloat("MoveX", moveX);
            animator.SetFloat("MoveY", moveY);
            animator.SetFloat("LastMoveX", lastX);
            animator.SetFloat("LastMoveY", lastY);
        }
    }

    private void Update()
    {
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 14f);
    }
}
