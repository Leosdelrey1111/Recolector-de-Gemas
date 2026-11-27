# Actividad Unity 2D: Recolector de Gemas (Guía Paso a Paso)

Guía completa para implementar el prototipo en Unity 2D cumpliendo al 100% con los 12 criterios de la rúbrica de evaluación (6/6 puntos).

---

## 1. Búsqueda de Assets y `Creditos.txt`

1. Ingresa a [itch.io game assets (tag: tileset)](https://itch.io/game-assets/tag-tileset) y filtra por **Free**.
2. Descarga paquetes que incluyan:
   - **Tileset:** Suelo/pasto y al menos 3 decoraciones (árboles, vallas, rocas, barriles, cajas).
   - **Jugador:** 1 sprite o spritesheet de personaje.
   - **Objeto positivo:** Gema, moneda, cristal, etc.
   - **Objeto negativo:** Bomba, veneno, cereza, trampa, etc.
3. En la raíz de la carpeta `Assets/` de tu proyecto Unity, crea un archivo llamado **`Creditos.txt`** con el siguiente formato:

```text
Nombre del paquete: [Ejemplo: Sprout Lands]
Autor: [Nombre del autor]
Enlace de itch.io: [https://...]
Licencia: [CC0 / CC-BY / etc.]
Tamaño de celda (PPU): 16 (o 32, según el paquete)
```

---

## 2. Configuración del Proyecto y Escena

1. Abre **Unity Hub** y crea un nuevo proyecto con la plantilla **2D** (o 2D URP).
2. Guarda la escena inicial con el nombre requerido:
   - Ve a `File > Save As...`.
   - Nómbrala exactamente: **`Nivel1`** (dentro de `Assets/Scenes/`).

---

## 3. Importación y Corte de Spritesheets (PPU y Slice)

1. Importa tus imágenes arrastrándolas a `Assets/Sprites/`.
2. Para cada spritesheet, selecciónalo y en el **Inspector** configura:
   - **Texture Type:** `Sprite (2D and UI)`
   - **Sprite Mode:** `Multiple`
   - **Pixels Per Unit (PPU):** Pon el tamaño exacto de la celda de tu asset (ej: `16` o `32`).
   - **Filter Mode:** `Point (no filter)` *(evita que el pixel art se vea borroso)*
   - **Compression:** `None`
   - Haz clic en **Apply**.
3. Haz clic en el botón **Sprite Editor**:
   - En la barra superior haz clic en **Slice**.
   - **Type:** `Grid By Cell Size`.
   - **Pixel Size:** Pon las dimensiones exactas (`X: 16, Y: 16` o `X: 32, Y: 32`).
   - Haz clic en **Slice**, luego en **Apply** (arriba a la derecha) y cierra el editor.

---

## 4. Construcción del Entorno con Tilemap

1. En la jerarquía haz clic derecho: **2D Object > Tilemap > Rectangular**. Se creará un GameObject `Grid` con un hijo `Tilemap`.
2. Abre la paleta de tiles en **Window > 2D > Tile Palette**.
3. Haz clic en **Create New Palette**, nómbrala `PaletaEntorno` y guárdala en `Assets/Palettes/`.
4. Arrastra el spritesheet cortado del tileset hacia la ventana Tile Palette.
5. Selecciona la herramienta pincel (**Brush - tecla B**) y dibuja:
   - Un área amplia de suelo/pasto.
   - Al menos **3 elementos decorativos** distintos (vallas, árboles, cajas, barriles o rocas).

---

## 5. Configuración del Personaje (Player)

1. Arrastra el sprite de tu personaje a la jerarquía y renómbralo como **`Player`**.
2. En el **Inspector** del `Player`, agrega los siguientes componentes:
   - **Rigidbody 2D:**
     - **Body Type:** `Dynamic`
     - **Gravity Scale:** `0` *(para evitar que caiga)*
     - En **Constraints**, marca la casilla **Freeze Rotation Z** *(para que no rote al chocar)*.
   - **Box Collider 2D** o **Circle Collider 2D:**
     - Ajusta el tamaño al cuerpo del personaje.
     - Deja **Is Trigger** desmarcado.

---

## 6. Script de Movimiento del Jugador

1. Crea una carpeta `Assets/Scripts/`.
2. Crea un script de C# llamado **`PlayerMovement.cs`**:

```csharp
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Vector2 movement;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // Movimiento con W, A, S, D y flechas
        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        // Normalizar para que la velocidad en diagonal sea uniforme
        movement = movement.normalized;
    }

    void FixedUpdate()
    {
        // En Unity 6 / 2023+ se usa linearVelocity; en versiones previas puedes usar velocity
        rb.linearVelocity = movement * moveSpeed;
    }
}
```

3. Arrastra el script **`PlayerMovement`** al GameObject **`Player`**.

---

## 7. Tags, Puntuación y Coleccionables

### A. Crear los Tags
1. Selecciona cualquier objeto, ve a la esquina superior del Inspector: **Tag > Add Tag...**.
2. Presiona `+` y añade dos tags:
   - `Puntos`
   - `Trampa`

### B. Script de Puntuación (`PlayerScore.cs`)
1. Crea un script llamado **`PlayerScore.cs`**:

```csharp
using UnityEngine;

public class PlayerScore : MonoBehaviour
{
    private int score = 0;

    void Start()
    {
        Debug.Log("Puntaje inicial: " + score);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Puntos"))
        {
            score += 10;
            Debug.Log("Puntaje actual: " + score);
            Destroy(collision.gameObject);
        }
        else if (collision.CompareTag("Trampa"))
        {
            score -= 5;
            Debug.Log("Puntaje actual: " + score);
            Destroy(collision.gameObject);
        }
    }
}
```

2. Asigna el script **`PlayerScore`** al GameObject **`Player`**.

### C. Instanciar los Objetos en la Escena
1. **Objetos que suman (+10):**
   - Arrastra el sprite del objeto positivo (gema/moneda) a la escena.
   - Añade un **Box Collider 2D** o **Circle Collider 2D**.
   - Marca la casilla **`Is Trigger`**.
   - En **Tag**, asígnale `Puntos`.
   - Duplícalo (`Ctrl + D`) hasta tener **al menos 8 objetos** repartidos por el mapa.
2. **Objetos que restan (-5):**
   - Arrastra el sprite del objeto negativo (bomba/veneno) a la escena.
   - Añade un **Collider 2D**.
   - Marca la casilla **`Is Trigger`**.
   - En **Tag**, asígnale `Trampa`.
   - Duplícalo hasta tener **al menos 5 objetos** repartidos por el mapa.

---

## 8. Bordes y Límites del Mapa

1. Crea un GameObject vacío: clic derecho en Hierarchy > **Create Empty**, llámalo **`BordesMapa`**.
2. Dentro de él crea 4 objetos vacíos:
   - `BordeSuperior`
   - `BordeInferior`
   - `BordeIzquierdo`
   - `BordeDerecho`
3. A cada uno de estos 4 objetos:
   - Agrégale un **Box Collider 2D**.
   - **Asegúrate de dejar `Is Trigger` desmarcado** (deben actuar como paredes sólidas).
   - Ajusta la posición y el parámetro `Size` del collider para rodear todo el perímetro del mapa.

---

## 9. Cámara que Sigue al Jugador

1. Crea un script llamado **`CameraFollow.cs`**:

```csharp
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0, 0, -10f);

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }
    }
}
```

2. Arrastra el script a tu **`Main Camera`**.
3. En el Inspector de la Main Camera, arrastra el GameObject **`Player`** al campo **Target**.

---

## 10. Lista de Cotejo / Checklist de la Rúbrica (6.0 / 6.0 pts)

| # | Indicador | Estado |
|---|-----------|:------:|
| 1 | Escena llamada `Nivel1`, `Creditos.txt` completo en Assets, sprites cortados por celda con PPU correcto. | [X] |
| 2 | Entorno con Tilemap de suelo/pasto construido con el tileset elegido. | [X] |
| 3 | Entorno con al menos 3 elementos decorativos (vallas, árboles, rocas, etc.). | [X] |
| 4 | El personaje se mueve con W, A, S, D en las 4 direcciones. | [X] |
| 5 | Movimiento diagonal fluido, `Gravity Scale = 0` y rotación Z congelada. | [X] |
| 6 | Al menos 8 objetos positivos distribuidos con collider en modo `Trigger`. | [X] |
| 7 | Al tocar el objeto positivo suma puntos (+10) y desaparece. | [X] |
| 8 | Al menos 5 objetos negativos distribuidos con collider en modo `Trigger`. | [X] |
| 9 | Al tocar el objeto negativo resta puntos (-5) y el objeto desaparece. | [X] |
| 10 | La consola (`Console`) imprime el puntaje actual cada vez que cambia. | [X] |
| 11 | 4 objetos vacíos con `Box Collider 2D` (sin Trigger) impiden salir del mapa. | [X] |
| 12 | La cámara sigue al personaje de manera continua durante el juego. | [X] |
