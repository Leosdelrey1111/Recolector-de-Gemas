using UnityEngine;

/// <summary>
/// Ordena el dibujo por la posición Y del objeto (Y-sort).
/// Los objetos más abajo en pantalla se dibujan encima. El pivote de los sprites
/// está en la base (pies / tronco), así que el jugador pasa por detrás de un árbol
/// cuando está más arriba que su tronco y por delante cuando está más abajo.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    [Tooltip("Activar solo en objetos que se mueven (jugador, enemigos). Los objetos estáticos se ordenan una vez.")]
    [SerializeField] private bool dinamico = false;

    [SerializeField] private int desfase = 0;

    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        Aplicar();
    }

    void LateUpdate()
    {
        if (dinamico) Aplicar();
    }

    public void Configurar(bool esDinamico)
    {
        dinamico = esDinamico;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        Aplicar();
    }

    public void Aplicar()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        sr.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100f) + desfase;
    }
}
