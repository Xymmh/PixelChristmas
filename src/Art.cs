// 程序化像素美术：每一件都由骰子决定样子
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public struct Lamp { public int X, Y; public Lamp(int x, int y) { X = x; Y = y; } }

    public class KidLook
    {
        public int Skin, Hair, Cut, Hat, Coat, Scarf, Pants; public double Bits;
        public static KidLook Roll()
        {
            double save = D.Bits; D.Bits = 0; KidLook k = new KidLook();
            k.Skin = D.Pick("kid.skin"); k.Hair = D.Pick("kid.hair"); k.Cut = D.Pick("kid.cut"); k.Hat = D.Pick("kid.hat");
            k.Coat = D.Pick("kid.coat"); k.Scarf = D.Pick("kid.scarf"); k.Pants = D.Pick("kid.pants");
            k.Bits = D.Bits; D.Bits = save; return k;
        }
        public string Describe()
        {
            return D.Get("kid.coat").Opts[Coat] + "外套·" + D.Get("kid.hat").Opts[Hat] + "·" + D.Get("kid.hair").Opts[Hair] + D.Get("kid.cut").Opts[Cut];
        }
    }

    public enum Pose { Stand, Walk, Cheer, Push, Throw, Sit, Wave, Angel, Bow, Cry, Kneel }

    public static class Art
    {
        public static int[] Skins { get { return Skin; } } public static int[] Hairs { get { return Hair; } }
        static readonly int[] Skin = { 0xFBE3D2, 0xF3CBA9, 0xDFAA7C, 0xAF7850, 0x7C5039 };
        static readonly int[] SkinD = { 0xE9BFAC, 0xD9A583, 0xBE855A, 0x8C5B3C, 0x5F3B2B };
        static readonly int[] Hair = { 0x2C2A3A, 0x4E3429, 0x83523A, 0xE2B45C, 0xB35A3A, 0xD5D9E6 };
        static readonly int[] Scarf = { Pal.Cream, Pal.Gold, Pal.Red, Pal.Teal };
        static readonly int[] ScarfD = { Pal.CreamD, Pal.GoldD, Pal.RedD, Pal.TealD };
        static readonly int[] Pants = { 0x46618F, 0x6E4A3B, 0x474D66, 0x32594C };

        public const int KW = 30, KH = 32, KX = 15, KY = 30; // 小孩精灵尺寸与脚底锚点（面朝右）

        public static Pix Kid(KidLook k, Pose pose, double ph, bool blink, bool happy, int hx = -1, int hand = -1)
        {
            // hx、hand：手里拿着东西时，手在哪一格
            Pix p = new Pix(KW, KH); int coat = Pal.Coat[k.Coat], coatD = Pal.CoatD[k.Coat], skin = Skin[k.Skin], skinD = SkinD[k.Skin], hair = Hair[k.Hair], hairD = Pix.Mix(hair, 0x1A1830, 0.35);
            int pants = Pants[k.Pants], pantsD = Pix.Mix(pants, 0x1A1830, 0.3), boot = 0x4A3340, scarf = k.Scarf < 4 ? Scarf[k.Scarf] : coatD, scarfD = k.Scarf < 4 ? ScarfD[k.Scarf] : coatD;
            int mitt = k.Scarf < 4 ? scarf : Pal.Cream;
            double sw = Math.Sin(ph); int bob = pose == Pose.Walk && Math.Abs(sw) > 0.7 ? 1 : 0; int sit = pose == Pose.Sit || pose == Pose.Kneel ? 3 : 0;
            int by = KY - 11 + sit + (pose == Pose.Walk ? 1 - bob : 1) - 1; // 身体顶
            // 腿
            if (pose == Pose.Sit) { p.Rect(14, KY - 4, 7, 3, pants); p.Rect(19, KY - 4, 3, 3, boot); }
            else if (pose == Pose.Kneel) { p.Rect(12, KY - 4, 6, 4, pants); p.Rect(12, KY - 1, 6, 1, pantsD); p.Rect(9, KY - 2, 3, 2, boot); }
            else
            {
                int s = pose == Pose.Walk ? (int)Math.Round(sw * 2.4) : pose == Pose.Angel ? (int)(1 + Math.Abs(sw) * 1.6) : 0;
                int lift = pose == Pose.Walk ? 1 : 0;
                Leg(p, 15 - s - 1 + (s == 0 ? 2 : 1), by + 6, KY - (s < 0 ? lift : 0), pantsD, Pix.Mix(boot, 0, 0.25));
                Leg(p, 12 + s + (s == 0 ? 0 : 1), by + 6, KY - (s > 0 ? lift : 0), pants, boot);
            }
            // 后臂
            if (pose == Pose.Cheer || pose == Pose.Angel) { int up = pose == Pose.Angel ? (int)(Math.Abs(sw) * 5) : (sw > 0 ? 1 : 0); ArmUp(p, 18, by, up, coatD, mitt, 1, pose == Pose.Angel); }
            else if (pose == Pose.Push) Arm(p, 17, by + 2 + (sw > 0 ? 0 : 1), coatD, mitt, true);
            // 身体
            p.Rect(12, by, 6, 7, coat); p.Rect(12, by + 6, 6, 1, coatD); p.Rect(12, by, 1, 7, coatD); p.Set(15, by + 2, Pal.Cream); p.Set(15, by + 4, Pal.Cream);
            // 头：8x8
            bool bow = pose == Pose.Bow || pose == Pose.Cry || pose == Pose.Kneel; Pix body = p; if (bow) { p = new Pix(KW, KH); blink = true; } int hy = by - 8; p.Rect(11, hy, 8, 8, skin); p.Rect(11, hy + 7, 8, 1, skinD);
            // 头发
            p.Rect(11, hy, 8, 2, hair); p.Rect(11, hy, 2, 6, hair); p.Set(13, hy + 2, hair); p.Set(18, hy + 2, hair); p.Rect(11, hy + 5, 1, 1, hairD); p.Set(16, hy + 2, hairD);
            if (k.Cut == 1) { p.Rect(10, hy + 1, 2, 10, hair); p.Rect(10, hy + 9, 2, 2, hairD); }
            if (k.Cut == 2) { p.Rect(9, hy + 4, 2, 6, hair); p.Rect(9, hy + 4, 2, 1, Pal.Gold); p.Set(9, hy + 9, hairD); p.Rect(19, hy + 5, 1, 4, hairD); p.Set(19, hy + 5, Pal.Gold); }
            // 脸
            int eye = Pal.Ink;
            if (blink) { p.Set(14, hy + 4, skinD); p.Set(17, hy + 4, skinD); }
            else { p.Rect(14, hy + 3, 1, 2, eye); p.Rect(17, hy + 3, 1, 2, eye); int wht = Pix.Mix(skin, 0xFFFFFF, 0.75); p.Rect(13, hy + 3, 1, 2, wht); p.Rect(16, hy + 3, 1, 2, wht); }
            p.Set(13, hy + 5, Pix.Mix(skin, 0xF0787E, 0.6)); p.Set(18, hy + 5, Pix.Mix(skin, 0xF0787E, 0.6));
            if (happy) { p.Rect(15, hy + 6, 2, 1, 0xB4504F); } else p.Set(16, hy + 6, skinD);
            DrawHat(p, k, hy); if (bow) { body.Draw(p, 1, pose == Pose.Cry && sw > 0.6 ? 2 : 1); p = body; }
            // 围巾
            if (k.Scarf < 4) { p.Rect(11, by, 8, 2, scarf); p.Rect(11, by + 1, 8, 1, scarfD); int tail = pose == Pose.Walk ? (sw > 0 ? 0 : 1) : 0; if (pose == Pose.Walk) { p.Rect(8, by + tail, 3, 2, scarf); p.Set(8, by + tail + 1, scarfD); } else { p.Rect(12, by + 2, 2, 3, scarf); p.Rect(12, by + 4, 2, 1, scarfD); } }
            // 前臂
            if (hx >= 0) { p.Line(hx < 13 ? 12 : 14, by + 2, hx, hand, coatD); p.Line(hx < 13 ? 12 : 14, by + 3, hx, hand + 1, coatD); p.Rect(hx, hand, 2, 2, mitt); }
            else switch (pose)
            {
                case Pose.Cry: p.Rect(14, by + 1, 2, 3, coatD); p.Rect(15, by, 3, 2, coatD); p.Rect(16, by - 3 + (sw > 0.6 ? 1 : 0), 3, 3, mitt); break;
                case Pose.Kneel: Arm(p, 14, by + 2, coatD, mitt, true); break;
                case Pose.Walk: int a = (int)Math.Round(sw * 2); p.Rect(13 + a / 2, by + 2, 2, 3, coatD); p.Rect(13 + a, by + 5, 2, 1, coatD); p.Rect(13 + a, by + 6, 2, 1, mitt); break;
                case Pose.Cheer: ArmUp(p, 10, by, sw > 0 ? 0 : 1, coatD, mitt, -1, false); break;
                case Pose.Angel: ArmUp(p, 10, by, (int)(Math.Abs(sw) * 5), coatD, mitt, -1, true); break;
                case Pose.Push: Arm(p, 15, by + 2 + (sw > 0 ? 1 : 0), coatD, mitt, true); break;
                case Pose.Throw: if (ph < 0.5) { p.Rect(9, by - 1, 2, 4, coatD); p.Rect(10, by + 2, 3, 2, coatD); p.Rect(8, by - 4, 3, 3, Pal.Snow1); } else Arm(p, 15, by + 1, coatD, mitt, true); break;
                case Pose.Wave: int wv = sw > 0 ? 0 : 1; p.Rect(18, by, 2, 3, coatD); p.Rect(19 + wv, by - 4, 2, 4, coatD); p.Rect(19 + wv, by - 6, 2, 2, mitt); break;
                case Pose.Sit: Arm(p, 14, by + 3, coatD, mitt, true); break;
                default: p.Rect(13, by + 2, 2, 4, coatD); p.Rect(13, by + 6, 2, 1, mitt); break;
            }
            return p.Outline();
        }
        static void Leg(Pix p, int x, int y, int bottom, int c, int boot) { p.Rect(x, y, 3, Math.Max(1, bottom - y - 2), c); p.Rect(x, bottom - 2, 3, 2, boot); }
        static void Arm(Pix p, int x, int y, int c, int mitt, bool fwd) { p.Rect(x, y, 5, 2, c); p.Rect(x + 5, y, 2, 2, mitt); }
        static void ArmUp(Pix p, int x, int by, int up, int c, int mitt, int side, bool angel)
        {
            if (angel) { int y = by + 3 - up; for (int i = 0; i < 5; i++) { int ax = side > 0 ? x + i : x + 1 - i; int ay = by + 1 + (y - by - 1) * i / 4; p.Rect(ax, ay, 1, 2, i > 3 ? mitt : c); } return; }
            int ox = side > 0 ? x : x; p.Rect(ox, by - 1, 2, 3, c); p.Rect(ox + side, by - 5 - up, 2, 5, c); p.Rect(ox + side, by - 7 - up, 2, 2, mitt);
        }
        static void DrawHat(Pix p, KidLook k, int hy)
        {
            int c = Pal.Coat[(k.Coat + 3) % 7], cd = Pal.CoatD[(k.Coat + 3) % 7];
            switch (k.Hat)
            {
                case 0: p.Rect(11, hy - 3, 8, 3, c); p.Rect(12, hy - 4, 6, 1, c); p.Rect(11, hy - 1, 8, 2, Pal.Cream); for (int i = 12; i < 19; i += 2) p.Set(i, hy, Pal.CreamD); p.Rect(14, hy - 6, 2, 2, Pal.Snow1); p.Rect(11, hy - 3, 1, 2, cd); break;
                case 1: p.Rect(11, hy - 3, 7, 3, Pal.Red); p.Rect(10, hy - 5, 6, 2, Pal.Red); p.Rect(9, hy - 6, 4, 1, Pal.Red); p.Rect(8, hy - 5, 2, 3, Pal.RedD); p.Rect(7, hy - 3, 3, 3, Pal.Snow1); p.Rect(10, hy - 1, 10, 2, Pal.Snow1); p.Rect(10, hy, 10, 1, Pal.Snow2); break;
                case 2: p.Rect(11, hy - 1, 7, 1, cd); p.Rect(10, hy, 1, 3, cd); p.Rect(10, hy + 2, 3, 4, c); p.Set(10, hy + 5, cd); break;
                case 3: p.Rect(11, hy - 2, 8, 3, 0xB98A62); p.Rect(10, hy - 1, 2, 7, 0xB98A62); p.Rect(11, hy - 4, 2, 2, 0xB98A62); p.Rect(17, hy - 4, 2, 2, 0xB98A62); p.Set(12, hy - 3, 0xF0C9A8); p.Set(17, hy - 3, 0xF0C9A8); p.Rect(11, hy, 8, 1, 0x96694A); break;
                case 5: p.Rect(11, hy - 1, 8, 1, Pal.Red); p.Rect(12, hy - 5, 1, 4, Pal.Wood); p.Rect(10, hy - 4, 2, 1, Pal.Wood); p.Set(10, hy - 5, Pal.Wood); p.Rect(17, hy - 5, 1, 4, Pal.Wood); p.Rect(18, hy - 4, 2, 1, Pal.Wood); p.Set(19, hy - 5, Pal.Wood); break;
                case 6: p.Rect(11, hy - 2, 8, 2, Pal.Gold); for (int i = 11; i < 19; i += 3) p.Rect(i, hy - 4, 2, 2, Pal.Gold); p.Set(13, hy - 1, Pal.Red); p.Set(16, hy - 1, Pal.Teal); p.Rect(11, hy - 1, 1, 1, Pal.GoldD); break;
                default: break;
            }
        }

        // ---------- 树 ----------
        static readonly int[][] PineTone = {
            new int[]{0x58A56C,0x3F8A5A,0x2D6B4B,0x20503F}, new int[]{0x6CA8A6,0x4B878F,0x356874,0x274D5C},
            new int[]{0x4A8558,0x346A49,0x25503C,0x1B3D33}, new int[]{0xEAF3FC,0xCFE0F2,0xAEC7E3,0x8CA9CD}, new int[]{0xFBC6D3,0xF09DB3,0xD6789A,0xAF587F} };

        public static Pix Pine(double h, int tone, int seed, bool xmas, List<Lamp> lamps)
        {
            int H = (int)h, half = (int)(H * 0.31), W = half * 2 + 6, cx = W / 2; Pix p = new Pix(W, H + 14); int bottom = p.H - 1; int[] t = PineTone[tone];
            int trunk = Math.Max(5, H / 9); int tw = H > 48 ? 6 : 4;
            for (int y = 0; y < trunk; y++) for (int x = -tw / 2; x < tw / 2; x++) p.Set(cx + x, bottom - y, x < 0 ? Pal.Wood : x == tw / 2 - 1 ? Pal.WoodDD : Pal.WoodD);
            int leaf = H - trunk, tiers = Math.Max(3, H / 15), topY = bottom - H + 1; double th = leaf / (double)tiers;
            for (int y = 0; y < leaf; y++)
            {
                int tier = Math.Min(tiers - 1, (int)(y / th)); double f = (y - tier * th) / th;
                double bw = half * Math.Pow((tier + 1.0) / tiers, 0.85), sw = tier == 0 ? 0.6 : bw * 0.42, hw = sw + (bw - sw) * f; int q = Math.Max(1, (int)(hw + 0.5));
                for (int x = -q; x < q; x++)
                {
                    double sh = 0.42 + 0.33 * x / q + 0.32 * f + (Pix.Hash((cx + x) / 2, y / 2, seed) - 0.5) * 0.62;
                    p.Set(cx + x, topY + y, t[sh < 0.24 ? 0 : sh < 0.56 ? 1 : sh < 0.86 ? 2 : 3]);
                }
            }
            if (tone != 3) p.SnowCap(seed, xmas ? 1 : 2);
            if (xmas)
            {
                // 斜绕的灯链与彩球
                for (int y = 7; y < leaf - 2; y++) for (int x = -half; x < half; x++)
                    {
                        if (!p.Has(cx + x, topY + y)) continue; double s = (y - 7) - x * 0.35; int m = ((int)Math.Floor(s) % 13 + 13) % 13;
                        if (m == 0) { p.Set(cx + x, topY + y, 0x1C4437); if (((x % 5) + 5) % 5 == 0) lamps.Add(new Lamp(cx + x, topY + y)); }
                    }
                int[] orn = { Pal.Red, Pal.Gold, Pal.Blue, Pal.Purple, Pal.Cream };
                for (int i = 0; i < H / 5; i++)
                {
                    int oy = 9 + (int)(Pix.Hash(i, 1, seed) * (leaf - 13)), ox = (int)((Pix.Hash(i, 2, seed) - 0.5) * 2 * half * oy / leaf); if (!p.Has(cx + ox - 1, topY + oy) || !p.Has(cx + ox + 2, topY + oy + 1)) continue;
                    int c = orn[(int)(Pix.Hash(i, 3, seed) * 5)]; p.Rect(cx + ox, topY + oy, 2, 2, c); p.Set(cx + ox, topY + oy, Pix.Mix(c, 0xFFFFFF, 0.5)); p.Set(cx + ox + 1, topY + oy + 1, Pix.Mix(c, 0x201838, 0.3));
                }
            }
            return p.Outline(90);
        }
        public static void TreeTop(Pix c, int x, int y, int kind, double t)
        {
            c.Glow(x, y, 11, kind == 1 ? 0xBFE4FF : kind == 2 ? 0xFF8F86 : 0xFFDF8E, 0.8 + 0.3 * Math.Sin(t * 2));
            int a = kind == 1 ? 0xE6F5FF : kind == 2 ? 0xE8545A : 0xFFD766, b = kind == 1 ? 0x9CCBF0 : kind == 2 ? 0xA9323F : 0xE8A03F;
            if (kind == 1) { for (int i = -4; i <= 4; i++) { c.Set(x + i, y, a); c.Set(x, y + i, a); if (Math.Abs(i) < 4) { c.Set(x + i, y + i, b); c.Set(x + i, y - i, b); } } c.Set(x, y, 0xFFFFFF); return; }
            c.Rect(x - 1, y - 5, 2, 3, a); c.Rect(x - 5, y - 2, 10, 2, a); c.Rect(x - 3, y, 6, 2, a); c.Rect(x - 4, y + 2, 3, 2, b); c.Rect(x + 1, y + 2, 3, 2, b); c.Rect(x - 1, y - 2, 2, 2, 0xFFF6D6);
        }
        public static Pix Bare(int seed)
        {
            Pix p = new Pix(44, 50); Branch(p, 22, 49, -Math.PI / 2, 15, 4, seed); p.SnowCap(seed, 1); return p.Outline(90);
        }
        static void Branch(Pix p, double x, double y, double a, double len, int w, int seed)
        {
            for (int i = 0; i < len; i++) { for (int k = 0; k < w; k++) p.Set((int)x - w / 2 + k, (int)y, k == 0 ? 0x8C7168 : k == w - 1 && w > 1 ? 0x57444A : 0x705A58); x += Math.Cos(a); y += Math.Sin(a); }
            if (len < 4) return; double s1 = 0.35 + Pix.Hash(seed, (int)len, 1) * 0.4, s2 = 0.35 + Pix.Hash(seed, (int)len, 2) * 0.4;
            Branch(p, x, y, a - s1, len * 0.68, Math.Max(1, w - 1), seed * 2 + 1); Branch(p, x, y, a + s2, len * 0.66, Math.Max(1, w - 1), seed * 2 + 2);
        }
        public static Pix Bush(int seed)
        {
            Pix p = new Pix(20, 13); for (int y = 0; y < 9; y++) for (int x = 1; x < 19; x++) { if ((y == 0 && (x < 6 || x > 14)) || (y < 3 && (x < 3 || x > 16))) continue; double n = Pix.Hash(x / 2, y / 2, seed); p.Set(x, y + 4, PineTone[0][n < 0.25 ? 0 : n < 0.6 ? 1 : 2]); if (Pix.Hash(x, y, seed + 5) < 0.07) p.Set(x, y + 4, Pal.Red); }
            p.SnowCap(seed, 2); return p.Outline(90);
        }
        // ---------- 建筑 ----------
        public static Pix House(int style, int seed, List<Lamp> lamps, out int doorX, out Lamp chimney)
        {
            int[][] wall = { new int[] { 0xB98654, 0x9C6C43, 0x7D5437 }, new int[] { 0x86583F, 0x6D4534, 0x55352B }, new int[] { 0xB65F54, 0x9A4B47, 0x7E3B3E }, new int[] { 0xC98548, 0xB06F3B, 0x8F5630 } };
            int[] c = wall[style]; int W = 62, wallH = 26, top = 33; Pix p = new Pix(W, top + wallH + 1); int b = p.H - 1;
            for (int y = 0; y < wallH; y++) for (int x = 8; x < W - 8; x++)
                {
                    int wy = b - y; double n = Pix.Hash(x / 3, wy, seed); int col = n < 0.2 ? c[0] : n < 0.85 ? Pix.Mix(c[0], c[1], 0.6) : c[1];
                    if (style == 2) { if (y % 4 == 3 || (x + (y / 4 % 2) * 4) % 8 == 0) col = c[2]; } else if (y % 5 == 4) col = c[2];
                    p.Set(x, wy, col);
                }
            for (int x = 8; x < W; x += W - 19) p.Rect(x, b - wallH + 1, 3, wallH, c[2]); // 角柱
            // 烟囱
            p.Rect(42, 4, 7, 22, 0x8B5A58); for (int y = 5; y < 26; y += 3) p.Rect(42, y, 7, 1, 0x6C444A); p.Rect(41, 3, 9, 2, 0xA3706A); chimney = new Lamp(45, 2);
            // 阶梯山墙
            for (int s = 0; s < 8; s++)
            {
                int yy = top + 1 - s * 4, x0 = 8 + s * 3, x1 = W - 8 - s * 3;
                for (int y = yy - 3; y <= yy; y++) for (int x = x0; x < x1; x++) p.Set(x, y, (y % 5 == 0) ? c[2] : Pix.Hash(x / 3, y, seed) < 0.3 ? c[0] : Pix.Mix(c[0], c[1], 0.6));
            }
            int roof = style == 3 ? 0x7A4A3A : style == 2 ? 0x4E4F6B : 0x5C3B36;
            for (int s = 0; s < 9; s++)
            {
                int yy = top + 2 - s * 4, xl = 3 + s * 3, xr = W - 3 - s * 3 - 5;
                p.Rect(xl, yy - 3, 5, 4, roof); p.Rect(xr, yy - 3, 5, 4, roof); p.Rect(xl, yy - 5, 5, 3, Pal.Snow1); p.Rect(xr, yy - 5, 5, 3, Pal.Snow2); p.Rect(xl, yy - 3, 5, 1, Pal.Snow3); p.Rect(xr, yy - 3, 5, 1, Pal.Snow3);
                if (s < 8) { lamps.Add(new Lamp(xl + 2, yy + 1)); lamps.Add(new Lamp(xr + 2, yy + 1)); }
            }
            p.Rect(28, 0, 7, 3, Pal.Snow1); p.Rect(41, 1, 9, 2, Pal.Snow1);
            // 门 + 花环
            doorX = 21; p.Rect(15, b - 18, 12, 19, Pal.WoodDD); p.Rect(16, b - 17, 10, 18, style == 1 ? Pal.Red : Pal.GreenD); p.Rect(20, b - 17, 1, 18, style == 1 ? Pal.RedD : 0x1F523E); p.Set(24, b - 8, Pal.Gold);
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; p.Set(21 + (int)Math.Round(Math.Cos(a) * 2.6), b - 12 + (int)Math.Round(Math.Sin(a) * 2.6), i % 3 == 0 ? Pal.Red : 0x62B076); } p.Rect(20, b - 10, 3, 1, Pal.Gold);
            // 窗
            p.Rect(WX - 1, b - 20, WW + 2, WH + 2, Pal.WoodDD); p.Rect(WX, b - 19, WW, WH, 0xFFD27A); // 大窗内容每帧由 Room 绘制
            Window(p, 27, top - 14, 9, 8);
            p.Rect(WX - 1, b - 6, WW + 2, 2, Pal.WoodDD); p.Rect(WX - 1, b - 4, WW + 2, 1, c[2]);
            if (style == 3) { int[] cd = { Pal.Pink, Pal.Teal, Pal.Gold, Pal.Cream }; for (int i = 0; i < 9; i++) p.Rect(11 + i * 5, top + 2, 2, 2, cd[i % 4]); }
            return p.Outline(90);
        }
        public const int WX = 31, WW = 19, WH = 13; // 木屋大窗在精灵里的位置和大小
        static int Warm(int c) { return Pix.Mix(c, 0xFFB65E, 0.16); }
        static Person Granny(int who) { Person v = Person.Extra(who, '-', 2, who == 0 ? 4 : 1); v.L.Cut = who == 0 ? 1 : 3; v.L.Skin = 0; return v; }
        static void Bust(Pix p, int x, int who, int dir, int bob)
        {
            // who：0 奶奶（长发） 1 爷爷（白胡子）。和街上的老人同一套画法，窗里只露出上半身
            Person v = Granny(who); Person.Part(p, v.Still, 7, v.HeadY, 8, WH + 3 - bob, dir > 0 ? x - 4 : x - 3, 2 + bob, dir < 0);
        }
        /// 长辈和他手上的活。act 与概率表 elder.act 的顺序一致
        static void Elder(Pix p, int cx, int range, int who, int act, double t)
        {
            if (act == 7) return; int skin = Warm(0xF3CBA9), sw = (int)Math.Round(Math.Sin(t * 5) * 1.4), dir = cx > WW / 2 ? -1 : 1, bob = Math.Sin(t * 2.5) > 0.6 ? 1 : 0, x = cx, table = WH - 2;
            if (act == 3) { double u = t * 0.9; x = cx + (int)Math.Round(Math.Sin(u) * range); dir = Math.Cos(u) > 0 ? 1 : -1; bob = Math.Sin(t * 9) > 0 ? 1 : 0; }
            Bust(p, x, who, dir, bob); int hx = x + dir * 4; Action counter = delegate { p.Rect(x - 5, table, 11, 2, 0x8A5A3C); p.Rect(x - 5, table, 11, 1, 0xB07A50); };
            switch (act)
            {
                case 0: counter(); p.Rect(hx - 2, table - 3, 5, 3, 0x4A5270); p.Rect(hx - 2, table - 3, 5, 1, 0x7C86A8); p.Rect(hx + sw / 2, table - 6, 1, 3, 0xC99A66); p.Rect(hx - dir * 2 + sw / 2, table - 6, 2, 1, skin); for (int i = 0; i < 3; i++) { double q = (t * 0.7 + i / 3.0) % 1; p.Blend(hx - 1 + i + (int)Math.Round(Math.Sin(t * 3 + i)), table - 4 - (int)(q * 7), 0xFFFFFF, (int)(190 * (1 - q))); } break;
                case 1: counter(); p.Rect(x - 3, table - 1, 7, 1, 0xFFF1D6); p.Rect(x - 3 + sw, table - 2, 6, 1, 0xC48A52); p.Set(x - 4 + sw, table - 2, skin); p.Set(x + 3 + sw, table - 2, skin); break;
                case 2: p.Rect(x - 2, WH - 4, 5, 4, Pal.Red); p.Rect(x - 2, WH - 3, 5, 1, Pal.Cream); p.Set(x - 2 + (sw > 0 ? 1 : 0), WH - 5, 0xF2F5FF); p.Set(x + 2 - (sw > 0 ? 1 : 0), WH - 5, 0xF2F5FF); p.Set(x - 3, WH - 4, skin); p.Set(x + 3, WH - 4, skin); p.Rect(x - dir * 5, WH - 2, 2, 2, Pal.RedD); break;
                case 3: p.Rect(hx - 2, WH - 5 + bob, 5, 1, 0xDDE3F2); p.Rect(hx - 1, WH - 7 + bob, 3, 2, 0xD98E45); p.Rect(hx - 1, WH - 7 + bob, 3, 1, 0xF2BE76); p.Set(hx - dir * 2, WH - 4 + bob, skin); break;
                case 4: counter(); p.Rect(x - 2, table - 4, 5, 4, Pal.Teal); p.Rect(x, table - 4, 1, 4, Pal.Gold); p.Rect(x - 1, table - 5, 3, 1, Pal.Gold); p.Set(x - 3, table - 3 + (sw > 0 ? 1 : 0), skin); p.Set(x + 3, table - 2 - (sw > 0 ? 1 : 0), skin); break;
                case 5: int wx = hx + (int)Math.Round(Math.Cos(t * 4) * 1.5), wy = 5 + (int)Math.Round(Math.Sin(t * 4) * 1.5); p.Rect(wx, wy, 2, 2, 0xF4F8FF); p.Set(wx, wy + 2, skin); p.Rect(x + dir * 3, WH - 5, 1, 2, skin); break;
                case 6: p.Rect(hx, 6, 1, 3, skin); p.Rect(hx + (sw > 0 ? 1 : 0) * dir, 4, 2, 2, skin); break;
            }
        }
        /// 木屋大窗里的一帧：暖光房间 + 长辈 + 进屋取暖的小孩 + 窗框
        public static Pix Room(int who, int act, int act2, double t, List<Kid> guests)
        {
            Pix p = new Pix(WW, WH); for (int y = 0; y < WH; y++) p.Rect(0, y, WW, 1, y < 4 ? 0xF6C877 : y < 9 ? 0xE9AC5E : 0xD08C4C);
            p.Rect(1, 5, 4, 1, 0xC98F52); p.Set(2, 4, 0xB8604F); p.Set(3, 4, 0x5F8F72); p.Rect(14, 4, 3, 3, 0xD39A5A); p.Set(15, 5, 0x6F9BB8); // 搁板和挂画
            if (who == 2) { Elder(p, 5, 1, 0, act, t); Elder(p, 13, 1, 1, act2, t + 1.7); } else Elder(p, 9, 5, who, act, t);
            for (int i = 0; i < Math.Min(2, guests.Count); i++) { KidLook k = guests[i].Look; int up = Math.Sin(t * 1.3 + i * 2) > 0 ? 1 : 0; p.Draw(Kid(k, Pose.Stand, 0, t * 0.3 % 1 < 0.04, true), i == 0 ? WW - 21 : -10, WH - 19 - up, i == 1); } // 趴在窗边往外看，还是街上那顶帽子
            p.Rect(0, 1, WW, 1, Pal.WoodDD); p.Rect(6, 0, 1, 1, Pal.WoodDD); p.Rect(12, 0, 1, 1, Pal.WoodDD); // 只留上横档，不挡住人
            for (int y = 2; y < WH - 1; y++) { p.Set(0, y, y < 8 ? Pal.Red : Pal.RedD); p.Set(WW - 1, y, y < 8 ? Pal.Red : Pal.RedD); } p.Rect(1, 2, 2, 2, Pal.Red); p.Rect(WW - 3, 2, 2, 2, Pal.Red); // 窗帘
            for (int i = 0; i < WW; i++) if (i % 3 != 1) p.Set(i, WH - 1, Pal.Snow2); return p;
        }
        public static void Attic(Pix c, int x, int y, int kind, double t)
        {
            if (kind == 1) { int k = 0x4B4560; bool l = Math.Sin(t * 0.7) > 0; p5(c, x + 2, y + 4, 4, 4, k); p5(c, x + (l ? 1 : 3), y + 2, 4, 3, k); c.Set(x + (l ? 1 : 3), y + 1, k); c.Set(x + (l ? 4 : 6), y + 1, k); if (Math.Sin(t * 1.9) > -0.9) { c.Set(x + (l ? 2 : 4), y + 3, 0xFFE08A); c.Set(x + (l ? 4 : 6) - (l ? 0 : 1), y + 3, 0xFFE08A); } c.Set(x + 7, y + 6 + (Math.Sin(t * 3) > 0 ? -1 : 0), k); }
            else if (kind == 2) { p5(c, x + 3, y + 4, 2, 4, 0xFBF3E2); c.Set(x + 3, y + 3, 0xFF9A3C); c.Set(x + 4, y + (Math.Sin(t * 11) > 0 ? 2 : 3), 0xFFF6C8); c.Glow(x + 4, y + 3, 9, 0xFFB95E, 0.7 + 0.15 * Math.Sin(t * 9)); }
        }
        static void p5(Pix c, int x, int y, int w, int h, int rgb) { c.Rect(x, y, w, h, rgb); }
        /// 打开的门：屋里的光，以及来应门的长辈（who &lt; 0 表示没人）
        public static void Door(Pix c, int x, int y, int who, double t)
        {
            c.Rect(x, y, 10, 17, 0xE9AC5E); c.Rect(x, y, 10, 4, 0xF6C877); c.Rect(x, y + 13, 10, 4, 0xC27F47); c.Rect(x - 3, y, 3, 18, Pal.RedD); c.Set(x - 2, y + 9, Pal.Gold);
            if (who >= 0) { Pix p = new Pix(10, 16); Bust(p, 5, who, -1, 1); p.Rect(0, 10 + (Math.Sin(t * 6) > 0 ? 0 : 1), 3, 1, Warm(0xF3CBA9)); c.Draw(p, x, y + 1); }
        }
        public static void Treat(Pix c, int x, int y, int k)
        {
            if (k == 0) { c.Rect(x, y, 3, 2, 0xB9763F); c.Rect(x - 1, y + 2, 5, 1, 0xB9763F); c.Rect(x, y + 3, 3, 1, 0xB9763F); c.Set(x, y + 4, 0xB9763F); c.Set(x + 2, y + 4, 0xB9763F); c.Set(x + 1, y + 2, 0xFFFFFF); }
            else if (k == 1) { c.Rect(x, y + 1, 4, 4, Pal.Red); c.Rect(x, y + 1, 4, 1, 0x6B4230); c.Set(x + 4, y + 2, Pal.RedD); c.Blend(x + 1, y - 1, 0xFFFFFF, 170); c.Blend(x + 2, y - 2, 0xFFFFFF, 110); }
            else if (k == 2) { c.Rect(x, y - 1, 4, 4, Pal.Pink); c.Rect(x + 1, y, 2, 2, 0xFFF4F0); c.Rect(x + 1, y + 3, 1, 4, 0xF2EBDD); }
            else { c.Rect(x, y + 1, 5, 3, 0x8E4A5E); c.Rect(x + 3, y + 1, 2, 2, 0xFFB648); c.Blend(x + 3, y - 1, 0xFFFFFF, 150); }
        }
        static void Window(Pix p, int x, int y, int w, int h)
        {
            p.Rect(x - 1, y - 1, w + 2, h + 2, Pal.WoodDD); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) p.Set(x + i, y + j, j < h / 3 ? 0xFFE9A8 : j < h * 2 / 3 ? 0xFFD27A : 0xF7B45C);
            p.Rect(x + w / 2, y, 1, h, Pal.WoodDD); p.Rect(x, y + h / 2, w, 1, Pal.WoodDD); p.Rect(x + 1, y + 1, 2, 1, 0xFFFBE8); for (int i = 0; i < w; i += 3) p.Set(x + i, y + h - 1, Pal.Snow2);
        }
        public static Pix Igloo(int seed)
        {
            Pix p = new Pix(52, 26); int b = 25;
            for (int y = 0; y < 23; y++) for (int x = 2; x < 42; x++)
                {
                    double dx = (x - 21.5) / 20, dy = y / 22.0; if (dx * dx + dy * dy > 1) continue; int row = y / 4; bool line = y % 4 == 3 || (x + row % 2 * 5) % 10 == 0;
                    double sh = dx * 0.6 - dy * 0.7; p.Set(x, b - y, line ? Pal.Snow3 : sh < -0.4 ? Pal.Snow1 : sh < 0.25 ? Pal.Snow2 : 0xCADBF0);
                }
            for (int y = 0; y < 15; y++) for (int x = 34; x < 50; x++) { double dx = (x - 42) / 8.0, dy = y / 14.0; if (dx * dx + dy * dy > 1) continue; bool inn = Math.Abs(x - 42) < 5 && y < 10; p.Set(x, b - y, inn ? (y < 4 ? 0x4C5F92 : 0x37477A) : y % 4 == 3 ? Pal.Snow4 : Pal.Snow2); }
            return p.Outline(90);
        }
        public static Pix LampPost()
        {
            Pix p = new Pix(15, 40); int b = 39; p.Rect(6, 12, 3, 28, 0x3A4060); p.Rect(6, 12, 1, 28, 0x566088); p.Rect(4, b - 2, 7, 3, 0x2C3150); p.Rect(3, 3, 9, 1, 0x2C3150); p.Rect(3, 11, 9, 2, 0x2C3150);
            p.Rect(4, 4, 7, 7, 0xFFDB88); p.Rect(5, 5, 5, 4, 0xFFF3C9); p.Rect(3, 4, 1, 7, 0x3A4060); p.Rect(11, 4, 1, 7, 0x3A4060); p.Rect(4, 1, 7, 2, Pal.Snow1); p.Rect(3, 2, 9, 1, Pal.Snow2);
            p.Rect(4, 16, 7, 2, Pal.Red); p.Rect(3, 15, 3, 4, Pal.Red); p.Rect(9, 15, 3, 4, Pal.Red); p.Rect(7, 16, 1, 2, Pal.Gold); return p.Outline(90);
        }
        public static Pix Cane()
        {
            Pix p = new Pix(16, 30); for (int y = 6; y < 30; y++) for (int x = 3; x < 6; x++) p.Set(x, y, (y + x) / 3 % 2 == 0 ? Pal.Red : Pal.Snow1);
            for (int a = 0; a <= 40; a++) for (int r = 0; r < 3; r++) { double t = Math.PI * a / 40; int x = (int)Math.Round(8.5 - Math.Cos(t) * (3 + r)), y = (int)Math.Round(6 - Math.Sin(t) * (2.4 + r)); p.Set(x, y, a / 7 % 2 == 0 ? Pal.Snow1 : Pal.Red); }
            p.Rect(12, 6, 3, 3, Pal.Red); p.Rect(2, 18, 5, 2, Pal.Green); p.Rect(1, 17, 2, 4, Pal.Green); p.Rect(6, 17, 2, 4, Pal.Green); p.Set(4, 18, Pal.Gold); return p.Outline(90);
        }
        public static Pix Gift(int k)
        {
            int[] a = { Pal.Red, Pal.Green, Pal.Blue, Pal.Purple }, ad = { Pal.RedD, Pal.GreenD, Pal.BlueD, Pal.PurpleD }, r = { Pal.Gold, Pal.Red, Pal.Snow1, Pal.Gold };
            Pix p = new Pix(12, 13); p.Rect(1, 6, 10, 6, a[k]); p.Rect(1, 11, 10, 1, ad[k]); p.Rect(1, 4, 10, 2, Pix.Mix(a[k], 0xFFFFFF, 0.2)); p.Rect(1, 6, 10, 1, ad[k]); p.Rect(5, 4, 2, 8, r[k]); p.Rect(3, 2, 2, 2, r[k]); p.Rect(7, 2, 2, 2, r[k]); p.Set(5, 3, r[k]); p.Set(6, 3, r[k]); return p.Outline();
        }
        // ---------- 方块 ----------
        public static void Block(Pix p, int x, int y, int kind, int seed, bool ice)
        {
            int[] dirt = { 0x7F5A4A, 0x775244, 0x6E4C40, 0x86604F }, stone = { 0x727993, 0x6C738E, 0x656C86, 0x79809A }; // 同一材质内明暗差收小，大片地层看起来安静
            int[] ore = { 0, 0, 0x2B2F45, 0xFFCF63, 0xE4566A, 0x74E3E6 }, oreL = { 0, 0, 0x454B66, 0xFFEBA6, 0xFF97A0, 0xD2FCFB };
            for (int j = 0; j < 8; j++) for (int i = 0; i < 8; i++)
                {
                    double n = Pix.Hash(x + i, y + j, seed); int[] b = kind == 0 ? dirt : stone; int c = b[n < 0.42 ? 1 : n < 0.68 ? 0 : n < 0.9 ? 2 : 3];
                    if (ice) { c = j < 2 ? 0xCDEBFA : (i + j * 2) % 9 == 0 ? 0xD9F2FD : Pix.Mix(0x9DCBEA, 0x6FA3D3, j / 8.0); }
                    p.Set(x + i, y + j, c);
                }
            if (!ice && kind >= 2) { int[] ox = { 1, 5, 3, 6 }, oy = { 1, 2, 5, 6 }; for (int k = 0; k < 4; k++) { p.Rect(x + ox[k], y + oy[k], k == 3 ? 1 : 2, k == 1 ? 1 : 2, ore[kind]); p.Set(x + ox[k], y + oy[k], oreL[kind]); } }
        }
        /// 地表那一层：1 石板路，2 沙，3 裸岩
        public static void Paving(Pix p, int x, int y, int top, int col)
        {
            for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++)
                {
                    double n = Pix.Hash(col * 8 + i, j, 77); if (top == 1) { if (j < 5) p.Set(x + i, y + j, j == 4 ? 0x565E7C : i == 0 && col % 2 == 0 ? 0x747D99 : n < 0.3 ? 0x939CB4 : 0x9CA5BB); }
                    else { int d = 6 + (int)(Pix.Hash(col * 8 / 3 + i / 3, 3, 78) * 3); if (j < d) p.Set(x + i, y + j, top == 2 ? (n < 0.2 ? 0xF3D9A6 : n < 0.55 ? 0xE2BD82 : 0xD6AC70) : n < 0.25 ? 0x8E95AE : n < 0.6 ? 0x7A819C : 0x6C738E); }
                }
        }
        // ---------- 动物 ----------
        static readonly string[][] Beast = {
 new string[]{ @"
...........o..o
...........oo.oo
...........ooooo
.oo........okook
ooooo.ooooooowwwk
wooooooooooowww
wwoooooooooow
.ww..ooooooo", ".....k.k..k.k|.....k..kk..k" },
 new string[]{ @"
........wp.wp
........wp.wp
........wwwww
........wkwwk
..wwwwwwwwwpw
.wwwwwwwwwww
wwwwwwwwwww
swwwwwwwwws", "..ss....ss|...ss..ss" },
 new string[]{ @"
...kkkkk
..kkkkkkk
..kkwwkww
..kkwkwwk
..kkwwyyyy
.rrrrrrrr
.kkkwwwww
kkkwwwwww
kkkwwwwww
.kkwwwwww
.kkwwwwww
..kkwwww", "..yy.yy|...yyy" },
 new string[]{ @"
....wwwwww
..wwwswwwwwwbbb
.wwswwwwswwbbbbb
.wwwwwswwwwbkbkb
.wswwwwwwswbbbbb
.wwwwswwwwwsbbb
.swwwwwwswww
..ssssssss", "...b.b..b.b|...b..bb..b" },
 new string[]{ @"
...........ww..ww
...........wwwwww
..wwwwwwwwwwwwwww
.wwwwwwwwwwwkwwkw
wwwwwwwwwwwwwwkks
wwwwwwwwwwwwwwwws
wwwwwwwwwwwrrrrr
wwwwwwwwwwwwwww
swwwwwwwwwwwwws
.sswwwwwwwwwss", ".www.www.www.ww|..wwwww...wwwww" } };
        static readonly Pix[,] beasts = new Pix[5, 2];
        public static Pix Animal(int k, int frame)
        {
            if (beasts[k, 0] == null)
            {
                Dictionary<char, int> pal = new Dictionary<char, int>(); pal['w'] = Pal.Snow1; pal['s'] = Pal.Snow3; pal['k'] = Pal.Ink; pal['o'] = 0xE58A48; pal['p'] = 0xF3A9B2; pal['y'] = 0xF2A541; pal['r'] = Pal.Red; pal['b'] = 0x6B5560;
                string[] legs = Beast[k][1].Split('|'); for (int f = 0; f < 2; f++) beasts[k, f] = Pix.Parse(Beast[k][0] + "\n" + legs[f] + "\n" + legs[f], pal);
            }
            return beasts[k, frame & 1];
        }
        static readonly string DeerBody = @"
.............b.b..b
.............bbb.bb
..............bbbb
..............nnnn
.............nnnkn
.............nnnnnX
...nnnnnnnnnnnn
.wnnnnnnnnnnnrr
..nnnnnnnnnnnn
..nnnnnnnnnnnn
..dnnnnddnnnd";
        static readonly string[] DeerLegs = { "..n..d....n..d\n.n...d...n....d\n.k....k..k.....k", "...nd......nd\n....d......d\n....kk.....kk" };
        static readonly Pix[] deer = new Pix[4];
        public static Pix Deer(int f, bool red)
        {
            int i = (f & 1) + (red ? 2 : 0);
            if (deer[i] == null) { Dictionary<char, int> pal = new Dictionary<char, int>(); pal['b'] = 0xC9A27C; pal['n'] = 0xA5724E; pal['d'] = 0x7E5340; pal['k'] = Pal.Ink; pal['w'] = Pal.Snow1; pal['r'] = Pal.Red; pal['X'] = red ? 0xFF4D55 : Pal.Ink; deer[i] = Pix.Parse(DeerBody + "\n" + DeerLegs[f & 1], pal); }
            return deer[i];
        }
        static Pix sleigh;
        public static Pix Sleigh()
        {
            if (sleigh != null) return sleigh;
            Dictionary<char, int> q = new Dictionary<char, int>(); q['r'] = Pal.Red; q['d'] = Pal.RedD; q['w'] = Pal.Snow1; q['s'] = Pal.Snow3; q['f'] = 0xF3CBA9; q['k'] = Pal.Ink; q['g'] = Pal.Gold; q['o'] = Pal.GoldD; q['n'] = Pal.Wood; q['m'] = Pal.WoodD; q['e'] = Pal.Green; q['b'] = Pal.Blue;
            sleigh = Pix.Parse(@"
................rrrr
..............rrrrrrr
.............wrrrrrrr
.............wwwwwwwww
....nnnn......wfffkfk
...nnnnnn.....wfffffff
..gnnnnmnee...wwwwwwww
..nnnnnmmeegg.wwwwwww
.nnnnnnmbbbeerrwwwwwr
.nnnnnmmbwberrrrwwrrrrr
g.nnnnmmbbbrrrrrrrrrrrrww
ggrrrrrrrrrdrrrrrrrdd...
.gggggggggggggggggggg....g
.rrrrrrrrrrrrrrrrrrrrr..gg
..rrrdrrrrrdrrrrrdrrrrgg
..drrrrrrrrrrrrrrrrrrrg
...ddddddddddddddddd
....o....o.....o...
oo..o....o.....o.....oo
.ooooooooooooooooooooo", q); return sleigh;
        }
        static readonly string[] Emo = {
 ".rr.rr.\nrrrrrrr\nrrrrrrr\n.rrrrr.\n..rrr..\n...r...", "...bbb.\n...b.bb\n...b...\n.bbb...\nbbbb...\n.bb....", "..c.c..\nc..c..c\n.ccccc.\nc..c..c\n..c.c..",
 "..oo..\n..oo..\n..oo..\n......\n..oo..", ".yyyyy.\nyykykyy\nyyyyyyy\nykyyyky\nyykkkyy\n.yyyyy.", "...y...\n..yyy..\nyyyyyyy\n.yyyyy.\n.yy.yy." };
        static readonly Pix[] emos = new Pix[6];
        public static Pix Emote(int i)
        {
            if (emos[i] == null) { Dictionary<char, int> q = new Dictionary<char, int>(); q['r'] = 0xF0606C; q['b'] = 0x7FC4F2; q['c'] = 0xCDEBFF; q['o'] = 0xFFB24A; q['y'] = 0xFFD766; q['k'] = Pal.Ink; emos[i] = Pix.Parse(Emo[i], q); }
            return emos[i];
        }
        static readonly string[] Hang = { "", "...y...\n...y...\n.yyyyy.\n..yyy..\n.yy.yy.", "...o...\n..yyy..\n..yyy..\n.yyyyy.\n.ooooo.\n...r...", ".wwww.\n.wwww.\n.rrrr.\n.rrrr.\n.rrrrr\n.wrrrw", "..g..\n.rrr.\nrwrrr\nrrrrd\n.rdd.", "..c.c..\nc..c..c\n.ccccc.\nc..c..c\n..c.c..", ".rw.\nr..r\nw..w\n...r\n...w\n...r" };
        static readonly Pix[] hangs = new Pix[7];
        public static Pix Hanging(int i)
        {
            if (hangs[i] == null) { Dictionary<char, int> q = new Dictionary<char, int>(); q['r'] = Pal.Red; q['d'] = Pal.RedD; q['w'] = Pal.Snow1; q['y'] = Pal.Gold; q['o'] = Pal.GoldD; q['g'] = Pal.GoldD; q['c'] = 0xCDEBFF; hangs[i] = Pix.Parse(Hang[i], q); }
            return hangs[i];
        }
    }
}
