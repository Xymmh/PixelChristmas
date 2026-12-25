// 低分辨率像素画布（预乘 alpha）
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public class Pix
    {
        public readonly int W, H; public readonly int[] P; public int OX; // OX：镜头横向偏移，绘制时自动减去
        // 裁剪罩：从世界坐标 MX 起，每列只有 [MT, MB) 之间能画。洞穴、隧道、水底里的东西都套着罩子画，不会画到洞外
        public int[] MT, MB; public int MX; public void Mask(int x, int[] top, int[] bottom) { MX = x; MT = top; MB = bottom; } public void NoMask() { MT = MB = null; }
        bool Out(int x, int y) { x += OX - MX; return (uint)x >= (uint)MT.Length || y < MT[x] || y >= MB[x]; }
        public Pix(int w, int h) { W = w; H = h; P = new int[w * h]; }
        public void Clear() { Array.Clear(P, 0, P.Length); }
        public static int C(int rgb, int a) { return (a << 24) | (rgb & 0xFFFFFF); }
        public static int Mix(int a, int b, double t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            int r = (int)(((a >> 16) & 255) * (1 - t) + ((b >> 16) & 255) * t), g = (int)(((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t), l = (int)((a & 255) * (1 - t) + (b & 255) * t);
            return (r << 16) | (g << 8) | l;
        }
        public static double Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216.0;
            }
        }
        /// 不透明像素
        public void Set(int x, int y, int rgb) { x -= OX; if ((uint)x < (uint)W && (uint)y < (uint)H && (MT == null || !Out(x, y))) P[y * W + x] = unchecked((int)0xFF000000) | (rgb & 0xFFFFFF); }
        public void Erase(int x, int y) { if ((uint)x < (uint)W && (uint)y < (uint)H) P[y * W + x] = 0; }
        public bool Has(int x, int y) { return (uint)x < (uint)W && (uint)y < (uint)H && (P[y * W + x] >> 24) != 0; }
        /// 半透明叠加，a: 0..255
        public void Blend(int x, int y, int rgb, int a)
        {
            if (a >= 255) { Set(x, y, rgb); return; }
            x -= OX; if ((uint)x >= (uint)W || (uint)y >= (uint)H || a <= 0 || MT != null && Out(x, y)) return;
            int i = y * W + x; uint d = (uint)P[i]; uint ia = (uint)(255 - a);
            uint r = (uint)((((rgb >> 16) & 255) * a + ((d >> 16) & 255) * ia) / 255), g = (uint)((((rgb >> 8) & 255) * a + ((d >> 8) & 255) * ia) / 255);
            uint b = (uint)(((rgb & 255) * a + (d & 255) * ia) / 255), na = (uint)((255 * a + (d >> 24) * ia) / 255);
            P[i] = (int)((na << 24) | (r << 16) | (g << 8) | b);
        }
        public void Rect(int x, int y, int w, int h, int rgb) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, rgb); }
        public void RectA(int x, int y, int w, int h, int rgb, int a) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Blend(i, j, rgb, a); }
        public void Line(int x0, int y0, int x1, int y1, int rgb, int a = 255) { int n = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0))); for (int i = 0; i <= n; i++) Blend((int)Math.Round(x0 + (x1 - x0) * i / (double)n), (int)Math.Round(y0 + (y1 - y0) * i / (double)n), rgb, a); }
        /// 方块感的柔光：三圈递减，不用平滑渐变
        public void Glow(int cx, int cy, int r, int rgb, double k)
        {
            if (cx + r < OX || cx - r >= OX + W) return;
            for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
                {
                    double d = Math.Sqrt(x * x + y * y) / r; if (d >= 1) continue;
                    int step = (int)((1 - d) * 4) + 1; Blend(cx + x, cy + y, rgb, (int)(step * 13 * k));
                }
        }
        public void Ball(double cx, double cy, double r, int hi, int mid, int lo)
        {
            for (int y = (int)Math.Floor(cy - r); y <= cy + r; y++) for (int x = (int)Math.Floor(cx - r); x <= cx + r; x++)
                {
                    double dx = x + 0.5 - cx, dy = y + 0.5 - cy; if (dx * dx + dy * dy > r * r) continue;
                    double s = (dx + dy * 1.3) / r; Set(x, y, s < -0.35 ? hi : s < 0.72 ? mid : lo);
                }
        }
        public void Draw(Pix s, int x, int y, bool flip = false, bool rot = false, int alpha = 255)
        {
            x -= OX; int w = rot ? s.H : s.W, h = rot ? s.W : s.H; if (x >= W || x + w <= 0) return;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
                {
                    int sx = flip ? w - 1 - i : i, sy = j;
                    if (rot) { int t = sx; sx = sy; sy = t; }
                    int c = s.P[sy * s.W + sx]; int a = (int)((uint)c >> 24); if (a == 0) continue;
                    int dx = x + i, dy = y + j; if ((uint)dx >= (uint)W || (uint)dy >= (uint)H || MT != null && Out(dx, dy)) continue;
                    if (a == 255 && alpha == 255) { P[dy * W + dx] = c; continue; }
                    // 源已预乘
                    int k = dy * W + dx; uint d = (uint)P[k]; uint ea = (uint)(a * alpha / 255), ia = 255 - ea, u = (uint)c, al = (uint)alpha;
                    uint r = (((u >> 16) & 255) * al + ((d >> 16) & 255) * ia) / 255, g = (((u >> 8) & 255) * al + ((d >> 8) & 255) * ia) / 255, b = ((u & 255) * al + (d & 255) * ia) / 255;
                    P[k] = (int)(((ea * 255 + (d >> 24) * ia) / 255 << 24) | (r << 16) | (g << 8) | b);
                }
        }
        /// 给剪影描一圈半透明深色边，让角色在任何壁纸上都看得清
        public Pix Outline(int a = 120)
        {
            List<int> pts = new List<int>();
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    if (!Has(x, y) && (Has(x - 1, y) || Has(x + 1, y) || Has(x, y - 1) || Has(x, y + 1))) pts.Add(y * W + x);
            foreach (int i in pts) Blend(i % W, i / W, 0x141B34, a);
            return this;
        }
        /// 给所有朝上的边缘盖雪
        public void SnowCap(int seed, int max)
        {
            bool[] top = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) top[y * W + x] = Has(x, y) && !Has(x, y - 1);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    if (!top[y * W + x]) continue; int t = 1 + (int)(Hash(x / 2, y, seed) * max);
                    for (int k = 0; k < t; k++) if (Has(x, y + k)) Set(x, y + k, k == t - 1 && t > 1 ? Pal.Snow3 : k == 0 ? Pal.Snow1 : Pal.Snow2);
                }
        }
        public static Pix Parse(string art, Dictionary<char, int> pal)
        {
            string[] rows = art.Trim('\r', '\n').Replace("\r", "").Split('\n'); int w = 0; foreach (string r in rows) w = Math.Max(w, r.Length);
            Pix p = new Pix(w + 2, rows.Length + 2);
            for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length; x++) { int c; if (pal.TryGetValue(rows[y][x], out c)) p.Set(x + 1, y + 1, c); }
            return p.Outline();
        }
    }

    /// 统一调色板：冷雪 + 暖灯，低饱和度主色，少量高亮点缀
    public static class Pal
    {
        public const int Snow1 = 0xF7FBFF, Snow2 = 0xDFEBF8, Snow3 = 0xB9CFE9, Snow4 = 0x8DABD1;
        public const int Red = 0xD6454F, RedD = 0xA32E41, Green = 0x3F8F5E, GreenD = 0x2A6A4C, Gold = 0xFFD06A, GoldD = 0xE09A3E;
        public const int Blue = 0x4A86C5, BlueD = 0x34629A, Teal = 0x45ACA5, TealD = 0x2F7F80, Purple = 0x8F74C0, PurpleD = 0x684F96, Pink = 0xF08E94, PinkD = 0xC4657A;
        public const int Cream = 0xF3E6CF, CreamD = 0xCDB999, Ink = 0x232A47, Coal = 0x2D3148, Wood = 0x9A6A45, WoodD = 0x744B33, WoodDD = 0x523428;
        public static readonly int[] Coat = { Red, Green, Blue, 0xEDB24F, Purple, Pink, Teal, Cream };
        public static readonly int[] CoatD = { RedD, GreenD, BlueD, 0xBD7F35, PurpleD, PinkD, TealD, CreamD };
    }
}
