// 城市引擎：把数据库组合成多层建筑，并让居民在楼层、地下和街道之间流动
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public class Spot { public Room R; public int X, Dir; /* 用这件家具时面朝哪边，0 表示随意 */ public char Pose; public Person User, Owner; public string Name = ""; }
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
        public string Mat; // 外墙材料。能换色的建筑从一组柔和的颜色里挑，并和左边那栋错开
        static readonly string[] Paint = { "农舍 wood plasty barnr elfw plastw", "独栋小楼 plasty plastb plastg plastp plastw", "联排住宅 brickr plasty plastb plastg plastp", "别墅 plastw plasty plastb brickg plastg", "公寓楼 brickb plasty brickr plastg plastb", "高层住宅 plastw plasty plastb plastp plastg", "学生宿舍 plastb brickr plasty plastg plastw", "酒店 plasty plastw plastp brickr plastb", "写字楼 glass marble plastw brickg glass", "面包店 plasty plastp wood plastw plastg", "咖啡馆 brickr wood plastg plasty plastb", "餐厅 brickb brickr plasty plastw wood", "便利店 plastw plastb plastg plasty plastp", "健身中心 plastb plastw brickg plastg plasty", "停车楼 concr plastw brickg concr plastb", "幼儿园 plasty plastp plastb plastg plastw", "五金店 brickg brickr plastb wood plasty", "书店 brickg wood brickr plastg plasty", "服装店 plastp plastw plastb plasty brickg", "玩具店 plasty plastp plastb plastg brickr" };
        static string Coat(BldDef d, string beside) { int k = D.Pick("bld.paint"); foreach (string l in Paint) { string[] a = l.Split(' '); if (a[0] != d.Name) continue; for (int i = 0; i < 5; i++) { string m = a[1 + (k + i) % 5]; if (m != beside) return m; } } return d.Mat; }
        public const int FH = 29; public BldDef Def; public int W, F, BF, Shaft, ShaftKind, View, Door, RoofH, Seed, Extra; public bool Dead, Inited; public List<Room> Rooms = new List<Room>(); public List<Person> People = new List<Person>(); public Pix Upper, Lower, Over; public Prop P; public double Car, Dark, Party, Fire; public int FireF, FireX; // Car：电梯轿厢高度
        /// 电梯：只有一个轿厢，最多坐两个人。人在门口按了才来，顺路的一起接，进出时停着等
        public const int Lift = 2; public readonly List<Person> Riders = new List<Person>(); int to, way = 1; double hold, held;
        /// 屋顶地面比楼板高几格，最后一层慢慢抬上去，不会到了才跳一下
        public double Raise(double up) { return RoofTop ? (Def.Roof == "battle" ? 5 : 4) * Math.Max(0, Math.Min(1, up / FH - F + 1)) : 0; }
        /// 轿厢正停在这一层
        public bool At(int f) { return to == f && Car == f * FH; }
        /// 门开着、下来的人已经走开、还有空位
        public bool Boards(int f) { return At(f) && hold < 0.7 && Riders.Count < Lift; }
        public void StepLift(double dt)
        {
            if (ShaftKind != 1 || F + BF < 2) return; Riders.RemoveAll(delegate(Person p) { return p.Gone || p.In != this || p.InLift == 0; });
            double want = to * FH; if (Car != want) { Car = Math.Abs(want - Car) <= 40 * dt ? want : Car + Math.Sign(want - Car) * 40 * dt; if (Car == want) { hold = 1.1; held = 0; } return; }
            hold -= dt; held += dt; if (hold > 0 || People.Count == 0) return; foreach (Person p in Riders) if (p.InLift == 1) return;
            if (Riders.Count > 0 && Riders.Count < Lift && held < 4) foreach (Person p in People) if (p.Coming) return; // 有人正走过来，等他一下
            int next; if (Seek(way, out next) || Seek(-way, out next)) { way = next > to ? 1 : -1; to = next; }
        }
        /// 朝一个方向找下一站：先停最近的（要下的人、同方向等着的人），没有就去最远那个等着往回走的人那里
        bool Seek(int dir, out int next)
        {
            int near = 999, far = 0; foreach (Person p in Riders) { int d = (p.Goal - to) * dir; if (d > 0) near = Math.Min(near, d); }
            if (Riders.Count < Lift) foreach (Person p in People) if (p.Calls) { int d = (p.F - to) * dir; if (d <= 0) continue; if ((p.Goal - p.F) * dir > 0) near = Math.Min(near, d); else far = Math.Max(far, d); }
            int go = near < 999 ? near : far; next = to + go * dir; return go > 0;
        }
        public static readonly string[] Views = { "剖面", "落地窗", "普通窗" };

        public Bld(BldDef d, int maxF, int maxB, Rng g, int room = 999, int same = 0, string beside = null)
        {
            Def = d; Seed = g.Int(100000); Mat = Coat(d, beside); double[] q = { 0, 0.34, 0.67, 1 }; double k = q[D.Pick("bld.height")]; int hi = Math.Min(d.F1, maxF), lo = Math.Min(d.F0, hi); F = lo + (int)Math.Round((hi - lo) * k); if (same > 0) F = Math.Max(lo, Math.Min(hi, same)); /* 同一排楼一样高 */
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
            // 随机起点循环取家具，放得下就放，间隙随机。家具左右两种摆法各一半，给人留的空位跟着换边
            int x = r.X + 2 + (r.F == 0 && r.X < 20 ? 0 : g.Int(3)), end = r.X + r.W - 2, i = g.Int(r.Def.Pieces.Length), miss = 0; HashSet<string> used = new HashSet<string>();
            int clear = r.F == 0 && !Rooms.Exists(delegate(Room o) { return o.F == 0; }) ? r.X + 9 + 14 : -99; // 进门这一小块不设座位和站位，免得有人长时间被门框切成两半；摆设照放
            while (x < end - 4)
            {
                if (miss >= r.Def.Pieces.Length) { if (x >= clear) break; x += 2; miss = 0; }
                Piece p = CityData.Pieces[r.Def.Pieces[i++ % r.Def.Pieces.Length]]; int pre = p.Dx < 0 ? 5 : 0; if (x + pre + p.W > end || p.Pose != 'N' && Math.Max(Spot0(p, x, pre, false), Spot0(p, x, pre, true)) < clear || (used.Contains(p.Name) && miss < r.Def.Pieces.Length / 2)) { miss++; continue; }
                miss = 0; used.Add(p.Name); bool flip = Pix.Hash(x, r.F * 31 + r.Items.Count, Seed) < 0.5; if (p.Pose != 'N' && Spot0(p, x, pre, flip) < clear) flip = !flip; if (flip) p = p.Mirror(); Placed q = new Placed(); q.P = p; q.X = flip ? x : x + pre; r.Items.Add(q); if (p.Pose != 'N') { Spot s = new Spot(); s.R = r; s.X = q.X + p.Dx; s.Dir = flip ? -1 : 1; s.Name = p.Name; s.Pose = p.Pose; r.Spots.Add(s); } x += pre + p.W + 2 + g.Int(5);
            }
            if (r.Spots.Count == 0) { Spot s = new Spot(); s.R = r; s.X = Math.Min(Math.Max(r.X + r.W / 2, clear), r.X + r.W - 6); s.Pose = 'S'; r.Spots.Add(s); }
        }
        /// 家具放在 x 处、朝左或朝右摆时，人会待在哪一格
        static int Spot0(Piece p, int x, int pre, bool flip) { if (flip) return x + p.Mirror().Dx; return x + pre + p.Dx; }
        int RoofHeight() { switch (Def.Roof) { case "gable": case "barn": return Math.Min(30, W / 4 + 6); case "dome": return 26; case "spire": return 50; case "pagoda": return 20; case "saw": return 14; case "battle": return 14; case "arc": return 16; case "light": return 18; case "blades": return 26; case "crane": return 44; case "colum": return 18; case "clock": return 26; case "tank": return 22; case "tower": return 34; case "stack": return 40; case "scope": return 24; case "canopy": return 10; default: return 16; } }

        void Draw(Rng g)
        {
            int hh = F * FH + RoofH; Upper = new Pix(W, hh); Over = new Pix(W + 6, hh); string mat = Mat; int dk = Gfx.Dark(mat);
            for (int f = 0; f < F; f++) Floor(Upper, f, hh - f * FH, mat); if (BF > 0) { Lower = new Pix(W, BF * FH + 3); for (int f = -1; f >= -BF; f--) Floor(Lower, f, -f * FH, "concr"); Lower.Rect(0, BF * FH, W, 3, 0x5C6684); Lower.Rect(0, BF * FH, W, 1, 0x8C96B2); }
            Roof(Upper, mat, g);
            // 外立面：留出窗洞，人在屋里走动时透过窗户看得到
            if (View > 0) for (int f = 0; f < F; f++)
                {
                    int fy = hh - f * FH, ww = f == 0 ? 20 : View == 1 ? 17 : 10, step = f == 0 ? 23 : View == 1 ? 20 : 16, wt = f == 0 || View == 1 ? 28 : 26, /* 窗子高到天花板下，戴帽子的人站在窗前也是完整的 */ wb = f == 0 ? (View == 1 ? 3 : 7) : View == 1 ? 5 : 8; int cnt = Math.Max(1, (W - 6) / step), off = (W - cnt * step + step - ww) / 2; bool[] glass = f == 0 ? Shopfront() : null;
                    for (int y = fy - FH; y < fy; y++) for (int x = 0; x < W; x++)
                        {
                            int h = fy - y, u = x - off; bool door = f == 0 && x >= Door - 6 && x <= Door + 5, hole = door ? h <= 27 : f == 0 ? glass[x] && h <= wt && h > wb : u >= 0 && u < cnt * step && u % step < ww && h <= wt && h > wb;
                            if (!hole) { Over.Set(x + 3, y, Gfx.Wall(mat, x, y, Seed)); continue; }
                            bool edge = !door && (f == 0 ? !glass[x - 1] || !glass[x + 1] : u % step == 0 || u % step == ww - 1); edge |= !door && (h == wt || h == wb + 1); if (edge) Over.Set(x + 3, y, h == wb + 1 ? Pal.Snow2 : Pix.Mix(dk, 0x2A2038, 0.35)); else if (f > 0 && u % step == ww / 2 && View == 2) Over.Set(x + 3, y, Pix.Mix(dk, 0x2A2038, 0.2));
                        }
                }
            for (int f = 1; f <= F; f++) for (int x = 0; x < W; x++) if ((View == 0 || f == F) && (f == F || F + BF < 2 || Math.Abs(x - Shaft) > 5)) Over.Set(x + 3, hh - f * FH, Gfx.Dark(mat)); for (int y = RoofH; y < hh; y++) { Over.Set(3, y, dk); Over.Set(W + 2, y, dk); Over.Set(4, y, Gfx.Light(mat)); Over.Set(W + 1, y, Gfx.Light(mat)); }
            int gy = hh; // 门框、雨棚、招牌
            int wood = Entrance(gy);
            if (Def.Roof == "awn") { int[] ac = { Pal.Red, Pal.Green, Pal.Blue, Pal.GoldD, Pal.Purple }; int a = ac[Seed % 5]; for (int x = 0; x < W + 4; x++) for (int y = 0; y < 5; y++) if (y < 4 || x / 4 % 2 == 0) Over.Set(x + 1, gy - FH - 3 + y, x / 4 % 2 == 0 ? a : Pal.Snow1); }
            if (Def.Icon != "-") { int sx = Math.Min(W - 14, Door + 12), sy = gy - FH - 8; Over.Rect(sx, sy, 13, 9, 0x2A3052); Over.Rect(sx, sy, 13, 1, Pal.Snow1); Gfx.Icon(Over, Def.Icon, sx + 4, sy + 2, 0xFFE08A); }
            Over.Outline(80); Leaf(wood, gy);
        }
        /// 底层的橱窗：让开门的位置，在门两边各自排匀，不会被门切掉一半
        bool[] Shopfront()
        {
            bool[] g = new bool[W + 1]; for (int k = 0; k < 2; k++) { int a = k == 0 ? 4 : Door + 10, len = (k == 0 ? Door - 10 : W - 4) - a; if (len < 8) continue; int n = Math.Max(1, (len + 4) / 23), w = Math.Min(22, (len - (n - 1) * 4) / n), o = a + (len - n * w - (n - 1) * 4) / 2; for (int i = 0; i < n; i++) for (int x = 0; x < w; x++) g[o + i * (w + 4) + x] = true; } return g;
        }
        /// 门在临街的那一面，屋里的人都在门后面：门框、门扇、把手一律画在人前面，只有玻璃的底色垫在人后面。横档高过最高的帽子，隔着玻璃看人是完整的
        int Entrance(int gy)
        {
            int c = new int[] { 0x8A5A3C, 0xA8434C, 0x3F7A58, 0x3F6A94, 0x5E6883 }[Mat == "glass" || Mat == "marble" || Mat == "concr" ? 4 : Seed % 4]; c = Pix.Mix(c, Gfx.Dark(Mat), 0.28); /* 往外墙的色调靠一点 */ int lt = Pix.Mix(c, 0xFFFFFF, 0.28), x0 = Door - 6;
            for (int y = 1; y < 28; y++) for (int x = 0; x < 12; x++) Upper.Blend(x0 + x, gy - y, 0xDDF0FA, 70);
            x0 += 3; Over.Rect(x0 - 2, gy - 28, 2, 28, c); Over.Rect(x0 - 2, gy - 28, 1, 28, lt); Over.Rect(x0 + 12, gy - 28, 2, 28, c); Over.Rect(x0 - 2, gy - 29, 16, 2, c); Over.Rect(x0 - 2, gy - 29, 16, 1, lt); return c;
        }
        void Leaf(int c, int gy)
        {
            int lt = Pix.Mix(c, 0xFFFFFF, 0.28), x0 = Door - 3; for (int y = 5; y < 25; y++) for (int x = 1; x < 11; x++) if ((x + y) % 13 < 2) { Over.Erase(x0 + x, gy - y); Over.Blend(x0 + x, gy - y, 0xFFFFFF, 30); } // 玻璃上斜斜的反光
            Over.Rect(x0, gy - 25, 12, 1, lt); Over.Rect(x0, gy - 24, 1, 24, c); Over.Rect(x0 + 11, gy - 24, 1, 24, c); Over.Rect(x0 + 1, gy - 4, 10, 3, c); Over.Rect(x0 + 1, gy - 4, 10, 1, lt); Over.Rect(x0 + 9, gy - 13, 1, 4, Pal.Gold);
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
                int s = Shaft - 5, open = f == F - 1 ? 2 : 0; p.Rect(s, top + open, 11, FH - open, 0x565E7C); // 井道上下贯通，只有顶层封口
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
    }

    public class PersonLook { public int Skin, Hair, Coat, Pants, Cut; public char Uni; public int Age; /* 0 成人 1 孩子 2 老人 */ }

    public partial class Person : Body
    {
        public int Hold; bool run; public Person Foe; public PersonLook L = new PersonLook(); public KidLook Kl; /* 从街上进来的小孩：进屋后还是原来那身打扮 */ public Bld In; public int F; public double Up, LX; int tf; double tx, t, ph, speed, target; Spot spot; Room room; bool go, leaving; public bool Guest; Bld goal; char pose = 'S'; int chat;
        void Roll(char uni, int age) { L.Uni = uni; L.Age = age >= 0 ? age : D.Pick("person.age"); L.Skin = D.Pick("kid.skin"); L.Hair = L.Age == 2 ? 5 : D.Pick("kid.hair"); L.Coat = D.Pick("kid.coat"); L.Pants = S.V.Int(4); Hold = D.Pick("person.hold"); L.Cut = S.V.Int(4); }
        /// 大型地形上的人：换上职业的衣服，由外面指定位置和姿势
        public void Dress(char uni) { L.Uni = uni; L.Age = 0; Hold = 0; if (L.Hair == 5) L.Hair = 0; }
        public void Show(Pix c, int x, int y, int dir, char p) { X = x; Y = y; Dir = dir; pose = p; go = false; ph = S.T * (p == '1' || p == 'U' ? 7 : 4) + Slot; Draw(c, 0); }
        public void Seat(char p) { pose = p; }
        public override void Shift(double d) { X -= d; target -= d; }

        public void Draw(Pix c, int surfaceY)
        {
            int x = (int)Math.Round(X), y = In == null ? (int)Math.Round(Y) : surfaceY - (int)Math.Round(Up + In.Raise(Up)) - 1, al = (int)(255 * Math.Max(0, Math.Min(1, Fade))); if (al <= 0) return; if (al > 127) Things(c, x, y, surfaceY, false); if (In != null && In.Dark > 0) c.Glow(x + Dir * 7, y - 12, 10, 0xFFF4C0, 0.9); if (In != null && spot != null && !go && pose == 'L') { DrawSleep(c, x, y); return; }
            Pix p = Sprite(); if (In != null && !go && pose == 'T') y -= 0; c.Draw(p, Dir > 0 ? x - 10 : x - 11, y - 28, Dir < 0, false, al); if (al > 127) Things(c, x, y, surfaceY, true);
        }
        /// 所有的小孩都是这一套画法：街上玩的、屋里的、跟着大人走的、坐在车厢里的。从街上进来的带着原来那身打扮，其余的由长相推出帽子和围巾
        KidLook Garb()
        {
            if (Kl != null) return Kl; KidLook k = new KidLook(); int q = L.Skin + L.Hair * 5 + L.Coat * 30 + L.Pants * 240 + L.Cut * 960; k.Skin = L.Skin; k.Hair = L.Hair; k.Coat = L.Coat; k.Pants = L.Pants; k.Cut = L.Cut % 3; k.Hat = Lot("kid.hat", q, 6); k.Scarf = Lot("kid.scarf", q, 7); return k;
        }
        Pix Child()
        {
            Pose k; switch (pose) { case '1': case 'R': case 'U': k = Pose.Walk; break; case 'T': k = go ? Pose.Stand : Pose.Sit; break; case 'C': k = Pose.Cheer; break; case 'W': k = Pose.Wave; break; case 'H': k = Pose.Push; break; case 'D': case 'J': k = Pose.Bow; break; case 'B': k = Pose.Cry; break; case 'G': k = Pose.Kneel; break; default: k = Pose.Stand; break; }
            KidLook g = Garb(); if (pose == 'L') { KidLook b = new KidLook(); b.Skin = g.Skin; b.Hair = g.Hair; b.Cut = g.Cut; b.Coat = g.Coat; b.Pants = g.Pants; b.Scarf = 4; b.Hat = 4; g = b; } // 睡觉时摘了帽子
            int held = Held, hx = -1, hy = -1; if (held > 0 && held != 10) { Grip(held, 19, 5, out hx, out hy); hx += 5; hy++; }
            bool sad = k == Pose.Bow || k == Pose.Cry || k == Pose.Kneel; Pix s = Art.Kid(g, k, k == Pose.Push || k == Pose.Wave || k == Pose.Cheer ? (Beat ? 1.5 : -1.5) : ph, S != null && (S.T + Slot) % 3.4 < 0.14, !sad, hx, hy);
            Pix p = new Pix(22, 31); for (int y = 0; y < 31; y++) for (int x = 0; x < 22; x++) p.P[y * 22 + x] = s.P[(y + 1) * s.W + x + 5]; return p; // 脚底和身体中线对到大人的格子上
        }
        /// 随身的东西进屋也带着：走动时拿在手里，坐下或忙起来就放在脚边。在屋里不画到墙和楼板外面去
        void Things(Pix c, int x, int y, int surfaceY, bool front)
        {
            if (In == null) { DrawHold(c, x, y, front); return; } if (Carry == 0) return; bool own = !Between; if (own) { int w = Math.Max(1, In.W - 4), b = surfaceY - F * Bld.FH; int[] t = new int[w], e = new int[w]; for (int i = 0; i < w; i++) { t[i] = b - (F < In.F ? Bld.FH - 2 : 60); e[i] = b; } c.Mask(In.P.X + 2, t, e); }
            if (!Busy || Hold == 10) DrawHold(c, x, y, front); else if (!front) DrawHold(c, x, y, false, true); if (own) c.NoMask();
        }
        /// 在屋里腾出手来做事
        bool Busy { get { return In != null && !go && InLift == 0 && pose != 'S'; } }
        /// 牵着狗、推着车、拿着气球的人不上下楼
        bool Bulky { get { return Hold >= 4 && Hold <= 6 || Hold == 24; } }
        /// 正拿在手里的东西
        int Held { get { int k = Carry; return k != 10 && Busy ? 0 : k; } }
        /// 随身带着的东西；雨伞只在下得大时才撑，老人空手走路时拄拐杖
        int Carry { get { if (In == null && (pose == 'B' || pose == 'G' || pose == 'J')) return 0; if (Ride != null && Ride.G.Kind > 2 && Ride.G.Kind != 6) return Hold == 10 ? 10 : 0; if (Hold == 1 && S.Weather < 2) return L.Age == 2 ? 12 : 0; return Hold == 0 && L.Age == 2 ? 12 : Hold; } }
        /// 手的位置（精灵坐标，面朝右）。手臂和物品都从这一个点推出来，所以不会脱开
        void Grip(int held, int by, int body, out int hx, out int hy)
        {
            bool kid = L.Age == 1; switch (held)
            {
                case 1: hx = 15; hy = by + 2; break; case 2: hx = 13; hy = by + body - 2; break; case 3: case 8: hx = 15; hy = by + 2; break; case 4: hx = 15; hy = by + (kid ? 2 : 4); break;
                case 5: hx = 15; hy = by - 1; break; case 6: hx = 16; hy = by + (kid ? 1 : 5); break; case 7: hx = 5; hy = by + (kid ? 2 : 5); break; case 9: hx = 14; hy = by + 2; break; case 11: hx = 16; hy = by + 2; break;
                case 12: hx = 15; hy = by + 4; break; case 20: hx = 6; hy = by + 1; break; case 21: case 23: hx = 15; hy = by + 4; break; case 22: hx = 15; hy = by + 3; break; case 24: hx = 16; hy = by + 4; break; case 25: case 26: hx = 15; hy = by + 3; break; default: hx = 10; hy = by + body - 1; break;
            }
        }
        /// 街上带的东西。front=false 画在人后面，true 画在人前面
        void DrawHold(Pix c, int x, int y, bool front, bool rest = false)
        {
            int k = rest ? Carry : Held; if (k == 0) return; int ox = 0, oy = 0, d = Dir, leg = L.Age == 1 ? 5 : L.Age == 2 ? 7 : 8, body = L.Age == 1 ? 5 : 8, by = 29 - leg - body, hx, hy, col = Pal.Coat[(L.Coat + 2) % 7], dark = Pix.Mix(col, 0x201C40, 0.28), f = rest ? 0 : (int)ph % 2; Grip(k, by, body, out hx, out hy);
            if (rest)
            {
                switch (k) { case 4: case 6: ox = -36; break; case 24: ox = -38; break; case 5: ox = -16; break; case 1: case 9: case 11: ox = -13; break; case 12: ox = -12; break; case 20: oy = 20 - by; break; case 21: ox = -17; oy = 22 - by; break; case 23: ox = -19; oy = 22 - by; break; case 22: ox = -14; oy = 27 - hy; break; case 2: case 7: break; default: return; } // 放在身后；身后没地方就放到另一边
                if ((d > 0 ? x - In.P.X : In.P.X + In.W - x) < (k == 4 || k == 6 || k == 24 ? 26 : 10)) d = -d;
            }
            else if (Between) ox = k == 7 ? 6 : k == 21 || k == 23 ? -5 : k == 20 ? 2 : 0; // 电梯里东西贴着身子
            Action<int, int, int, int, int> R = delegate(int lx, int ly, int w, int h, int rgb) { lx += ox; ly += oy; c.Rect(d > 0 ? x - 10 + lx : x + 10 - lx - w + 1, y - 28 + ly, w, h, rgb); }; Func<int, int> SX = delegate(int lx) { return x + d * (lx + ox - 10); };
            if (rest && k == 2) { R(1, 21, 1, 2, 0x5E6883); R(4, 21, 1, 2, 0x5E6883); R(0, 23, 6, 6, col); R(0, 23, 6, 1, Pal.Cream); R(5, 23, 1, 6, dark); return; }
            if (front) { if (k == 2) { R(hx - 1, hy + 2, 1, 2, 0x5E6883); R(hx + 2, hy + 2, 1, 2, 0x5E6883); int top = hy + 3, h = Math.Max(3, 28 - top); R(hx - 2, top, 6, h, col); R(hx - 2, top, 6, 1, Pal.Cream); R(hx + 3, top, 1, h, dark); } return; }
            switch (k)
            {
                case 1: if (In != null) { R(hx, hy - 2, 1, 4, 0x4A4560); R(hx, hy + 2, 2, 9, col); R(hx + 1, hy + 2, 1, 9, dark); R(hx, hy + 11, 1, 2, 0x4A4560); break; } R(hx, by - 14, 1, hy + 5 - by + 14, 0x4A4560); R(hx - 1, hy + 4, 1, 1, 0x4A4560); for (int i = 0; i < 5; i++) R(hx - 4 - i * 2 + (i == 4 ? 1 : 0), by - 18 + i, 9 + i * 4 - (i == 4 ? 2 : 0), 1, i == 0 ? Pal.Snow1 : i % 2 == 1 ? col : Pix.Mix(col, 0x201C40, 0.15)); break;
                case 3: R(hx, hy - 3, 2, 4, 0x2A3050); R(hx, hy - 3, 1, 3, 0x9FD8F0); c.Glow(SX(hx), y - 28 + hy - 2, 5, 0x9FD8F0, 0.6); break;
                case 4: { int dc = new int[] { 0x9A6A45, 0xE9E2D8, 0x4A4458, 0xD9A05A }[L.Pants]; R(23, 21, 9, 4, dc); R(30, 18, 5, 5, dc); R(34, 20, 2, 2, Pix.Mix(dc, 0xFFFFFF, 0.3)); c.Set(SX(33), y - 28 + 19, Pal.Ink); R(30, 17, 1, 2, Pix.Mix(dc, 0x201C40, 0.3)); R(23 + f, 25, 2, 3, dc); R(30 - f, 25, 2, 3, dc); R(22, 19 - f, 1, 3, dc); R(30, 22, 2, 1, Pal.Red); if (rest) break; int mx = SX((hx + 31) / 2), my = y - 28 + (hy + 22) / 2 + 2; c.Line(SX(hx + 1), y - 28 + hy + 1, mx, my, Pal.Red, 235); c.Line(mx, my, SX(30), y - 28 + 22, Pal.Red, 235); break; }
                case 5: { int sway = (int)Math.Round(Math.Sin(S.T * 1.6 + L.Pants) * 2), bx = SX(hx) + sway, bb = y - 28 + by - 17; if (In != null) { bx = SX(22) + sway / 2; bb = y - 21; } c.Line(SX(hx), rest ? y : y - 28 + hy, bx, bb + 5, 0xE8ECF6, 200); c.Ball(bx + 0.5, bb, 5, Pix.Mix(col, 0xFFFFFF, 0.4), col, dark); c.Set(bx, bb + 5, dark); break; }
                case 6: c.Line(SX(hx + 1), y - 28 + hy + 1, SX(21), y - 28 + 19, 0x5E6883); c.Line(SX(hx + 1), y - 28 + hy, SX(21), y - 28 + 18, 0x5E6883); R(20, 17, 12, 6, col); R(20, 22, 12, 1, dark); R(26, 12, 6, 5, dark); R(25, 13, 1, 4, dark); R(22, 15, 3, 2, 0xF3CBA9); R(22, 23, 1, 3, 0x5E6883); R(29, 23, 1, 3, 0x5E6883); R(21, 25, 3, 3, Pal.Ink); R(28, 25, 3, 3, Pal.Ink); break;
                case 7: { int ch = L.Age == 1 ? 4 : 6, top = 27 - ch; R(-3, top, 7, ch, col); R(-3, top + ch / 2, 7, 1, dark); R(-3, top, 7, 1, Pix.Mix(col, 0xFFFFFF, 0.3)); R(-2, 27, 1, 1, Pal.Ink); R(2, 27, 1, 1, Pal.Ink); c.Line(SX(hx), y - 28 + hy + 1, SX(2), y - 28 + top - 1, 0xB8C2D8); c.Line(SX(hx + 1), y - 28 + hy + 1, SX(3), y - 28 + top - 1, 0x5E6883); break; }
                case 8: R(hx, hy - 3, 3, 5, 0xF4F7FC); R(hx, hy - 1, 3, 1, 0x9A6A45); { double q = S.T * 0.8 % 1; c.Blend(SX(hx + 1), y - 28 + hy - 5 - (int)(q * 4), 0xFFFFFF, (int)(190 * (1 - q))); } break;
                case 9: R(hx, by - 13, 1, 40 - by, Pal.Cream); R(hx + 1, by - 13, 1, 40 - by, col); R(hx + 1, by - 14, 2, 1, col); break;
                case 10: R(3, by, 5, L.Age == 1 ? 5 : 7, col); R(3, by, 5, 1, Pix.Mix(col, 0xFFFFFF, 0.3)); R(4, by + 3, 3, 1, dark); R(4, by - 2, 4, 2, 0xC99A66); break;
                case 11: R(hx + 1, hy - 3, 1, 31 - hy, 0x8A5A3C); R(hx, 26, 3, 1, 0x5E6883); break;
                case 12: R(hx, hy - 1, 2, 1, 0x8A5A3C); R(hx + 1, hy - 1, 1, 29 - hy, 0x8A5A3C); break;
                case 20: R(-1, by, 8, 9, 0xC99A66); R(0, by - 1, 6, 1, 0xC99A66); R(5, by - 1, 3, 2, 0x9A6A45); R(1, by + 4, 3, 3, Pal.Gold); break;
                case 22: for (int i = 0; i < 3; i++) { R(hx - 1 + i * 2, hy - 4, 1, 4, 0x5E9C6E); R(hx - 2 + i * 2, hy - 6 - i % 2, 2, 2, i == 1 ? 0xF3E3A0 : 0xFFFFFF); } R(hx - 1, hy - 1, 5, 3, 0xC9B8D8); break;
                case 23: R(16, by + 1, 9, 6, 0xC99A66); R(15, by, 11, 1, 0xDDB27E); R(18, by - 5, 1, 5, 0x5E9C6E); R(16, by - 5, 2, 2, 0x6CB87F); R(19, by - 6, 3, 2, 0x6CB87F); R(22, by - 3, 3, 3, 0xE9E2D8); break;
                case 24: { int wx = SX(26), wy = y; if (Load != null) Load.Show(c, SX(25), y - 3, d, 'J'); R(20, by + 1, 1, 14, 0x5E6883); R(hx + 1, by + 3, 4, 1, 0x5E6883); R(21, 24, 9, 1, 0x3A4060); R(32, 27, 3, 1, 0x5E6883); for (int i = 0; i < 24; i++) { double q = i * Math.PI / 12; c.Set(wx + (int)Math.Round(Math.Cos(q) * 4), wy - 3 + (int)Math.Round(Math.Sin(q) * 4), 0x3A4060); } c.Set(wx, wy - 3, 0xC6CEDC); R(32, 28, 2, 2, 0x3A4060); break; }
                case 25: R(hx, hy - 4, 5, 6, 0x8A5A3C); R(hx + 1, hy - 3, 3, 4, 0xE9DCC0); R(hx + 2, hy - 2, 1, 2, 0x8A7460); break;
                case 26: R(hx, hy - 6, 7, 9, 0xFFF8EC); R(hx + 1, hy - 5, 5, 1, Pal.Red); R(hx + 2, hy - 3, 3, 3, 0x9A6A45); R(hx + 1, hy + 1, 5, 1, 0x9AA5BD); break;
                case 21: R(16, by, 8, 7, 0xC99A66); R(16, by, 8, 1, 0xDDB27E); R(19, by, 2, 7, Pal.Red); break;
            }
        }
        // ---- 景物里的人：划船的、泡温泉的、车窗里的……和街上的居民是同一套画法，长相由种子决定，不占用世界的骰子 ----
        static readonly Dictionary<long, Person> extras = new Dictionary<long, Person>(); Pix still;
        Person() { }
        static int Lot(string key, int seed, int n) { double[] w = D.Get(key).W; double s = 0; foreach (double v in w) s += v; double u = Pix.Hash(seed, n, 61) * s; for (int i = 0; i < w.Length; i++) if ((u -= w[i]) < 0) return i; return 0; }
        public static Person Extra(int seed, char uni = '-', int age = 0, int coat = -1)
        {
            long key = ((long)seed << 20) ^ (uni << 8) ^ (age << 4) ^ (coat + 1); Person p; if (extras.TryGetValue(key, out p)) return p; if (extras.Count > 600) extras.Clear();
            p = new Person(); p.L.Uni = uni; p.L.Age = age; p.L.Skin = Lot("kid.skin", seed, 1); p.L.Hair = age == 2 ? 5 : Lot("kid.hair", seed, 2); if (age != 2 && p.L.Hair == 5) p.L.Hair = 0; p.L.Coat = coat >= 0 ? coat : Lot("kid.coat", seed, 3); p.L.Pants = (int)(Pix.Hash(seed, 4, 61) * 4); p.L.Cut = (int)(Pix.Hash(seed, 5, 61) * 4); extras[key] = p; return p;
        }
        /// 举手欢呼的姿势里，哪只手举得更高
        public bool Up2 { get { double h0 = ph; ph = 0; bool b = Beat; ph = h0; return b; } }
        public Pix Figure(char p, double phase = 0) {  char p0 = pose; double h0 = ph; bool g0 = go; pose = p; ph = phase; go = false; Pix s = Sprite(); pose = p0; ph = h0; go = g0; return s; }
        /// 站着不动的样子，车窗里只露出头的也从这里裁
        public Pix Still { get { return still ?? (still = Figure('S')); } }
        public int HeadY { get { return L.Age == 1 ? 10 : L.Age == 2 ? 7 : 6; } }
        /// 脚踩在 feet 这一行，身体中线在 x
        public static void Put(Pix c, Pix s, int x, int feet, int dir) { c.Draw(s, dir > 0 ? x - 10 : x - 11, feet - 28, dir < 0); }
        /// 只画精灵的一块（隔着窗、坐在车厢里），lo、hi 是左右边界
        public static void Part(Pix c, Pix s, int sx, int sy, int w, int h, int x, int y, bool flip = false, int lo = int.MinValue, int hi = int.MaxValue)
        {
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { int px = x + i; if (px < lo || px >= hi || sy + j < 0 || sy + j >= s.H) continue; int v = s.P[(sy + j) * s.W + (flip ? sx + w - 1 - i : sx + i)]; if ((uint)v >> 24 == 255) c.Set(px, y + j, v & 0xFFFFFF); }
        }
        /// 头枕在枕头上，闭着眼
        void DrawSleep(Pix c, int x, int y) { int sk = Pix.Mix(Art.Skins[L.Skin], Pal.Ink, 0.45); Part(c, Figure(L.Age == 1 ? 'L' : 'S'), 7, HeadY, 8, 7, Dir > 0 ? x - 9 : x + 2, y - 12, Dir < 0); c.Set(x - 5 * Dir, y - 9, sk); c.Set(x - 3 * Dir, y - 9, sk); double q = (S.T * 0.5 + x * 0.1) % 1; c.Blend(x + Dir * (int)(q * 5), y - 12 - (int)(q * 7), 0xFFFFFF, (int)(200 * (1 - q))); c.Blend(x + Dir * (1 + (int)(q * 5)), y - 12 - (int)(q * 7), 0xFFFFFF, (int)(200 * (1 - q))); }
        /// 原地动作的节拍：抬手三次，歇两拍。每人错开，不会整齐划一
        bool Beat { get { double c = ph / (2 * Math.PI) + (L.Coat * 5 + L.Skin * 3 + L.Hair * 7 + L.Pants * 11) % 20 * 0.25; return c % 5 < 3 && c % 1 < 0.5; } }
        Pix Sprite()
        {
            if (L.Age == 1 && L.Uni == '-') return Child();
            Pix p = new Pix(22, 31); int skin = Art.Skins[L.Skin], hair = Art.Hairs[L.Hair], coat = Pal.Coat[L.Coat], coatD = Pal.CoatD[L.Coat], pants = new int[] { 0x46618F, 0x6E4A3B, 0x474D66, 0x32594C }[L.Pants], hat = -1;
            switch (L.Uni) { case 'c': coat = 0xF4F7FC; coatD = 0xC6D0E0; hat = 0xFFFFFF; break; case 'd': case 'l': coat = 0xF4F7FC; coatD = 0xBFD6DE; pants = 0x5C8F9C; break; case 'p': coat = 0x34508A; coatD = 0x263A68; pants = 0x2C3454; hat = 0x263A68; break; case 'f': coat = 0xC9923A; coatD = 0x9A6B2C; pants = 0x5A4A46; hat = Pal.Red; break; case 'm': coat = 0xE58A48; coatD = 0xB5662F; hat = Pal.Gold; break; case 's': coat = 0x3E4666; coatD = 0x2C3350; pants = 0x343B58; break; case 'n': coat = 0x8E5A3C; coatD = 0x6B4230; pants = 0x6B4230; break; case 'k': coat = Pal.Green; coatD = Pal.GreenD; pants = Pal.RedD; hat = Pal.Red; break; case 'z': coat = 0x3A3A48; coatD = 0x26262F; pants = 0x26262F; hat = 0x26262F; break; case 'r': coat = 0x4A78A8; coatD = 0x365A80; hat = 0xD9B36A; break; case 'g': coat = 0x4A4F6E; coatD = 0x363A54; hat = 0x363A54; break; case 'b': coat = skin; coatD = Pix.Mix(skin, 0x8A4A3A, 0.3); break; case 't': coat = Pal.Teal; coatD = Pal.TealD; pants = 0x3A4060; break; }
            int leg = L.Age == 1 ? 5 : L.Age == 2 ? 7 : 8, body = L.Age == 1 ? 5 : 8, hd = L.Age == 1 ? 6 : 7, fy = 29; double sw = Math.Sin(ph); bool sit = (pose == 'T' || pose == 'J') && !go, low = pose == 'G', bow = low || pose == 'D' || pose == 'B' || pose == 'J'; if (sit) leg = 5; if (low) leg = 2; int by = fy - leg - body, hy = by - hd;
            if (pose == 'R' || pose == '1' || pose == 'U') { int s = (int)Math.Round(sw * 2.2); p.Rect(9 - s, by + body, 2, leg - (s > 0 ? 1 : 0), Pix.Mix(pants, 0x1A1830, 0.3)); p.Rect(11 + s, by + body, 2, leg - (s < 0 ? 1 : 0), pants); p.Rect(9 - s, fy - 1 - (s > 0 ? 1 : 0), 3, 1, 0x3A2A34); p.Rect(11 + s, fy - 1 - (s < 0 ? 1 : 0), 3, 1, 0x3A2A34); }
            else if (low) { p.Rect(8, by + body, 7, 2, Pix.Mix(pants, 0x1A1830, 0.25)); p.Line(12, by + body, 15, by + body - 4, pants); p.Line(12, by + body + 1, 15, by + body - 3, pants); p.Rect(15, by + body - 4, 2, 5, pants); p.Rect(15, fy - 1, 3, 1, 0x3A2A34); }
            else if (sit) { p.Rect(9, by + body, 7, 2, pants); p.Rect(14, by + body, 2, leg, pants); p.Rect(14, fy - 1, 3, 1, 0x3A2A34); }
            else { p.Rect(8, by + body, 2, leg, Pix.Mix(pants, 0x1A1830, 0.25)); p.Rect(11, by + body, 2, leg, pants); p.Rect(8, fy - 1, 3, 1, 0x3A2A34); p.Rect(11, fy - 1, 3, 1, 0x3A2A34); }
            p.Rect(8, by, 6, body, coat); p.Rect(8, by, 1, body, coatD); p.Rect(8, by + body - 1, 6, 1, coatD); if (L.Uni == 's') { p.Rect(11, by, 2, 4, 0xF4F7FC); p.Rect(12, by + 1, 1, 3, Pal.Red); } if (L.Uni == 'a') p.Rect(10, by + 2, 4, body - 2, Pal.GreenD); if (L.Uni == 'n' || L.Cut == 3 && L.Age != 1 && L.Uni == '-') p.Rect(8, by + body, 6, Math.Max(1, leg - 4), coat);
            Pix h = bow ? new Pix(22, 31) : p; h.Rect(8, hy, 7, hd, skin); h.Rect(8, hy, 7, 2, hair); h.Rect(8, hy, 2, L.Cut == 0 ? 3 : 5, hair); if (L.Cut == 1) h.Rect(7, hy + 1, 2, hd + 2, hair); if (L.Cut == 2) h.Rect(9, hy - 2, 3, 2, hair); if (L.Uni == 'n') h.Rect(8, hy, 7, 2, skin); if (L.Uni == 'z') h.Rect(10, hy + 2, 5, 2, 0x15182B); int eye = bow && L.Uni != 'z' ? Pix.Mix(skin, Pal.Ink, 0.45) : Pal.Ink; h.Set(11, hy + 3, L.Uni == 'z' ? 0xFFFFFF : eye); h.Set(13, hy + 3, eye); h.Set(12, hy + 5, Pix.Mix(skin, 0xA04040, 0.5)); if (L.Age == 2 && L.Cut > 1) h.Rect(10, hy + 5, 5, 3, 0xE8ECF6);
            if (hat >= 0) { if (L.Uni == 'c') h.Rect(8, hy - 3, 7, 4, hat); else if (L.Uni == 'k') { h.Rect(8, hy - 1, 7, 2, hat); h.Rect(7, hy - 3, 5, 2, hat); h.Rect(5, hy - 2, 2, 2, Pal.Snow1); } else { h.Rect(8, hy - 1, 7, 2, hat); h.Rect(L.Uni == 'r' ? 6 : 12, hy + 1, L.Uni == 'r' ? 11 : 5, 1, hat); } } else if (L.Uni == '-' && L.Age != 1) p.Rect(8, by, 6, 1, Pal.Coat[(L.Coat + 3) % 7]); if (bow) p.Draw(h, 1, pose == 'B' && sw > 0.6 ? 2 : 1);
            int ay = by + 1, held = Held; if (held > 0 && held != 10)
            {
                int gx, gy; Grip(held, by, body, out gx, out gy); int sx0 = gx < 9 ? 9 : 11; p.Line(sx0, by + 1, gx, gy, coatD); p.Line(sx0, by + 2, gx, gy + 1, coatD); if (held == 21 || held == 6) p.Line(9, by + 3, gx, gy + 1, coatD); p.Rect(gx, gy, 2, 2, skin); if (pose == 'W' && gx < 9) { int m = Beat ? 1 : 0; p.Rect(12, ay + 2, 5, 2, coatD); p.Rect(16, ay + 1 + m, 2, 2, skin); }
            }
            else switch (pose) { case 'B': p.Line(11, by + 2, 14, hy + 7, coatD); p.Line(11, by + 3, 15, hy + 7, coatD); p.Rect(13, hy + 4 + (sw > 0.6 ? 1 : 0), 3, 3, skin); break; case 'G': p.Rect(11, by + 3, 4, 2, coatD); p.Rect(15, by + 3, 2, 2, skin); break; case 'W': int m = Beat ? 1 : 0; p.Rect(12, ay + 2, 5, 2, coatD); p.Rect(16, ay + 1 + m, 2, 2, skin); break; case 'C': int u = Beat ? 2 : 0; p.Rect(6, by - 3 - u, 2, 6 + u, coatD); p.Rect(14, by - 3 - (2 - u), 2, 6 + 2 - u, coatD); p.Rect(6, by - 5 - u, 2, 2, skin); p.Rect(14, by - 7 + u, 2, 2, skin); break; case 'T': case 'H': p.Rect(12, ay + 3, 5, 2, coatD); p.Rect(16, ay + 3, 2, 2, skin); break; case 'U': p.Rect(12, by - 2 + (sw > 0 ? 2 : 0), 2, 5, coatD); break; case '1': case 'R': int a = (int)Math.Round(sw * 2); p.Rect(10 + a, ay + 1, 2, body - 3, coatD); p.Rect(10 + a, ay + body - 2, 2, 1, skin); break; default: p.Rect(10, ay + 1, 2, body - 3, coatD); p.Rect(10, ay + body - 2, 2, 1, skin); break; }
            return p.Outline(120);
        }
    }
    public class Car { public Giant At; public int Side; public Carrier Boat; /* 在哪片水边等渡轮，或已经在哪条船上 */ public Piece P; public Pix S; public double X, Y, V, StopX = double.NaN, StopT; public int Dir, Seed; public bool Held; }
    public class Flyer { public Piece P; public Pix S; public double X, Y, V, T; public int Dir; }
    public class Nook { public int Kind, W, Seed; public double X; public int[] T, B; /* 每列洞顶和洞底 */ }
}
