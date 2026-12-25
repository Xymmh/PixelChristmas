// 大型地形：大江、大海、大湖、大峡谷、高山、冰川、沼泽、沙漠。几乎占满一屏，走路过不去，只能坐船、溜索、结绳、骑骆驼……
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    /// 在大型地形上干活的人
    public class Worker { public int Job, Seed; public double U; public Person P; }
    /// 往返两岸的交通工具（或带路的队伍）。U：0 在左岸，1 在右岸
    public class Carrier
    {
        public Giant G; public int Side, Dir = 1, Seed; public double U, Wait, Pace; public bool Go; public Person Crew; public Car Load; public readonly List<Body> Riders = new List<Body>();
        public bool Full { get { return Riders.Count >= Giant.Cap[G.Kind]; } }
    }
    public class Giant
    {
        public const int N = 8;
        public static readonly string[] Names = { "大江", "大海", "大湖", "大峡谷", "高山", "冰川", "沼泽", "沙漠" };
        /// 过去的办法
        public static readonly string[] Way = { "坐汽车渡轮", "坐客轮", "坐帆船", "挂溜索", "结绳翻山，车走隧道", "结绳走梯桥", "坐风力艇", "骑骆驼" };
        public static readonly int[] Cap = { 5, 7, 3, 1, 3, 3, 3, 3 }; static readonly double[] Speed = { 25, 30, 20, 62, 17, 15, 44, 17 }; static readonly int[] Fleet = { 1, 1, 2, 2, 2, 2, 2, 2 };
        public static readonly string[] Jobs =
        {
            "渡船水手 航标工 引航员 水文勘测员 趸船救助员 江上渔民", "灯塔看守人 商业潜水员 远洋渔民 海洋学家 载人深潜员 风电运维工", "渔把头 渔工 水质监测员 湖面保洁员 水上救生员 采藕人",
            "溜索医生 溜索邮递员 采药人 岩壁清洁工 地质学家 溜索检修工", "登山向导 隧道工 山地救援员 挑山工 气象观测员 落石防护工", "冰瀑修路工 冰川向导 高山背夫 冰川学家 滑雪巡逻员 冰芯钻探员",
            "湿地技术员 湿地生态学家 植物学家 割苇人 观鸟员 湿地巡护员", "牵驼人 守井人 沙漠护林员 治沙工 沙漠科考员 公路养护工"
        };
        // 每个职业：位置 + 制服 + 工具。位置 o 小船 u 水下 i 礁石 t 风机 z 溜索 c 吊在崖壁 l 岩台 s 地面 n 隧道 r 山顶小屋
        static readonly string[] Spec =
        {
            "ovL obL ovM oth ovR orN", "ipB uwH orN osh ugX tmW", "orP orN odh ovG ivR orS", "zdK zpK crS cmG lgm cmW", "sfB nmH cvR srC rgB cmW", "sfW sfB srC sth svR smD", "ovT oth lkS orS lgB opB", "srC smT skS srG sgm smG"
        };
        public int Kind, W, Seed; public double X; public Pix Behind, Bed; public int[] MT, MB; public int Rise, Floor, Rim; public int[] Prof; public readonly List<Carrier> Boats = new List<Carrier>(); public readonly List<Worker> Men = new List<Worker>(); public List<int> Gaps = new List<int>();
        public double X1 { get { return X + W; } }
        public static char Place(int kind, int job) { return Spec[kind].Split(' ')[job][0]; } public static char Uni(int kind, int job) { return Spec[kind].Split(' ')[job][1]; } public static char Tool(int kind, int job) { return Spec[kind].Split(' ')[job][2]; }
        public string JobText { get { List<string> l = new List<string>(); foreach (Worker w in Men) l.Add(Jobs[Kind].Split(' ')[w.Job]); return string.Join("、", l.ToArray()); } }
        public int Len { get { switch (Kind) { case 0: return Math.Min(112, W / 2); case 1: return Math.Min(158, W / 2); case 2: return 46; case 6: return 46; default: return 0; } } }
        public bool OneWay { get { return Kind == 3; } }
        public double Rate(Carrier b) { return Speed[Kind] * Math.Max(1, W / 560.0) * (OneWay && b.Dir != Home(b) ? 1.7 : 1) / Math.Max(40, W - Len); }
        /// 溜索是单向的：每条索一头高一头低，只能从高的一头上
        public int Home(Carrier b) { return Boats.IndexOf(b) % 2 == 0 ? 1 : -1; }

        public Giant(int kind, double x, int w, int seed, int hAll, int g)
        {
            Kind = kind; X = x; W = w; Seed = seed; Floor = g; Rim = kind == 3 ? hAll - 80 : g; int room = Math.Max(46, Math.Min(236, hAll - 64 - 44)), depth = Math.Max(8, hAll - g); Prof = new int[w + 1];
            switch (kind)
            {
                case 0: case 1: case 2: case 6: Bed = WaterBed(depth); if (kind == 6) Behind = SwampTrees(Math.Min(130, room)); break;
                case 3: Rise = Math.Min(92, room - 10); Behind = Canyon(Rise + 72); break;
                case 4: Mountain(room); break;
                case 5: for (int q = 34 + H(1, 1, 26); q < w - 40; q += 74 + H(q, 2, 50)) Gaps.Add(q); Bed = IceBed(depth); Behind = Seracs(Math.Min(112, room)); break;
                case 7: for (int i = 0; i <= w; i++) { double u = i / (double)w, e = Math.Min(1, Math.Min(u, 1 - u) * 7); Prof[i] = (int)(e * (15 + 9 * Math.Sin(u * 11 + seed % 7) + 6 * Math.Sin(u * 23 + seed % 5))); } Bed = Dunes(depth + 36); break;
            }
        }
        public void Launch(Scene s) { for (int i = 0; i < Fleet[Kind]; i++) { Carrier b = new Carrier(); b.G = this; b.Seed = Seed + i * 37; b.Side = i % 2; b.U = b.Side; b.Dir = b.Side == 0 ? 1 : -1; Boats.Add(b); } }
        int H(int a, int b, int n) { return (int)(Pix.Hash(a, b, Seed) * n); }
        public int Up(double x) { return Prof[Math.Max(0, Math.Min(W, (int)(x - X)))]; }
        /// 溜索在 x 处的高度（相对崖顶，向上为正）；k=0 左高右低，k=1 相反
        public double Cable(double x, int k) { double u = Math.Max(0, Math.Min(1, (x - X + 14) / (W + 28))); if (k == 1) u = 1 - u; return 66 - 26 * u - 20 * Math.Sin(u * Math.PI); }
        public double PosX(Carrier b) { int l = Len; return Kind == 3 ? X - 10 + b.U * (W + 20) : X + l / 2.0 + 2 + b.U * (W - l - 4); }

        // ---------- 静态画面 ----------
        Pix WaterBed(int d)
        {
            int[][] cs = { new int[] { 0x5BA6B4, 0x24546E, 0x8C8672 }, new int[] { 0x3F8CC4, 0x12264E, 0xC9B98E }, new int[] { 0x5AB2C8, 0x1F4F74, 0x7A8468 }, new int[0], new int[0], new int[0], new int[] { 0x647F5A, 0x2C3C33, 0x54463C } }; int[] k = cs[Kind]; Pix p = new Pix(W, d);
            for (int x = 0; x < W; x++)
            {
                int bed = 5 + (int)(4 * Math.Sin(x * 0.021 + Seed) + 3 * Pix.Hash(x / 5, 1, Seed)); if (Kind == 6) bed += d / 3; double edge = Math.Min(x, W - 1 - x); if (edge < 26) bed = Math.Max(bed, (int)(d * (1 - edge / 26.0)) - 6); if (MT == null) { MT = new int[W]; MB = new int[W]; } MT[x] = Floor; MB[x] = Floor + 2 + d - Math.Max(0, bed); // 鱼和鲸只在水里，游到岸坡就被挡住
                for (int y = 0; y < d; y++) { bool b = y > d - bed; p.Set(x, y, b ? Pix.Mix(k[2], Pix.Mix(k[2], 0x1C2444, 0.45), Pix.Hash(x / 2, y / 2, Seed) * 0.6 + (y - d + bed) / 40.0) : Pix.Mix(k[0], k[1], y / 4 * 4 / (double)d + (Pix.Hash(x / 6, y / 3, Seed) < 0.18 ? 0.06 : 0))); }
                if (Kind != 0 && Pix.Hash(x / 3, 7, Seed) > 0.86 && x % 3 == 0) { int h = 4 + H(x, 8, Kind == 2 ? 15 : 9); for (int y = 0; y < h; y++) p.Set(x + (y / 3 % 2), d - bed - y, Kind == 1 ? new int[] { 0xE4688A, 0xF09A5C, 0xB06AD0 }[x / 3 % 3] : 0x4F8F62); }
                if (Kind == 0 && Pix.Hash(x / 9, 5, Seed) > 0.8) { int u = x % 9; int h = u < 1 || u > 7 ? 2 : 5; p.Rect(x, d - bed - h + 1, 1, h, u < 3 ? 0xA8A290 : 0x7C776A); }
            }
            if (Kind == 1 && W > 260) { int wx = W * 2 / 3, wy = d - 10; for (int y = 0; y < 13; y++) p.Rect(wx - 26 + y, wy - 12 + y, 50 - y, 1, y % 3 == 0 ? 0x3E3034 : 0x5A4640); p.Line(wx, wy - 12, wx + 12, wy - 30, 0x5A4640); p.Rect(wx - 14, wy - 7, 3, 3, 0x1A2140); p.Rect(wx - 4, wy - 7, 3, 3, 0x1A2140); p.Rect(wx + 6, wy - 7, 3, 3, 0x1A2140); }
            return p;
        }
        Pix SwampTrees(int h)
        {
            Pix p = new Pix(W, h + 8); for (int k = 0; k * 46 < W - 40; k++)
            {
                int x = 20 + k * 46 + H(k, 3, 26), th = (int)(h * (0.55 + 0.45 * Pix.Hash(k, 4, Seed))), b = p.H - 1; for (int y = 0; y < th; y++) { int w = y < 14 ? 4 + (14 - y) / 2 : y < th * 2 / 3 ? 4 : 2; p.Rect(x - w / 2, b - y, w, 1, Pix.Hash(x, y / 2, Seed) < 0.25 ? 0x4A4250 : 0x64586A); }
                for (int q = 0; q < 6; q++) { int y0 = b - (int)(th * (0.45 + q * 0.09)), dir = q % 2 == 0 ? 1 : -1, len = 9 + H(k, q + 9, 11); for (int i = 0; i < len; i++) { p.Rect(x + dir * i, y0 - i / 3, 1, 2, 0x64586A); p.Set(x + dir * i, y0 - i / 3 - 1, Pal.Snow2); if (i > 3 && i % 4 == 0) for (int j = 0; j < 4 + H(i, q, 9); j++) p.Set(x + dir * i, y0 - i / 3 + 2 + j, j % 3 == 2 ? 0x6E8A62 : 0x86A074); } }
            }
            return p.Outline(70);
        }
        Pix Canyon(int h)
        {
            Pix p = new Pix(W, h); int[] c = { 0x9C6A5C, 0xB8806A, 0x8A5C58, 0xC79A7E, 0xA87264 };
            for (int x = 0; x < W; x++)
            {
                double e = Math.Min(1, Math.Min(x, W - 1 - x) / 70.0), mesa = Math.Max(Pix.Hash(x / 58, 1, Seed), Pix.Hash((x + 20) / 37, 2, Seed) * 0.8); int up = 74 + (int)(e * (h - 78) * (0.25 + 0.75 * mesa)) - H(x / 4, 3, 5); up = Math.Min(h, Math.Max(66, up));
                for (int y = 0; y < up; y++) { int yy = y + (int)(3 * Math.Sin(x * 0.03 + Seed)); int band = ((yy / 9) % 5 + 5) % 5; int col = Pix.Mix(c[band], 0x6C6480, 0.28 + 0.14 * Pix.Hash(x / 7, y / 11, Seed)); if (yy % 9 == 0) col = Pix.Mix(col, 0x2A2440, 0.28); if (yy % 9 == 8 && Pix.Hash(x / 6, yy / 9, Seed) < 0.28) col = Pal.Snow2; if (Pix.Hash(x / 5, 6, Seed) < 0.16) col = Pix.Mix(col, 0x2A2440, 0.22); if (y > up - 4) col = y == up - 1 ? Pal.Snow1 : Pal.Snow2; p.Set(x, h - 1 - y, col); }
            }
            return p;
        }
        void Mountain(int h)
        {
            double[] ux = { 0, 0.10, 0.2, 0.3, 0.42, 0.5, 0.6, 0.7, 0.8, 0.9, 1 }, uy = { 0, 0.2, 0.36, 0.5, 0.82, 1, 0.76, 0.62, 0.36, 0.18, 0 }; for (int i = 1; i < 10; i++) if (i != 5) uy[i] *= 0.88 + 0.22 * Pix.Hash(i, 1, Seed); double[] raw = new double[W + 1];
            for (int x = 0; x <= W; x++) { double u = x / (double)W; int k = 0; while (k < 9 && u > ux[k + 1]) k++; double f = (u - ux[k]) / (ux[k + 1] - ux[k]); raw[x] = (uy[k] + (uy[k + 1] - uy[k]) * f) * (h - 8) + Math.Min(1, Math.Min(u, 1 - u) * 12) * (Pix.Hash(x / 6, 2, Seed) * 7 + Pix.Hash(x / 15, 3, Seed) * 6); }
            for (int x = 0; x <= W; x++) { double s = 0; int n = 0; for (int q = Math.Max(0, x - 3); q <= Math.Min(W, x + 3); q++) { s += raw[q]; n++; } Prof[x] = Math.Min(h - 1, (int)(s / n)); }
            Pix p = new Pix(W, h); int peak = W / 2; for (int x = 0; x < W; x++) for (int y = 0; y < Prof[x]; y++)
                {
                    double down = Prof[x] - y; double fan = (x - peak + (Pix.Hash(y / 5, 4, Seed) - 0.5) * 9) / (15 + (h - y) * 0.3) + 0.2, fr = fan - Math.Floor(fan); bool lit = fan < 0 ? fr > 0.3 : fr > 0.74; /* 从山顶散开的山脊，左坡向光 */ double line = h * (0.40 + 0.16 * Pix.Hash(x / 6, 5, Seed)); bool rock = Pix.Hash((x + (lit ? y : -y) / 2 + H(y / 4, 6, 5)) / 6, y / 7, Seed) < (y > line ? 0.2 : 0.62); bool snow = down < 4 || !rock;
                    int c = snow ? (lit ? 0xF1F6FD : 0xB7C9E4) : lit ? 0x8C93AE : 0x666F90; if (y < 40) c = Pix.Mix(c, 0x76809E, 0.25); p.Set(x, h - 1 - y, c);
                }
            // 隧道：剖面画法，看得到车从山肚子里过去
            int a = 0; while (a < W && Prof[a] < 36) a++; int z = W - 1; while (z > 0 && Prof[z] < 36) z--; for (int x = a; x <= z; x++) { for (int y = 0; y < 30; y++) p.Set(x, h - 1 - y, y > 27 ? 0x7D89A8 : y < 2 ? 0x565E7C : (x - a) % 24 == 0 ? 0x4A5272 : 0x39415F); if ((x - a) % 48 < 7 && x > a + 8) { p.Set(x, h - 26, 0xFFE9A8); p.Set(x, h - 25, 0xFFE9A8); } }
            foreach (int q in new int[] { a, z }) { p.Rect(q - 3, h - 32, 7, 32, 0x9AA5BD); p.Rect(q - 5, h - 34, 11, 3, 0xC6CEDC); p.Rect(q - 5, h - 35, 11, 1, Pal.Snow1); } Rise = a; Behind = p;
        }
        Pix IceBed(int d)
        {
            Pix p = new Pix(W, d); for (int x = 0; x < W; x++) for (int y = 0; y < d; y++) { double v = y / (double)d; int c = Pix.Mix(0xCDEBFA, 0x4A86BE, v); if ((y + (int)(4 * Math.Sin(x * 0.04))) % 9 == 0) c = Pix.Mix(c, 0xFFFFFF, 0.35); if (Pix.Hash(x / 5, y / 6, Seed) < 0.15) c = Pix.Mix(c, 0x2F6BA6, 0.25); if (y < 2) c = Pal.Snow1; else if (y < 4) c = Pal.Snow2; p.Set(x, y, c); }
            foreach (int q in Gaps) for (int y = 0; y < d; y++) { int hw = (int)(13 * (1 - y / (double)d * 0.8)); int o = (int)(3 * Math.Sin(y * 0.16 + q)); for (int x = -hw; x <= hw; x++) p.Set(q + x + o, y, x == -hw || x == hw ? 0xE6F6FF : Pix.Mix(0x2E5F98, 0x0E1A3C, y / (double)d)); }
            return p;
        }
        Pix Seracs(int h)
        {
            Pix p = new Pix(W, h + 2); for (int k = 0; k * 34 < W; k++)
            {
                int x0 = k * 34 + H(k, 1, 14), w = 20 + H(k, 2, 26); double e = Math.Min(1, Math.Min(x0, W - x0) / 90.0); int hh = (int)(h * (0.3 + 0.7 * Pix.Hash(k, 3, Seed)) * (0.35 + 0.65 * e)); double lean = (Pix.Hash(k, 4, Seed) - 0.5) * 0.4;
                for (int y = 0; y < hh; y++) { double t = y / (double)hh; int ww = (int)(w * (1 - t * t * 0.55)); int xs = x0 + (int)(lean * y) + (w - ww) / 2; for (int x = 0; x < ww; x++) p.Set(xs + x, p.H - 1 - y, y > hh - 3 ? Pal.Snow1 : x < ww * 2 / 5 ? Pix.Mix(0xE4F5FF, 0xA6D4F0, t * 0.4 + (y / 7 % 2) * 0.2) : Pix.Mix(0x8EC4EA, 0x5E9ACE, (y / 9 + k) % 3 * 0.3)); }
            }
            return p.Outline(60);
        }
        Pix Dunes(int h)
        {
            Pix p = new Pix(W, h); for (int x = 0; x < W; x++) { int top = 36 - Prof[x]; for (int y = top; y < h; y++) { int d = y - top; int c = Pix.Mix(0xF0CE92, 0xB98552, Math.Min(1, d / 58.0)); if ((d + (int)(3 * Math.Sin(x * 0.09 + d * 0.13))) % 6 == 0) c = Pix.Mix(c, 0x9A6A45, 0.3); if (d < 2) c = Pix.Hash(x / 4, 1, Seed) < 0.6 ? Pal.Snow1 : 0xFBE3B4; if (Pix.Hash(x, y, Seed) < 0.03) c = 0xFFE9BE; p.Set(x, y, c); } }
            for (int k = 0; k * 120 < W - 60; k++) { int x = 40 + k * 120 + H(k, 9, 40), y = h - 22; if (k % 2 == 0) { p.Rect(x, y, 22, 2, 0xF1E9D6); for (int i = 0; i < 6; i++) p.Rect(x + 2 + i * 3, y + 2, 1, 6 - Math.Abs(i - 2), 0xE4D9C0); p.Rect(x - 7, y - 3, 7, 6, 0xF1E9D6); p.Set(x - 5, y - 1, 0x4A3A30); } else { p.Rect(x, y - 4, 16, 9, 0xA8583E); p.Rect(x + 3, y - 7, 10, 3, 0xC4704E); p.Rect(x + 5, y - 9, 6, 2, 0xA8583E); p.Rect(x, y, 16, 1, 0xE0A070); } }
            return p;
        }
    }

    public partial class Scene
    {
        public readonly List<Giant> Giants = new List<Giant>();
        public Giant HereGiant { get { foreach (Giant g in Giants) if (g.X >= here.X && g.X < here.X + chunkCols * B) return g; return null; } }
        public Giant GiantAt(double x) { foreach (Giant g in Giants) if (x > g.X && x < g.X1) return g; return null; }
        /// 从 a 走到 b 会不会踏进大型地形
        public Giant Barrier(double a, double b) { foreach (Giant g in Giants) if ((a <= g.X && b > g.X) || (a >= g.X1 && b < g.X1)) return g; return null; }
        /// 从左右两头选一个能站人的入口；两头都不行就返回 NaN
        double Entry(double l, double r) { bool a = V.U() < 0.5; double x = a ? l : r; if (GiantAt(x) == null) return x; x = a ? r : l; return GiantAt(x) == null ? x : double.NaN; }
        /// 掉进地形里的人挪到近的那一岸
        public double Bank(double x) { Giant g = GiantAt(x); if (g == null) return x; bool left = x - g.X < g.X1 - x; if (left && g.X < VL && g.X1 < VR || !left && g.X1 > VR && g.X > VL) left = !left; /* 近岸在画面外就去另一岸 */ return left ? g.X - 3 : g.X1 + 3; }
        /// 把目标收在大型地形的这一侧
        public double Bound(double x, double target) { Giant g = Barrier(x, target); return g == null ? target : x <= g.X ? g.X - 5 : g.X1 + 5; }
        double Shore(double x) { Giant g = GiantAt(x); return g == null ? x : V.U() < 0.5 && g.X > VL + 30 || g.X1 > VR - 20 ? g.X - V.Range(4, Math.Max(40, Math.Min(200, g.X - VL - 10))) : g.X1 + V.Range(4, Math.Max(20, Math.Min(200, VR - g.X1 - 10))); }
        /// 这一岸还排得下几个人吗：队伍短才会加入，人多就改天再说
        public bool Room(Giant g, int side, int party) { foreach (Body k in Waiting(g, side)) party++; return party <= (g.Kind == 3 ? 2 : 3); }

        void MakeGiant(Chunk ch, int[] hh, bool[] ic, double startX, Rng g, Rng v)
        {
            int kind = ch.District - Flow.Giant, n = hh.Length, bank = Math.Max(3, Math.Min(5, n / 6)), rb = beltCols; for (int i = 0; i < n; i++) { bool mid = i >= bank && i < n - rb; int far = i - (n - rb); ic[i] = mid; hh[i] = mid ? (kind == 3 ? 2 : kind == 5 ? 9 : 8) : kind == 3 ? (i == 0 ? 9 : far < 0 || far < 5 ? 10 : far < 9 ? 9 : 8) : kind == 5 || kind == 4 ? (far < 7 ? 9 : 8) : 8; } // 右岸接着过渡带，地势慢慢降回平地
            Giant t = new Giant(kind, startX + bank * B, (n - bank - rb) * B, ch.Seed2, H, H - hh[bank] * B); t.Launch(this); int want = Math.Max(1, Math.Min(6, t.W / 128)); string key = "job." + ch.District; List<int> got = new List<int>();
            for (int k = 0; k < 40 && got.Count < want; k++) { int j = D.Pick(key); if (!got.Contains(j)) got.Add(j); }
            for (int i = 0; i < got.Count; i++) { Worker w = new Worker(); w.Job = got[i]; w.Seed = v.Int(9999); w.U = (i + 0.5 + v.Range(-0.18, 0.18)) / got.Count; w.P = new Person(this, 0); w.P.Dress(Giant.Uni(kind, w.Job)); t.Men.Add(w); }
            foreach (Carrier b in t.Boats) { b.Crew = new Person(this, 0); b.Crew.Dress(new char[] { 'p', 'p', 'r', 'm', 'f', 'f', 'r', 'r' }[kind]); } Giants.Add(t);
        }
        void ShiftGiants(int d) { foreach (Giant g in Giants) g.X -= d; Giants.RemoveAll(delegate(Giant g) { if (g.X1 > -30) return false; foreach (Carrier b in g.Boats) foreach (Body r in b.Riders) r.Gone = true; return true; }); }
        /// 开场时人已经在半路上，不必都从岸边排起
        void Embark(Body k, double x) { Giant g = GiantAt(x); if (g == null || V.U() < 0.7) return; foreach (Carrier b in g.Boats) if (!b.Full) { if (!b.Go) { b.Go = true; b.Dir = b.Side == 0 ? 1 : -1; b.U = g.OneWay ? (b.Side == 0 ? 0.3 : 0.7) : Math.Max(0.1, Math.Min(0.9, (x - g.X) / g.W)); } Board(b, k); k.HopT = 1; Seat(b, 0); return; } }
        void Board(Carrier b, Body k) { k.Place = 0; while (b.Riders.Exists(delegate(Body o) { return o.Place == k.Place; })) k.Place++; k.Ride = b; k.WaitAt = null; k.Air = false; k.VY = 0; k.Off = false; k.HopT = 0; k.HopX = k.X - b.G.X; k.HopY = k.Y; b.Riders.Add(k); Kid c = k as Kid; if (c != null) c.Aboard(); }
        IEnumerable<Body> Waiting(Giant g, int side) { foreach (Kid k in Kids) if (k.WaitAt == g && k.WaitSide == side && k.Ride == null && !k.Gone) yield return k; foreach (Person k in People) if (k.WaitAt == g && k.WaitSide == side && k.Ride == null && !k.Gone && k.In == null) yield return k; }
        void StepGiants(double dt)
        {
            foreach (Giant g in Giants) foreach (Carrier b in g.Boats)
                {
                    b.Riders.RemoveAll(delegate(Body r) { return r.Gone || r.Ride != b; }); if (b.Riders.Exists(delegate(Body r) { return r.Off; })) { Seat(b, dt); foreach (Body k in b.Riders.ToArray()) if (k.Off && k.HopT >= 1) { b.Riders.Remove(k); k.Ride = null; k.Off = false; k.Arrive(b.Dir); } b.Wait = 0; continue; }
                    if (!b.Go) { b.Dir = b.Side == 0 ? 1 : -1; if (g.OneWay && b.Dir != g.Home(b)) b.Go = true; } /* 空溜梆自己回起点 */
                     if (b.Load != null && !cars.Contains(b.Load)) b.Load = null;
                    if (!b.Go)
                    {
                        b.Wait += dt; b.Pace -= dt; if (b.Pace <= 0 && !b.Full) { Body k = null; foreach (Body o in Waiting(g, b.Side)) if (k == null || o.Since < k.Since) k = o; if (k != null) { Board(b, k); b.Pace = 0.6; b.Wait = Math.Min(b.Wait, 3); } }
                        if (g.Kind < 2 && b.Load == null) foreach (Car c in cars) if (c.At == g && c.Side == b.Side) { b.Load = c; c.Boat = b; c.At = null; b.Wait = Math.Min(b.Wait, 3); break; }
                        bool any = b.Riders.Count > 0 || b.Load != null, more = false, other = false; foreach (Body k in Waiting(g, b.Side)) { more = true; break; } foreach (Body k in Waiting(g, 1 - b.Side)) { other = true; break; }
                        if (any ? b.Full && b.Wait > 1 || b.Wait > (more ? 6 : 4.5) : b.Wait > (other ? 2 : 15)) { b.Go = true; b.Wait = 0; b.Dir = b.Side == 0 ? 1 : -1; }
                    }
                    else
                    {
                        b.U += b.Dir * g.Rate(b) * dt; if (b.Dir > 0 ? b.U >= 1 : b.U <= 0)
                        {
                            b.U = b.Dir > 0 ? 1 : 0; b.Side = b.Dir > 0 ? 1 : 0; b.Go = false; b.Wait = 0; double edge = b.Dir > 0 ? g.X1 : g.X; int i = 0;
                            for (i = b.Riders.Count - 1; i >= 0; i--) { Body k = b.Riders[i]; k.Off = true; k.HopX = edge + b.Dir * (4 + i * 6) - g.X; k.HopY = Ground(edge + b.Dir * (4 + i * 6)); k.HopT = 0; k.Dir = b.Dir; } // 一个个走下来
                            if (b.Load != null) { Car c = b.Load; c.Boat = null; c.Dir = b.Dir; c.X = b.Dir > 0 ? g.X1 + 1 : g.X - c.P.W - 1; c.Y = Ground(c.X + c.P.W / 2); b.Load = null; }
                        }
                    }
                    Seat(b, dt);
                }
        }
        /// 队伍里第 i 个人的横坐标
        double Trail(Carrier b, int i, int step) { Giant g = b.G; return Math.Max(g.X + 1, Math.Min(g.X1 - 1, g.X + b.U * g.W + b.Dir * (step * 1.5 - i * step))); }
        void Seat(Carrier b, double dt)
        {
            Giant g = b.G; double x = g.PosX(b); int f = g.Floor, l = g.Len, bob = (int)Math.Round(Math.Sin(T * 1.3 + b.Seed));
            foreach (Body k in b.Riders)
            {
                int i = k.Place; char pose = 'S'; if (b.Go) k.Dir = b.Dir; switch (g.Kind)
                {
                    case 0: k.X = x + b.Dir * (l * 0.12 + i * Math.Min(9, l * 0.07)); k.Y = f - 8 + bob; break;
                    case 1: k.X = x - l * 0.30 + i * Math.Min(12, l * 0.075); k.Y = f - 25 + bob; if (i % 3 == 1) pose = 'W'; break;
                    case 2: k.X = x - 13 + i * 10; k.Y = f - 2 + bob; break;
                    case 3: k.X = x; k.Y = g.Rim - g.Cable(x, g.Boats.IndexOf(b) % 2) + 38; pose = 'C'; break;
                    case 4: k.X = Trail(b, i + 1, 15); k.Y = f - g.Up(k.X) + 1; pose = 'U'; break;
                    case 5: k.X = Trail(b, i + 1, 15); k.Y = f; pose = '1'; break;
                    case 6: k.X = x + b.Dir * (2 + i * 7); k.Y = f - 3 + bob; break;
                    default: k.X = Trail(b, i + 1, 34); k.Y = f - g.Up(k.X) - 15; pose = 'T'; break;
                }
                k.Air = false; k.VY = 0; if (k.HopT < 1)
                {
                    double sx = k.X, sy = k.Y, tx = g.X + k.HopX; if (k.HopT == 0) k.HopLen = Math.Max(0.5, Math.Abs(tx - sx) / 48); k.HopT = Math.Min(1, k.HopT + dt / k.HopLen); double u = k.Off ? k.HopT : 1 - k.HopT;
                    k.X = sx + (tx - sx) * u; k.Y = sy + (k.HopY - sy) * u - Math.Sin(u * Math.PI) * 4; if (Math.Abs(tx - sx) > 3) k.Dir = (tx > sx) == k.Off ? 1 : -1; pose = '1';
                }
                Person p = k as Person; if (p != null) p.Seat(pose != 'U' && pose != '1' || b.Go || k.HopT < 1 ? pose : 'S');
            }
            if (b.Load != null) { b.Load.X = x - b.Dir * l * 0.18 - b.Load.P.W / 2; b.Load.Y = f - 8 + bob; if (b.Go) b.Load.Dir = b.Dir; }
        }

        // ================= 绘制 =================
        void DrawGiantBehind(Pix c)
        {
            foreach (Giant g in Giants)
            {
                if (g.X > VR || g.X1 < VL) continue; int x = (int)g.X, f = g.Floor; if (g.Behind != null) c.Draw(g.Behind, x, f - g.Behind.H + (g.Kind == 3 ? 1 : 2));
                if (g.Kind == 4) { int px = 0; for (int i = 0; i < g.W; i++) if (g.Prof[i] > g.Prof[px]) px = i; int py = f - g.Prof[px]; c.Rect(x + px, py - 15, 1, 16, Pal.WoodD); int fl = (int)(T * 4) % 2; c.Rect(x + px + 1, py - 15, 9, 3, Pal.Red); c.Rect(x + px + 1, py - 12 + fl, 7, 2, Pal.RedD); for (int i = 6; i < g.W; i += 2) { int a = f - g.Up(g.X + i) - 5; c.Blend(x + i, a, 0xE58A48, 220); if (i % 30 == 0) { c.Rect(x + i, a - 1, 1, 7, 0x4A5272); } } }
                foreach (Worker w in g.Men) { char p = Giant.Place(g.Kind, w.Job); if (p != 'u') DrawWorker(c, g, w, p, f); }
                foreach (Carrier b in g.Boats) DrawCarrier(c, g, b, f, false);
            }
        }
        void DrawGiantFront(Pix c) { foreach (Giant g in Giants) if (g.X < VR && g.X1 > VL) foreach (Carrier b in g.Boats) DrawCarrier(c, g, b, g.Floor, true); }
        void DrawGiantOver(Pix c)
        {
            foreach (Giant g in Giants)
            {
                if (g.X > VR + 24 || g.X1 < VL - 24) continue; int x0 = (int)g.X, f = g.Floor, w = g.W, a = Math.Max(0, c.OX - x0), e = Math.Min(w, c.OX + c.W - x0); Seam(c, g, x0, f);
                if (g.Kind == 3)
                {
                    for (int x = a; x < e; x++) { int t = (int)(Math.Sin(x * 0.2 + T * 3) * 1.2); c.Rect(x0 + x, f + 2 + t, 1, H - f - 2 - t, 0x3D8FA6); c.Set(x0 + x, f + 2 + t, (x + (int)(T * 26)) % 13 < 5 ? 0xF4FCFF : 0x8FD6DE); if (Pix.Hash((x - (int)(T * 30)) / 4, 3, g.Seed) > 0.8) c.Rect(x0 + x, f + 7, 1, 1, 0xBDE8EC); }
                    for (int k = 0; k < 2; k++) for (int x = a - 14; x < e + 14; x++) c.Set(x0 + x, g.Rim - (int)g.Cable(x0 + x, k), k == 0 ? 0xD8DEEA : 0xAEB8CE); continue;
                }
                if (g.Kind == 4) { continue; }
                if (g.Kind == 7) { c.Draw(g.Bed, x0, f - 36); if (Weather == 0 || V.U() < 0.5) for (int i = 0; i < 14; i++) { double q = (T * 0.23 + i * 0.071) % 1; int x = (int)(q * w); c.Blend(x0 + x, f - g.Prof[x] - 1 - i % 3, 0xFBE3B4, (int)(170 * Math.Sin(q * Math.PI))); } continue; }
                c.Draw(g.Bed, x0, f + (g.Kind == 5 ? 0 : 2)); if (g.Kind == 5) { foreach (int q in g.Gaps) { c.Rect(x0 + q - 18, f - 1, 37, 1, 0xE6EBF4); c.Rect(x0 + q - 18, f + 2, 37, 1, 0x9AA5BD); for (int i = -17; i < 18; i += 4) c.Rect(x0 + q + i, f, 1, 2, 0xC6CEDC); foreach (int s in new int[] { -20, 19 }) { c.Rect(x0 + q + s, f - 11, 1, 12, 0x5E6883); c.Rect(x0 + q + s + 1, f - 11, 4, 3, Pal.Red); } } continue; }
                c.Mask(x0, g.MT, g.MB); DrawLife(c, g, x0, f, a, e); c.NoMask(); foreach (Worker m in g.Men) if (Giant.Place(g.Kind, m.Job) == 'u') DrawWorker(c, g, m, 'u', f);
                int calm = g.Kind == 1 ? 3 : g.Kind == 0 ? 2 : 1; for (int x = a; x < e; x++) { int t = (int)Math.Round(Math.Sin(x * (g.Kind == 1 ? 0.09 : 0.17) + T * (g.Kind == 0 ? 2.6 : 1.5)) * calm * 0.6); c.RectA(x0 + x, f + t, 1, 5 - t, g.Kind == 6 ? 0x7E9668 : 0x8CD0EA, 170); int run = (int)(T * (g.Kind == 0 ? 15 : 5)); c.Set(x0 + x, f + t, (x - run) % 17 < 5 && (x - run) % 17 >= 0 ? 0xFFFFFF : g.Kind == 6 ? 0xA9BE8E : 0xBFE8F6); }
                if (g.Kind == 6) for (int i = 0; i < w / 15; i++) { int x = 8 + (int)(Pix.Hash(i, 21, g.Seed) * (w - 16)), h = 7 + (int)(Pix.Hash(i, 22, g.Seed) * 15); if (i % 4 == 0) { c.Rect(x0 + x - 3, f, 8, 2, 0x5FA06C); if (i % 8 == 0) c.Rect(x0 + x, f - 2, 2, 2, Pal.Pink); } else { int s = (int)Math.Round(Math.Sin(T * 1.1 + i) * 0.9); c.Rect(x0 + x, f - h / 2, 1, h / 2 + 2, 0x8A9A5A); c.Rect(x0 + x + s, f - h, 1, h / 2 + 1, 0x9AAA64); c.Rect(x0 + x + s, f - h - 3, 2, 4, 0x7A5238); c.Set(x0 + x + s, f - h - 4, Pal.Snow1); } }
                else for (int i = 0; i < w / 90; i++) { int x = 20 + (int)((Pix.Hash(i, 23, g.Seed) * w + T * (g.Kind == 0 ? 3 : 1)) % (w - 44)), fw = 9 + i * 5 % 12; c.Rect(x0 + x, f - 1, fw, 3, Pal.Snow1); c.Rect(x0 + x + 1, f + 2, fw - 2, 2, 0xA8DCF2); }
                foreach (int s in new int[] { 0, 1 }) { int d = s == 0 ? 1 : -1, px = s == 0 ? x0 - 14 : x0 + w + 13; for (int i = 0; i < 26; i++) { c.Rect(px + d * i, f - 2, 1, 3, i % 4 == 0 ? Pal.WoodDD : Pal.Wood); } for (int i = 16; i < 26; i += 7) c.Rect(px + d * i, f - 5, 2, 12, Pal.WoodDD); c.Rect(px + d * 2, f - 20, 1, 18, Pal.WoodDD); c.Rect(px + d * 2 - 2, f - 23, 5, 5, 0xFFE2A0); c.Glow(px + d * 2, f - 21, 14, 0xFFD98C, 0.6); }
            }
        }
        /// 岸里的土和水底的沙、沙漠的沙、冰川的冰犬牙交错地咬在一起，不是一刀切
        void Seam(Pix c, Giant g, int x0, int f)
        {
            Pix s = g.Kind == 3 ? g.Behind : g.Bed; if (s == null) return; int oy = g.Kind == 3 ? f - s.H + 1 : g.Kind == 7 ? f - 36 : g.Kind == 5 ? f : f + 2, y0 = g.Kind == 3 ? g.Rim + 5 : g.Kind == 7 || g.Kind == 5 ? f + 5 : f + 9;
            for (int k = 0; k < 2; k++) for (int y = y0; y < H; y++)
                {
                    int reach = (int)(4 + 9 * Pix.Hash(y / 5, k, g.Seed) + 9 * Pix.Hash(y / 13, k + 2, g.Seed)), sy = y - oy; if (sy < 0 || sy >= s.H) continue;
                    for (int i = 1; i <= reach; i++) { if (i > reach * 2 / 3 && Pix.Hash(i / 2, y / 2, g.Seed) < 0.45) continue; int sx = Math.Min(s.W - 1, i % 12), v = s.P[sy * s.W + (k == 0 ? sx : s.W - 1 - sx)]; if (v != 0) c.Set(k == 0 ? x0 - i : x0 + g.W - 1 + i, y, Pix.Mix(v & 0xFFFFFF, 0x6C738E, 0.35 * i / reach)); }
                }
        }
        /// 水里的鱼、鲸、水鸟
        void DrawLife(Pix c, Giant g, int x0, int f, int a, int e)
        {
            int w = g.W, d = H - f; int[][] fc = { new int[] { 0xC9CFDA, 0x8FA4B8 }, new int[] { 0xFFB648, 0xF0606C, 0x9FD8F0, 0xFFE08A }, new int[] { 0xE8875A, 0xD9DEE8 }, null, null, null, new int[] { 0x9AAA7A } }; int[] cs = fc[g.Kind];
            if (g.Kind == 1 && d > 40) { double q = (T * 7 + g.Seed % 900) % (w + 160) - 80; int wx = x0 + (int)q, wy = f + d / 2 + (int)(Math.Sin(T * 0.4) * 4); Action<int, int, int, int, int> R = delegate(int rx, int ry, int rw, int rh, int rgb) { int l = Math.Max(rx, x0), r = Math.Min(rx + rw, x0 + w); if (r > l) c.Rect(l, ry, r - l, rh, rgb); }; for (int y = -8; y <= 8; y++) { int hw = (int)(30 * Math.Sqrt(Math.Max(0, 1 - y * y / 72.0))); R(wx - hw, wy + y, hw * 2, 1, y > 3 ? 0xB9CBE2 : y < -5 ? 0x4E6FA4 : 0x3E5C90); } R(wx - 38, wy - 2, 12, 4, 0x3E5C90); int tl = Math.Sin(T * 1.6) > 0 ? -5 : 1; R(wx - 44, wy + tl, 8, 4, 0x3E5C90); R(wx - 41, wy - 2, 4, 4, 0x3E5C90); R(wx + 20, wy - 1, 2, 2, Pal.Ink); R(wx + 4, wy + 6, 9, 4, 0x35507E); }
            for (int i = 0; i < w / 42; i++) { double sp = 5 + Pix.Hash(i, 31, g.Seed) * 11, q = (Pix.Hash(i, 32, g.Seed) * w + T * sp) % (w - 16); int dir = i % 2 == 0 ? 1 : -1, x = x0 + 8 + (int)(dir > 0 ? q : w - 16 - q), y = f + 12 + (int)(Pix.Hash(i, 33, g.Seed) * Math.Max(1, d * (g.Kind == 6 ? 0.25 : 0.55) - 8)) + (int)(Math.Sin(T + i) * 2), col = cs[i % cs.Length]; c.Rect(x - 2, y - 1, 5, 3, col); c.Rect(dir > 0 ? x - 4 : x + 3, y - 1 + (int)(T * 6 + i) % 2, 2, 2, Pix.Mix(col, 0x203050, 0.3)); c.Set(dir > 0 ? x + 2 : x - 2, y - 1, Pal.Ink); }
        }

        void DrawCarrier(Pix c, Giant g, Carrier b, int f, bool front)
        {
            double cx = g.PosX(b); int x = (int)Math.Round(cx), d = b.Dir, l = g.Len, bob = (int)Math.Round(Math.Sin(T * 1.3 + b.Seed)), s = f + bob; Action<int, int, int, int, int> R = delegate(int ax, int up, int w, int h, int rgb) { c.Rect(d > 0 ? x + ax : x - ax - w + 1, s - up - h, w, h, rgb); };
            switch (g.Kind)
            {
                case 0:
                    if (!front) { R(-l / 2 + 4, 8, 18, 12, 0xE4E9F2); R(-l / 2 + 4, 20, 18, 1, 0x7D89A8); R(-l / 2 + 7, 21, 12, 9, Pal.Snow1); R(-l / 2 + 8, 24, 10, 4, 0x9FD8F0); R(-l / 2 + 6, 30, 14, 2, Pal.Red); R(-l / 2 + 6, 32, 14, 1, Pal.Snow1); b.Crew.Show(c, x - d * (l / 2 - 26), s - 8, d, 'S'); c.Rect(x, s - 40, 1, 32, 0x5E6883); for (int i = -l / 2 + 12; i < l / 2 - 2; i += 6) { int y = s - 40 + (int)(Math.Abs(i) * 26.0 / (l / 2)); int n = Math.Abs(i) / 6; c.Rect(x + i, y, 2, 2, Pix.Mix(0x3A4060, BulbColor(n), Lit(n))); if (Lit(n) > 0.6) c.Glow(x + i, y, 5, BulbColor(n), 0.6); } }
                    else { R(-l / 2, 0, l, 8, Pal.Green); R(-l / 2, 6, l, 2, Pal.Cream); R(-l / 2 + 3, -4, l - 6, 4, Pal.GreenD); for (int i = -l / 2 + 6; i < l / 2; i += 12) R(i, 2, 4, 3, Pal.Ink); for (int i = -1; i < 2; i += 2) { bool open = !b.Go && (b.Side == 1) == (i * d > 0); for (int q = 0; q < 12; q++) R(i > 0 ? l / 2 + (open ? q : 0) - 1 : -l / 2 - (open ? q : 0), 7 + (open ? 0 : q), 2, 2, 0x7D89A8); } if (b.Go) Wake(c, x - d * l / 2, f, d); }
                    break;
                case 1:
                    if (!front) { R(-l * 3 / 8, 24, l * 11 / 16, 2, 0xC6CEDC); R(-l / 4, 26, l / 3, 11, 0xE4E9F2); for (int i = -l / 4 + 3; i < l / 12; i += 7) R(i, 29, 4, 4, 0xFFE0A0); R(l / 12, 26, 18, 18, Pal.Snow1); R(l / 12 + 6, 36, 12, 5, 0x9FD8F0); R(-l / 6, 37, 10, 15, Pal.Red); R(-l / 6, 46, 10, 3, Pal.Snow1); R(-l / 6 + 14, 37, 10, 12, Pal.Red); R(-l / 6 + 14, 44, 10, 3, Pal.Snow1); for (int i = 0; i < 5; i++) { double q = (T * 0.25 + i * 0.2) % 1; c.RectA(x - d * (l / 6 - 4) - d * (int)(q * 26) - 2, s - 55 - (int)(q * 16), 4 + (int)(q * 4), 4, 0xD5DCEA, (int)(170 * (1 - q))); } for (int i = -l / 2; i < l / 2; i += 5) { int y = s - 58 + (int)(Math.Abs(i) * 34.0 / (l / 2)); int n = i / 5 + 40; c.Rect(x + i, y, 2, 2, Pix.Mix(0x3A4060, BulbColor(n), Lit(n))); } }
                    else { for (int y = 0; y < 25; y++) R(-l / 2 + (24 - y) / 5, y - 2, l - (24 - y) / 5 - (24 - y) * 2 / 3, 1, y < 5 ? Pal.RedD : y > 21 ? Pal.Snow1 : 0x2F4470); for (int i = -l / 2 + 10; i < l / 2 - 22; i += 9) { R(i, 13, 3, 3, 0xFFE0A0); } R(l / 2 - 22, 9, 3, 6, 0xC6CEDC); for (int i = -l * 3 / 8; i < l * 5 / 16; i += 4) R(i, 23, 1, 8, 0xC6CEDC); R(-l * 3 / 8, 31, l * 11 / 16, 1, 0xE4E9F2); if (b.Go) Wake(c, x - d * l / 2, f, d); }
                    break;
                case 2:
                    if (!front) { int col = Pal.Coat[b.Seed % 7]; R(-2, 3, 2, 52, Pal.WoodD); for (int y = 0; y < 40; y++) { int w = 3 + y * 20 / 40; R(1, 52 - y, w, 1, y / 8 % 2 == 0 ? Pal.Snow1 : col); if (y > 8) R(-3 - (y - 8) * 13 / 32, 50 - y, (y - 8) * 13 / 32, 1, 0xE4E9F2); } R(1, 55, 6, 3, Pal.Red); b.Crew.Show(c, x - d * 20, s - 3, d, 'T'); }
                    else { for (int y = 0; y < 8; y++) R(-l / 2 + (7 - y) / 2, y - 2, l - (7 - y) * 2, 1, y > 5 ? Pal.Cream : y % 3 == 0 ? Pal.WoodD : Pal.Wood); if (b.Go) Wake(c, x - d * l / 2, f, d); }
                    break;
                case 3:
                    {
                        int k = g.Boats.IndexOf(b) % 2, rim = g.Rim; if (!front) { foreach (int side in new int[] { 0, 1 }) { int px = side == 0 ? (int)g.X - 13 : (int)g.X1 + 12, top = rim - (int)g.Cable(px, k); c.Rect(px - 1, top - 2, 3, rim - top + 4, Pal.WoodD); c.Rect(px - 4, top - 4, 9, 2, Pal.Wood); c.Rect(px - 4, top - 5, 9, 1, Pal.Snow1); } break; }
                        int y = rim - (int)Math.Round(g.Cable(cx, k)); c.Rect(x - 3, y - 2, 7, 4, 0x3A4060); c.Rect(x - 2, y - 1, 5, 1, Pal.Gold); c.Rect(x, y + 2, 1, 6, 0x5E6883); if (b.Riders.Count > 0) { c.Line(x, y + 8, x - 3, y + 24, Pal.RedD); c.Line(x, y + 8, x + 3, y + 24, Pal.RedD); } else c.Rect(x - 2, y + 8, 5, 2, Pal.RedD); break;
                    }
                case 4: case 5:
                    {
                        if (front) break; double hx = Trail(b, 0, 15); int hy = f - (g.Kind == 4 ? g.Up(hx) - 1 : 0); b.Crew.Show(c, (int)hx, hy, d, b.Go ? (g.Kind == 4 ? 'U' : '1') : 'W'); double lx = hx, ly = hy - 12; foreach (Body r in b.Riders) { double my = (ly + r.Y - 12) / 2 + 3, mx = (lx + r.X) / 2; c.Line((int)lx, (int)ly, (int)mx, (int)my, Pal.Red); c.Line((int)mx, (int)my, (int)r.X, (int)r.Y - 12, Pal.Red); lx = r.X; ly = r.Y - 12; } if (g.Kind == 4) c.Rect((int)hx + d * 7, hy - 20, 1, 8, 0x8A5A3C); if (g.Kind == 4) c.Rect((int)hx + d * 7 - 2, hy - 21, 5, 1, 0xC6CEDC); break;
                    }
                case 6:
                    if (!front) { R(-l / 2 + 2, 7, 3, 24, 0x5E6883); for (int i = 0; i < 40; i++) { double t = i * Math.PI / 20; c.Set(x - d * (l / 2 - 3) + (int)(Math.Cos(t) * 4), s - 20 + (int)(Math.Sin(t) * 13), 0xC6CEDC); } int bl = (int)(Math.Abs(Math.Sin(T * (b.Go ? 23 : 1.5))) * 11); c.RectA(x - d * (l / 2 - 3), s - 20 - bl, 2, bl * 2, 0xF4F7FC, b.Go ? 150 : 255); R(-l / 2 + 8, 7, 9, 8, 0x4A5272); b.Crew.Show(c, x - d * (l / 2 - 14), s - 9, d, 'T'); }
                    else { for (int y = 0; y < 7; y++) R(-l / 2, y - 1, l - (6 - y) * 2, 1, y > 4 ? Pal.Snow1 : Pal.Gold); R(-l / 2 + 4, 1, l - 16, 1, Pal.GoldD); if (b.Go) { Wake(c, x - d * l / 2, f, d); if (V.U() < 0.4) Puff(cx - d * l / 2, f - 2, 1, 0xDDF3FA, 26); } }
                    break;
                default:
                    {
                        if (front) break; double hx = Trail(b, 0, 34); int hy = f - g.Up(hx) + 1; b.Crew.Show(c, (int)hx, hy, d, b.Go ? '1' : 'S'); double px = hx + d * 3, py = hy - 11;
                        for (int i = 1; i <= 3; i++) { double mx = Trail(b, i, 34); int my = f - g.Up(mx) + 1; Camel(c, (int)mx, my, d, b.Go ? T * 5 + i : 0, i, i <= b.Riders.Count); c.Line((int)px, (int)py, (int)mx + d * 17, my - 24, Pal.WoodD, 220); px = mx - d * 13; py = my - 15; } break;
                    }
            }
        }
        void Wake(Pix c, int x, int f, int d) { for (int i = 0; i < 22; i++) c.Blend(x - d * i, f - 1 + (int)(Math.Sin(i * 0.8 + T * 9) * 1.2), 0xFFFFFF, 220 - i * 9); }
        void Camel(Pix c, int x, int y, int d, double ph, int k, bool ridden)
        {
            int col = 0xC99A5E, dk = 0x9A6E40; Action<int, int, int, int, int> R = delegate(int ax, int up, int w, int h, int rgb) { c.Rect(d > 0 ? x + ax : x - ax - w + 1, y - up - h, w, h, rgb); }; int s = (int)Math.Round(Math.Sin(ph) * 2);
            R(-10 + s, 0, 2, 10, dk); R(-6 - s, 0, 2, 10, col); R(5 + s, 0, 2, 10, dk); R(9 - s, 0, 2, 10, col); R(-12, 9, 24, 8, col); R(-12, 9, 24, 2, dk); R(-9, 17, 7, 4, col); R(-8, 21, 5, 2, dk); R(4, 17, 7, 4, col); R(5, 21, 5, 2, dk);
            R(11, 13, 4, 5, col); R(14, 16, 3, 9, col); R(14, 24, 7, 4, col); R(19, 24, 2, 2, dk); R(15, 28, 2, 1, dk); c.Set(x + d * 17, y - 27, Pal.Ink); R(-14, 10, 2, 6, dk); int bl = Pal.Coat[(k * 2 + 1) % 7]; R(-3, 10, 7, 9, bl); R(-3, 12, 7, 1, Pal.Gold); R(-3, 9, 7, 1, Pal.Gold); if (!ridden) { R(-8, 12, 5, 6, 0x8A5A3C); R(4, 12, 5, 6, 0x8A5A3C); } R(14, 21, 3, 2, Pal.Red); R(15, 19, 1, 2, Pal.Gold);
        }

        // ---------- 职业 ----------
        void DrawWorker(Pix c, Giant g, Worker w, char place, int f)
        {
            int s = w.Seed, x = (int)g.X + (int)(26 + w.U * (g.W - 52)), y = f + 1, d = s % 2 == 0 ? 1 : -1, bob = (int)Math.Round(Math.Sin(T * 1.4 + s)); char tool = Giant.Tool(g.Kind, w.Job), pose = 'H'; double t = T + s % 50;
            switch (place)
            {
                case 'o': y = f - 3 + bob; x += (int)(Math.Sin(t * 0.13) * 12); w.P.Show(c, x - d * 4, y, d, 'T'); { int col = Pal.Coat[s % 7]; for (int i = 0; i < 7; i++) c.Rect(x - 17 + (6 - i < 3 ? 0 : (6 - i) / 2), y - 4 + (6 - i < 0 ? 0 : i), 34 - i, 1, i == 0 ? Pal.Cream : i < 4 ? col : Pix.Mix(col, 0x201C40, 0.3)); } Tool(c, tool, x - d * 4, y + 3, d, t, s, f); return;
                case 'u': y = f + (H - f) * 3 / 5 + (int)(Math.Sin(t * 0.7) * 3); x += (int)(Math.Sin(t * 0.11) * 24); if (tool == 'X') { c.Ball(x, y - 6, 9, 0xFFE08A, 0xF2B84B, 0xB97F2C); c.Rect(x - 18, y - 9, 12, 7, 0xF2B84B); c.Rect(x - 21, y - 11, 3, 11, Pal.Red); c.Ball(x + 4, y - 6, 5, 0xDFF6FF, 0x8FD0EC, 0x5AA0C8); c.Rect(x + 2, y - 7, 5, 5, 0xF3CBA9); c.Rect(x + 2, y - 9, 5, 2, Pal.Red); c.Set(x + 5, y - 5, Pal.Ink); for (int i = 0; i < 34; i++) for (int q = -i / 4; q <= i / 4; q++) c.Blend(x + 12 + i, y - 3 + q + i / 5, 0xFFF2B8, 90 - i * 2); } else { w.P.Show(c, x, y + 8, d, 'T'); Tool(c, tool, x, y + 8, d, t, s, f); c.Line(x - d * 3, y - 6, x - d * 14, f + 2, 0xE8C060, 200); } for (int i = 0; i < 4; i++) { double q = (t * 0.5 + i * 0.25) % 1; int by = y - 14 - (int)(q * (y - f - 14)); if (by > f + 3) c.Rect(x + (int)(Math.Sin(q * 9 + i) * 2), by, 2, 2, 0xD8F2FC); } return;
                case 'i': for (int i = -20; i <= 20; i++) { int h = (int)(9 * Math.Sqrt(Math.Max(0, 1 - i * i / 420.0)) + Pix.Hash(i / 4, 1, s) * 3); c.Rect(x + i, f - h, 1, h + 6, Pix.Mix(0x7D859E, 0x565E7C, Pix.Hash(i / 3, 2, s))); c.Rect(x + i, f - h, 1, 2, Pal.Snow1); } if (g.Kind == 1) { for (int q = 0; q < 58; q++) { int hw = 4 + (57 - q) / 12 - 0; hw = 4 + (58 - q) / 14; c.Rect(x - 6 - hw, f - 8 - q, hw * 2, 1, q / 10 % 2 == 0 ? Pal.Snow1 : Pal.Red); } c.Rect(x - 12, f - 75, 12, 9, 0xFFE9A8); c.Rect(x - 13, f - 67, 14, 2, 0x39425F); c.Rect(x - 11, f - 79, 10, 4, Pal.Red); double u = Math.Sin(T * 0.7); for (int i = 4; i < 110; i++) for (int q = -i / 10; q <= i / 10; q++) c.Blend(x - 6 + (int)(i * u), f - 71 + q, 0xFFF2B8, (int)(80 * (1 - i / 110.0) * Math.Abs(u))); c.Glow(x - 6, f - 71, 14, 0xFFE9A8, 1); x += 9; } else { c.Rect(x - 12, f - 32, 2, 24, Pal.Snow1); c.Rect(x + 2, f - 32, 2, 24, Pal.Snow1); c.Rect(x - 14, f - 33, 20, 3, Pal.Red); y = f - 32; d = 1; w.P.Show(c, x - 5, y, d, 'T'); Tool(c, tool, x - 5, y, d, t, s, f); return; } y = f - 8; break;
                case 't': { int top = f - Math.Min(118, H - 64 - 60); for (int q = top; q < f + 4; q++) { int hw = 2 + (q - top) / 40; c.Rect(x - hw, q, hw * 2 + 1, 1, q > f - 12 ? Pal.Gold : 0xE4E9F2); c.Set(x + hw, q, 0xAAB4CA); } for (int k = 0; k < 3; k++) { double a = t * 0.9 + k * Math.PI * 2 / 3; c.Line(x, top, x + (int)(Math.Cos(a) * 34), top + (int)(Math.Sin(a) * 34), 0xF4F7FC); c.Line(x + 1, top, x + 1 + (int)(Math.Cos(a) * 30), top + (int)(Math.Sin(a) * 30), 0xD3DCEA); } c.Rect(x - 3, top - 2, 7, 5, 0x9AA5BD); y = f - 12 - (int)((Math.Sin(t * 0.2) * 0.5 + 0.5) * Math.Max(10, f - top - 60)); c.Rect(x + 5, top + 6, 1, f - top - 16, 0x5E6883); x += 9; d = -1; pose = 'U'; break; }
                case 'z': { int k = s % 2, rim = g.Rim; double zx = x + Math.Sin(t * 0.16) * Math.Min(60, g.W * 0.12); int cy = rim - (int)g.Cable(zx, k); x = (int)zx; d = Math.Cos(t * 0.16) > 0 ? 1 : -1; c.Rect(x - 3, cy - 2, 7, 4, 0x3A4060); y = cy + 38; w.P.Show(c, x, y, d, 'C'); c.Line(x, cy + 2, x - 3, cy + 23, Pal.RedD); c.Line(x, cy + 2, x + 3, cy + 23, Pal.RedD); Tool(c, tool, x, y, d, t, s, f); return; }
                case 'c': { int top; if (g.Kind == 4) { top = f - g.Up(x) + 4; y = Math.Min(f - 34, top + 44 + (int)(Math.Sin(t * 0.3) * 9)); if (y < top + 26) y = top + 26; } else { top = g.Rim - 30; y = top + 62 + (int)(Math.Sin(t * 0.3) * 14); } c.Line(x + d * 2, top - 3, x + d * 2, y - 14, Pal.Red); c.Rect(x + d * 2 - 1, top - 4, 3, 3, 0xC6CEDC); pose = 'T'; break; }
                case 'l': y = g.Kind == 3 ? f - 34 - s % 14 : f - 6; if (g.Kind == 3) { c.Rect(x - 15, y, 30, 4, 0x8A5C58); c.Rect(x - 15, y, 30, 2, Pal.Snow1); c.Rect(x - 10, y + 4, 20, 2, 0x6A4850); } else { for (int i = -17; i <= 17; i++) { int h = 7 - i * i / 60; c.Rect(x + i, f - h, 1, h + 4, 0x5E6A44); c.Rect(x + i, f - h, 1, 1, Pix.Hash(i, 1, s) < 0.6 ? Pal.Snow1 : 0x8AA05E); } } break;
                case 'n': x = Math.Max((int)g.X + g.Rise + 14, Math.Min((int)g.X1 - g.Rise - 14, x)); y = f; break;
                case 'r': { x = (int)g.X + g.W * 7 / 10; int gy = f - g.Up(x); c.Rect(x - 13, gy - 16, 20, 18, 0xE4E9F2); c.Rect(x - 13, gy - 9, 20, 1, 0xB4BED2); c.Rect(x - 10, gy - 13, 5, 5, 0xFFE0A0); c.Rect(x - 15, gy - 19, 24, 3, Pal.Red); c.Rect(x - 15, gy - 20, 24, 1, Pal.Snow1); c.Rect(x - 4, gy - 34, 1, 14, 0x5E6883); int k = (int)(Math.Sin(t * 5) * 4); c.Rect(x - 4 - Math.Abs(k), gy - 34, Math.Abs(k) * 2 + 1, 2, 0x9AA5BD); x += 13; y = f - g.Up(x) + 1; d = 1; break; }
                default: y = f - (g.Kind == 4 || g.Kind == 7 ? g.Up(x) : 0) + 1; if (g.Kind == 5) foreach (int q in g.Gaps) if (Math.Abs(x - g.X - q) < 24 && tool != 'W') x = (int)g.X + q + 30; break;
            }
            w.P.Show(c, x, y, d, pose); Tool(c, tool, x, y, d, t, s, f);
        }
        /// 手在 (x+6d, y-11)，工具都从这里画起
        void Tool(Pix c, char k, int x, int y, int d, double t, int s, int f)
        {
            int hx = x + d * 6, hy = y - 11, m = Math.Sin(t * 4) > 0 ? 1 : 0; Action<int, int, int, int, int> R = delegate(int ax, int ay, int w, int h, int rgb) { c.Rect(d > 0 ? hx + ax : hx - ax - w + 1, hy + ay, w, h, rgb); };
            switch (k)
            {
                case 'L': R(0, -9, 1, 17, Pal.WoodD); R(22, 6, 9, 6, Pal.Red); R(24, -4, 5, 10, Pal.Red); R(25, -7, 3, 3, m > 0 ? 0xFFE9A8 : 0x7A5A3A); if (m > 0) c.Glow(hx + d * 26, hy - 6, 9, 0xFFD766, 0.9); R(22, 1, 9, 2, Pal.Snow1); break; // 航标
                case 'M': R(0, -3, 6, 4, Pal.Cream); R(5, -5, 3, 8, 0xE58A48); if (m > 0) R(10, -4, 1, 6, 0xFFFFFF); break; // 喊话筒
                case 'h': case 'm': R(-1, -2, 6, 7, k == 'h' ? 0x2A3052 : Pal.Cream); if (k == 'h') { R(0, -1, 4, 4, 0x9FD8F0); c.Line(hx + d * 9, hy + 2, hx + d * 9, y + 12, 0xE4E9F2, 220); R(8, 13, 3, 6, 0xF4F7FC); } else { R(0, 0, 4, 1, 0x8A5A3C); R(0, 2, 3, 1, 0x4F8F62); R(9, 6, 5, 4, 0x8A5C58); R(9, 6, 5, 1, 0xC79A7E); } break; // 仪器 / 图纸
                case 'R': c.Ball(hx + d * 2, hy + 1, 5, 0xFF7A5A, 0xF0573C, 0xB03A2C); c.Ball(hx + d * 2, hy + 1, 2, 0xF4F7FC, 0xF4F7FC, 0xD3DCEA); R(1, -4, 2, 2, Pal.Snow1); R(1, 4, 2, 2, Pal.Snow1); break; // 救生圈
                case 'N': { int q = m * 2; c.Line(hx, hy, hx + d * 16, hy - 12 + q, Pal.WoodD); c.Line(hx + d * 16, hy - 12 + q, hx + d * 18, Math.Max(hy + 10, f + 3), 0xE4E9F2, 210); if (Math.Sin(t * 0.8) > 0.4) { R(15, 2, 6, 3, 0xC9CFDA); R(21, 1 + m, 2, 3, 0x8FA4B8); } break; } // 鱼竿渔网
                case 'P': R(0, -18, 1, 32, Pal.Wood); R(-1, -20, 3, 3, Pal.Red); R(8, 2, 8, 6, Pal.Wood); for (int i = 0; i < 3; i++) R(9 + i * 2, 0 - (i + m) % 2, 2, 3, 0xD9DEE8); break;
                case 'G': c.Line(hx - d * 3, hy - 6, hx + d * 9, y - 1, Pal.WoodD); R(8 + m, 8, 5, 3, 0xE0B45C); R(-14, 1, 5, 9, 0x4F8F62); R(-14, 0, 5, 1, 0x32594C); break; // 夹子、扫把
                case 'S': c.Line(hx, hy, hx + d * 5, hy + 7, Pal.WoodD); R(4 + m, 6, 4, 2, 0xC6CEDC); for (int i = 0; i < 4; i++) R(9 + i * 3, 2 + i % 2, 1, 9, i % 2 == 0 ? 0x5FA06C : 0x8AA05E); R(9, 1, 3, 2, Pal.Pink); break; // 采摘
                case 'K': R(-13, -2, 7, 8, s % 2 == 0 && k == 'K' ? 0x8A5A3C : 0x8A5A3C); R(-12, 0, 5, 4, Pal.Snow1); R(-10, 0, 1, 4, Pal.Red); R(-12, 1, 5, 1, Pal.Red); break; // 药箱 / 邮包
                case 'W': R(0, -2, 5, 2, 0xC6CEDC); R(4, -3, 3, 4, 0x9AA5BD); if (m > 0) { R(8, -2, 1, 1, 0xFFE08A); R(9, -4, 1, 1, 0xFFB648); R(9, 0, 1, 1, 0xFFE08A); } break; // 扳手
                case 'H': R(0, -4 + m * 3, 1, 8, Pal.Wood); R(-2, -5 + m * 3, 6, 3, 0x9AA5BD); if (m > 0) R(6, 0, 2, 2, 0xFFE08A); break;
                case 'C': R(-16, -13, 6, 14, 0x9A6A45); R(-16, -13, 6, 2, Pal.Red); R(-15, -18, 5, 5, 0xC99A66); R(0, -4, 1, 14, 0x8A5A3C); break; // 背负
                case 'B': R(-1, -8, 5, 3, 0x2A3052); R(4, -8, 1, 3, 0x9FD8F0); break; // 望远镜
                case 'D': R(3, -16, 2, 27, 0x9AA5BD); R(0, -4, 8, 5, Pal.Red); for (int i = 0; i < 4; i++) R(4 - (i + (int)(t * 8)) % 2, 2 + i * 2, 2, 1, 0x39425F); R(12, 6, 12, 3, 0xBFE8F6); R(12, 6, 12, 1, 0xFFFFFF); break; // 冰芯钻
                case 'T': R(1, -14, 1, 25, 0x5E6883); R(-3, -15, 9, 3, 0x9AA5BD); R(9, 3, 9, 8, 0x6C7896); R(10, 5, 4, 3, 0x9FE0A8); R(13, -5, 1, 8, 0x5E6883); R(11, -7, 6, 3, 0x3A5A90); break; // 监测 / 水泵
            }
        }
    }
}
