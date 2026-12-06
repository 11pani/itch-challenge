using UnityEngine;

// Builds the 3D jelly egg device out of simple shapes, at runtime.
public class Device
{
    public Transform root, body, wingL, wingR, screen;
    public Transform[] buttons = new Transform[3];
    public Material shellMat, coreMat, screenMat, wingMat, bgMat;
}

public static class DeviceBuilder
{
    // Egg body size (full width, height, depth).
    public static readonly Vector3 EggSize = new Vector3(2.0f, 2.4f, 0.9f);
    public const float ScreenSize = 1.0f;
    public static readonly Vector3 ScreenCenter = new Vector3(0f, 0.2f, 0f);

    public static Material Mat(string shader) => new Material(Resources.Load<Shader>("Shaders/" + shader));

    static Color Hex(int h, float a = 1f) => new Color((h >> 16) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f, a);

    // Destroy in Play mode, DestroyImmediate in edit mode (for the edit-mode preview).
    public static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Material m, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent, false);
        if (!keepCollider) Kill(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    // z of the egg's front surface at (x, y)
    static float FrontZ(float x, float y)
    {
        float a = x / (EggSize.x / 2), b = y / (EggSize.y / 2);
        float k = 1f - a * a - b * b;
        return -(EggSize.z / 2) * Mathf.Sqrt(Mathf.Max(0f, k));
    }

    public static Device Build(Texture screenTex)
    {
        var d = new Device();
        d.root = new GameObject("Device").transform;
        d.body = new GameObject("Body").transform;
        d.body.SetParent(d.root, false);

        // ---- materials ----
        d.shellMat = Mat("HP_Jelly");
        d.shellMat.SetColor("_Color", Hex(0xff9fd0, 0.38f));
        d.shellMat.SetColor("_ShadeColor", Hex(0xd77ad6, 0.5f));
        d.shellMat.SetFloat("_RimStart", 0.55f);
        d.shellMat.SetFloat("_SpecSize", 0.975f);

        d.coreMat = Mat("HP_Toon");
        d.coreMat.SetColor("_Color", Hex(0xffc4e4));
        d.coreMat.SetColor("_ShadeColor", Hex(0xc98ade));
        d.coreMat.SetColor("_RimColor", Hex(0xffe9f6));

        var btnMat = Mat("HP_Toon");
        btnMat.SetColor("_Color", Hex(0xff4fa3));
        btnMat.SetColor("_ShadeColor", Hex(0xb8307a));
        btnMat.SetColor("_RimColor", Hex(0xffb3dc));
        btnMat.SetFloat("_SpecSize", 0.9f);

        var chainMat = Mat("HP_Toon");
        chainMat.SetColor("_Color", Hex(0xe6e0ee));
        chainMat.SetColor("_ShadeColor", Hex(0x8c8299));
        chainMat.SetFloat("_SpecSize", 0.85f);

        d.wingMat = Mat("HP_Jelly");
        d.wingMat.SetColor("_Color", Hex(0xf4f0ff, 0.28f));
        d.wingMat.SetColor("_ShadeColor", Hex(0xe0d4ff, 0.32f));
        d.wingMat.SetFloat("_Cull", 0f);

        var lineMat = Mat("HP_Unlit");
        lineMat.SetColor("_Color", Hex(0xffffff));

        // ---- body: transparent jelly shell + opaque core inside ----
        var core = Prim(PrimitiveType.Sphere, "Core", d.body, d.coreMat);
        core.transform.localScale = new Vector3(EggSize.x * 0.84f, EggSize.y * 0.86f, EggSize.z * 0.6f);
        var shell = Prim(PrimitiveType.Sphere, "Shell", d.body, d.shellMat);
        shell.transform.localScale = EggSize;

        // ---- screen bezel (wavy white frame) + screen ----
        var bezelMat = Mat("HP_Unlit");
        bezelMat.mainTexture = MakeBezelTexture();
        var bezel = Prim(PrimitiveType.Quad, "Bezel", d.body, bezelMat);
        bezel.transform.localPosition = ScreenCenter + new Vector3(0, 0, -EggSize.z / 2 - 0.015f);
        bezel.transform.localScale = Vector3.one * ScreenSize * 1.32f;

        d.screenMat = Mat("HP_Screen");
        d.screenMat.mainTexture = screenTex;
        var scr = Prim(PrimitiveType.Quad, "Screen", d.body, d.screenMat);
        scr.transform.localPosition = ScreenCenter + new Vector3(0, 0, -EggSize.z / 2 - 0.03f);
        scr.transform.localScale = Vector3.one * ScreenSize;
        d.screen = scr.transform;

        // ---- three buttons ----
        float[] bx = { -0.38f, 0f, 0.38f };
        float by = -0.72f;
        for (int i = 0; i < 3; i++)
        {
            float y = by + (i == 1 ? -0.06f : 0f);
            var b = Prim(PrimitiveType.Cylinder, "Button" + i, d.body, btnMat, keepCollider: true);
            b.transform.localRotation = Quaternion.Euler(90, 0, 0);
            b.transform.localScale = new Vector3(0.24f, 0.07f, 0.24f);
            b.transform.localPosition = new Vector3(bx[i], y, FrontZ(bx[i], y) - 0.02f);
            d.buttons[i] = b.transform;
        }

        // ---- little bow next to the buttons ----
        // Free model "Bowtie" by JuanG3D (CC BY 4.0, see CREDITS.md), in Y2K chrome-lavender.
        // Falls back to two spheres if the model is missing.
        var bowMesh = LoadModel("BowtieJuanG3D", 0);
        if (bowMesh != null)
        {
            var bow = new GameObject("Bow");
            bow.transform.SetParent(d.body, false);
            bow.AddComponent<MeshFilter>().sharedMesh = bowMesh;
            bow.AddComponent<MeshRenderer>().sharedMaterial = Mat("HP_Chrome");
            bow.transform.localPosition = new Vector3(0.6f, -0.46f, FrontZ(0.6f, -0.46f) - 0.14f);
            bow.transform.localRotation = Quaternion.Euler(-10, BowYaw - 20, 8);
            bow.transform.localScale = Vector3.one * 0.42f; // mesh is normalized to width 1
        }
        else
        {
        var bowL = Prim(PrimitiveType.Sphere, "BowL", d.body, btnMat);
        bowL.transform.localScale = new Vector3(0.12f, 0.08f, 0.05f);
        bowL.transform.localPosition = new Vector3(0.6f, -0.5f, FrontZ(0.6f, -0.5f) - 0.02f);
        bowL.transform.localRotation = Quaternion.Euler(0, 0, 25);
        var bowR = Prim(PrimitiveType.Sphere, "BowR", d.body, btnMat);
        bowR.transform.localScale = new Vector3(0.12f, 0.08f, 0.05f);
        bowR.transform.localPosition = new Vector3(0.72f, -0.5f, FrontZ(0.72f, -0.5f) - 0.02f);
        bowR.transform.localRotation = Quaternion.Euler(0, 0, -25);
        }

        // ---- ball chain: a ring on top of the egg, then a closed loop of small touching beads ----
        var ring = Prim(PrimitiveType.Cylinder, "Ring", d.body, chainMat);
        ring.transform.localScale = new Vector3(0.14f, 0.02f, 0.14f);
        ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
        ring.transform.localPosition = new Vector3(0.5f, 1.1f, 0f);
        Vector3 p0 = new Vector3(0.42f, 1.14f, 0f), p1 = new Vector3(0.15f, 2.05f, -0.03f);
        Vector3 p2 = new Vector3(1.05f, 2.05f, -0.03f), p3 = new Vector3(0.6f, 1.14f, 0f);
        int beads = 48;
        for (int i = 0; i <= beads; i++)
        {
            float t = i / (float)beads, u = 1f - t;
            Vector3 p = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
            var bead = Prim(PrimitiveType.Sphere, "Bead" + i, d.body, chainMat);
            bead.transform.localScale = Vector3.one * 0.05f;
            bead.transform.localPosition = p;
        }
        var clasp = Prim(PrimitiveType.Capsule, "Clasp", d.body, chainMat);
        clasp.transform.localScale = new Vector3(0.06f, 0.06f, 0.06f);
        clasp.transform.localPosition = new Vector3(0.51f, 1.18f, -0.02f);
        clasp.transform.localRotation = Quaternion.Euler(0, 0, 90);

        // ---- bat wings ----
        d.wingL = MakeWing("WingL", d.root, d.wingMat, lineMat, true);
        d.wingR = MakeWing("WingR", d.root, d.wingMat, lineMat, false);
        return d;
    }

    // Bat wing outline (right side). Root at (0,0).
    static readonly Vector2[] WingPts = {
        new Vector2(0.00f, -0.30f), new Vector2(0.22f, -0.12f), new Vector2(0.42f, -0.40f),
        new Vector2(0.58f, -0.08f), new Vector2(0.86f, -0.26f), new Vector2(0.96f, 0.10f),
        new Vector2(1.22f, 0.06f), new Vector2(1.16f, 0.48f), new Vector2(1.08f, 0.86f),
        new Vector2(0.70f, 0.70f), new Vector2(0.34f, 0.50f), new Vector2(0.00f, 0.36f),
    };
    static readonly int[] FingerTips = { 2, 4, 6, 8 };

    // ---- free models (Assets/ThirdParty/*/Resources) ----
    const float BowYaw = 180f;       // turn the bow's front toward the camera
    const float WingWidth = 1.5f;    // how far each imported wing reaches out from its pivot
    static Material importedWingMat;

    // Loads every mesh of a model from Resources and merges it into one normalized mesh.
    // half: 0 = whole model, centered, width 1.  +1 / -1 = only the triangles on the +x / -x side,
    // with the inner edge moved to x = 0 (that becomes the wing's hinge), width 1, centered in y.
    static Mesh LoadModel(string res, int half)
    {
        var parts = Resources.LoadAll<Mesh>(res);
        if (parts == null || parts.Length == 0) return null;
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        var remap = new System.Collections.Generic.Dictionary<long, int>();
        for (int pi = 0; pi < parts.Length; pi++)
        {
            var src = parts[pi];
            if (!src.isReadable) continue;
            var v = src.vertices;
            for (int sm = 0; sm < src.subMeshCount; sm++)
            {
                var t = src.GetTriangles(sm);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    float cx = (v[t[i]].x + v[t[i + 1]].x + v[t[i + 2]].x) / 3f;
                    if (half > 0 && cx < 0) continue;
                    if (half < 0 && cx > 0) continue;
                    for (int k = 0; k < 3; k++)
                    {
                        long key = ((long)pi << 32) | (uint)t[i + k];
                        if (!remap.TryGetValue(key, out int ni)) { ni = verts.Count; verts.Add(v[t[i + k]]); remap[key] = ni; }
                        tris.Add(ni);
                    }
                }
            }
        }
        if (verts.Count == 0) return null;
        var b = new Bounds(verts[0], Vector3.zero);
        foreach (var p in verts) b.Encapsulate(p);
        float s = 1f / Mathf.Max(0.0001f, b.size.x);
        float ox = half > 0 ? b.min.x : half < 0 ? b.max.x : b.center.x;
        for (int i = 0; i < verts.Count; i++)
        {
            var p = verts[i];
            verts[i] = new Vector3((p.x - ox) * s, (p.y - b.center.y) * s, (p.z - b.center.z) * s);
        }
        var mesh = new Mesh { name = res + (half > 0 ? "_R" : half < 0 ? "_L" : "") };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Transform MakeWing(string name, Transform parent, Material m, Material lineMat, bool left)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(left ? -0.9f : 0.9f, 0.25f, 0.05f);

        // Free model "Bat wing" by Poly by Google (CC BY, see CREDITS.md).
        // The file has both wings; take one side each. Falls back to the drawn wing if missing.
        var wingMesh = LoadModel("bat wing", left ? -1 : 1);
        if (wingMesh != null)
        {
            if (importedWingMat == null)
            {
                importedWingMat = Mat("HP_Jelly");
                importedWingMat.SetColor("_Color", Hex(0xf1e6ff, 0.62f));
                importedWingMat.SetColor("_ShadeColor", Hex(0xc8a6f0, 0.7f));
                importedWingMat.SetFloat("_Cull", 0f);
            }
            var w = new GameObject(name + "Mesh");
            w.transform.SetParent(pivot, false);
            w.transform.localPosition = new Vector3(0, 0.22f, 0);
            w.transform.localScale = Vector3.one * WingWidth;
            w.AddComponent<MeshFilter>().sharedMesh = wingMesh;
            w.AddComponent<MeshRenderer>().sharedMaterial = importedWingMat;
            return pivot;
        }

        float sx = left ? -1f : 1f;
        var center = new Vector2(0.45f, 0.22f);
        var verts = new Vector3[WingPts.Length + 1];
        var normals = new Vector3[verts.Length];
        verts[0] = new Vector3(center.x * sx, center.y, 0);
        for (int i = 0; i < WingPts.Length; i++) verts[i + 1] = new Vector3(WingPts[i].x * sx, WingPts[i].y, 0);
        for (int i = 0; i < normals.Length; i++) normals[i] = new Vector3(0, 0.25f, -1f).normalized;
        var tris = new int[WingPts.Length * 3];
        for (int i = 0; i < WingPts.Length; i++)
        {
            tris[i * 3] = 0;
            int a = 1 + i, b = 1 + (i + 1) % WingPts.Length;
            // mirrored wing needs the opposite winding so its front faces the camera
            tris[i * 3 + 1] = left ? a : b;
            tris[i * 3 + 2] = left ? b : a;
        }
        var mesh = new Mesh { name = name };
        mesh.vertices = verts; mesh.normals = normals; mesh.triangles = tris;
        mesh.RecalculateBounds();

        var go = new GameObject(name + "Mesh");
        go.transform.SetParent(pivot, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;

        // white acrylic edge
        var edge = new GameObject("Edge").AddComponent<LineRenderer>();
        edge.transform.SetParent(go.transform, false);
        edge.useWorldSpace = false; edge.loop = true;
        edge.widthMultiplier = 0.035f;
        edge.sharedMaterial = lineMat;
        edge.positionCount = WingPts.Length;
        for (int i = 0; i < WingPts.Length; i++) edge.SetPosition(i, new Vector3(WingPts[i].x * sx, WingPts[i].y, -0.01f));

        // finger bones
        foreach (int tip in FingerTips)
        {
            var bone = new GameObject("Bone").AddComponent<LineRenderer>();
            bone.transform.SetParent(go.transform, false);
            bone.useWorldSpace = false;
            bone.widthMultiplier = 0.02f;
            bone.sharedMaterial = lineMat;
            bone.positionCount = 2;
            bone.SetPosition(0, new Vector3(0.05f * sx, 0.3f, -0.01f));
            bone.SetPosition(1, new Vector3(WingPts[tip].x * sx, WingPts[tip].y, -0.01f));
        }
        return pivot;
    }

    // Wavy white frame with a pink inner line; transparent outside.
    // Wavy white frame around the screen: a rounded square with 4 big even waves on every side.
    // Made at high resolution with smooth (bilinear + mipmap) filtering so the edge looks clean.
    public static Texture2D MakeBezelTexture()
    {
        const int N = 512;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
        var px = new Color32[N * N];
        Color32 white = new Color32(255, 246, 251, 255), pink = new Color32(255, 159, 208, 255);
        float half = N / 2f;
        float screenHalf = half / 1.32f;          // the screen quad is 1/1.32 of the bezel
        float outer = half - 22f, radius = 24f;   // rounded square the waves sit on
        const int Waves = 4;                      // big waves per side (whole number, so every side ends the same way)
        const float Amp = 11f;                    // wave height in pixels
        float perSide = (outer - radius) * 2f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float px0 = x + 0.5f - half, py0 = y + 0.5f - half;
                float ax = Mathf.Abs(px0), ay = Mathf.Abs(py0);
                // signed distance to the rounded square
                float qx = ax - (outer - radius), qy = ay - (outer - radius);
                float d = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                // big waves, measured along each straight side so all 4 sides line up; corners stay round
                float along = qx > qy ? py0 : px0;
                float inCorner = (qx > 0 && qy > 0) ? 1f : 0f;
                float bump = inCorner > 0 ? Amp : Mathf.Cos((along + perSide / 2f) / perSide * Waves * 2f * Mathf.PI) * Amp;
                float edge = d - bump;
                float a = Mathf.Clamp01(0.5f - edge / 1.5f);          // ~1.5px soft edge
                Color32 c = white;
                float m = Mathf.Max(ax, ay);
                if (m >= screenHalf - 3f && m < screenHalf + 7f) c = pink; // pink rim that tucks under the screen edge
                c.a = (byte)(a * 255);
                px[y * N + x] = c;
            }
        tex.SetPixels32(px);
        tex.Apply(true);
        return tex;
    }
}
