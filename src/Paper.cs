// 覆盖壁纸用的像素天空：不用原来的壁纸时，把这张图垫在场景后面
using System;

namespace PixelXmas
{
    public static class Paper
    {
        public static readonly string[] Names = { "保留原壁纸", "随时间变化的天空", "冬夜星空", "雪天浅灰", "暮色晚霞" };
        // 一天里的天色：时刻、天顶、中间、地平线、星光强度
        static readonly double[] At = { 0, 5, 6.5, 8, 12, 15.5, 17.2, 18.4, 20, 24 };
        static readonly int[][] Tone = { new int[] { 0x0F1736, 0x1C2A58, 0x3A4F85 }, new int[] { 0x141E44, 0x2A3A70, 0x5A6CA0 }, new int[] { 0x4A5C94, 0xA58DB0, 0xF2C2A0 }, new int[] { 0x6FA0D0, 0xA4C8E6, 0xE6EEF2 }, new int[] { 0x5F9AD2, 0x97C3E8, 0xDCECF6 }, new int[] { 0x6A98C8, 0xA8C4DE, 0xF0E4D0 }, new int[] { 0x4C5C98, 0xB4809C, 0xF6B488 }, new int[] { 0x28356C, 0x5C5790, 0xC08A9C }, new int[] { 0x121B40, 0x223262, 0x46598E }, new int[] { 0x0F1736, 0x1C2A58, 0x3A4F85 } };
        static readonly double[] Star = { 1, 0.9, 0.15, 0, 0, 0, 0.1, 0.5, 1, 1 };
        /// 天色每 15 分钟变一次；固定的几种不变
        public static int Phase(int mode, double hour) { return mode == 1 ? (int)(hour * 4) : -1; }
        /// w×h 的低分辨率天空。horizon 以下是地面被任务栏挡住的部分
        public static Pix Make(int mode, double hour, int w, int h, int horizon)
        {
            int[] c; double star = 0; bool sun = false; double hh = hour;
            switch (mode)
            {
                case 2: c = Tone[0]; star = 1; hh = 22; break; case 3: c = new int[] { 0x9FB4CC, 0xC0CFDF, 0xE2E8EE }; hh = 12; break; case 4: c = new int[] { 0x3A3F7C, 0xA06C98, 0xF4AE86 }; star = 0.25; hh = 17.5; break;
                default: int i = 0; while (i < At.Length - 2 && hour >= At[i + 1]) i++; double u = Math.Max(0, Math.Min(1, (hour - At[i]) / (At[i + 1] - At[i]))); c = new int[3]; for (int k = 0; k < 3; k++) c[k] = Pix.Mix(Tone[i][k], Tone[i + 1][k], u); star = Star[i] + (Star[i + 1] - Star[i]) * u; sun = hour > 7 && hour < 17.6; break;
            }
            Pix p = new Pix(w, h); const int band = 5;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    if (y >= horizon) { p.Set(x, y, Pix.Hash(x / 2, y / 2, 3) < 0.3 ? 0x5C627C : 0x6C738E); continue; }
                    int q = y / band; if (y % band == band - 1 && (x + q) % 2 == 0 || y % band == band - 2 && (x + q * 3) % 4 == 0) q++; // 色带之间用网点过渡
                    double t = q * band / (double)horizon; p.Set(x, y, t < 0.55 ? Pix.Mix(c[0], c[1], t / 0.55) : Pix.Mix(c[1], c[2], (t - 0.55) / 0.45));
                }
            if (star > 0.05) for (int i = 0; i < w * horizon / 900; i++)
                {
                    int x = (int)(Pix.Hash(i, 1, 77) * w), y = (int)(Math.Pow(Pix.Hash(i, 2, 77), 1.4) * horizon * 0.8); double b = star * (0.35 + 0.65 * Pix.Hash(i, 3, 77)) * (1 - y / (double)horizon); int col = i % 7 == 0 ? 0xFFE9C0 : 0xE6EEFF; p.Blend(x, y, col, (int)(255 * b));
                    if (i % 23 == 0 && b > 0.4) { p.Blend(x - 1, y, col, (int)(110 * b)); p.Blend(x + 1, y, col, (int)(110 * b)); p.Blend(x, y - 1, col, (int)(110 * b)); p.Blend(x, y + 1, col, (int)(110 * b)); }
                }
            if (star > 0.4) { int mx = w * 4 / 5, my = horizon / 5; p.Glow(mx, my, 34, 0xDCE6FF, 0.5); p.Ball(mx, my, 10, 0xFFFBEA, 0xF6EDCB, 0xDCCFA8); p.Rect(mx - 5, my - 3, 3, 3, 0xE3D8B4); p.Rect(mx + 2, my + 3, 4, 2, 0xE3D8B4); p.Rect(mx + 3, my - 5, 2, 2, 0xE3D8B4); }
            else if (sun) { double u = (hour - 7) / 10.6; int sx = (int)(w * (0.1 + 0.8 * u)), sy = (int)(horizon * (0.62 - 0.44 * Math.Sin(u * Math.PI))); p.Glow(sx, sy, 40, 0xFFF3CC, 0.7); p.Ball(sx, sy, 9, 0xFFFDF0, 0xFFF1C2, 0xFFE3A0); }
            int cloud = hh > 7 && hh < 16.5 ? 0xFFFFFF : hh >= 16.5 && hh < 19 || hh >= 5.5 && hh <= 7 ? 0xF7CFC0 : 0x6C7DB0; int n = mode == 3 ? 12 : 6; // 扁平的方块云
            for (int i = 0; i < n; i++)
            {
                int cw = 46 + (int)(Pix.Hash(i, 5, 31) * 70), x0 = (int)((i + 0.1 + Pix.Hash(i, 6, 31) * 0.7) * w / n) - cw / 3, y0 = (int)(horizon * (0.13 + 0.42 * Pix.Hash(i, 7, 31))); int a = hh > 19 || hh < 5.5 ? 60 : mode == 3 ? 120 : 130;
                for (int x = 0; x < cw; x += 6) { double e = Math.Sin((x + 3) / (double)cw * Math.PI); int up = (int)(e * (6 + 9 * Pix.Hash(i, x / 12, 32))) / 3 * 3; p.RectA(x0 + x, y0 - up, 6, up + 5, cloud, a); if (up > 3) p.RectA(x0 + x, y0 - up, 6, 2, 0xFFFFFF, a / 3); }
            }
            return p;
        }
    }
}
