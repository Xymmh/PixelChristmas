// 自然场景：树林、雪山、冰湖、雪原、温泉谷的景物与远景
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public static class Nature
    {
        // 物件编号：0/1/2/3/6/8/9 沿用原有物件（可以互动），400 起是自然场景专用
        public const string Items = "小松树 大松树 参天古松 白桦 枯树 灌木 岩石 倒木 树桩 木屋 露营帐篷 瞭望塔 冰面 冰钓 芦苇 冰瀑 温泉 路标";
        public static readonly int[] Kind = { 0, 1, 400, 401, 2, 9, 402, 403, 404, 3, 405, 406, 8, 407, 408, 409, 410, 411 };
        // 行：针叶林 白桦林 雪山 冰湖 雪原 温泉谷
        public static readonly double[][] W = {
            new double[] { 25, 31, 8, 2, 3, 6, 6, 5, 5, 2, 2, 2, 1, 0, 0, 0, 0, 2 },
            new double[] { 4, 4, 0, 47, 5, 9, 6, 7, 6, 2, 3, 1, 2, 0, 1, 0, 0, 3 },
            new double[] { 17, 11, 1, 0, 4, 2, 27, 3, 1, 3, 5, 3, 4, 0, 0, 14, 1, 4 },
            new double[] { 9, 9, 0, 4, 4, 4, 8, 3, 2, 3, 3, 1, 22, 13, 13, 0, 0, 2 },
            new double[] { 12, 5, 0, 4, 12, 18, 14, 5, 5, 4, 4, 4, 4, 0, 4, 0, 0, 5 },
            new double[] { 11, 14, 2, 3, 3, 7, 21, 3, 2, 3, 1, 0, 2, 0, 2, 6, 18, 2 } };
        /// 物件间距倍数：树林密，雪原空
        public static readonly double[] Gap = { 0.5, 0.55, 1.4, 1.2, 2.4, 1.1 };

        static int R(int seed, int k, int n) { return (int)(Pix.Hash(seed, k, 91) * n); }
        public static Pix Make(int kind, int seed)
        {
            Pix p; switch (kind)
            {
                case 400: return Art.Pine(112 + R(seed, 1, 28), 2, seed, false, null);
                case 401: return Birch(58 + R(seed, 1, 40), seed);
                case 402: return Rock(16 + R(seed, 1, 26), 9 + R(seed, 2, 16), seed);
                case 403: p = new Pix(38, 14); for (int x = 1; x < 34; x++) for (int y = 5; y < 13; y++) p.Set(x, y, (y + (Pix.Hash(x / 4, y, seed) < 0.3 ? 1 : 0)) % 4 == 0 ? Pal.WoodDD : y < 8 ? Pal.Wood : Pal.WoodD); p.Rect(33, 5, 4, 8, 0xC99A66); p.Rect(34, 7, 2, 4, 0x9A6A45); p.Rect(9, 2, 3, 4, Pal.WoodD); p.SnowCap(seed, 2); return p.Outline(90);
                case 404: p = new Pix(16, 12); p.Rect(3, 4, 10, 7, Pal.WoodD); p.Rect(3, 4, 3, 7, Pal.Wood); p.Rect(1, 9, 14, 2, Pal.WoodDD); p.Rect(3, 3, 10, 2, 0xC99A66); p.Rect(6, 3, 4, 1, 0x9A6A45); if (seed % 2 == 0) { p.Rect(7, 0, 1, 6, Pal.Wood); p.Rect(8, 0, 4, 3, 0xB8C2D8); } else p.SnowCap(seed, 1); return p.Outline(90); // 一半的树桩上插着斧头
                case 405: return Tent(seed);
                case 406: p = new Pix(38, 92); for (int y = 34; y < 91; y++) { int d = (y - 34) / 11; p.Rect(8 - d, y, 3, 1, Pal.Wood); p.Rect(27 + d, y, 3, 1, Pal.WoodD); int u = (y - 34) % 19; p.Set(9 - d + (int)(u * (20 + 2 * d) / 19.0), y, Pal.WoodDD); p.Set(9 - d + (int)(u * (20 + 2 * d) / 19.0) + 1, y, Pal.WoodDD); }
                    p.Rect(3, 32, 32, 3, Pal.WoodD); p.Rect(6, 12, 26, 20, Pal.Wood); for (int y = 15; y < 32; y += 4) p.Rect(6, y, 26, 1, Pal.WoodD); p.Rect(10, 17, 18, 9, 0xFFE2A0); p.Rect(18, 17, 1, 9, Pal.WoodDD); p.Rect(13, 20, 4, 6, 0x5A4256); p.Rect(13, 18, 4, 3, 0xF3CBA9); p.Rect(2, 24, 1, 8, Pal.WoodD); p.Rect(35, 24, 1, 8, Pal.WoodD); p.Rect(2, 24, 4, 1, Pal.WoodD); p.Rect(32, 24, 4, 1, Pal.WoodD);
                    for (int y = 0; y < 8; y++) p.Rect(19 - 3 - y * 2, 4 + y, 6 + y * 4, 1, Pal.RedD); p.SnowCap(seed, 2); return p.Outline(90);
                case 407: return new Pix(64, 30);
                case 408: p = new Pix(30, 26); for (int i = 0; i < 11; i++) { int x = 2 + R(seed, i, 25), h = 11 + R(seed, i + 20, 12); for (int k = 0; k < h; k++) p.Set(x + (k > h * 2 / 3 ? 1 : 0), 25 - k, 0xB99A62); p.Rect(x + 1, 25 - h - 1, 2, 4, 0x6B4532); p.Set(x + 1, 25 - h - 2, Pal.Snow1); } return p.Outline(70);
                case 409: return Icefall(seed);
                case 410: return new Pix(66, 24);
                default: p = new Pix(24, 26); p.Rect(10, 4, 3, 21, Pal.WoodD); p.Rect(10, 4, 1, 21, Pal.Wood); p.Rect(3, 6, 17, 5, 0xC99A66); p.Rect(20, 7, 1, 3, 0xC99A66); p.Rect(21, 8, 1, 1, 0xC99A66); p.Rect(5, 8, 11, 1, Pal.WoodDD); p.Rect(5, 13, 14, 5, Pal.Wood); p.Rect(4, 14, 1, 3, Pal.Wood); p.Rect(7, 15, 9, 1, Pal.WoodDD); p.SnowCap(seed, 1); return p.Outline(90);
            }
        }
        static Pix Birch(int h, int seed)
        {
            Pix p = new Pix(40, h + 6); int cx = 20, b = p.H - 1; double lean = (Pix.Hash(seed, 3, 5) - 0.5) * 6;
            for (int k = 0; k < 9; k++) // 先画枝条，树干压在上面
            {
                double t = 0.38 + k * 0.066; int y0 = b - (int)(h * t), x0 = cx + (int)(lean * t), dir = (k + seed) % 2 == 0 ? 1 : -1, len = (int)((1.12 - t) * 17) + 3;
                for (int i = 0; i < len; i++) { int x = x0 + dir * i, y = y0 - i * 3 / 4; p.Set(x, y, 0x7B6A72); if (i > 2 && i % 3 == 0) for (int j = 1; j < 5; j++) p.Set(x, y + j, 0x8E7C80); if (i > 1 && i % 4 != 0) p.Set(x, y - 1, Pal.Snow2); }
            }
            int w = h > 78 ? 4 : 3; for (int y = 0; y < h; y++) { double t = y / (double)h; int ww = t > 0.8 ? 1 : t > 0.5 ? w - 1 : w, x = cx + (int)(lean * t) - ww / 2; for (int i = 0; i < ww; i++) p.Set(x + i, b - y, i == ww - 1 && ww > 1 ? 0xBFC6D6 : 0xEEF0F4); if (t < 0.8 && Pix.Hash(y / 2, 1, seed) < 0.3) p.Rect(x + (Pix.Hash(y / 2, 2, seed) < 0.5 ? 0 : 1), b - y, Math.Max(1, ww - 1), 1, 0x4A4458); }
            return p.Outline(80);
        }
        static Pix Rock(int w, int h, int seed)
        {
            Pix p = new Pix(w + 2, h + 2); for (int x = 0; x < w; x++) { double u = (x + 0.5) / w * 2 - 1; int hh = Math.Max(2, (int)(h * Math.Pow(1 - Math.Pow(Math.Abs(u), 2.4), 0.6) - Pix.Hash(x / 4, 1, seed) * h * 0.25)); for (int y = 0; y < hh; y++) { double s = u * 0.55 - y / (double)h * 0.6 + (Pix.Hash(x / 3, y / 3, seed) - 0.5) * 0.5; p.Set(x + 1, h - y, s < -0.55 ? 0x9AA6C2 : s < 0 ? 0x7D89A8 : 0x5F6A8C); } }
            p.SnowCap(seed, 3); return p.Outline(90);
        }
        static Pix Tent(int seed)
        {
            int[] cs = { Pal.Red, 0xEDB24F, Pal.Teal, Pal.Blue }; int c = cs[seed % 4], d = Pix.Mix(c, 0x201C40, 0.32); Pix p = new Pix(46, 28);
            for (int y = 0; y < 22; y++) { int hw = 1 + y * 15 / 21; p.Rect(18 - hw, 5 + y, hw, 1, c); p.Rect(18, 5 + y, hw + 8 * y / 21, 1, d); } for (int y = 8; y < 22; y++) { int hw = (y - 7) * 5 / 14; p.Rect(16 - hw, 5 + y, 2 * hw + 1, 1, y > 14 ? 0xFFE2A0 : 0xF2C46D); }
            p.Line(18, 4, 2, 26, 0xD8E0EE, 200); p.SnowCap(seed, 1); p.Rect(17, 2, 2, 4, Pal.WoodD); return p.Outline(90);
        }
        static Pix Icefall(int seed)
        {
            int w = 58, h = 66 + R(seed, 3, 22); Pix p = new Pix(w, h); for (int x = 0; x < w; x++) { double u = x / (double)(w - 1) * 2 - 1; int hh = (int)(h * (1 - Math.Pow(Math.Abs(u), 3.2) * 0.75) - Pix.Hash(x / 5, 2, seed) * 9); bool ice = Math.Abs(u) < 0.42; for (int y = 0; y < hh; y++) { int c; double n = Pix.Hash(x / 4, y / 4, seed); if (ice) { double m = Pix.Hash(x / 2, 7, seed); c = m < 0.22 ? 0xF4FBFF : m < 0.55 ? 0xC4E6F8 : m < 0.85 ? 0x96CBEA : 0x74B2DC; if (y < 5) c = 0xE6F6FF; } else c = n + u * 0.3 < 0.35 ? 0x8794B4 : n < 0.75 ? 0x6C7897 : 0x566182; p.Set(x, h - 1 - y, c); } }
            for (int i = 0; i < 7; i++) { int x = 17 + i * 4, l = 5 + R(seed, i + 40, 10), y0 = h / 3 + R(seed, i + 60, h / 4); for (int k = 0; k < l; k++) p.Rect(x, y0 + k, k < l / 2 ? 2 : 1, 1, 0xF4FBFF); }
            p.SnowCap(seed, 3); return p.Outline(90);
        }

        // ---------- 远景 ----------
        public const int Over = 72; // 远景左右各伸出的渐隐宽度，让相邻两段自然搭接
        public static Pix Back(int scene, int width, int maxH, int seed)
        {
            if (scene == 16 || scene == 17 || maxH < 24) return null; int w = width + 2 * Over; Pix p = new Pix(w, maxH);
            switch (scene)
            {
                case 0: Hills(p, 0.13, 0.05, seed, 0x93A9CC, 0xDCE8F6, 120); break;
                case 1: Hills(p, 0.12, 0.05, seed, 0x93A9CC, 0xDCE8F6, 120); Skyline(p, 0.10, 0.24, seed + 1, 0); break;
                case 2: Skyline(p, 0.16, 0.36, seed, 0); break; case 3: Hills(p, 0.14, 0.05, seed, 0x93A9CC, 0xDCE8F6, 140); Skyline(p, 0.10, 0.28, seed + 1, 0); Trees(p, 0.06, 0.13, seed + 2, 0x6C8FAA, 12, 0.35); break;
                case 4: Skyline(p, 0.10, 0.26, seed, 1); break; case 5: Skyline(p, 0.30, 0.72, seed + 3, 0); Skyline(p, 0.18, 0.46, seed, 0); break;
                case 6: Hills(p, 0.20, 0.07, seed, 0x8FA3C6, 0xD5E2F2, 130); Trees(p, 0.07, 0.16, seed + 2, 0x6C8FAA, 13, 0.4); break;
                case 13: case 15: Hills(p, 0.24, 0.10, seed, 0x7F97BF, 0xC9D9EE, 130); Trees(p, 0.10, 0.24, seed + 1, 0x54808F, 10, 0.35); break;
                case 14: Hills(p, 0.09, 0.06, seed, 0x9DB4D6, 0xD5E2F2, 90); break;
                case 18: Peaks(p, 0.95, 4, seed, 0.42); break;
                case 19: Hills(p, 0.12, 0.05, seed, 0x8FA3B8, 0xD5E2EC, 120); break;
                case 20: Hills(p, 0.30, 0.12, seed, 0xC9A878, 0xF3E6CC, 150); Hills(p, 0.18, 0.08, seed + 4, 0xBE9562, 0xF0DDB8, 100); break;
                case 7: Hills(p, 0.30, 0.10, seed, 0x7F97BF, 0xC9D9EE, 130); Trees(p, 0.34, 0.50, seed + 1, 0x5F83A0, 9, 0.24); Trees(p, 0.12, 0.40, seed + 2, 0x3C6B77, 11, 0.4); break;
                case 8: Hills(p, 0.26, 0.09, seed, 0x8FA3C6, 0xD5E2F2, 110); Trunks(p, 0.62, seed + 1, 0xA9B6D0, 9); Trunks(p, 0.50, seed + 2, 0xCBD3E4, 14); break;
                case 9: Peaks(p, 0.98, 3, seed, 0.38); Peaks(p, 0.66, 4, seed + 5, 0); Trees(p, 0.06, 0.17, seed + 2, 0x3C6B77, 9, 0.6); break;
                case 10: Peaks(p, 0.42, 3, seed, 0.45); Trees(p, 0.07, 0.17, seed + 1, 0x54808F, 8, 0.4); break;
                case 11: Hills(p, 0.20, 0.07, seed, 0xA3B8D8, 0xE6EFFA, 190); Hills(p, 0.10, 0.05, seed + 3, 0xBCCDE6, 0xF1F6FD, 90); break;
                case 12: Peaks(p, 0.55, 4, seed, 0.25); Hills(p, 0.16, 0.07, seed + 2, 0x6D7C9E, 0xCFDDEF, 70); Trees(p, 0.10, 0.18, seed + 3, 0x4A7383, 16, 0.5); break;
            }
            return p;
        }
        /// 两端平滑降到 0
        static double Env(int x, int w) { double e = Math.Min(x, w - 1 - x) / (double)(Over * 2); if (e >= 1) return 1; if (e <= 0) return 0; return e * e * (3 - 2 * e); }
        static double Wave(double x, int seed, double len) { double s = 0; for (int k = 0; k < 3; k++) s += Math.Sin(x / len * (1 + k * 0.83) * 6.283 + Pix.Hash(seed, k, 11) * 6.283) / (k + 1); return s / 1.83; }
        static void Hills(Pix p, double h, double amp, int seed, int lo, int snow, double len)
        {
            for (int x = 0; x < p.W; x++) { int hh = (int)((h + amp * Wave(x, seed, len * 2)) * p.H * Env(x, p.W)); for (int y = 0; y < hh; y++) { int d = hh - y; p.Set(x, p.H - 1 - y, d < 3 ? snow : Pix.Mix(snow, lo, Math.Min(1, d / (hh * 0.75 + 1) + (Pix.Hash(x / 3, y / 2, seed) - 0.5) * 0.22))); } }
        }
        static void Peaks(Pix p, double h, int n, int seed, double haze)
        {
            double[] cx = new double[n], ph = new double[n], sl = new double[n]; for (int i = 0; i < n; i++) { cx[i] = Over + (i + 0.5 + (Pix.Hash(i, 1, seed) - 0.5) * 0.7) * (p.W - 2 * Over) / n; ph[i] = h * p.H * (0.62 + 0.36 * Pix.Hash(i, 2, seed)); sl[i] = 0.72 + 0.4 * Pix.Hash(i, 3, seed); }
            for (int x = 0; x < p.W; x++)
            {
                int bi = 0; double bh = -1; for (int i = 0; i < n; i++) { double q = ph[i] - Math.Abs(x - cx[i]) * sl[i]; if (q > bh) { bh = q; bi = i; } } if (bh < 0) bh = 0;
                bh = Math.Max(bh, h * p.H * (0.2 + 0.05 * Wave(x, seed, 150))); bh -= Pix.Hash(x / 3, 4, seed) * 5 + Pix.Hash(x / 9, 5, seed) * 6; int hh = (int)(bh * Env(x, p.W));
                for (int y = 0; y < hh; y++)
                {
                    double down = ph[bi] - y, ridge = cx[bi] + Math.Sin(down * 0.09 + bi) * 5 + (Pix.Hash((int)down / 5, bi, seed) - 0.5) * 9; bool lit = x < ridge; double snowline = ph[bi] * (0.44 + 0.2 * Pix.Hash(x / 5, 6, seed)); // 雪线犬牙交错
                    bool gully = Pix.Hash((x + (lit ? y : -y) / 2 + (int)(Pix.Hash(y / 4, 8, seed) * 4)) / 6, y / 8, seed + 3) < 0.2; bool snow = y > snowline ? !gully || down < 14 : gully && y > snowline * 0.35;
                    int c = snow ? (lit ? 0xEDF4FC : 0xB4C8E4) : lit ? 0x93A3C4 : 0x7585AA; c = Pix.Mix(c, 0x8FA6CC, haze + 0.3 * (1 - y / (h * p.H))); p.Set(x, p.H - 1 - y, c);
                }
            }
        }
        /// 远处的楼群剪影，两头渐矮；kind 1 是厂房和烟囱
        static void Skyline(Pix p, double lo, double hi, int seed, int kind)
        {
            int x = 0; for (int k = 0; x < p.W; k++)
            {
                int w = 12 + (int)(Pix.Hash(k, 1, seed) * 20); double t = Pix.Hash(k, 2, seed); int h = (int)((lo + (hi - lo) * t * t) * p.H * Env(x + w / 2, p.W)); int c = Pix.Mix(0x8397BD, 0x9BAFD0, Pix.Hash(k, 3, seed)); if (h > 5)
                {
                    if (kind == 1 && t > 0.6) { for (int y = 0; y < h * 5 / 4; y++) p.Rect(x + w / 2, p.H - 1 - y, 4, 1, y / 7 % 3 == 2 ? 0xB9A3B4 : c); h = h / 2; }
                    p.Rect(x, p.H - h, w, h, c); p.Rect(x, p.H - h, w, 1, 0xDCE8F6); p.Rect(x + w - 2, p.H - h + 1, 2, h - 1, Pix.Mix(c, 0x6A7CA6, 0.5)); if (kind == 0 && t > 0.75) p.Rect(x + w / 2, p.H - h - 6, 1, 6, c);
                    for (int y = p.H - h + 4; y < p.H - 3; y += 5) for (int i = 3; i < w - 4; i += 4) if (Pix.Hash(x + i, y, seed) < 0.4) p.Rect(x + i, y, 2, 2, 0xD9DCE2);
                }
                x += w + (int)(Pix.Hash(k, 4, seed) * 7);
            }
        }
        /// 成片的远处针叶林剪影，树尖带雪
        static void Trees(Pix p, double lo, double hi, int seed, int col, int step, double snow)
        {
            for (int k = 0; k * step < p.W; k++)
            {
                int x0 = k * step + (int)(Pix.Hash(k, 1, seed) * step), h = (int)((lo + (hi - lo) * Pix.Hash(k, 2, seed)) * p.H * Env(x0, p.W)); if (h < 6) continue; int half = Math.Max(3, (int)(h * 0.2)), tier = Math.Max(5, h / 6); int c = Pix.Mix(col, 0x22385A, Pix.Hash(k, 3, seed) * 0.22);
                for (int y = 0; y < h; y++) { double f = y / (double)h, saw = 0.62 + 0.38 * (y % tier) / tier; int q = (int)(half * f * saw + 0.6); for (int x = -q; x <= q; x++) p.Set(x0 + x, p.H - h + y, x < 0 && y % tier < 2 && Pix.Hash(x0 + x, y, seed) < snow + 0.35 || y < 3 ? Pix.Mix(c, 0xF0F6FE, 0.72) : x > q / 2 ? Pix.Mix(c, 0x1C2C4C, 0.2) : c); }
            }
        }
        static void Trunks(Pix p, double h, int seed, int col, int step)
        {
            for (int k = 0; k * step < p.W; k++)
            {
                int x = k * step + (int)(Pix.Hash(k, 1, seed) * step), hh = (int)(h * p.H * (0.7 + 0.5 * Pix.Hash(k, 2, seed)) * Env(x, p.W)); if (hh < 8) continue; int tw = hh > p.H * 0.4 ? 2 : 1;
                for (int i = 0; i < 6; i++) { int y0 = (int)(hh * (0.45 + i * 0.085)), d = (i + k) % 2 == 0 ? 1 : -1; for (int q = 0; q < 9 - i; q++) { p.Set(x + d * q, p.H - 1 - y0 - q, Pix.Mix(col, 0x6D7694, 0.35)); if (q % 2 == 0) p.Set(x + d * q, p.H - 2 - y0 - q, 0xE8F0FA); } }
                for (int y = 0; y < hh; y++) for (int i = 0; i < tw; i++) p.Set(x + i, p.H - 1 - y, Pix.Hash(y / 2, k, seed) < 0.16 ? Pix.Mix(col, 0x4A4E6C, 0.6) : col);
            }
        }

        // ---------- 会动的部分 ----------
        public static void Draw(Pix c, Prop p, int y, double t)
        {
            int x = p.X, g = p.Y, s = p.Seed; if (p.Kind != 407 && p.Kind != 410) c.Draw(p.S, x, y);
            switch (p.Kind)
            {
                case 405: c.Glow(x + 16, g - 6, 18, 0xFFD58A, 0.55 + 0.06 * Math.Sin(t * 3 + s)); break;
                case 406: c.Glow(x + 19, y + 22, 16, 0xFFE0A0, 0.6); break;
                case 407: // 冰钓：人坐在箱子上，手握鱼竿，线垂进冰洞
                    {
                        c.Rect(x + 40, g - 1, 12, 3, 0x2C5F8C); c.Rect(x + 41, g, 10, 1, 0x4C93C4); c.Rect(x + 39, g - 2, 14, 1, Pal.Snow1); c.Rect(x + 12, g - 8, 11, 7, Pal.Wood); c.Rect(x + 12, g - 8, 11, 1, 0xC99A66);
                        int coat = Pal.Coat[s % 7], cd = Pal.CoatD[s % 7], sk = Art.Skins[s / 7 % 5]; c.Rect(x + 14, g - 17, 7, 9, coat); c.Rect(x + 14, g - 17, 1, 9, cd); c.Rect(x + 14, g - 24, 7, 7, sk); c.Rect(x + 13, g - 25, 9, 3, cd); c.Rect(x + 12, g - 23, 2, 5, cd); c.Set(x + 18, g - 21, Pal.Ink); c.Set(x + 20, g - 21, Pal.Ink); c.Rect(x + 15, g - 9, 10, 3, 0x474D66); c.Rect(x + 23, g - 6, 3, 5, 0x474D66); c.Rect(x + 23, g - 2, 5, 2, 0x3A2A34);
                        double bite = (t * 0.13 + s * 0.017) % 1; int lift = bite > 0.86 ? (int)(Math.Sin((bite - 0.86) / 0.14 * Math.PI) * 7) : 0; int tx = x + 46, ty = g - 19 - lift; c.Line(x + 24, g - 12, tx, ty, Pal.WoodD, 255); c.Line(tx, ty, tx, g - 1, 0xE8ECF6, 170); c.Line(x + 18, g - 15, x + 24, g - 13, cd, 255); c.Line(x + 18, g - 14, x + 24, g - 12, cd, 255); c.Rect(x + 24, g - 13, 2, 2, sk);
                        if (lift > 3) { c.Rect(tx - 2, g - 3 - lift, 5, 3, 0x8FC3E6); c.Rect(tx - 4, g - 4 - lift, 2, 4, 0x6FA5CF); } c.Rect(x + 3, g - 7, 6, 6, 0x6C7896); c.Rect(x + 3, g - 7, 6, 1, 0xA8B4CE); c.Rect(x + 5, g - 9, 2, 3, 0x8FC3E6); break;
                    }
                case 408: break;
                case 409: for (int i = 0; i < 4; i++) { double q = (t * 0.7 + i * 0.25) % 1; int k = (int)(t * 0.7 + i * 0.25); c.Rect(x + 18 + (int)(Pix.Hash(k, i, s) * 22), y + 12 + (int)(q * (p.S.H - 16)), 1, 3, 0xFFFFFF); } break;
                case 410: // 温泉：石头围边，猴子泡澡，水汽上升
                    {
                        for (int i = 5; i < 61; i++) { c.Rect(x + i, g - 5, 1, 6, 0x4FB2BE); c.Set(x + i, g - 5, (i + (int)(t * 4)) % 9 < 3 ? 0xE2FBFA : 0x8EDAD8); }
                        int n = 1 + s % 3; for (int m = 0; m < n; m++) { int mx = x + 14 + m * 16 + s % 5, my = g - 11 + (Math.Sin(t * 1.1 + m * 2) > 0.6 ? 1 : 0); c.Rect(mx, my, 9, 7, 0x9A8270); c.Rect(mx + 2, my + 2, 6, 4, 0xE88F86); c.Set(mx + 3, my + 3, Pal.Ink); c.Set(mx + 6, my + 3, Pal.Ink); c.Rect(mx - 1, my + 2, 1, 2, 0x7D6858); c.Rect(mx + 9, my + 2, 1, 2, 0x7D6858); c.Rect(mx + 1, my - 1, 7, 1, m % 2 == 0 ? Pal.Snow1 : 0x9A8270); }
                        for (int i = 5; i < 61; i++) c.Blend(x + i, g - 4, 0x8EDAD8, 150);
                        for (int i = 0; i < 9; i++) { int rw = 5 + (int)(Pix.Hash(i, 1, s) * 5), rx = x + i * 7, rh = i == 0 || i == 8 ? 8 : 3; c.Rect(rx, g - rh + 1, rw, rh, i % 2 == 0 ? 0x7D89A8 : 0x67738F); c.Rect(rx, g - rh, rw, 1, Pal.Snow1); }
                        for (int i = 0; i < 9; i++) { double q = (t * 0.22 + i / 9.0) % 1; int r = 3 + (int)(q * 5), sx = x + 8 + (int)(Pix.Hash(i, 3, s) * 46 + Math.Sin(t * 0.9 + i) * 3), sy = g - 9 - (int)(q * 34); c.RectA(sx - r / 2, sy, r, r - 1, 0xF4FAFF, (int)(150 * (1 - q))); } break;
                    }
            }
        }
    }
}
