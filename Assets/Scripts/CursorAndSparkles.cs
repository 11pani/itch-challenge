using UnityEngine;

// 1) A holographic pixel-art arrow cursor, drawn in code (32x32, works in WebGL).
// 2) A little burst of pastel sparkles wherever you click.
//    Sparkle textures: Kenney "Particle Pack" (CC0), Assets/ThirdParty/KenneyParticlePack.
public class CursorAndSparkles : MonoBehaviour
{
    // ---------------------------------------------------------------- cursor
    // Holographic sticker arrow (style reference from Isabella): classic pixel arrow with a chunky
    // black stair-step outline (each art pixel = 2x2 screen pixels), rainbow holo fill and a pale
    // sticker border. 32x32 so it also works in WebGL.
    const int CS = 32;
    public static readonly Vector2 Hotspot = new Vector2(1, 1); // the arrow tip
    static readonly string[] Arrow = {
        "K.........",
        "KK........",
        "KFK.......",
        "KFFK......",
        "KFFFK.....",
        "KFFFFK....",
        "KFFFFFK...",
        "KFFFFFFK..",
        "KFFFFFFFK.",
        "KFFFFKKKKK",
        "KFFKFFK...",
        "KFK.KFFK..",
        "KK..KFFK..",
        "K....KFFK.",
        "......KK..",
    };

    static char ArtAt(int x, int y) // screen pixel -> art pixel (1px border all around)
    {
        if (x < 1 || y < 1) return '.';
        int lx = (x - 1) / 2, ly = (y - 1) / 2;
        if (ly >= Arrow.Length || lx >= Arrow[ly].Length) return '.';
        return Arrow[ly][lx];
    }

    public static Texture2D MakeCursor()
    {
        var tex = new Texture2D(CS, CS, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[CS * CS];
        Color black = new Color(0.05f, 0.04f, 0.07f), sticker = new Color(0.96f, 0.95f, 1f);
        for (int y = 0; y < CS; y++)
            for (int x = 0; x < CS; x++)
            {
                char ch = ArtAt(x, y);
                Color c = Color.clear;
                if (ch == 'K') c = black;
                else if (ch == 'F') c = HoloColor(x, y);
                else
                {
                    // pale sticker edge around the whole shape
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (ArtAt(x + dx, y + dy) != '.') { near = true; break; }
                    if (near) c = sticker;
                }
                px[(CS - 1 - y) * CS + x] = c; // texture rows go bottom-up
            }
        tex.SetPixels32(px);
        tex.Apply(false);
        return tex;
    }

    // green / cyan on the left, blue-purple-violet toward the tip and right edge,
    // a little yellow-pink in the tail, plus soft silver sheen bands
    static Color HoloColor(int x, int y)
    {
        float u = x / 20f, v = y / 30f;
        float hue = Mathf.Lerp(0.36f, 0.80f, Mathf.Clamp01(u * 1.1f + (1f - v) * 0.55f - 0.2f));
        var c = Color.HSVToRGB(hue, 0.62f, 1f);
        if (v > 0.68f) c = Color.Lerp(c, Color.Lerp(new Color(1f, 0.95f, 0.55f), new Color(1f, 0.7f, 0.92f), u), Mathf.Clamp01((v - 0.68f) * 3.2f));
        float sheen = Mathf.Max(0f, Mathf.Sin((x * 0.9f - y * 0.55f) * 0.55f)) * 0.32f;
        return Color.Lerp(c, new Color(0.95f, 0.95f, 1f), sheen);
    }

    // ---------------------------------------------------------------- sparkles
    class Spark { public Transform t; public Renderer r; public Vector3 vel; public float life, max, size, spin; public Color col; public bool ring; }
    const int Pool = 40;
    readonly Spark[] sparks = new Spark[Pool];
    MaterialPropertyBlock block;
    static readonly Color[] SparkColors = {
        new Color(1f, 0.55f, 0.85f), new Color(0.75f, 0.6f, 1f), new Color(0.55f, 0.95f, 1f),
        new Color(0.65f, 1f, 0.85f), new Color(1f, 0.92f, 0.55f), Color.white,
    };

    void Start()
    {
        Cursor.SetCursor(MakeCursor(), Hotspot, CursorMode.Auto);

        block = new MaterialPropertyBlock();
        var star6 = Resources.Load<Texture2D>("star_06");
        var star8 = Resources.Load<Texture2D>("star_08");
        var glow = Resources.Load<Texture2D>("circle_05");
        var sh = Resources.Load<Shader>("Shaders/HP_Additive");
        if (sh == null) return;
        Material Make(Texture2D t) { var m = new Material(sh); m.mainTexture = t != null ? t : Texture2D.whiteTexture; return m; }
        Material m6 = Make(star6), m8 = Make(star8), mg = Make(glow);
        var root = new GameObject("ClickSparkles").transform;
        for (int i = 0; i < Pool; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(root, false);
            var s = new Spark { t = q.transform, r = q.GetComponent<Renderer>(), ring = i % 10 == 0 };
            s.r.sharedMaterial = s.ring ? mg : (i % 2 == 0 ? m6 : m8);
            q.SetActive(false);
            sparks[i] = s;
        }
    }

    void Update()
    {
        if (block == null || sparks[0] == null) return;
        var cam = Camera.main;
        if (cam != null && Input.GetMouseButtonDown(0)) Burst(cam);

        float dt = Time.deltaTime;
        foreach (var s in sparks)
        {
            if (s.life <= 0) continue;
            s.life -= dt;
            if (s.life <= 0) { s.t.gameObject.SetActive(false); continue; }
            float k = s.life / s.max;                       // 1 -> 0
            s.t.position += s.vel * dt;
            s.vel *= 1f - 3.5f * dt;
            if (cam != null) s.t.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, s.spin * (1 - k) * 90f);
            float size = s.ring ? s.size * (1.4f - k) : s.size * Mathf.Sin(k * Mathf.PI) * 1.2f;
            s.t.localScale = Vector3.one * size;
            block.SetColor("_Color", new Color(s.col.r, s.col.g, s.col.b, s.ring ? k * 0.6f : Mathf.Min(1f, k * 1.6f)));
            s.r.SetPropertyBlock(block);
        }
    }

    void Burst(Camera cam)
    {
        Vector3 p = cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, 2.5f));
        int made = 0;
        for (int i = 0; i < Pool && made < 9; i++)
        {
            var s = sparks[i];
            if (s.life > 0) continue;
            bool wantRing = made == 0;
            if (s.ring != wantRing) continue;
            float ang = Random.value * Mathf.PI * 2f;
            float speed = wantRing ? 0f : Random.Range(0.25f, 0.6f);
            s.vel = (cam.transform.right * Mathf.Cos(ang) + cam.transform.up * Mathf.Sin(ang)) * speed;
            s.max = s.life = wantRing ? 0.35f : Random.Range(0.35f, 0.6f);
            s.size = wantRing ? 0.35f : Random.Range(0.08f, 0.16f);
            s.spin = Random.Range(-1f, 1f);
            s.col = SparkColors[Random.Range(0, SparkColors.Length)];
            s.t.position = p;
            s.t.gameObject.SetActive(true);
            made++;
        }
    }
}
