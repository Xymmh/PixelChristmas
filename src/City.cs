// 城市引擎：把数据库组合成多层建筑，并让居民在楼层、地下和街道之间流动
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public class Spot { public Room R; public int X; public char Pose; public Person User; }
    public class Placed { public Piece P; public int X; }
    public class Room { public RoomDef Def; public int F, X, W; public List<Spot> Spots = new List<Spot>(); public List<Placed> Items = new List<Placed>(); }

    public static class Gfx
    {
        /// 家具静态部分烘焙成图，会动的部分每帧单独画
        public static Pix Bake(Piece p)
        {
            if (p.Baked != null) return p.Baked; int w = p.W; foreach (int[] o in p.Ops) w = Math.Max(w, o[1] + o[3]); Pix b = new Pix(w + 2, p.H + 1);
            foreach (int[] o in p.Ops) { char c = (char)o[0]; if (c >= '1' && c <= '6') continue; int rgb = CityData.Col(c); b.Rect(o[1] + 1, p.H + 1 - o[2] - o[4], o[3], o[4], rgb); if (o[3] > 2 && o[4] > 2) { b.Rect(o[1] + 1, p.H + 1 - o[2] - o[4], o[3], 1, Pix.Mix(rgb, 0xFFFFFF, 0.22)); b.Rect(o[1] + o[3], p.H + 2 - o[2] - o[4], 1, o[4] - 1, Pix.Mix(rgb, 0x201C40, 0.22)); } }
            p.Baked = b.Outline(110); return b;
        }
        public static void Anim(Pix c, Piece p, int x, int floorY, double t, int seed, bool flip)
        {
            if (!p.Anim) return;
            foreach (int[] o in p.Ops)
            {
                char k = (char)o[0]; if (k < '1' || k > '6') continue; int w = o[3], h = o[4], ox = x + (flip ? p.W - o[1] - w : o[1]), oy = floorY - o[2] - h;
                switch (k)
                {
                    case '1': int[] sc = { 0x6FC3F0, 0x7ED6A5, 0xF2C46D, 0xB79AF0, 0xF08E94 }; int m = (int)(Pix.Hash((int)(t * 0.7 + seed * 0.37), seed, 5) * 5); c.Rect(ox, oy, w, h, Pix.Mix(sc[m], 0x18204A, 0.25)); if (h > 2) { int q = (int)(Pix.Hash((int)(t * 3), seed, 6) * Math.Max(1, w - 2)); c.Rect(ox + q, oy + 1 + (int)(t * 2 + seed) % (h - 1), Math.Min(w - q, 3), 1, 0xF4F7FC); c.Rect(ox, oy + h - 1, w, 1, Pix.Mix(sc[(m + 2) % 5], 0x18204A, 0.3)); } break;
                    case '2': for (int i = 0; i < w; i++) { int fh = 1 + (int)(Pix.Hash(i, (int)(t * 9), seed) * h); for (int j = 0; j < fh; j++) c.Set(ox + i, oy + h - 1 - j, j < h / 3 ? 0xFFF0A8 : j < h * 2 / 3 ? 0xFFB648 : 0xF0713C); } c.Glow(ox + w / 2, oy + h / 2, 8, 0xFFA64F, 0.5); break;
                    case '3': bool on = Math.Sin(t * 5 + seed) > 0; if (w >= 4) { c.Rect(ox, oy, w / 2, h, on ? 0xFF4A55 : 0x7A2A3A); c.Rect(ox + w / 2, oy, w - w / 2, h, on ? 0x2A3E7A : 0x5AA0FF); c.Glow(ox + (on ? 0 : w), oy, 9, on ? 0xFF4A55 : 0x5AA0FF, 0.7); } else c.Rect(ox, oy, w, h, on ? 0xFF5A5F : 0x5FD08A); break;
                    case '4': for (int i = 0; i < 3; i++) { double q = (t * 0.6 + i / 3.0 + seed * 0.13) % 1; c.RectA(ox + (int)((w - 1) * (0.5 + 0.5 * Math.Sin(t * 2 + i * 2.1))), oy + h - 1 - (int)(q * h), w > 3 ? 2 : 1, 1, 0xFFFFFF, (int)(170 * (1 - q))); } break;
                    case '5': for (int i = 0; i < w; i++) c.Set(ox + i, oy + (h > 1 ? (int)(i + t * 14) % h : 0), (i + (int)(t * 4)) % 5 < 2 ? 0xE6F7FF : 0x8FCBE8); break;
                    default: int[] rb = { 0xFF6B6B, 0xFFC45A, 0x7ADB86, 0x5CCBE0, 0xC58AF2 }; c.Rect(ox, oy, w, h, rb[(int)(t * 2 + o[1] + o[2]) % 5]); break;
                }
            }
        }
        static readonly string[] IconK = { "cup", "heart", "cross", "star", "book", "note", "fork", "coin", "mail", "scissor", "fish", "gear", "film", "paw", "flower", "bed", "shirt", "bread", "gas", "flag", "tooth", "flame", "tree", "sun", "plane", "boat", "ball", "P", "train", "metro" };
        static readonly int[][] IconV = { new int[] { 30, 31, 31, 30, 28 }, new int[] { 10, 31, 31, 14, 4 }, new int[] { 4, 4, 31, 4, 4 }, new int[] { 4, 31, 14, 27, 17 }, new int[] { 27, 31, 31, 27, 0 }, new int[] { 7, 5, 4, 28, 28 }, new int[] { 21, 21, 14, 4, 4 }, new int[] { 15, 20, 14, 5, 30 }, new int[] { 31, 27, 21, 17, 31 }, new int[] { 17, 10, 4, 27, 27 }, new int[] { 9, 31, 29, 31, 9 }, new int[] { 21, 14, 27, 14, 21 }, new int[] { 31, 21, 31, 21, 31 }, new int[] { 10, 10, 0, 14, 14 }, new int[] { 10, 31, 14, 4, 12 }, new int[] { 16, 16, 31, 31, 17 }, new int[] { 27, 31, 14, 14, 14 }, new int[] { 14, 31, 31, 31, 0 }, new int[] { 28, 21, 29, 30, 28 }, new int[] { 16, 30, 31, 30, 16 }, new int[] { 31, 31, 31, 21, 0 }, new int[] { 4, 12, 14, 31, 14 }, new int[] { 4, 14, 31, 4, 4 }, new int[] { 21, 14, 31, 14, 21 }, new int[] { 4, 4, 31, 4, 14 }, new int[] { 4, 6, 31, 14, 0 }, new int[] { 14, 21, 31, 21, 14 }, new int[] { 30, 17, 30, 16, 16 }, new int[] { 14, 31, 21, 31, 17 }, new int[] { 17, 27, 21, 17, 17 } };
        public static void Icon(Pix p, string k, int x, int y, int rgb) { int i = Array.IndexOf(IconK, k); if (i < 0) return; for (int r = 0; r < 5; r++) for (int b = 0; b < 5; b++) if ((IconV[i][r] >> (4 - b) & 1) != 0) p.Set(x + b, y + r, rgb); }

        static readonly Dictionary<string, int[]> Mats = MakeMats();
        static Dictionary<string, int[]> MakeMats()
        {
            Dictionary<string, int[]> m = new Dictionary<string, int[]>(); // 亮面, 暗缝, 纹理类型 0平 1横板 2竖板 3砖 4石块 5玻璃 6条带
            string s = "wood 9A6C43 7D5437 1|barnr A8434A 85333F 2|glass 86B8D2 5E8FB0 5|plastw ECE8DE CFC9C0 0|plasty EED39A CDB07A 0|plastb B4CEE2 90AECB 0|plastg B9D8B8 94B896 0|plastp E6BCC6 C597A6 0|brickr B65F54 8E4547 3|brickb 8D6E6E 6A5058 3|brickg A8A398 827D78 3|concr A6AFC0 838DA2 4|marble E4E0D6 C4BEB4 4|metal 8A9BB4 6C7C96 2|dark 4D4869 36324F 3|stone 8F95A8 6D7389 4|frame E0A844 B07F35 0|templ BC5145 8F3A38 2|lightb EFEAE2 C94A52 6|elfw 78A873 5A875C 1";
            foreach (string l in s.Split('|')) { string[] a = l.Split(' '); m[a[0]] = new int[] { Convert.ToInt32(a[1], 16), Convert.ToInt32(a[2], 16), int.Parse(a[3]) }; } return m;
        }
        public static int Wall(string mat, int x, int y, int seed)
        {
            int[] m = Mats[mat]; double n = (Pix.Hash(x / 2, y / 2, seed) - 0.5) * 0.35; bool seam = false;
            switch (m[2]) { case 1: seam = y % 5 == 0; break; case 2: seam = x % 5 == 0; break; case 3: seam = y % 4 == 0 || (x + (y / 4 % 2) * 4) % 8 == 0; break; case 4: seam = y % 8 == 0 || (x + (y / 8 % 2) * 6) % 12 == 0; break; case 5: seam = y % 10 == 0 || x % 12 == 0; n *= 0.4; break; case 6: seam = y / 12 % 2 == 0; break; }
            return Pix.Mix(m[0], m[1], seam ? 0.9 : 0.12 + n);
        }
        public static int Light(string mat) { return Mats[mat][0]; }
        public static int Dark(string mat) { return Mats[mat][1]; }
    }

    public class Bld
    {
        public const int FH = 29; public BldDef Def; public int W, F, BF, Shaft, ShaftKind, View, Door, RoofH, Seed, Extra; public bool Dead, Inited; public List<Room> Rooms = new List<Room>(); public List<Person> People = new List<Person>(); public Pix Upper, Lower, Over; public Prop P; public double Car, Dark, Party, Fire; public int FireF, FireX; // Car：电梯轿厢高度
        public static readonly string[] Views = { "剖面", "落地窗", "普通窗" };

        public Bld(BldDef d, int maxF, int maxB, Rng g, int room = 999)
        {
            Def = d; Seed = g.Int(100000); double[] q = { 0, 0.34, 0.67, 1 }; double k = q[D.Pick("bld.height")]; int hi = Math.Min(d.F1, maxF), lo = Math.Min(d.F0, hi); F = lo + (int)Math.Round((hi - lo) * k);
            W = Math.Max(d.W0 * 4 / 5, Math.Min(room, d.W0 + g.Int(d.W1 - d.W0 + 1))); BF = Math.Min(Math.Min(D.Pick("bld.base"), d.Base), maxB); if (d.Name == "地铁站") BF = maxB >= 2 ? 2 : 1;
            View = d.Mat == "frame" ? 0 : D.Pick("bld.view"); ShaftKind = D.Pick("bld.shaft"); if (F + BF > 4) ShaftKind = 1; Extra = D.Pick("bld.roof"); bool left = g.U() < 0.5; int sw = F + BF > 1 ? 12 : 0; Shaft = left ? 8 : W - 8;
            int x0 = 2 + (left ? sw : 0), x1 = W - 2 - (left ? 0 : sw); string last = "";
            for (int f = -BF; f < F; f++)
            {
                string[] pool = f < 0 ? d.L : f == 0 || d.U.Length == 0 ? d.G : d.U; int n = Math.Max(1, Math.Min(3, (x1 - x0) / 38)); if (pool.Length == 1 && f != 0) n = Math.Min(n, 2); int start = g.Int(pool.Length);
                for (int i = 0; i < n; i++)
                {
                    string key = f == 0 ? pool[i % pool.Length] : pool[(start + i) % pool.Length]; if (key == last && pool.Length > 1) key = pool[(start + i + 1) % pool.Length]; if (d.Name == "地铁站" && f < 0) key = f == -1 ? "station" : "platf"; last = key;
                    Room r = new Room(); r.Def = CityData.Rooms[key]; r.F = f; r.X = x0 + (x1 - x0) * i / n; r.W = x0 + (x1 - x0) * (i + 1) / n - r.X; Furnish(r, g); Rooms.Add(r);
                }
            }
            if (RoofTop) { Room r = new Room(); r.Def = CityData.Rooms["roof"]; r.F = F; r.X = 6; r.W = W - 12; for (int i = 0; i < 3; i++) { Spot s = new Spot(); s.R = r; s.X = 10 + (W - 20) * i / 3 + g.Int(6); s.Pose = "SWCS"[g.Int(4)]; r.Spots.Add(s); } Rooms.Add(r); }
            Door = Rooms.Find(delegate(Room r) { return r.F == 0; }).X + 9; RoofH = RoofHeight(); Car = 0; Draw(g);
        }
        public bool RoofTop { get { string r = Def.Roof; return F > 1 && (r == "flat" || r == "garden" || r == "awn" || r == "heli" || r == "battle"); } }
        void Furnish(Room r, Rng g)
        {
            // 随机起点循环取家具，放得下就放，间隙随机
            int x = r.X + 2 + (r.F == 0 && r.X < 20 ? 0 : g.Int(3)), end = r.X + r.W - 2, i = g.Int(r.Def.Pieces.Length), miss = 0; HashSet<string> used = new HashSet<string>();
            while (miss < r.Def.Pieces.Length && x < end - 4)
            {
                Piece p = CityData.Pieces[r.Def.Pieces[i++ % r.Def.Pieces.Length]]; int pre = p.Dx < 0 ? 5 : 0; if (x + pre + p.W > end || (used.Contains(p.Name) && miss < r.Def.Pieces.Length / 2)) { miss++; continue; }
                miss = 0; used.Add(p.Name); Placed q = new Placed(); q.P = p; q.X = x + pre; r.Items.Add(q); if (p.Pose != 'N') { Spot s = new Spot(); s.R = r; s.X = q.X + p.Dx; s.Pose = p.Pose; r.Spots.Add(s); } x = q.X + p.W + 2 + g.Int(5);
            }
            if (r.Spots.Count == 0) { Spot s = new Spot(); s.R = r; s.X = r.X + r.W / 2; s.Pose = 'S'; r.Spots.Add(s); }
        }
        int RoofHeight() { switch (Def.Roof) { case "gable": case "barn": return Math.Min(30, W / 4 + 6); case "dome": return 26; case "spire": return 50; case "pagoda": return 20; case "saw": return 14; case "battle": return 14; case "arc": return 16; case "light": return 18; case "blades": return 26; case "crane": return 44; case "colum": return 18; case "clock": return 26; case "tank": return 22; case "tower": return 34; case "stack": return 40; case "scope": return 24; case "canopy": return 10; default: return 16; } }

        void Draw(Rng g)
        {
            int hh = F * FH + RoofH; Upper = new Pix(W, hh); Over = new Pix(W + 6, hh); string mat = Def.Mat; int dk = Gfx.Dark(mat);
            for (int f = 0; f < F; f++) Floor(Upper, f, hh - f * FH, mat); if (BF > 0) { Lower = new Pix(W, BF * FH + 3); for (int f = -1; f >= -BF; f--) Floor(Lower, f, -f * FH, "concr"); Lower.Rect(0, BF * FH, W, 3, 0x5C6684); Lower.Rect(0, BF * FH, W, 1, 0x8C96B2); }
            Roof(Upper, mat, g);
            // 外立面：留出窗洞，人在屋里走动时透过窗户看得到
            if (View > 0) for (int f = 0; f < F; f++)
                {
                    int fy = hh - f * FH, ww = f == 0 ? 20 : View == 1 ? 17 : 10, step = f == 0 ? 23 : View == 1 ? 20 : 16, wt = f == 0 ? 25 : View == 1 ? 24 : 21, wb = f == 0 ? (View == 1 ? 3 : 7) : View == 1 ? 5 : 8; int cnt = Math.Max(1, (W - 6) / step), off = (W - cnt * step + step - ww) / 2;
                    for (int y = fy - FH; y < fy; y++) for (int x = 0; x < W; x++)
                        {
                            int h = fy - y, u = x - off; bool hole = u >= 0 && u < cnt * step && u % step < ww && h <= wt && h > wb; if (f == 0 && Math.Abs(x - Door) < 7 && h <= 21) hole = true;
                            if (!hole) { Over.Set(x + 3, y, Gfx.Wall(mat, x, y, Seed)); continue; }
                            bool edge = !(f == 0 && Math.Abs(x - Door) < 7) && (u % step == 0 || u % step == ww - 1 || h == wt || h == wb + 1); if (edge) Over.Set(x + 3, y, h == wb + 1 ? Pal.Snow2 : Pix.Mix(dk, 0x2A2038, 0.35)); else if (u % step == ww / 2 && View == 2 && f > 0) Over.Set(x + 3, y, Pix.Mix(dk, 0x2A2038, 0.2));
                        }
                }
            for (int f = 1; f <= F; f++) for (int x = 0; x < W; x++) if (View == 0 || f == F) Over.Set(x + 3, hh - f * FH, Gfx.Dark(mat)); for (int y = RoofH; y < hh; y++) { Over.Set(3, y, dk); Over.Set(W + 2, y, dk); Over.Set(4, y, Gfx.Light(mat)); Over.Set(W + 1, y, Gfx.Light(mat)); }
            int gy = hh; // 门框、雨棚、招牌
            Over.Rect(Door - 4, gy - 21, 14, 1, dk); Over.Rect(Door - 4, gy - 20, 1, 20, dk); Over.Rect(Door + 9, gy - 20, 1, 20, dk);
            if (Def.Roof == "awn") { int[] ac = { Pal.Red, Pal.Green, Pal.Blue, Pal.GoldD, Pal.Purple }; int a = ac[Seed % 5]; for (int x = 0; x < W + 4; x++) for (int y = 0; y < 5; y++) if (y < 4 || x / 4 % 2 == 0) Over.Set(x + 1, gy - FH + 1 + y, x / 4 % 2 == 0 ? a : Pal.Snow1); }
            if (Def.Icon != "-") { int sx = Math.Min(W - 14, Door + 12), sy = gy - FH - (Def.Roof == "awn" || F > 1 ? 5 : 2); Over.Rect(sx, sy, 13, 9, 0x2A3052); Over.Rect(sx, sy, 13, 1, Pal.Snow1); Gfx.Icon(Over, Def.Icon, sx + 4, sy + 2, 0xFFE08A); }
            Over.Outline(80);
        }
        /// 一层楼的室内：墙纸、地板、隔墙、楼梯间、家具
        void Floor(Pix p, int f, int fy, string mat)
        {
            int top = fy - FH; p.Rect(0, top, W, 2, Gfx.Dark(mat)); p.Rect(0, top + 2, W, FH - 2, 0x6E748C);
            foreach (Room r in Rooms)
            {
                if (r.F != f) continue; int wl = r.Def.Wall; for (int y = top + 2; y < fy; y++) for (int x = r.X; x < r.X + r.W; x++) { int h = fy - y; int c = h == 1 ? r.Def.Floor : h < 9 && h > 1 ? Pix.Mix(wl, r.Def.Floor, h == 8 ? 0.5 : 0.22) : Pix.Mix(wl, 0xFFFFFF, (x + (Seed & 3)) % 6 == 0 ? 0.13 : 0.03); p.Set(x, y, c); }
                p.Rect(r.X, top + 2, 1, 6, Gfx.Dark(mat)); int lx = r.X + r.W / 2; p.Rect(lx, top + 2, 1, 2, 0x4A4560); p.Rect(lx - 2, top + 4, 5, 1, 0xFFF3C4);
                foreach (Placed q in r.Items) { Pix b = Gfx.Bake(q.P); p.Draw(b, q.X - 1, fy - 1 - q.P.H - (b.H - q.P.H - 1)); }
            }
            if (F + BF > 1)
            {
                int s = Shaft - 5; p.Rect(s, top + 2, 11, FH - 2, 0x565E7C);
                if (ShaftKind == 0) for (int i = 0; i < FH; i += 3) { int sx = f % 2 == 0 ? i / 3 : 9 - i / 3; p.Rect(s + sx, fy - i - 2, 3, 2, Pal.Wood); p.Rect(s + sx, fy - i - 2, 3, 1, 0xC99A66); }
                else if (ShaftKind == 1) { p.Rect(s, top, 1, FH, 0x3C435E); p.Rect(s + 10, top, 1, FH, 0x3C435E); p.Rect(s + 5, top, 1, FH, 0x7A84A4); }
                else { p.Rect(s + 2, top, 1, FH, Pal.Wood); p.Rect(s + 8, top, 1, FH, Pal.Wood); for (int y = top + 2; y < fy; y += 4) p.Rect(s + 2, y, 7, 1, 0xC99A66); }
            }
            p.Rect(0, top, 2, FH, Gfx.Dark(mat)); p.Rect(W - 2, top, 2, FH, Gfx.Dark(mat));
        }
        void Roof(Pix p, string mat, Rng g)
        {
            int h = RoofH, dk = Pix.Mix(Gfx.Dark(mat), 0x2A2440, 0.45), c = W / 2; Action<int, int, int, int> snow = delegate(int x, int y, int w, int t) { p.Rect(x, y, w, t, Pal.Snow1); if (t > 1) p.Rect(x, y + t - 1, w, 1, Pal.Snow3); };
            switch (Def.Roof)
            {
                case "gable": case "barn": case "blades":
                    int rh = Def.Roof == "blades" ? 16 : h; for (int y = 0; y < rh; y++) { double k = (y + 1.0) / rh; if (Def.Roof == "barn") k = Math.Pow(k, 0.55); int hw = Math.Max(3, (int)(c * k)) / 2 * 2; int yy = h - rh + y; for (int x = -hw; x < hw; x++) { bool e = x < -hw + 4 || x >= hw - 4; p.Set(c + x, yy, e ? dk : Gfx.Wall(mat, c + x, yy, Seed)); } int nx = Math.Max(3, (int)(c * Math.Pow(y / (double)rh, Def.Roof == "barn" ? 0.55 : 1))) / 2 * 2; p.Rect(c - hw, yy, Math.Max(2, hw - nx + 2), 2, Pal.Snow1); p.Rect(c + nx - 2, yy, Math.Max(2, hw - nx + 2), 2, Pal.Snow2); }
                    if (Def.Roof == "gable") { p.Rect(c - 5, h - 13, 10, 9, dk); p.Rect(c - 4, h - 12, 8, 7, 0xFFD98A); p.Rect(c, h - 12, 1, 7, dk); p.Rect(W * 3 / 4, 2, 6, Math.Max(4, h / 2 + 2), 0x8B5A58); snow(W * 3 / 4 - 1, 1, 8, 2); } break;
                case "dome": for (int y = 0; y < 20; y++) { int hw = (int)(c * 0.55 * Math.Sqrt(1 - Math.Pow((19 - y) / 20.0, 2))); for (int x = -hw; x < hw; x++) p.Set(c + x, 2 + y, y < 2 || (y < 5 && x < 0) ? Pal.Snow1 : (x + 40) % 7 == 0 ? Pal.TealD : Pal.Teal); } p.Rect(c, 0, 1, 4, Pal.Gold); p.Rect(2, 21, W - 4, 5, Gfx.Light(mat)); snow(0, 21, W, 2); break;
                case "spire": for (int y = 0; y < 34; y++) { int hw = 1 + y / 4; for (int x = -hw; x <= hw; x++) p.Set(c + x, 8 + y, x < -hw / 2 ? Pal.Snow2 : dk); } p.Rect(c, 0, 1, 9, Pal.Gold); p.Rect(c - 2, 3, 5, 1, Pal.Gold); p.Rect(c - 9, 38, 19, 12, Gfx.Light(mat)); p.Rect(c - 3, 40, 7, 9, 0xFFD98A); p.Rect(c - 1, 42, 3, 4, Pal.GoldD); for (int y = 0; y < 8; y++) { int hw = c - (8 - y) * 3; p.Rect(c - hw, 42 + y, Math.Max(0, hw - 9), 1, y < 2 ? Pal.Snow1 : dk); p.Rect(c + 10, 42 + y, Math.Max(0, hw - 10), 1, y < 2 ? Pal.Snow1 : dk); } break;
                case "pagoda": for (int t = 0; t < 2; t++) for (int y = 0; y < 9; y++) { int hw = (int)(c * (t == 0 ? 0.62 : 1)) - (8 - y) * 2; if (hw < 4) hw = 4; int yy = 2 + t * 9 + y; p.Rect(c - hw, yy, hw * 2, 1, y < 3 ? Pal.Snow1 : y == 8 ? Pal.Gold : 0x3F4E63); if (y == 8) { p.Rect(c - hw, yy - 2, 2, 2, Pal.Gold); p.Rect(c + hw - 2, yy - 2, 2, 2, Pal.Gold); } } p.Rect(c - 1, 0, 3, 3, Pal.Gold); break;
                case "saw": for (int x = 0; x < W; x++) { int q = x % 24, t = q * h / 26; for (int y = h - 1; y >= h - 2 - t; y--) p.Set(x, y, q > 20 ? 0x9FD3E8 : dk); p.Set(x, h - 2 - t, Pal.Snow1); p.Set(x, h - 3 - t, Pal.Snow1); } break;
                case "battle": for (int x = 0; x < W; x++) for (int y = 0; y < h; y++) { bool tw = x < 14 || x >= W - 14; int t = tw ? 0 : 7; if (x / 4 % 2 == 1) t += 3; if (y >= t) p.Set(x, y, y < t + 2 ? Pal.Snow1 : Gfx.Wall(mat, x, y, Seed)); } break;
                case "arc": for (int x = 0; x < W; x++) { double u = (x - c) / (double)c; int t = (int)((1 - Math.Sqrt(1 - u * u * 0.98)) * (h - 2)); for (int y = t; y < h; y++) p.Set(x, y, y < t + 2 ? Pal.Snow1 : mat == "glass" ? (x % 10 == 0 ? 0xF4F7FC : 0x9FD3E8) : x % 8 == 0 ? dk : Gfx.Dark(mat)); } break;
                case "light": p.Rect(4, 6, W - 8, 12, 0x4A5270); p.Rect(6, 8, W - 12, 8, 0xFFE9A8); p.Rect(2, 16, W - 4, 2, Pal.RedD); for (int y = 0; y < 6; y++) p.Rect(c - 3 - y * 2, y, 6 + y * 4, 1, y < 2 ? Pal.Snow1 : Pal.Red); break;
                case "crane": p.Rect(c - 2, 0, 1, h, Pal.GoldD); p.Rect(c + 2, 0, 1, h, Pal.GoldD); for (int y = 0; y < h; y += 4) p.Rect(c - 2, y, 5, 1, Pal.Gold); p.Rect(0, 6, W, 1, Pal.Gold); p.Rect(0, 9, W, 1, Pal.GoldD); for (int x = 0; x < W; x += 5) p.Rect(x, 6, 1, 4, Pal.Gold); p.Rect(c + 3, 10, 6, 6, Pal.Gold); p.Rect(c + 5, 11, 3, 3, 0xBFE3F5); p.Rect(2, 10, 7, 6, 0x5E6883); break;
                case "colum": for (int y = 0; y < 12; y++) { int hw = c * (y + 1) / 12; p.Rect(c - hw, y, hw * 2, 1, Gfx.Light(mat)); p.Rect(c - hw, y, Math.Max(2, c / 12 + 1), 1, Pal.Snow1); p.Rect(c + hw - c / 12 - 1, y, Math.Max(2, c / 12 + 1), 1, Pal.Snow2); } p.Rect(c - 3, 5, 6, 5, Pal.Gold); p.Rect(0, 12, W, 6, Gfx.Dark(mat)); snow(0, 11, W, 2); for (int x = 3; x < W - 3; x += 6) p.Rect(x, 15, 3, 3, Gfx.Light(mat)); break;
                case "clock": p.Rect(c - 9, 6, 19, 20, Gfx.Light(mat)); for (int y = 0; y < 7; y++) p.Rect(c - 2 - y * 2 + 1, y, 3 + y * 4 - 1, 1, y < 2 ? Pal.Snow1 : dk); p.Ball(c + 0.5, 16, 6, 0xFFFBEF, 0xF6EBD0, 0xD8C8A4); p.Rect(0, 21, c - 9, 5, dk); p.Rect(c + 10, 21, W - c - 10, 5, dk); snow(0, 20, c - 9, 2); snow(c + 10, 20, W - c - 10, 2); break;
                case "tank": p.Rect(2, 4, W - 4, 14, 0x7F93B4); p.Rect(2, 4, 3, 14, 0xA9BAD4); p.Rect(W - 7, 4, 5, 14, 0x5F7090); for (int y = 0; y < 4; y++) p.Rect(4 + (3 - y) * 3, y, W - 8 - (3 - y) * 6, 1, Pal.Snow1); p.Rect(5, 18, 2, 4, 0x5E6883); p.Rect(W - 7, 18, 2, 4, 0x5E6883); p.Rect(2, 11, W - 4, 2, Pal.Red); break;
                case "tower": p.Rect(W - 26, 12, 10, 22, Gfx.Light("concr")); p.Rect(W - 32, 3, 22, 10, 0x8FC4DC); p.Rect(W - 32, 3, 22, 1, Pal.Snow1); p.Rect(W - 33, 12, 24, 2, 0x5E6883); p.Rect(W - 21, 0, 1, 3, 0x5E6883); snow(0, 32, W, 2); break;
                case "stack": for (int i = 0; i < 2; i++) { int x = W / 5 + i * W / 2; for (int y = 4; y < h; y++) p.Rect(x - (y > 25 ? (y - 25) / 4 : 0), y, 12 + (y > 25 ? (y - 25) / 2 : 0), 1, y / 6 % 3 == 0 && y < 24 ? Pal.Red : 0xC6CEDC); p.Rect(x, 3, 12, 2, Pal.Snow1); } break;
                case "scope": for (int y = 0; y < 20; y++) { int hw = (int)(c * 0.8 * Math.Sqrt(1 - Math.Pow((19 - y) / 20.0, 2))); p.Rect(c - hw, 4 + y, hw * 2, 1, y < 3 ? Pal.Snow1 : 0xAEB9CE); } p.Rect(c + 2, 3, 7, 16, 0x2A3260); for (int i = 0; i < 12; i++) p.Rect(c + 3 + i / 2, 14 - i, 4, 2, 0xE8EDF6); break;
                case "canopy": p.Rect(0, 3, W, 7, Pal.Red); p.Rect(0, 5, W, 2, Pal.Snow1); snow(0, 1, W, 2); break;
                default: // flat / awn / sign / garden / heli / siren / dish
                    p.Rect(0, h - 4, W, 4, Gfx.Dark(mat)); snow(0, h - 5, W, 2);
                    if (Def.Roof == "garden") { for (int x = 4; x < W - 8; x += 9) { p.Rect(x, h - 9, 6, 4, 0x4F9A66); p.Rect(x + 1, h - 11, 4, 2, 0x6CB87F); p.Set(x + 2, h - 8, Pal.Red); } }
                    else if (Def.Roof == "heli") { p.Rect(c - 16, h - 8, 32, 3, 0x5E6883); p.Rect(c - 16, h - 9, 32, 1, Pal.Gold); p.Rect(c - 12, h - 5, 2, 3, 0x5E6883); p.Rect(c + 10, h - 5, 2, 3, 0x5E6883); }
                    else if (Def.Roof == "dish") { p.Rect(c, h - 9, 2, 5, 0x5E6883); for (int i = 0; i < 7; i++) p.Rect(c - 6 + i, h - 15 + i, 3, 2, 0xE6ECF6); p.Rect(c - 1, h - 13, 4, 1, 0x5E6883); }
                    else if (Def.Roof == "siren") p.Rect(c - 5, h - 8, 10, 4, 0x3A4266);
                    else if (Def.Roof == "sign") { p.Rect(c - 14, 1, 28, 10, 0x2A3052); p.Rect(c - 10, 11, 2, 2, 0x5E6883); p.Rect(c + 8, 11, 2, 2, 0x5E6883); for (int i = 0; i < 3; i++) Gfx.Icon(p, Def.Icon, c - 11 + i * 8, 4, i == 1 ? 0xFF9FAE : 0xFFE08A); }
                    if (Def.Roof != "heli" && W > 40) { int x = W - 20; if (Extra == 1) { p.Rect(x, 2, 11, 9, 0x8B6A50); p.Rect(x, 2, 11, 1, Pal.Snow1); p.Rect(x, 5, 11, 1, 0x5E4638); p.Rect(x + 1, 11, 1, 1, 0x5E6883); p.Rect(x + 9, 11, 1, 1, 0x5E6883); } else if (Extra == 2) { p.Rect(x, h - 11, 9, 6, 0xC6CEDC); p.Rect(x + 2, h - 10, 5, 4, 0x5E6883); snow(x, h - 12, 9, 1); } else if (Extra == 3) { p.Rect(x + 4, 0, 1, h - 5, 0x5E6883); p.Rect(x + 1, 2, 7, 1, 0x5E6883); p.Rect(x + 2, 5, 5, 1, 0x5E6883); } else if (Extra == 4) { p.Ball(x + 5, h - 9, 4.5, Pal.Snow1, Pal.Snow2, Pal.Snow3); p.Ball(x + 5, h - 14 + 0.5, 3, Pal.Snow1, Pal.Snow2, Pal.Snow3); p.Rect(x + 3, 0, 5, 1, Pal.Red); } else if (Extra == 5) { for (int i = 0; i < 14; i++) { int yy = h - 7 - i / 2; p.Rect(x - 2 + i, yy - 2, 1, 1, Pal.Snow1); p.Rect(x - 2 + i, yy - 1, 1, 3, i % 5 == 4 ? 0xBFD8F4 : 0x4F7CC8); } p.Rect(x + 9, h - 10, 1, 5, 0x5E6883); p.Rect(x, h - 6, 1, 1, 0x5E6883); } }
                    break;
            }
        }
        public bool Open(double hour)
        {
            if (Def.Hours == "H") return true; string[] a = Def.Hours.Split('-'); int o = int.Parse(a[0]), c = int.Parse(a[1]); return (hour >= o && hour < c) || hour + 24 < c;
        }
        /// 现在该有多少人：住家看作息，店铺看营业时间
        public double Load(double hour)
        {
            double cap = Math.Min(14, Rooms.Count * 0.95); if (Def.Hours == "H") return cap * (hour >= 18 || hour < 8 ? 0.85 : hour < 16 ? 0.35 : 0.6); return Open(hour) ? cap * 0.8 : cap * 0.1;
        }
        public Spot Pick(Rng v, int floor, bool sameRoom, Room cur, bool sleepy)
        {
            Spot best = null; double bs = -1; foreach (Room r in Rooms) { if (sameRoom && r != cur) continue; if (!sameRoom && r == cur && Rooms.Count > 1) continue; double rs = v.U(); foreach (Spot s in r.Spots) { if (s.User != null) continue; double q = rs + v.U() * 0.4 + (sleepy && s.Pose == 'L' ? 1.2 : 0) + (floor == r.F ? 0.12 : 0); if (q > bs) { bs = q; best = s; } } } return best;
        }
    }

    public class PersonLook { public int Skin, Hair, Coat, Pants, Cut; public char Uni; public int Age; /* 0 成人 1 孩子 2 老人 */ }

    public class Person : Body
    {
        public int Hold; bool run; public Person Foe; public PersonLook L = new PersonLook(); public Bld In; public int F; public double Up, LX; int tf; double tx, t, ph, speed, target; Spot spot; Room room; bool go, leaving; public bool Guest; Bld goal; char pose = 'S'; int chat;
        public Person(Scene s, double x) : base(s, x) { Roll('-', -1); speed = s.V.Range(12, 19); target = x; t = 0.1; }
        public Person(Scene s, Bld b, bool staff) : base(s, b.P.X + b.Door)
        {
            In = b; b.People.Add(this); Roll(staff ? b.Def.Uni : '-', staff ? 0 : -1); speed = s.V.Range(12, 19); Spot q = b.Pick(s.V, 0, false, null, Sleepy); if (q == null) { F = 0; LX = tx = b.Door; t = 1; return; } Take(q); F = q.R.F; Up = F * Bld.FH; LX = q.X; go = false; t = s.V.Range(1, 12);
        }
        bool Sleepy { get { double h = S.Hour; return In != null && (In.Def.Hours == "H" || In.Def.Icon == "bed") && (h >= 22 || h < 7); } }
        void Roll(char uni, int age) { L.Uni = uni; L.Age = age >= 0 ? age : D.Pick("person.age"); L.Skin = D.Pick("kid.skin"); L.Hair = L.Age == 2 ? 5 : D.Pick("kid.hair"); L.Coat = D.Pick("kid.coat"); L.Pants = S.V.Int(4); Hold = D.Pick("person.hold"); L.Cut = S.V.Int(4); }
        void Take(Spot q) { Free(); spot = q; room = q.R; q.User = this; tf = q.R.F; tx = q.X; go = true; }
        void Free() { if (spot != null) { spot.User = null; spot = null; } }
        public void Leave() { Free(); if (In != null) { In.People.Remove(this); X = In.P.X + LX; Y = S.Ground(X); In = null; } go = false; leaving = false; }
        public void Evacuate() { if (In == null || leaving) return; Free(); room = null; tf = 0; tx = In.Door; go = leaving = true; speed = 34; }
        public void RunTo(double x, double v) { target = x; speed = v; run = true; t = 0; goal = null; }
        public void Stand(double sec, char p) { t = sec; target = X; chat = p == 'W' ? 1 : 0; run = false; goal = null; }
        public void Visit(Bld b) { goal = b; t = 0; speed = 30; }
        public int Floor { get { return go || spot == null ? -99 : F; } }
        /// 大型地形上的人：换上职业的衣服，由外面指定位置和姿势
        public void Dress(char uni) { L.Uni = uni; L.Age = 0; Hold = 0; if (L.Hair == 5) L.Hair = 0; }
        public void Show(Pix c, int x, int y, int dir, char p) { X = x; Y = y; Dir = dir; pose = p; go = false; ph = S.T * (p == '1' || p == 'U' ? 7 : 4) + Slot; Draw(c, 0); }
        public void Seat(char p) { pose = p; }
        public override void Arrive(int dir) { WaitAt = null; t = 0; if (goal == null && (target - X) * dir < 20) target = X + dir * S.V.Range(20, 70); }
        public void Remove() { Free(); if (In != null) In.People.Remove(this); In = null; Gone = true; }
        public override void Shift(double d) { X -= d; target -= d; }

        public void Step(double dt)
        {
            if (Ride != null) { ph += dt * 6; return; } if (In == null && S.Giants.Count > 0 && S.GiantAt(X) != null) X = S.Bank(X);
            t -= dt; ph += dt * (go || In == null ? 8 : 5);
            if (In == null) { StepStreet(dt); return; } if (In.Dead) { Gone = true; return; } X = In.P.X + LX;
            if (go)
            {
                pose = '1'; double goalX = F != tf ? In.Shaft : tx;
                if (Math.Abs(Up - F * Bld.FH) > 0.01 || (F != tf && Math.Abs(LX - In.Shaft) < 0.6))
                {
                    double sp = In.ShaftKind == 1 ? 40 : In.ShaftKind == 0 ? 20 : 17, want = tf * Bld.FH, d = want - Up; pose = In.ShaftKind == 1 ? 'S' : 'U'; if (Math.Abs(d) <= sp * dt) { Up = want; F = tf; } else { Up += Math.Sign(d) * sp * dt; F = tf > Up / Bld.FH ? (int)Math.Floor(Up / Bld.FH) : (int)Math.Ceiling(Up / Bld.FH); if (F == tf) F = tf + (d > 0 ? -1 : 1); } if (In.ShaftKind == 1) In.Car = Up; return;
                }
                double dx = goalX - LX; if (Math.Abs(dx) <= speed * dt) { LX = goalX; if (F == tf) { go = false; if (leaving) { Leave(); t = 0; return; } t = 2 + D.Exp("person.stay"); } } else { LX += Math.Sign(dx) * speed * dt; Dir = dx > 0 ? 1 : -1; } return;
            }
            pose = spot == null ? 'S' : spot.Pose; if (spot != null && S.V.U() < dt * 0.15 && pose == 'S') Dir = -Dir; if (t > 0) return;
            bool closing = !In.Open(S.Hour) && L.Uni == '-' && !Guest; if (In.Party > 0) { pose = 'C'; t = 0.3; return; } int k = closing ? 2 : D.Pick("person.next"); if (Guest && k == 2) k = 1; if (Sleepy && pose == 'L') { t = 20; return; }
            if (k == 2) { Free(); room = null; tf = 0; tx = In.Door; go = leaving = true; return; }
            Spot q = In.Pick(S.V, F, k == 0 && room != null, room, Sleepy); if (q == null) q = In.Pick(S.V, F, false, null, Sleepy); if (q == null) t = 3; else Take(q);
        }
        void StepStreet(double dt)
        {
            if (run && t < -30) { run = false; speed = 15; }
            double d = target - X; if (X < -30 || X > S.W + 30) { Gone = true; return; }
            if (goal != null && goal.Dead) goal = null; if (goal != null) target = goal.P.X + goal.Door;
            Giant g; int side; double e = Edge(target, out g, out side); if (g != null)
            {
                t = 0; double q = e - X; if (Math.Abs(q) > 2.5) { WaitAt = null; pose = '1'; Move(dt, Math.Sign(q) * Math.Max(speed, 12)); return; }
                Move(dt, 0); Dir = side == 0 ? 1 : -1; pose = 'S'; Queue(g, side); return;
            }
            WaitAt = null; if (Math.Abs(d) > 1.5 && (run || t > -40)) { pose = '1'; Move(dt, Math.Sign(d) * speed); return; }
            Move(dt, 0); if (goal != null) { Bld b = goal; goal = null; In = b; b.People.Add(this); LX = b.Door; Up = 0; F = 0; Spot q = b.Pick(S.V, 0, false, null, Sleepy); if (q == null) { Leave(); t = 0; target = X + 40; } else Take(q); return; }
            if (t > 0) { pose = chat == 1 ? 'W' : 'S'; return; } chat = 0;
            switch (D.Pick("street.next"))
            {
                case 0: Bld best = null; double bd = 260; foreach (Prop p in S.Props) if (p.B != null && p.X + p.B.Door > S.VL + 10 && p.X + p.B.Door < S.VR + 20 && p.B.Open(S.Hour)) { double q = Math.Abs(p.X + p.B.Door - X) * S.V.Range(0.4, 1.4); if (q < bd && q > 8) { bd = q; best = p.B; } } goal = best; if (best == null) Stroll(); else t = 0; break;
                case 1: Stroll(); break;
                case 2: t = S.V.Range(2, 6); break;
                default: t = S.V.Range(3, 8); chat = 1; foreach (Person o in S.People) if (o != this && o.In == null && Math.Abs(o.X - X) < 40) { Dir = o.X > X ? 1 : -1; break; } break;
            }
        }
        void Stroll() { target = Math.Max(S.VL + 5, Math.Min(S.VR + 20, X + S.V.Range(-150, 170))); t = 0; }

        public void Draw(Pix c, int surfaceY)
        {
            int x = (int)Math.Round(X), y = In == null ? (int)Math.Round(Y) : surfaceY - (int)Math.Round(Up) - 1; if (In != null && F == In.F) y -= In.Def.Roof == "battle" ? 5 : 4; if (In == null) DrawHold(c, x, y, false); if (In != null && In.Dark > 0) c.Glow(x + Dir * 7, y - 12, 10, 0xFFF4C0, 0.9); if (In != null && spot != null && !go && pose == 'L') { DrawSleep(c, x, y); return; }
            Pix p = Sprite(); if (In != null && !go && pose == 'T') y -= 0; c.Draw(p, Dir > 0 ? x - 10 : x - 11, y - 28, Dir < 0); if (In == null) DrawHold(c, x, y, true);
        }
        /// 正拿在手里的东西；雨伞只在下得大时才撑，老人空手走路时拄拐杖
        int Held { get { if (In != null) return 0; if (Ride != null && Ride.G.Kind > 2 && Ride.G.Kind != 6) return Hold == 10 ? 10 : 0; if (Hold == 1 && S.Weather < 2) return L.Age == 2 ? 12 : 0; return Hold == 0 && L.Age == 2 ? 12 : Hold; } }
        /// 手的位置（精灵坐标，面朝右）。手臂和物品都从这一个点推出来，所以不会脱开
        void Grip(int held, int by, int body, out int hx, out int hy)
        {
            bool kid = L.Age == 1; switch (held)
            {
                case 1: hx = 15; hy = by + 2; break; case 2: hx = 13; hy = by + body - 2; break; case 3: case 8: hx = 15; hy = by + 2; break; case 4: hx = 15; hy = by + (kid ? 2 : 4); break;
                case 5: hx = 15; hy = by - 1; break; case 6: hx = 16; hy = by + (kid ? 1 : 5); break; case 7: hx = 5; hy = by + (kid ? 2 : 5); break; case 9: hx = 14; hy = by + 2; break; case 11: hx = 16; hy = by + 2; break;
                case 12: hx = 15; hy = by + 4; break; case 20: hx = 6; hy = by + 1; break; case 21: hx = 15; hy = by + 4; break; default: hx = 10; hy = by + body - 1; break;
            }
        }
        /// 街上带的东西。front=false 画在人后面，true 画在人前面
        void DrawHold(Pix c, int x, int y, bool front)
        {
            int k = Held; if (k == 0) return; int d = Dir, leg = L.Age == 1 ? 5 : L.Age == 2 ? 7 : 8, body = L.Age == 1 ? 5 : 8, by = 29 - leg - body, hx, hy, col = Pal.Coat[(L.Coat + 2) % 7], dark = Pix.Mix(col, 0x201C40, 0.28), f = (int)ph % 2; Grip(k, by, body, out hx, out hy);
            Action<int, int, int, int, int> R = delegate(int lx, int ly, int w, int h, int rgb) { c.Rect(d > 0 ? x - 10 + lx : x + 10 - lx - w + 1, y - 28 + ly, w, h, rgb); }; Func<int, int> SX = delegate(int lx) { return x + d * (lx - 10); };
            if (front) { if (k == 2) { R(hx - 1, hy + 2, 1, 2, 0x5E6883); R(hx + 2, hy + 2, 1, 2, 0x5E6883); int top = hy + 3, h = Math.Max(3, 28 - top); R(hx - 2, top, 6, h, col); R(hx - 2, top, 6, 1, Pal.Cream); R(hx + 3, top, 1, h, dark); } return; }
            switch (k)
            {
                case 1: R(hx, by - 14, 1, hy + 5 - by + 14, 0x4A4560); R(hx - 1, hy + 4, 1, 1, 0x4A4560); for (int i = 0; i < 5; i++) R(hx - 4 - i * 2 + (i == 4 ? 1 : 0), by - 18 + i, 9 + i * 4 - (i == 4 ? 2 : 0), 1, i == 0 ? Pal.Snow1 : i % 2 == 1 ? col : Pix.Mix(col, 0x201C40, 0.15)); break;
                case 3: R(hx, hy - 3, 2, 4, 0x2A3050); R(hx, hy - 3, 1, 3, 0x9FD8F0); c.Glow(SX(hx), y - 28 + hy - 2, 5, 0x9FD8F0, 0.6); break;
                case 4: { int dc = new int[] { 0x9A6A45, 0xE9E2D8, 0x4A4458, 0xD9A05A }[L.Pants]; R(23, 21, 9, 4, dc); R(30, 18, 5, 5, dc); R(34, 20, 2, 2, Pix.Mix(dc, 0xFFFFFF, 0.3)); c.Set(SX(33), y - 28 + 19, Pal.Ink); R(30, 17, 1, 2, Pix.Mix(dc, 0x201C40, 0.3)); R(23 + f, 25, 2, 3, dc); R(30 - f, 25, 2, 3, dc); R(22, 19 - f, 1, 3, dc); R(30, 22, 2, 1, Pal.Red); int mx = SX((hx + 31) / 2), my = y - 28 + (hy + 22) / 2 + 2; c.Line(SX(hx + 1), y - 28 + hy + 1, mx, my, Pal.Red, 235); c.Line(mx, my, SX(30), y - 28 + 22, Pal.Red, 235); break; }
                case 5: { int sway = (int)Math.Round(Math.Sin(S.T * 1.6 + L.Pants) * 2), bx = SX(hx) + sway, bb = y - 28 + by - 17; c.Line(SX(hx), y - 28 + hy, bx, bb + 5, 0xE8ECF6, 200); c.Ball(bx + 0.5, bb, 5, Pix.Mix(col, 0xFFFFFF, 0.4), col, dark); c.Set(bx, bb + 5, dark); break; }
                case 6: c.Line(SX(hx + 1), y - 28 + hy + 1, SX(21), y - 28 + 19, 0x5E6883); c.Line(SX(hx + 1), y - 28 + hy, SX(21), y - 28 + 18, 0x5E6883); R(20, 17, 12, 6, col); R(20, 22, 12, 1, dark); R(26, 12, 6, 5, dark); R(25, 13, 1, 4, dark); R(22, 15, 3, 2, 0xF3CBA9); R(22, 23, 1, 3, 0x5E6883); R(29, 23, 1, 3, 0x5E6883); R(21, 25, 3, 3, Pal.Ink); R(28, 25, 3, 3, Pal.Ink); break;
                case 7: { int ch = L.Age == 1 ? 4 : 6, top = 27 - ch; R(-3, top, 7, ch, col); R(-3, top + ch / 2, 7, 1, dark); R(-3, top, 7, 1, Pix.Mix(col, 0xFFFFFF, 0.3)); R(-2, 27, 1, 1, Pal.Ink); R(2, 27, 1, 1, Pal.Ink); c.Line(SX(hx), y - 28 + hy + 1, SX(2), y - 28 + top - 1, 0xB8C2D8); c.Line(SX(hx + 1), y - 28 + hy + 1, SX(3), y - 28 + top - 1, 0x5E6883); break; }
                case 8: R(hx, hy - 3, 3, 5, 0xF4F7FC); R(hx, hy - 1, 3, 1, 0x9A6A45); { double q = S.T * 0.8 % 1; c.Blend(SX(hx + 1), y - 28 + hy - 5 - (int)(q * 4), 0xFFFFFF, (int)(190 * (1 - q))); } break;
                case 9: R(hx, by - 13, 1, 40 - by, Pal.Cream); R(hx + 1, by - 13, 1, 40 - by, col); R(hx + 1, by - 14, 2, 1, col); break;
                case 10: R(3, by, 5, L.Age == 1 ? 5 : 7, col); R(3, by, 5, 1, Pix.Mix(col, 0xFFFFFF, 0.3)); R(4, by + 3, 3, 1, dark); R(4, by - 2, 4, 2, 0xC99A66); break;
                case 11: R(hx + 1, hy - 3, 1, 31 - hy, 0x8A5A3C); R(hx, 26, 3, 1, 0x5E6883); break;
                case 12: R(hx, hy - 1, 2, 1, 0x8A5A3C); R(hx + 1, hy - 1, 1, 29 - hy, 0x8A5A3C); break;
                case 20: R(-1, by, 8, 9, 0xC99A66); R(0, by - 1, 6, 1, 0xC99A66); R(5, by - 1, 3, 2, 0x9A6A45); R(1, by + 4, 3, 3, Pal.Gold); break;
                case 21: R(16, by, 8, 7, 0xC99A66); R(16, by, 8, 1, 0xDDB27E); R(19, by, 2, 7, Pal.Red); break;
            }
        }
        void DrawSleep(Pix c, int x, int y) { int sk = Art.Skins[L.Skin], hr = Art.Hairs[L.Hair]; c.Rect(x - 8, y - 10, 6, 5, sk); c.Rect(x - 8, y - 11, 6, 2, hr); c.Rect(x - 5, y - 8, 1, 1, Pal.Ink); c.Rect(x - 3, y - 8, 1, 1, Pal.Ink); double q = (S.T * 0.5 + x * 0.1) % 1; c.Blend(x + (int)(q * 5), y - 12 - (int)(q * 7), 0xFFFFFF, (int)(200 * (1 - q))); c.Blend(x + 1 + (int)(q * 5), y - 12 - (int)(q * 7), 0xFFFFFF, (int)(200 * (1 - q))); }
        Pix Sprite()
        {
            Pix p = new Pix(22, 31); int skin = Art.Skins[L.Skin], hair = Art.Hairs[L.Hair], coat = Pal.Coat[L.Coat], coatD = Pal.CoatD[L.Coat], pants = new int[] { 0x46618F, 0x6E4A3B, 0x474D66, 0x32594C }[L.Pants], hat = -1;
            switch (L.Uni) { case 'c': coat = 0xF4F7FC; coatD = 0xC6D0E0; hat = 0xFFFFFF; break; case 'd': case 'l': coat = 0xF4F7FC; coatD = 0xBFD6DE; pants = 0x5C8F9C; break; case 'p': coat = 0x34508A; coatD = 0x263A68; pants = 0x2C3454; hat = 0x263A68; break; case 'f': coat = 0xC9923A; coatD = 0x9A6B2C; pants = 0x5A4A46; hat = Pal.Red; break; case 'm': coat = 0xE58A48; coatD = 0xB5662F; hat = Pal.Gold; break; case 's': coat = 0x3E4666; coatD = 0x2C3350; pants = 0x343B58; break; case 'n': coat = 0x8E5A3C; coatD = 0x6B4230; pants = 0x6B4230; break; case 'k': coat = Pal.Green; coatD = Pal.GreenD; pants = Pal.RedD; hat = Pal.Red; break; case 'z': coat = 0x3A3A48; coatD = 0x26262F; pants = 0x26262F; hat = 0x26262F; break; case 'r': coat = 0x4A78A8; coatD = 0x365A80; hat = 0xD9B36A; break; case 'g': coat = 0x4A4F6E; coatD = 0x363A54; hat = 0x363A54; break; case 't': coat = Pal.Teal; coatD = Pal.TealD; pants = 0x3A4060; break; }
            int leg = L.Age == 1 ? 5 : L.Age == 2 ? 7 : 8, body = L.Age == 1 ? 5 : 8, hd = L.Age == 1 ? 6 : 7, fy = 29; double sw = Math.Sin(ph); bool sit = pose == 'T' && !go; if (sit) leg = 5; int by = fy - leg - body, hy = by - hd;
            if (pose == 'R' || pose == '1' || pose == 'U') { int s = (int)Math.Round(sw * 2.2); p.Rect(9 - s, by + body, 2, leg - (s > 0 ? 1 : 0), Pix.Mix(pants, 0x1A1830, 0.3)); p.Rect(11 + s, by + body, 2, leg - (s < 0 ? 1 : 0), pants); p.Rect(9 - s, fy - 1 - (s > 0 ? 1 : 0), 3, 1, 0x3A2A34); p.Rect(11 + s, fy - 1 - (s < 0 ? 1 : 0), 3, 1, 0x3A2A34); }
            else if (sit) { p.Rect(9, by + body, 7, 2, pants); p.Rect(14, by + body, 2, leg, pants); p.Rect(14, fy - 1, 3, 1, 0x3A2A34); }
            else { p.Rect(8, by + body, 2, leg, Pix.Mix(pants, 0x1A1830, 0.25)); p.Rect(11, by + body, 2, leg, pants); p.Rect(8, fy - 1, 3, 1, 0x3A2A34); p.Rect(11, fy - 1, 3, 1, 0x3A2A34); }
            p.Rect(8, by, 6, body, coat); p.Rect(8, by, 1, body, coatD); p.Rect(8, by + body - 1, 6, 1, coatD); if (L.Uni == 's') { p.Rect(11, by, 2, 4, 0xF4F7FC); p.Rect(12, by + 1, 1, 3, Pal.Red); } if (L.Uni == 'a') p.Rect(10, by + 2, 4, body - 2, Pal.GreenD); if (L.Uni == 'n' || L.Cut == 3 && L.Age != 1 && L.Uni == '-') p.Rect(8, by + body, 6, Math.Max(1, leg - 4), coat);
            p.Rect(8, hy, 7, hd, skin); p.Rect(8, hy, 7, 2, hair); p.Rect(8, hy, 2, L.Cut == 0 ? 3 : 5, hair); if (L.Cut == 1) p.Rect(7, hy + 1, 2, hd + 2, hair); if (L.Cut == 2) p.Rect(9, hy - 2, 3, 2, hair); if (L.Uni == 'n') p.Rect(8, hy, 7, 2, skin); if (L.Uni == 'z') p.Rect(10, hy + 2, 5, 2, 0x15182B); p.Set(11, hy + 3, L.Uni == 'z' ? 0xFFFFFF : Pal.Ink); p.Set(13, hy + 3, Pal.Ink); p.Set(12, hy + 5, Pix.Mix(skin, 0xA04040, 0.5)); if (L.Age == 2 && L.Cut > 1) p.Rect(10, hy + 5, 5, 3, 0xE8ECF6);
            if (hat >= 0) { if (L.Uni == 'c') p.Rect(8, hy - 3, 7, 4, hat); else if (L.Uni == 'k') { p.Rect(8, hy - 1, 7, 2, hat); p.Rect(7, hy - 3, 5, 2, hat); p.Rect(5, hy - 2, 2, 2, Pal.Snow1); } else { p.Rect(8, hy - 1, 7, 2, hat); p.Rect(L.Uni == 'r' ? 6 : 12, hy + 1, L.Uni == 'r' ? 11 : 5, 1, hat); } } else if (In == null && L.Age != 1) p.Rect(8, by, 6, 1, Pal.Coat[(L.Coat + 3) % 7]);
            int ay = by + 1, held = Held; if (held > 0 && held != 10)
            {
                int gx, gy; Grip(held, by, body, out gx, out gy); int sx0 = gx < 9 ? 9 : 11; p.Line(sx0, by + 1, gx, gy, coatD); p.Line(sx0, by + 2, gx, gy + 1, coatD); if (held == 21 || held == 6) p.Line(9, by + 3, gx, gy + 1, coatD); p.Rect(gx, gy, 2, 2, skin); if (pose == 'W' && gx < 9) { int m = sw > 0 ? 1 : 0; p.Rect(12, ay + 2, 5, 2, coatD); p.Rect(16, ay + 1 + m, 2, 2, skin); }
            }
            else switch (pose) { case 'W': int m = sw > 0 ? 1 : 0; p.Rect(12, ay + 2, 5, 2, coatD); p.Rect(16, ay + 1 + m, 2, 2, skin); break; case 'C': int u = sw > 0 ? 2 : 0; p.Rect(6, by - 3 - u, 2, 6 + u, coatD); p.Rect(14, by - 3 - (2 - u), 2, 6 + 2 - u, coatD); p.Rect(6, by - 5 - u, 2, 2, skin); p.Rect(14, by - 7 + u, 2, 2, skin); break; case 'T': case 'H': p.Rect(12, ay + 3, 5, 2, coatD); p.Rect(16, ay + 3, 2, 2, skin); break; case 'U': p.Rect(12, by - 2 + (sw > 0 ? 2 : 0), 2, 5, coatD); break; case '1': case 'R': int a = (int)Math.Round(sw * 2); p.Rect(10 + a, ay + 1, 2, body - 3, coatD); p.Rect(10 + a, ay + body - 2, 2, 1, skin); break; default: p.Rect(10, ay + 1, 2, body - 3, coatD); p.Rect(10, ay + body - 2, 2, 1, skin); break; }
            return p.Outline(120);
        }
    }
    public class Car { public Giant At; public int Side; public Carrier Boat; /* 在哪片水边等渡轮，或已经在哪条船上 */ public Piece P; public Pix S; public double X, Y, V, StopX = double.NaN, StopT; public int Dir, Seed; public bool Held; }
    public class Flyer { public Piece P; public Pix S; public double X, Y, V, T; public int Dir; }
    public class Nook { public int Kind, W, Seed; public double X; }
}
