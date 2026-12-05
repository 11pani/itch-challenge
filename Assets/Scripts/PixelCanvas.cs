using UnityEngine;

// A tiny pixel canvas. (0,0) is the TOP-LEFT pixel. Call Upload() to push to the texture.
public class PixelCanvas
{
    public readonly int W, H;
    public readonly Color32[] Buf;
    public readonly Texture2D Tex;

    public PixelCanvas(int w, int h)
    {
        W = w; H = h;
        Buf = new Color32[w * h];
        Tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Tex.filterMode = FilterMode.Point;
        Tex.wrapMode = TextureWrapMode.Clamp;
    }

    public void Upload() { Tex.SetPixels32(Buf); Tex.Apply(false); }

    public void Clear(Color32 c) { for (int i = 0; i < Buf.Length; i++) Buf[i] = c; }

    public void Set(int x, int y, Color32 c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        Buf[(H - 1 - y) * W + x] = c;
    }

    public Color32 Get(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return new Color32(0, 0, 0, 0);
        return Buf[(H - 1 - y) * W + x];
    }

    public void Blend(int x, int y, Color32 c, float a)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        int i = (H - 1 - y) * W + x;
        Buf[i] = Color32.Lerp(Buf[i], c, a);
    }

    public void Rect(int x, int y, int w, int h, Color32 c)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++) Set(xx, yy, c);
    }

    public void RectBlend(int x, int y, int w, int h, Color32 c, float a)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++) Blend(xx, yy, c, a);
    }

    // Multiply the whole canvas toward a dark color (lights dimming).
    public void Darken(Color32 c, float a)
    {
        if (a <= 0) return;
        for (int i = 0; i < Buf.Length; i++) Buf[i] = Color32.Lerp(Buf[i], c, a);
    }

    public void Ellipse(int cx, int cy, float rx, float ry, Color32 c)
    {
        if (rx <= 0 || ry <= 0) return;
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
            for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Set(x, y, c);
            }
    }

    // Sprite rows use palette characters (see Art.Palette). '.' = transparent.
    public void Sprite(string[] rows, int x, int y, int scale = 1, bool flip = false, float alpha = 1f, Color32? tint = null)
    {
        if (rows == null) return;
        for (int r = 0; r < rows.Length; r++)
        {
            string row = rows[r];
            int len = row.Length;
            for (int col = 0; col < len; col++)
            {
                char ch = flip ? row[len - 1 - col] : row[col];
                if (ch == '.' || ch == ' ') continue;
                Color32 c = tint ?? Art.Col(ch);
                float a = alpha * Art.Alpha(ch);
                for (int sy = 0; sy < scale; sy++)
                    for (int sx = 0; sx < scale; sx++)
                    {
                        int px = x + col * scale + sx, py = y + r * scale + sy;
                        if (a >= 0.99f) Set(px, py, c); else Blend(px, py, c, a);
                    }
            }
        }
    }

    public static int SpriteW(string[] rows) { int w = 0; foreach (var r in rows) w = Mathf.Max(w, r.Length); return w; }

    // ---------- 3x5 pixel font ----------
    public static int TextW(string s, int scale = 1)
    {
        int best = 0;
        foreach (var line in s.Split('\n')) best = Mathf.Max(best, line.Length * 4 * scale - scale);
        return best;
    }

    public void Text(string s, int x, int y, Color32 c, int scale = 1, Color32? outline = null)
    {
        if (outline.HasValue) TextPass(s, x, y, outline.Value, scale, true);
        TextPass(s, x, y, c, scale, false);
    }

    void TextPass(string s, int x, int y, Color32 c, int scale, bool isOutline)
    {
        string[] lines = s.Split('\n');
        for (int li = 0; li < lines.Length; li++)
        {
            int cx = x, cy = y + li * 6 * scale;
            foreach (char raw in lines[li])
            {
                string g = Art.Glyph(raw);
                if (g != null)
                    for (int gy = 0; gy < 5; gy++)
                        for (int gx = 0; gx < 3; gx++)
                        {
                            if (g[gy * 3 + gx] != '1') continue;
                            int px = cx + gx * scale, py = cy + gy * scale;
                            if (isOutline) Rect(px - 1, py - 1, scale + 2, scale + 2, c);
                            else Rect(px, py, scale, scale, c);
                        }
                cx += 4 * scale;
            }
        }
    }

    public void TextCenter(string s, int cx, int y, Color32 c, int scale = 1, Color32? outline = null)
    {
        string[] lines = s.Split('\n');
        for (int i = 0; i < lines.Length; i++)
            Text(lines[i], cx - TextW(lines[i], scale) / 2, y + i * 6 * scale, c, scale, outline);
    }

    // Box with text, centered. Returns nothing; draws a dark rounded box behind the text.
    public void TextBox(string s, int cx, int y, Color32 fg, Color32 bg, int scale = 1)
    {
        int w = TextW(s, scale) + 6, h = s.Split('\n').Length * 6 * scale + 4;
        int x0 = cx - w / 2;
        Rect(x0 + 1, y - 2, w - 2, h, bg);
        Rect(x0, y - 1, w, h - 2, bg);
        TextCenter(s, cx, y, fg, scale);
    }

    // Wrap words to a max character count per line.
    public static string Wrap(string s, int maxChars)
    {
        var words = s.Split(' ');
        var sb = new System.Text.StringBuilder();
        int lineLen = 0;
        foreach (var w in words)
        {
            if (lineLen > 0 && lineLen + 1 + w.Length > maxChars) { sb.Append('\n'); lineLen = 0; }
            else if (lineLen > 0) { sb.Append(' '); lineLen++; }
            sb.Append(w); lineLen += w.Length;
        }
        return sb.ToString();
    }
}
