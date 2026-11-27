using UnityEngine;

/// <summary>
/// Animal que descansa y camina a puntos al azar cerca de su punto de origen.
/// Se choca con árboles y rocas (usa Rigidbody2D) y voltea el sprite según la dirección.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D))]
public class AnimalWander : MonoBehaviour
{
    [SerializeField] private Sprite[] framesReposo;
    [SerializeField] private Sprite[] framesMovimiento;
    [SerializeField] private float fps = 8f;
    [SerializeField] private float velocidad = 1.5f;
    [SerializeField] private float radio = 4f;
    [SerializeField] private Vector2 pausa = new Vector2(1f, 3.5f);
    [Tooltip("Marcar si el sprite original mira hacia la izquierda.")]
    [SerializeField] private bool miraIzquierda = true;

    private SpriteRenderer sr;
    private Rigidbody2D rb;
    private Vector2 origen;
    private Vector2 destino;
    private bool caminando;
    private float temporizador;
    private float tiempoAnim;
    private float tiempoAtascado;

    public void Configurar(Sprite[] reposo, Sprite[] movimiento, float animFps, float vel, float rad, bool izquierda)
    {
        framesReposo = reposo;
        framesMovimiento = movimiento;
        fps = animFps;
        velocidad = vel;
        radio = rad;
        miraIzquierda = izquierda;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        origen = transform.position;
        tiempoAnim = Random.value * 5f;
        Descansar();
    }

    void Update()
    {
        temporizador -= Time.deltaTime;
        tiempoAnim += Time.deltaTime;

        if (caminando)
        {
            Vector2 hacia = destino - (Vector2)transform.position;
            if (hacia.magnitude < 0.2f || temporizador <= 0f || tiempoAtascado > 0.6f)
            {
                Descansar();
            }
            else
            {
                Vector2 dir = hacia.normalized;
                Mover(dir * velocidad);
                if (Mathf.Abs(dir.x) > 0.05f) sr.flipX = miraIzquierda ? dir.x > 0f : dir.x < 0f;
            }
        }
        else if (temporizador <= 0f)
        {
            Caminar();
        }

        Sprite[] activos = caminando ? framesMovimiento : framesReposo;
        if (activos != null && activos.Length > 0)
            sr.sprite = activos[(int)(tiempoAnim * fps) % activos.Length];
    }

    void FixedUpdate()
    {
        if (caminando)
        {
            // Si casi no avanza (choque con un árbol o roca) cuenta como atascado
            tiempoAtascado = Velocidad().magnitude < velocidad * 0.3f ? tiempoAtascado + Time.fixedDeltaTime : 0f;
        }
    }

    private void Descansar()
    {
        caminando = false;
        tiempoAtascado = 0f;
        Mover(Vector2.zero);
        temporizador = Random.Range(pausa.x, pausa.y);
    }

    private void Caminar()
    {
        caminando = true;
        tiempoAtascado = 0f;
        destino = origen + Random.insideUnitCircle * radio;
        temporizador = 4f;
    }

    private void Mover(Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    private Vector2 Velocidad()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }
}
