using UnityEngine;

/// <summary>Reproduce en bucle una lista de sprites (gemas, cerezas, etc.).</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float fps = 8f;
    [SerializeField] private bool desfaseAleatorio = true;

    private SpriteRenderer sr;
    private float tiempo;

    public void Configurar(Sprite[] nuevosFrames, float nuevosFps)
    {
        frames = nuevosFrames;
        fps = nuevosFps;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (desfaseAleatorio) tiempo = Random.value * 10f;
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        tiempo += Time.deltaTime;
        sr.sprite = frames[(int)(tiempo * fps) % frames.Length];
    }
}
