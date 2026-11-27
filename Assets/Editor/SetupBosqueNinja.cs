using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Crea la escena "BosqueNinja" (vista cenital) con los assets de "El zorro y su mundo" (Sunny Land).
/// Menú: Recolector de Gemas > Crear Escena Bosque Ninja
/// </summary>
[InitializeOnLoad]
public static class SetupBosqueNinjaAutoRunner
{
    static SetupBosqueNinjaAutoRunner()
    {
        EditorApplication.delayCall += () =>
        {
            if (SessionState.GetBool("BosqueNinja_AutoRun_v5", false)) return;
            SessionState.SetBool("BosqueNinja_AutoRun_v5", true);
            // Solo se ejecuta sola si la escena aún no existe y no hay cambios sin guardar.
            
            if (EditorSceneManager.GetActiveScene().isDirty) return;
            SetupBosqueNinja.Crear();
        };
    }
}

public static class SetupBosqueNinja
{
    public const string RutaEscena = "Assets/Scenes/BosqueNinja.unity";

    private const string Raiz = "Assets/ElZorro";
    private const string RutaTileset = Raiz + "/Tileset/tileset.png";
    private const string RutaIdle = Raiz + "/Foxy/fox_idle.png";
    private const string RutaRun = Raiz + "/Foxy/fox_run.png";
    private const string RutaClimb = Raiz + "/Foxy/fox_climb.png";
    private const string RutaZarigueya = Raiz + "/Animales/zarigueya.png";
    private const string RutaRanaIdle = Raiz + "/Animales/rana_idle.png";
    private const string RutaRanaSalto = Raiz + "/Animales/rana_salto.png";
    private const string RutaAguila = Raiz + "/Animales/aguila.png";
    private const string RutaCereza = Raiz + "/Animales/cereza.png";
    private const string RutaGema = Raiz + "/Animales/gema.png";
    private const string CarpetaTiles = Raiz + "/Tiles";
    private const string CarpetaAnim = Raiz + "/Animations";
    private const string CarpetaGen = Raiz + "/Generated";

    // Mapa en tiles (mínimo pedido: 40 x 30)
    private const int Ancho = 40;
    private const int Alto = 30;

    // Línea central del camino (coordenadas de mundo, el mapa va de -20..20 y -15..15)
    private static readonly Vector2[] Camino =
    {
        new Vector2(-20, -11), new Vector2(-12, -8), new Vector2(-5, -1),
        new Vector2(2, 1), new Vector2(9, 5), new Vector2(14, 9), new Vector2(20, 12)
    };
    private const float AnchoCaminoMitad = 1.6f;

    // Claro circular
    private static readonly Vector2 CentroClaro = new Vector2(-5f, 0f);
    private const float RadioClaro = 5.5f;

    // Zona densa (noreste)
    private static readonly Rect ZonaDensa = new Rect(4f, -2f, 16f, 15f);

    [MenuItem("Recolector de Gemas/Crear Escena Bosque Ninja")]
    public static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Crear();
        EditorUtility.DisplayDialog("Bosque Ninja",
            "Escena creada: " + RutaEscena + "\n\nPresiona Play y muévete con WASD o flechas.", "Aceptar");
    }

    public static void Crear()
    {
        Debug.Log("[BosqueNinja] Configurando importación de sprites...");
        ConfigurarSprites();

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Los tiles se crean DESPUÉS de NewScene: al cambiar de escena Unity descarga los assets
        // sin referencias y los Tile quedaban destruidos (el Tilemap salía vacío).
        Debug.Log("[BosqueNinja] Creando tiles...");
        Dictionary<string, Tile> tiles = CrearTiles();

        Debug.Log("[BosqueNinja] Construyendo terreno...");
        CrearTerreno(tiles);

        Debug.Log("[BosqueNinja] Colocando árboles, rocas y decoración...");
        CrearBosque();

        Debug.Log("[BosqueNinja] Creando bordes del mapa...");
        CrearBordes();

        Debug.Log("[BosqueNinja] Animales y objetos...");
        CrearAnimales();
        CrearItems();

        Debug.Log("[BosqueNinja] Creando jugador y animaciones...");
        GameObject jugador = CrearJugador();

        ConfigurarCamara(jugador);

        EditorSceneManager.SaveScene(scene, RutaEscena);
        AssetDatabase.SaveAssets();
        Debug.Log("[BosqueNinja] Listo: " + RutaEscena);
    }

    // ------------------------------------------------------------------
    // Importación de sprites
    // ------------------------------------------------------------------

    private static void ConfigurarSprites()
    {
        // Tileset: 400x368, celdas de 16x16 (25 columnas x 23 filas)
        Texture2D tex = LeerTextura(RutaTileset);
        var celdas = new List<(string, Rect)>();
        for (int r = 0; r < tex.height / 16; r++)
        {
            for (int c = 0; c < tex.width / 16; c++)
            {
                int yBase = tex.height - (r + 1) * 16;
                Color32[] px = tex.GetPixels(c * 16, yBase, 16, 16).Select(p => (Color32)p).ToArray();
                if (px.Any(p => p.a > 0))
                    celdas.Add(($"tile_{c}_{r}", new Rect(c * 16, yBase, 16, 16)));
            }
        }
        ImportarTextura(RutaTileset, true);
        Cortar(RutaTileset, celdas, SpriteAlignment.Center);

        // Zorro: frames de 33x32 (no 32). idle = 4, run = 6, climb (de espaldas) = 4
        ImportarTextura(RutaIdle, true);
        Cortar(RutaIdle, FramesFila("fox_idle", 4), SpriteAlignment.BottomCenter);
        ImportarTextura(RutaRun, true);
        Cortar(RutaRun, FramesFila("fox_run", 6), SpriteAlignment.BottomCenter);
        ImportarTextura(RutaClimb, true);
        Cortar(RutaClimb, FramesFila("fox_climb", 4), SpriteAlignment.BottomCenter);

        // Animales e items del pack (frames: zarigueya 36x28, rana 35x32, águila 40x41, cereza 21x21, gema 15x13)
        ImportarYCortar(RutaZarigueya, "zarigueya", 6, 36, 28);
        ImportarYCortar(RutaRanaIdle, "rana_idle", 4, 35, 32);
        ImportarYCortar(RutaRanaSalto, "rana_salto", 3, 35, 32);
        ImportarYCortar(RutaAguila, "aguila", 4, 40, 41);
        ImportarYCortar(RutaCereza, "cereza", 5, 21, 21);
        ImportarYCortar(RutaGema, "gema", 5, 15, 13);

        // Props: un sprite cada uno, pivote en la base para el Y-sort
        foreach (string n in new[] { "tree", "pine", "rock-1", "rock-2", "rock", "bush", "shrooms" })
        {
            ImportarTextura($"{Raiz}/Props/{n}.png", false, SpriteAlignment.BottomCenter);
        }

        AssetDatabase.Refresh();
    }

    private static void ImportarYCortar(string path, string prefijo, int cantidad, int w, int h)
    {
        ImportarTextura(path, true);
        Cortar(path, FramesFila(prefijo, cantidad, w, h), SpriteAlignment.BottomCenter);
    }

    private static List<(string, Rect)> FramesFila(string prefijo, int cantidad, int w = 33, int h = 32)
    {
        var lista = new List<(string, Rect)>();
        for (int i = 0; i < cantidad; i++)
            lista.Add(($"{prefijo}_{i}", new Rect(i * w, 0, w, h)));
        return lista;
    }

    private static Texture2D LeerTextura(string path)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(path));
        return t;
    }

    private static void ImportarTextura(string path, bool multiple, SpriteAlignment alineacion = SpriteAlignment.Center)
    {
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            imp = AssetImporter.GetAtPath(path) as TextureImporter;
        }

        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 16;
        imp.filterMode = FilterMode.Point;               // sin suavizado: pixel art nítido
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;

        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)alineacion;
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
    }

    private static void Cortar(string path, List<(string nombre, Rect rect)> celdas, SpriteAlignment alineacion)
    {
        int existentes = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
        if (existentes == celdas.Count) return; // ya cortado

        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        var fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        var proveedor = fabrica.GetSpriteEditorDataProviderFromObject(imp);
        proveedor.InitSpriteEditorDataProvider();

        Vector2 pivote = alineacion == SpriteAlignment.BottomCenter ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
        var rects = celdas.Select(c => new SpriteRect
        {
            name = c.nombre,
            rect = c.rect,
            alignment = alineacion,
            pivot = pivote,
            spriteID = GUID.Generate()
        }).ToArray();

        proveedor.SetSpriteRects(rects);
        var nombres = proveedor.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nombres.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        proveedor.Apply();
        imp.SaveAndReimport();
    }

    private static Sprite ObtenerSprite(string path, string nombre)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == nombre);
    }

    private static Sprite SpriteTile(int col, int fila)
    {
        return ObtenerSprite(RutaTileset, $"tile_{col}_{fila}");
    }

    private static Sprite SpriteProp(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{Raiz}/Props/{nombre}.png");
    }

    // ------------------------------------------------------------------
    // Tiles
    // ------------------------------------------------------------------

    private static Dictionary<string, Tile> CrearTiles()
    {
        Directory.CreateDirectory(CarpetaTiles);
        Directory.CreateDirectory(CarpetaGen);

        // El tileset del zorro es de plataformas (el pasto solo existe como "tapa" de un bloque de tierra).
        // Para el suelo cenital se genera un tile de pasto plano usando el verde exacto del propio tileset.
        Color32 verde = ColorVerdeDelTileset();
        Color32 acento = ColorAcentoDelTileset();
        string[] pasto = { "pasto_0", "pasto_1", "pasto_2", "pasto_3", "pasto_4" };
        for (int i = 0; i < pasto.Length; i++)
        {
            string p = $"{CarpetaGen}/{pasto[i]}.png";
            File.WriteAllBytes(p, GenerarPasto(verde, acento, i).EncodeToPNG());
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            ImportarTextura(p, false);
        }

        var d = new Dictionary<string, Tile>();
        for (int i = 0; i < pasto.Length; i++)
            d[pasto[i]] = ObtenerTile(pasto[i], AssetDatabase.LoadAssetAtPath<Sprite>($"{CarpetaGen}/{pasto[i]}.png"));

        // Tierra (camino): bloques de tierra del tileset
        d["tierra_a"] = ObtenerTile("tierra_a", SpriteTile(1, 3));
        d["tierra_b"] = ObtenerTile("tierra_b", SpriteTile(5, 3));
        d["tierra_c"] = ObtenerTile("tierra_c", SpriteTile(7, 1));

        // Bloques con pasto arriba (tile_1_1, tile_3_1, tile_5_1): se usan como borde del camino
        d["banco_a"] = ObtenerTile("banco_a", SpriteTile(1, 1));
        d["banco_b"] = ObtenerTile("banco_b", SpriteTile(3, 1));
        d["banco_c"] = ObtenerTile("banco_c", SpriteTile(5, 1));

        // Matas de hierba del tileset
        d["hierba_a"] = ObtenerTile("hierba_a", SpriteTile(1, 7));
        d["hierba_b"] = ObtenerTile("hierba_b", SpriteTile(3, 7));

        AssetDatabase.SaveAssets();
        return d;
    }

    private static Color32 ColorVerdeDelTileset()
    {
        Texture2D t = LeerTextura(RutaTileset);
        // Celda (1,1): bloque con pasto arriba
        var cuenta = new Dictionary<Color32, int>();
        int yBase = t.height - 2 * 16;
        foreach (Color px in t.GetPixels(16, yBase, 16, 16))
        {
            if (px.a < 0.99f || !(px.g > px.r && px.g > px.b)) continue;
            Color32 k = px;
            cuenta[k] = cuenta.TryGetValue(k, out int n) ? n + 1 : 1;
        }
        return cuenta.Count > 0 ? cuenta.OrderByDescending(kv => kv.Value).First().Key : new Color32(90, 160, 60, 255);
    }

    private static Color32 ColorAcentoDelTileset()
    {
        // Verde más oscuro de las 3 primeras filas del bloque con pasto (celda 1,1)
        Texture2D t = LeerTextura(RutaTileset);
        int yBase = t.height - 2 * 16;
        Color32 mejor = new Color32(83, 179, 57, 255);
        float lumMin = float.MaxValue;
        foreach (Color px in t.GetPixels(16, yBase + 13, 16, 3))
        {
            if (px.a < 0.99f || !(px.g > px.r && px.g > px.b)) continue;
            float lum = px.r + px.g + px.b;
            if (lum < lumMin) { lumMin = lum; mejor = px; }
        }
        return mejor;
    }

    private static Texture2D GenerarPasto(Color32 baseColor, Color32 acento, int variante)
    {
        // Mismos dos tonos de verde que usa el pack: base clara + acento oscuro
        var t = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        var px = Enumerable.Repeat(baseColor, 256).ToArray();
        var rng = new System.Random(100 + variante);
        int[] guiones = { 2, 4, 0, 3, 7 };
        int[] matas = { 0, 0, 3, 2, 2 };

        for (int i = 0; i < guiones[variante]; i++)
        {
            int x = rng.Next(0, 14), y = rng.Next(0, 16);
            for (int k = 0; k < 3; k++) px[y * 16 + x + k] = acento;      // guion de 3 px, como en el pack
        }
        for (int i = 0; i < matas[variante]; i++)
        {
            int x = rng.Next(2, 14), y = rng.Next(0, 13);
            px[y * 16 + x] = acento;                                       // brizna en "Y"
            px[(y + 1) * 16 + x] = acento;
            px[(y + 2) * 16 + x - 1] = acento;
            px[(y + 2) * 16 + x + 1] = acento;
        }

        t.SetPixels32(px);
        t.Apply();
        return t;
    }
    private static Color32 Escalar(Color32 c, float k)
    {
        return new Color32((byte)Mathf.Min(255, c.r * k), (byte)Mathf.Min(255, c.g * k), (byte)Mathf.Min(255, c.b * k), 255);
    }

    private static Texture2D GenerarSombra()
    {
        // Elipse de 48x16 px (3 x 1 unidades), negro semitransparente con borde duro (pixel art)
        var t = new Texture2D(48, 16, TextureFormat.RGBA32, false);
        var px = new Color32[48 * 16];
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 48; x++)
            {
                float dx = (x + 0.5f - 24f) / 24f, dy = (y + 0.5f - 8f) / 8f;
                px[y * 48 + x] = dx * dx + dy * dy <= 1f ? new Color32(0, 0, 0, 80) : new Color32(0, 0, 0, 0);
            }
        }
        t.SetPixels32(px);
        t.Apply();
        return t;
    }
    private static Tile ObtenerTile(string nombre, Sprite sprite)
    {
        string path = $"{CarpetaTiles}/{nombre}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    // ------------------------------------------------------------------
    // Terreno
    // ------------------------------------------------------------------

    private static Tilemap NuevoTilemap(Transform grid, string nombre, int orden)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(grid);
        var tm = go.AddComponent<Tilemap>();
        var tr = go.AddComponent<TilemapRenderer>();
        tr.sortingOrder = orden;
        return tm;
    }

    private static void CrearTerreno(Dictionary<string, Tile> tiles)
    {
        var gridGo = new GameObject("Grid");
        gridGo.AddComponent<Grid>();

        Tilemap suelo = NuevoTilemap(gridGo.transform, "Tilemap_Pasto", -30000);
        Tilemap camino = NuevoTilemap(gridGo.transform, "Tilemap_Camino", -29990);
        Tilemap detalle = NuevoTilemap(gridGo.transform, "Tilemap_Hierba", -29980);
        Tilemap bordes = NuevoTilemap(gridGo.transform, "Tilemap_BordeCamino", -29975);

        var rng = new System.Random(7);
        string[] tierras = { "tierra_a", "tierra_b", "tierra_c" };

        for (int x = -Ancho / 2; x < Ancho / 2; x++)
        {
            for (int y = -Alto / 2; y < Alto / 2; y++)
            {
                var celda = new Vector3Int(x, y, 0);
                var centro = new Vector2(x + 0.5f, y + 0.5f);

                suelo.SetTile(celda, tiles[ElegirPasto(x, y, rng)]);

                if (DistanciaAlCamino(centro) < AnchoCaminoMitad)
                {
                    camino.SetTile(celda, tiles[tierras[rng.Next(tierras.Length)]]);
                }
                else if (rng.NextDouble() < (DistanciaAlCamino(centro) < 3.2f ? 0.22 : 0.1))
                {
                    detalle.SetTile(celda, tiles[rng.Next(2) == 0 ? "hierba_a" : "hierba_b"]);
                }
            }
        }

        // Borde del camino: bloque de tierra con pasto arriba (tiles originales del pack)
        // en la celda de arriba, así el camino se ve hundido y con relieve.
        string[] bancos = { "banco_a", "banco_b", "banco_c" };
        for (int x = -Ancho / 2; x < Ancho / 2; x++)
        {
            for (int y = -Alto / 2; y < Alto / 2 - 1; y++)
            {
                bool esCamino = DistanciaAlCamino(new Vector2(x + 0.5f, y + 0.5f)) < AnchoCaminoMitad;
                bool arribaEsCamino = DistanciaAlCamino(new Vector2(x + 0.5f, y + 1.5f)) < AnchoCaminoMitad;
                if (esCamino && !arribaEsCamino)
                {
                    var arriba = new Vector3Int(x, y + 1, 0);
                    bordes.SetTile(arriba, tiles[bancos[rng.Next(bancos.Length)]]);
                    detalle.SetTile(arriba, null);
                }
            }
        }
    }

    private static string ElegirPasto(int x, int y, System.Random rng)
    {
        // Ruido suave: las zonas "altas" tienen pasto más oscuro (parches grandes)
        float n = Mathf.PerlinNoise(x * 0.12f + 50f, y * 0.12f + 50f);
        double r = rng.NextDouble();
        if (n > 0.55f) return r < 0.5 ? "pasto_4" : (r < 0.8 ? "pasto_3" : "pasto_2");
        return r < 0.4 ? "pasto_0" : (r < 0.65 ? "pasto_1" : (r < 0.85 ? "pasto_2" : "pasto_3"));
    }

    private static float DistanciaAlCamino(Vector2 p)
    {
        float min = float.MaxValue;
        for (int i = 0; i < Camino.Length - 1; i++)
        {
            Vector2 a = Camino[i], b = Camino[i + 1];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            min = Mathf.Min(min, Vector2.Distance(p, a + ab * t));
        }
        return min;
    }

    // ------------------------------------------------------------------
    // Bosque: árboles, rocas y decoración
    // ------------------------------------------------------------------

    private static bool EsZonaDensa(Vector2 p)
    {
        bool borde = Mathf.Abs(p.x) > 17f || Mathf.Abs(p.y) > 12.5f;
        return borde || ZonaDensa.Contains(p);
    }

    private static void CrearBosque()
    {
        var rng = new System.Random(2026);
        var arboles = new GameObject("Arboles").transform;
        var rocas = new GameObject("Rocas").transform;
        var deco = new GameObject("Decoracion").transform;
        var sombras = new GameObject("Sombras").transform;
        Sprite sprSombra = PrepararSombra();

        var ocupados = _ocupados;
        ocupados.Clear();
        Vector2 inicioJugador = new Vector2(-5f, 1f);

        // Árboles: 2 variantes (roble y pino)
        for (int intento = 0; intento < 4000; intento++)
        {
            var p = new Vector2((float)rng.NextDouble() * 38f - 19f, (float)rng.NextDouble() * 28f - 14f);
            if (DistanciaAlCamino(p) < 2.8f) continue;                       // camino libre
            if (Vector2.Distance(p, CentroClaro) < RadioClaro) continue;     // claro libre

            bool densa = EsZonaDensa(p);
            if (!densa && rng.NextDouble() > 0.15) continue;                 // zona abierta: pocos árboles
            float separacion = densa ? 1.9f : 4.5f;
            if (ocupados.Any(o => Vector2.Distance(o, p) < separacion)) continue;

            ocupados.Add(p);
            bool pino = rng.Next(2) == 0;
            float escala = 0.5f + (float)rng.NextDouble() * 0.1f;
            var go = CrearObjeto(pino ? "Pino" : "Roble", SpriteProp(pino ? "pine" : "tree"), p, arboles, escala, rng.Next(2) == 0);
            CrearSombra(sprSombra, p, sombras, (pino ? 0.8f : 1.1f) * escala / 0.5f);
            var col = go.AddComponent<BoxCollider2D>();
            // Colisión solo en el tronco (base del sprite)
            col.size = pino ? new Vector2(1.0f, 0.8f) : new Vector2(1.4f, 0.9f);
            col.offset = new Vector2(0f, col.size.y * 0.5f);
        }

        // Rocas: 3 variantes
        string[] tiposRoca = { "rock-1", "rock-2", "rock" };
        int colocadas = 0;
        for (int intento = 0; intento < 3000 && colocadas < 18; intento++)
        {
            var p = new Vector2((float)rng.NextDouble() * 36f - 18f, (float)rng.NextDouble() * 26f - 13f);
            if (DistanciaAlCamino(p) < 2.4f) continue;
            if (Vector2.Distance(p, inicioJugador) < 3f) continue;
            if (ocupados.Any(o => Vector2.Distance(o, p) < 2.6f)) continue;

            ocupados.Add(p);
            string tipo = tiposRoca[colocadas % tiposRoca.Length];
            float escala = tipo == "rock" ? 1f : 0.5f;
            var go = CrearObjeto("Roca_" + tipo, SpriteProp(tipo), p, rocas, escala, rng.Next(2) == 0);
            Vector2 tam = go.GetComponent<SpriteRenderer>().sprite.bounds.size;
            CrearSombra(sprSombra, p, sombras, tam.x * escala / 3f * 1.1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(tam.x * 0.8f, tam.y * 0.5f);
            col.offset = new Vector2(0f, col.size.y * 0.5f);
            colocadas++;
        }

        // Decoración sin colisión: arbustos y hongos
        int deco1 = 0;
        for (int intento = 0; intento < 2000 && deco1 < 30; intento++)
        {
            var p = new Vector2((float)rng.NextDouble() * 36f - 18f, (float)rng.NextDouble() * 26f - 13f);
            if (DistanciaAlCamino(p) < 1.9f) continue;
            if (ocupados.Any(o => Vector2.Distance(o, p) < 1.3f)) continue;
            ocupados.Add(p);
            bool arbusto = deco1 % 3 != 0;
            CrearObjeto(arbusto ? "Arbusto" : "Hongos", SpriteProp(arbusto ? "bush" : "shrooms"), p, deco, arbusto ? 0.6f : 1f, rng.Next(2) == 0);
            deco1++;
        }
    }

    private static Sprite PrepararSombra()
    {
        string p = CarpetaGen + "/sombra.png";
        File.WriteAllBytes(p, GenerarSombra().EncodeToPNG());
        AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
        ImportarTextura(p, false);
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    private static void CrearSombra(Sprite sprite, Vector2 pos, Transform padre, float escalaX)
    {
        var go = new GameObject("Sombra");
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(pos.x, pos.y + 0.1f, 0f);
        go.transform.localScale = new Vector3(escalaX, escalaX, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -29970; // sobre el suelo, bajo árboles, rocas y jugador
    }

    private static GameObject CrearObjeto(string nombre, Sprite sprite, Vector2 pos, Transform padre, float escala, bool voltear)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(escala, escala, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = voltear;
        var ys = go.AddComponent<YSort>();
        ys.Configurar(false);
        return go;
    }

    // ------------------------------------------------------------------
    // Animales e items
    // ------------------------------------------------------------------

    private static readonly List<Vector2> _ocupados = new List<Vector2>();

    private static bool BuscarLibre(System.Random rng, float separacion, out Vector2 pos)
    {
        for (int i = 0; i < 800; i++)
        {
            var p = new Vector2((float)rng.NextDouble() * 34f - 17f, (float)rng.NextDouble() * 24f - 12f);
            if (Vector2.Distance(p, new Vector2(-5f, 1f)) < 3f) continue;
            if (_ocupados.Any(o => Vector2.Distance(o, p) < separacion)) continue;
            _ocupados.Add(p);
            pos = p;
            return true;
        }
        pos = Vector2.zero;
        return false;
    }

    private static void CrearAnimales()
    {
        var rng = new System.Random(99);
        var padre = new GameObject("Animales").transform;
        Sprite sombra = AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaGen + "/sombra.png");

        Sprite[] ranaIdle = Frames(RutaRanaIdle, "rana_idle", 4);
        Sprite[] ranaSalto = Frames(RutaRanaSalto, "rana_salto", 3);
        Sprite[] zarigueya = Frames(RutaZarigueya, "zarigueya", 6);
        Sprite[] aguila = Frames(RutaAguila, "aguila", 4);

        // Ranas: saltan despacio cerca de su punto
        for (int i = 0; i < 6; i++)
            if (BuscarLibre(rng, 2.2f, out Vector2 p))
                CrearAnimal("Rana", p, padre, ranaIdle, ranaSalto, 5f, 1.4f, 3f, sombra, 0.45f);

        // Zarigüeyas: caminan más rápido y más lejos
        for (int i = 0; i < 5; i++)
            if (BuscarLibre(rng, 2.5f, out Vector2 p))
                CrearAnimal("Zarigueya", p, padre, new[] { zarigueya[0] }, zarigueya, 10f, 2.2f, 5f, sombra, 0.6f);

        // Águilas: sobrevuelan el bosque en círculos con su sombra en el suelo
        CrearAguila(padre, aguila, sombra, new Vector2(6f, 4f), 9f, 5f, 0.30f, 0f);
        CrearAguila(padre, aguila, sombra, new Vector2(-8f, -3f), 7f, 4f, -0.25f, 2f);
    }

    private static void CrearAnimal(string nombre, Vector2 pos, Transform padre, Sprite[] reposo, Sprite[] movimiento,
        float fps, float velocidad, float radio, Sprite sprSombra, float escalaSombra)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = reposo[0];

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.7f, 0.35f);
        col.offset = new Vector2(0f, 0.2f);

        go.AddComponent<YSort>().Configurar(true);
        go.AddComponent<AnimalWander>().Configurar(reposo, movimiento, fps, velocidad, radio, true);

        // Sombra hija: se mueve con el animal
        var sh = new GameObject("Sombra");
        sh.transform.SetParent(go.transform);
        sh.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        sh.transform.localScale = new Vector3(escalaSombra, escalaSombra, 1f);
        var ssr = sh.AddComponent<SpriteRenderer>();
        ssr.sprite = sprSombra;
        ssr.sortingOrder = -29970;
    }

    private static void CrearAguila(Transform padre, Sprite[] frames, Sprite sprSombra, Vector2 centro, float rx, float ry, float vel, float fase)
    {
        var sh = new GameObject("Sombra_Aguila");
        sh.transform.SetParent(padre);
        sh.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
        var ssr = sh.AddComponent<SpriteRenderer>();
        ssr.sprite = sprSombra;
        ssr.sortingOrder = -29960;

        var go = new GameObject("Aguila");
        go.transform.SetParent(padre);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = 30000; // siempre por encima de árboles y jugador
        go.AddComponent<AguilaVuelo>().Configurar(frames, centro, rx, ry, vel, fase, sh.transform);
    }

    private static void CrearItems()
    {
        var rng = new System.Random(55);
        var padre = new GameObject("Items").transform;
        Sprite[] gema = Frames(RutaGema, "gema", 5);
        Sprite[] cereza = Frames(RutaCereza, "cereza", 5);

        for (int i = 0; i < 12; i++)
            if (BuscarLibre(rng, 1.6f, out Vector2 p)) CrearItem("Gema", p, padre, gema, 8f);
        for (int i = 0; i < 6; i++)
            if (BuscarLibre(rng, 1.6f, out Vector2 p)) CrearItem("Cereza", p, padre, cereza, 8f);
    }

    private static void CrearItem(string nombre, Vector2 pos, Transform padre, Sprite[] frames, float fps)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = pos;
        go.tag = "Puntos"; // PlayerScore suma 10 puntos al tocarlo

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        go.AddComponent<YSort>().Configurar(false);
        go.AddComponent<SpriteLoop>().Configurar(frames, fps);

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.5f;
        col.offset = new Vector2(0f, 0.4f);
        col.isTrigger = true;
    }

    private static void CrearBordes()
    {
        var padre = new GameObject("BordesMapa").transform;
        float w = Ancho / 2f, h = Alto / 2f;
        CrearBorde("Norte", new Vector2(0, h + 0.5f), new Vector2(Ancho + 2, 1), padre);
        CrearBorde("Sur", new Vector2(0, -h - 0.5f), new Vector2(Ancho + 2, 1), padre);
        CrearBorde("Oeste", new Vector2(-w - 0.5f, 0), new Vector2(1, Alto + 2), padre);
        CrearBorde("Este", new Vector2(w + 0.5f, 0), new Vector2(1, Alto + 2), padre);
    }

    private static void CrearBorde(string nombre, Vector2 pos, Vector2 tam, Transform padre)
    {
        var go = new GameObject("Borde_" + nombre);
        go.transform.SetParent(padre);
        go.transform.position = pos;
        go.AddComponent<BoxCollider2D>().size = tam;
    }

    // ------------------------------------------------------------------
    // Jugador y animaciones
    // ------------------------------------------------------------------

    private static GameObject CrearJugador()
    {
        var go = new GameObject("Zorro");
        go.transform.position = new Vector3(-5f, 1f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ObtenerSprite(RutaIdle, "fox_idle_0");

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Colisión solo en los pies, para poder pasar por detrás de los troncos
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 0.4f);
        col.offset = new Vector2(0f, 0.25f);

        go.AddComponent<PlayerMovement>();
        go.AddComponent<PlayerScore>();
        var ys = go.AddComponent<YSort>();
        ys.Configurar(true);
        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = CrearAnimator();
        return go;
    }

    private static RuntimeAnimatorController CrearAnimator()
    {
        Directory.CreateDirectory(CarpetaAnim);

        Sprite[] idle = Frames(RutaIdle, "fox_idle", 4);
        Sprite[] run = Frames(RutaRun, "fox_run", 6);
        Sprite[] climb = Frames(RutaClimb, "fox_climb", 4);

        // El zorro del pack solo tiene: frente (idle), perfil (run) y espalda (climb).
        // Izquierda = perfil volteado con flipX.
        AnimationClip walkDown = Clip("Zorro_Walk_Down", idle, 8f, false);
        AnimationClip walkUp = Clip("Zorro_Walk_Up", climb, 8f, false);
        AnimationClip walkRight = Clip("Zorro_Walk_Right", run, 10f, false);
        AnimationClip walkLeft = Clip("Zorro_Walk_Left", run, 10f, true);

        AnimationClip idleDown = Clip("Zorro_Idle_Down", idle, 5f, false);
        AnimationClip idleUp = Clip("Zorro_Idle_Up", new[] { climb[0] }, 1f, false);
        AnimationClip idleRight = Clip("Zorro_Idle_Right", new[] { run[0] }, 1f, false);
        AnimationClip idleLeft = Clip("Zorro_Idle_Left", new[] { run[0] }, 1f, true);

        string ruta = CarpetaAnim + "/ZorroController.controller";
        AssetDatabase.DeleteAsset(ruta);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);

        // Mismos parámetros que usa PlayerMovement
        ctrl.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("LastMoveX", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("LastMoveY", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

        BlendTree arbolIdle;
        AnimatorState estadoIdle = ctrl.CreateBlendTreeInController("Idle", out arbolIdle, 0);
        arbolIdle.blendType = BlendTreeType.SimpleDirectional2D;
        arbolIdle.blendParameter = "LastMoveX";
        arbolIdle.blendParameterY = "LastMoveY";
        arbolIdle.AddChild(idleDown, new Vector2(0, -1));
        arbolIdle.AddChild(idleUp, new Vector2(0, 1));
        arbolIdle.AddChild(idleLeft, new Vector2(-1, 0));
        arbolIdle.AddChild(idleRight, new Vector2(1, 0));

        BlendTree arbolWalk;
        AnimatorState estadoWalk = ctrl.CreateBlendTreeInController("Walk", out arbolWalk, 0);
        arbolWalk.blendType = BlendTreeType.SimpleDirectional2D;
        arbolWalk.blendParameter = "MoveX";
        arbolWalk.blendParameterY = "MoveY";
        arbolWalk.AddChild(walkDown, new Vector2(0, -1));
        arbolWalk.AddChild(walkUp, new Vector2(0, 1));
        arbolWalk.AddChild(walkLeft, new Vector2(-1, 0));
        arbolWalk.AddChild(walkRight, new Vector2(1, 0));

        ctrl.layers[0].stateMachine.defaultState = estadoIdle;

        var aWalk = estadoIdle.AddTransition(estadoWalk);
        aWalk.hasExitTime = false;
        aWalk.duration = 0f;
        aWalk.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");

        var aIdle = estadoWalk.AddTransition(estadoIdle);
        aIdle.hasExitTime = false;
        aIdle.duration = 0f;
        aIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    private static Sprite[] Frames(string path, string prefijo, int cantidad)
    {
        var lista = new Sprite[cantidad];
        for (int i = 0; i < cantidad; i++) lista[i] = ObtenerSprite(path, $"{prefijo}_{i}");
        return lista;
    }

    private static AnimationClip Clip(string nombre, Sprite[] frames, float fps, bool voltear)
    {
        string path = $"{CarpetaAnim}/{nombre}.anim";
        AssetDatabase.DeleteAsset(path);
        var clip = new AnimationClip { frameRate = fps };

        var bindSprite = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        AnimationUtility.SetObjectReferenceCurve(clip, bindSprite, keys);

        // flipX como curva para que Izquierda/Derecha compartan los frames de perfil
        var bindFlip = EditorCurveBinding.FloatCurve("", typeof(SpriteRenderer), "m_FlipX");
        AnimationUtility.SetEditorCurve(clip, bindFlip, AnimationCurve.Constant(0f, 0f, voltear ? 1f : 0f));

        var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // ------------------------------------------------------------------
    // Cámara
    // ------------------------------------------------------------------

    private static void ConfigurarCamara(GameObject jugador)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.1f, 0.16f, 0.1f);
        cam.transform.position = new Vector3(jugador.transform.position.x, jugador.transform.position.y, -10f);
        var follow = cam.gameObject.GetComponent<CameraFollow>() ?? cam.gameObject.AddComponent<CameraFollow>();
        follow.SetTarget(jugador.transform);
    }
}
