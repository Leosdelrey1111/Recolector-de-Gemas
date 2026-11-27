using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Embellece visualmente Nivel1 y BosqueNinja en tiempo de ejecucion con:
/// - Petalos / luciernagas pastel flotando en el ambiente
/// - Sombras suaves bajo el jugador y los objetos
/// - Destellos de particulas al recoger gemas o pisar trampas
/// - Fondo de camara pastel coherente con el estilo kawaii
/// </summary>
public class LevelBeautifier : MonoBehaviour
{
    public static LevelBeautifier Instance { get; private set; }

    private class AmbientMote
    {
        public Transform tr;
        public SpriteRenderer sr;
        public Vector2 velocity;
        public float phase;
        public float baseAlpha;
    }

    private class BurstParticle
    {
        public Transform tr;
        public SpriteRenderer sr;
        public Vector2 velocity;
        public float life;
        public float maxLife;
        public Color color;
    }

    private readonly List<AmbientMote> motes = new List<AmbientMote>();
    private readonly List<BurstParticle> bursts = new List<BurstParticle>();
    private Camera mainCam;

    public static void EnsureActive()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("LevelBeautifier");
        Instance = go.AddComponent<LevelBeautifier>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        mainCam = Camera.main;
    }

    private void Start()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (mainCam != null)
        {
            // Reemplaza el azul generico de Unity por un tono pastel acorde al mapa
            mainCam.backgroundColor = sceneName == "BosqueNinja"
                ? new Color(0.54f, 0.78f, 0.62f, 1f)
                : new Color(0.68f, 0.88f, 0.72f, 1f);
        }

        // Sombra suave bajo el jugador local
        PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
        if (pm != null) AttachSoftShadow(pm.transform, new Vector3(0f, -0.38f, 0f), new Vector3(0.75f, 0.35f, 1f));

        // Sombras suaves bajo gemas y trampas
        foreach (GameObject g in GameObject.FindGameObjectsWithTag("Puntos"))
            AttachSoftShadow(g.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.52f, 0.25f, 1f));
        foreach (GameObject t in GameObject.FindGameObjectsWithTag("Trampa"))
            AttachSoftShadow(t.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.52f, 0.25f, 1f));

        SpawnAmbientMotes(sceneName == "BosqueNinja");
    }

    public static void AttachSoftShadow(Transform parent, Vector3 localPos, Vector3 localScale)
    {
        if (parent == null || parent.Find("SoftShadow") != null) return;
        GameObject s = new GameObject("SoftShadow");
        s.transform.SetParent(parent, false);
        s.transform.localPosition = localPos;
        s.transform.localScale = localScale;

        SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
        sr.sprite = UIHelper.CircleSprite;
        sr.color = new Color(0.15f, 0.1f, 0.22f, 0.28f);
        sr.sortingOrder = -50;
    }

    private void SpawnAmbientMotes(bool isForest)
    {
        Color[] palette = isForest
            ? new[]
            {
                new Color(1f, 0.76f, 0.88f, 0.75f), // petalo sakura
                new Color(1f, 0.96f, 0.62f, 0.7f),  // luciernaga dorada
                new Color(0.72f, 0.96f, 1f, 0.7f)   // brillo menta
            }
            : new[]
            {
                new Color(1f, 0.86f, 0.92f, 0.75f), // petalo rosa
                new Color(1f, 1f, 0.82f, 0.75f),    // polen calido
                new Color(0.75f, 0.94f, 1f, 0.65f)  // brisa azul
            };

        Vector3 center = mainCam != null ? mainCam.transform.position : Vector3.zero;
        for (int i = 0; i < 36; i++)
        {
            GameObject go = new GameObject("AmbientMote_" + i);
            go.transform.SetParent(transform, false);
            float scale = Random.Range(0.11f, 0.22f);
            go.transform.localScale = new Vector3(scale, scale * 0.75f, 1f);
            go.transform.position = new Vector3(
                center.x + Random.Range(-13f, 13f),
                center.y + Random.Range(-8f, 8f),
                0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = UIHelper.CircleSprite;
            Color c = palette[i % palette.Length];
            sr.color = c;
            sr.sortingOrder = 4000;

            motes.Add(new AmbientMote
            {
                tr = go.transform,
                sr = sr,
                velocity = new Vector2(Random.Range(0.25f, 0.65f), Random.Range(-0.45f, -0.15f)),
                phase = Random.Range(0f, 6.28f),
                baseAlpha = c.a
            });
        }
    }

    public void SpawnPickupBurst(Vector3 pos, bool isGem)
    {
        Color c = isGem ? new Color(0.45f, 0.92f, 1f, 1f) : new Color(1f, 0.42f, 0.52f, 1f);
        for (int i = 0; i < 10; i++)
        {
            GameObject go = new GameObject("Burst");
            go.transform.position = pos;
            float s = Random.Range(0.12f, 0.22f);
            go.transform.localScale = new Vector3(s, s, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = isGem ? UIHelper.GemIconSprite : UIHelper.CircleSprite;
            sr.color = c;
            sr.sortingOrder = 4500;

            float angle = (i / 10f) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            float speed = Random.Range(2.2f, 4.2f);

            bursts.Add(new BurstParticle
            {
                tr = go.transform,
                sr = sr,
                velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                life = 0.42f,
                maxLife = 0.42f,
                color = c
            });
        }
    }

    private void Update()
    {
        Vector3 camPos = mainCam != null ? mainCam.transform.position : Vector3.zero;

        for (int i = 0; i < motes.Count; i++)
        {
            var m = motes[i];
            if (m.tr == null) continue;
            Vector3 p = m.tr.position;
            p.x += (m.velocity.x + Mathf.Sin(Time.time * 1.5f + m.phase) * 0.25f) * Time.deltaTime;
            p.y += m.velocity.y * Time.deltaTime;

            if (p.x > camPos.x + 14f) p.x = camPos.x - 14f;
            if (p.x < camPos.x - 14f) p.x = camPos.x + 14f;
            if (p.y < camPos.y - 9f) p.y = camPos.y + 9f;
            if (p.y > camPos.y + 9f) p.y = camPos.y - 9f;

            m.tr.position = p;
            m.tr.Rotate(0f, 0f, 35f * Time.deltaTime);

            Color c = m.sr.color;
            c.a = m.baseAlpha * (0.65f + 0.35f * Mathf.Sin(Time.time * 2.5f + m.phase));
            m.sr.color = c;
        }

        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            var b = bursts[i];
            b.life -= Time.deltaTime;
            if (b.life <= 0f || b.tr == null)
            {
                if (b.tr != null) Destroy(b.tr.gameObject);
                bursts.RemoveAt(i);
                continue;
            }
            b.tr.position += (Vector3)(b.velocity * Time.deltaTime);
            b.velocity *= 0.94f;
            float t = b.life / b.maxLife;
            Color c = b.color;
            c.a = t;
            b.sr.color = c;
            b.tr.localScale *= 0.985f;
        }
    }
}
