using UnityEngine;

/// <summary>
/// Águila que sobrevuela el bosque en círculos. No colisiona; su sombra recorre el suelo.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AguilaVuelo : MonoBehaviour
{
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float fps = 6f;
    [SerializeField] private Vector2 centro;
    [SerializeField] private float radioX = 8f;
    [SerializeField] private float radioY = 5f;
    [SerializeField] private float velocidadAngular = 0.35f;
    [SerializeField] private float altura = 3.5f;
    [SerializeField] private Transform sombra;
    [Tooltip("Marcar si el sprite original mira hacia la izquierda.")]
    [SerializeField] private bool miraIzquierda = true;

    private SpriteRenderer sr;
    private float angulo;
    private Vector2 anterior;

    public void Configurar(Sprite[] nuevosFrames, Vector2 nuevoCentro, float rx, float ry, float vel, float fase, Transform nuevaSombra)
    {
        frames = nuevosFrames;
        centro = nuevoCentro;
        radioX = rx;
        radioY = ry;
        velocidadAngular = vel;
        angulo = fase;
        sombra = nuevaSombra;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        anterior = Punto();
    }

    void Update()
    {
        angulo += velocidadAngular * Time.deltaTime;
        Vector2 suelo = Punto();
        transform.position = new Vector3(suelo.x, suelo.y + altura, 0f);
        if (sombra != null) sombra.position = new Vector3(suelo.x, suelo.y, 0f);

        float dx = suelo.x - anterior.x;
        if (Mathf.Abs(dx) > 0.0001f) sr.flipX = miraIzquierda ? dx > 0f : dx < 0f;
        anterior = suelo;

        if (frames != null && frames.Length > 0)
            sr.sprite = frames[(int)(Time.time * fps) % frames.Length];
    }

    private Vector2 Punto()
    {
        return centro + new Vector2(Mathf.Cos(angulo) * radioX, Mathf.Sin(angulo) * radioY);
    }
}
