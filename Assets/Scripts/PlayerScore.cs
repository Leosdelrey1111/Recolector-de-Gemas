using UnityEngine;

public class PlayerScore : MonoBehaviour
{
    [Header("Puntaje Actual")]
    [SerializeField] private int score = 0;

    private int comboCount = 0;
    public int Score => score;

    public void SetScore(int newScore)
    {
        score = newScore;
        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.UpdateScore(score);
        }
    }

    void Start()
    {
        SoundFX.EnsureExists();
        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.UpdateScore(score);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        bool isGem = collision.CompareTag("Puntos");
        bool isTrap = collision.CompareTag("Trampa");
        if (!isGem && !isTrap) return;

        CollectibleItem item = collision.GetComponent<CollectibleItem>();
        if (item != null && item.IsCollected) return;

        int baseDelta = isGem ? 10 : -5;
        string itemId = item != null ? item.ItemId : collision.gameObject.name;

        if (item != null) item.SetCollected(true);
        else Destroy(collision.gameObject);

        SoundFX.EnsureExists();
        LevelBeautifier.Instance?.SpawnPickupBurst(collision.transform.position, isGem);
        if (isGem)
        {
            SoundFX.Instance.PlayGem();
            comboCount++;
        }
        else
        {
            SoundFX.Instance.PlayTrap();
            comboCount = 0;
            GetComponent<PlayerMovement>()?.FlashDamage();
            Camera.main?.GetComponent<CameraFollow>()?.Shake();
        }

        if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsInMatch)
        {
            MultiplayerManager.Instance.NotifyItemCollected(itemId, baseDelta);
        }
        else
        {
            int bonus = (isGem && comboCount >= 3) ? 5 : 0;
            int totalDelta = baseDelta + bonus;
            score = Mathf.Max(0, score + totalDelta);

            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.UpdateScore(score);
                string msg = isGem
                    ? (bonus > 0 ? $"+{totalDelta} Gema! (Combo x{comboCount})" : "+10 Gema!")
                    : "-5 Trampa!";
                GameHUD.Instance.ShowToast(msg, isGem ? new Color(0.3f, 1f, 0.6f) : new Color(1f, 0.4f, 0.4f));
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnSinglePlayerScoreChanged(score, isGem);
            }
        }
    }
}
