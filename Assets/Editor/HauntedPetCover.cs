using UnityEditor;
using UnityEngine;

// Haunted Pet > Make Cover
// Renders the itch.io cover image from the real game: the jelly egg with wings, bow and keychain,
// a cute evening moment on the little screen, film grain + vignette, and the title in the
// game's pixel font. Saves Screenshots/cover_1260x1000.png and Screenshots/cover_630x500.png.
// To use another name, change CoverTitle below and run the menu again.
public static class HauntedPetCover
{
    public const string CoverTitle = "KOWAKAWA";
    public const string CoverLine = "TAKE CARE OF ME UNTIL MIDNIGHT...";

    [MenuItem("Haunted Pet/Make Cover")]
    public static void MakeCoverMenu()
    {
        string path = MakeCover(CoverTitle, CoverLine);
        if (path != null) EditorUtility.RevealInFinder(path);
    }

    // Returns the folder the images were saved in.
    public static string MakeCover(string title, string line)
    {
        var temp = new GameObject("COVER (temporary)");
        temp.hideFlags = HideFlags.DontSave;
        try
        {
            var game = temp.AddComponent<HauntedPetGame>();
            game.BuildEditPreview(temp.transform);
            var cam = game.StageCoverMoment();

            const int W = 1260, H = 1000;
            cam.transform.position = new Vector3(0, -0.12f, -7.5f);
            cam.fieldOfView = 32f;
            cam.aspect = W / (float)H;
            // make the background fill this shape too
            var bg = temp.transform.Find("Background");
            if (bg != null)
            {
                float dist = bg.position.z - cam.transform.position.z;
                float h = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
                bg.position = new Vector3(0, cam.transform.position.y, bg.position.z);
                bg.localScale = new Vector3(h * cam.aspect, h, 1);
            }
            // lean the device a little, like it floats in the game
            var device = temp.transform.Find("Device");
            if (device != null) device.rotation = Quaternion.Euler(4f, -8f, 2f);

            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 1;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var img = new Texture2D(W, H, TextureFormat.RGBA32, false);
            img.ReadPixels(new Rect(0, 0, W, H), 0, 0); img.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);

            var px = img.GetPixels32();
            GrainAndVignette(px, W, H);
            DrawTitle(px, W, H, title, line);
            img.SetPixels32(px); img.Apply();

            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Screenshots"));
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "cover_1260x1000.png"), img.EncodeToPNG());
            var small = Downscale(img, 630, 500);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "cover_630x500.png"), small.EncodeToPNG());
            Object.DestroyImmediate(img); Object.DestroyImmediate(small);
            Debug.Log("Haunted Pet: cover saved to " + dir);
            return dir;
        }
        finally { Object.DestroyImmediate(temp); }
    }

    static void GrainAndVignette(Color32[] px, int w, int h)
    {
        var rng = new System.Random(7);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float dx = x / (float)w - 0.5f, dy = y / (float)h - 0.5f;
                float vig = 1f - 0.5f * (dx * dx + dy * dy) * 2f;
                float n = (float)(rng.NextDouble() - 0.5) * 0.05f;
                var c = (Color)px[i];
                c.r = Mathf.Clamp01((c.r + n) * vig); c.g = Mathf.Clamp01((c.g + n) * vig); c.b = Mathf.Clamp01((c.b + n) * vig);
                c.a = 1f;
                px[i] = c;
            }
    }

    // Title in the game's 3x5 pixel font, drawn on a quarter-size canvas and scaled up 4x
    // so it stays crisp and blocky.
    static void DrawTitle(Color32[] px, int w, int h, string title, string line)
    {
        const int K = 4;
        var c = new PixelCanvas(w / K, h / K);
        int ts = TitleScale(title, c.W);
        int titleY = c.H - 12 - 6 * ts - 2;
        // soft dark band behind the text
        for (int y = titleY - 8; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float a = Mathf.Clamp01((y - (titleY - 8)) / 8f);
                c.Set(x, y, new Color(0.08f, 0.03f, 0.12f, a));
            }
        // title: dark outline, hot pink fill, light pink top half for a shiny look
        int tw = PixelCanvas.TextW(title, ts);
        int tx = c.W / 2 - tw / 2;
        c.Text(title, tx + ts, titleY + ts, Art.Black, ts);                 // drop shadow
        c.Text(title, tx, titleY, Art.HotPink, ts, Art.DarkPurple);
        for (int y = titleY; y < titleY + 2 * ts; y++)
            for (int x = tx; x < tx + tw; x++)
                if (Same(c.Get(x, y), Art.HotPink)) c.Set(x, y, Art.LightPink);
        c.TextCenter(line, c.W / 2, c.H - 9, Art.White, 1, Art.DarkPurple);

        // composite onto the big image (PixelCanvas y=0 is the top; texture rows go bottom-up)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var s = c.Get(x / K, (h - 1 - y) / K);
                if (s.a == 0) continue;
                int i = y * w + x;
                px[i] = Color32.Lerp(px[i], new Color32(s.r, s.g, s.b, 255), s.a / 255f);
            }
    }

    static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

    static int TitleScale(string title, int canvasW)
    {
        for (int s = 5; s > 1; s--) if (PixelCanvas.TextW(title, s) + 2 * s + 8 <= canvasW) return s;
        return 1;
    }

    static Texture2D Downscale(Texture2D src, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 0);
        src.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        return t;
    }
}
