// 场景：地形、天气、彩灯、事件，以及全部绘制
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public class Settings
    {
        public double Snow = 1, Kids = 7; public bool Lights = false, Aurora = false, AllScreens = true, Clock = true; public double Scroll = 4 /*低分辨率像素/秒*/; public bool Sky = true /*天上飞的东西*/; public int Paper = 1 /*背景，见 Paper.Names*/, Layer = 0 /*0桌面图标后面 1置顶*/, Scale = 0 /*0自动*/, Fps = 30;
    }
    public class Flake { public double X, Y, V, Ph; public int Size, Layer; }
    public class Spark { public double X, Y, VX, VY, G, Life, Max; public int C, Size; }
    public class Ball { public double X, Y, VX, VY; public Kid Owner; public bool AtCursor; public double TX, TY; }
    public class Present { public double X, Y, VY, Age; public int Color; public bool Landed, Chute; }
    public class Prop { public Bld B; public int Big; public Piece Item; public int Kind, X, Y, Seed; public Pix S; public List<Lamp> Lamps = new List<Lamp>(); public int Door; public Lamp Chimney; public double T; public int Top;
        public int Who = -1, Act1, Act2, Attic, DoorWho = -1; public double ElderT, DoorT, Shake, Shine; public readonly List<Kid> In = new List<Kid>(); public readonly List<int[]> Hung = new List<int[]>(); // 互动状态：窗里的长辈、门、摇晃、许愿发光、屋里的小孩、小孩挂上去的彩球
        public int CX { get { return X + S.W / 2; } }
        public void Open(double t, int who) { DoorT = Math.Max(DoorT, t); DoorWho = who; } }
    public class Snowman
    {
        public double X, Prog, BuildT, Life, Size, Melt, Age, Hop; public int Balls, Shape, Hat, Nose, Scarf, Skin; public bool Alive, Done; public int Helpers;
        public double R(int i) { double r = 7.2 * Size; for (int k = 0; k < i; k++) r *= 0.76; return r; }
    }
    public class Meteor { public double X, Y, VX, VY, Life; }
    public class Santa { public double X, Y, Y0, T, V, Wait; public int Dir, Deer, Left; public bool Nose; }

    public partial class Scene
    {
        public const int B = 8; public const double Grav = 260;
        // W 是模拟世界的宽度：左边距 + 可见宽度 VW + 右边距；镜头每走满一格方块，整个世界左移一格
        /// 画面两侧各多留一段看不见的真实世界：那里的人和动物一样过日子，镜头到了才看见
        public const int ML = 240, MR = 240; public readonly int W, H, VW; public readonly Pix Cv, Top; public Settings Cfg;
        public double Cam; int absX; // Cam ∈ [0, B)；absX：累计左移的像素
        public double VL { get { return ML + Cam; } } public double VR { get { return ML + Cam + VW; } } public bool Moving { get { return Cfg.Scroll > 0.01; } }
        class Chunk { public uint Seed; public double X, Bits; public int Scheme, Mode, District, Dir, Deep, Air, Seed2; public int[] MT, MB; public int L, Span; /* 隧道和高架在这段路里的起点和长度，两头各留一截实土，和隔壁的隧道不会头碰头 */ public Area Area; public Density Crowd; public double Mood = 1, Herd = 1; public Pix Back; public bool Wild { get { return District >= Flow.City; } } public double TrainX, TrainWait = 3, Stopped; } readonly List<Chunk> chunks = new List<Chunk>(); Chunk here; int chunkCols, beltCols; uint nextSeed; public Area HereArea { get { return here.Area; } } public string Place { get { return here.Area == null ? Flow.Names[here.District] : here.Area.Name + "（" + Flow.Names[here.District] + "）"; } }
        class Col { public int H, Top; public bool Ice, Raw; public int[] Kinds; public int Tex; } readonly Queue<Col> ahead = new Queue<Col>();
        public uint Seed { get { return here.Seed; } } public double WorldBits { get { return here.Bits; } } public int Travelled { get { return absX; } }
        readonly Rng rng; public readonly Rng V; // rng：记账的骰子；V：粒子飞溅等纯装饰抖动
        int[] hgt; bool[] ice; double[] snow; Pix terrain; int cols, oldScheme; double schemeT = 99;
        public List<Prop> Props = new List<Prop>(); public List<Kid> Kids = new List<Kid>(); public List<Critter> Beasts = new List<Critter>(); public List<Snowman> Men = new List<Snowman>();
        public List<Ball> Balls = new List<Ball>(); public List<Present> Gifts = new List<Present>(); public List<Spark> Sparks = new List<Spark>();
        List<Flake> flakes = new List<Flake>(); List<Meteor> meteors = new List<Meteor>(); public Santa Klaus;
        public int Weather, Scheme, Mode; public double Wind, T; double weatherT, modeT, spawnAcc, auroraT = -1, auroraLen = 26, auroraA; int auroraHue;
        double nSanta, nStar, nAurora, nFight, nAnimal, nKid; public string LastEvent = "世界诞生"; public double LastEventT;
        class Span { public double X0, X1, Sag; public int Hang; } List<Span> spans = new List<Span>(); List<bool> dead = new List<bool>();
        public double MX = -999, MY = -999, MVX, MVY; // 鼠标（低分辨率坐标）
        static readonly double[] Amount = { 20, 90, 210, 390, 620 }, WindMu = { 0, 3, 7, 13, 34 }, WindSd = { 3, 6, 9, 13, 24 };

        public Scene(int w, int h, uint seed, Settings cfg)
        {
            VW = w; W = (ML + w + MR + B - 1) / B * B; H = h; Cfg = cfg; Cv = new Pix(w + 1, h); Top = new Pix(w, Math.Min(h, 56)); rng = new Rng(seed); V = new Rng(seed ^ 0xABCDEF1234UL); D.R = rng;
            Build(seed);
            weatherT = D.Exp("weather.stay"); modeT = D.Exp("light.stay");
            nSanta = 300 + D.Exp("santa.wait"); nStar = Ev("ev.star"); nAurora = Ev("ev.aurora"); nFight = Ev("ev.fight"); nAnimal = D.Exp("ev.animal"); nKid = D.Exp("kid.arrive"); Weigh();
            Tread(); Settle();
            int f = (int)Target(); for (int i = 0; i < f; i++) { AddFlake(); flakes[flakes.Count - 1].Y = V.Range(0, H - 20); }
        }
        // 12 月 24、25 日事件频率翻倍
        static double Ev(string k) { DateTime d = DateTime.Now; return D.Exp(k, d.Month == 12 && (d.Day == 24 || d.Day == 25) ? 0.5 : 1); }
        /// 画面中央这一段的下一段路，和一直看着它走过去会遇到的一样
        public uint Ahead { get { int i = chunks.IndexOf(here); return i >= 0 && i + 1 < chunks.Count ? chunks[i + 1].Seed : nextSeed; } }
        /// 接着上一段路往前走：天气和风不突变，圣诞老人接着原来的倒计时。隔得太久就让天气自己变
        public void Inherit(Scene o, double gone) { nSanta = Math.Max(20, o.nSanta - gone); if (gone > 1800) return; Weather = o.Weather; Wind = o.Wind; weatherT = Math.Max(20, o.weatherT - gone); }
        double Target() { return Amount[Weather] * Cfg.Snow * W * H / (640.0 * 360); }
        public void Say(string s) { LastEvent = s; LastEventT = T; }

        // ================= 生成世界 =================
        void Build(uint seed)
        {
            cols = W / B; hgt = new int[cols]; ice = new bool[cols]; snow = new double[W]; terrain = new Pix(W, 10 * B); chunkCols = (VW + B - 1) / B; beltCols = Math.Max(14, chunkCols / 4); chunkCols += beltCols; /* 每段路 = 一屏正文 + 四分之一屏过渡带 */ nextSeed = seed;
            Weather = D.Pick("sky.1");
            // 画面左边看不见的那一截，是通向这里的上一段路的末尾；画面正好从这个种子的开头开始
            Rng back = new Rng(seed ^ 0x3C6EF372UL); do nextSeed = (uint)back.Int(int.MaxValue); while (Flow.Decode(nextSeed) / 2 >= Flow.Giant); arrive = seed; Generate(ML - chunkCols * B); arrive = null;
            for (int i = chunkCols - ML / B; i > 0; i--) ahead.Dequeue();
            for (int i = 0; i < cols; i++)
            {
                if (ahead.Count == 0) Generate(i * B); PutColumn(i, ahead.Dequeue());
            }
            foreach (Chunk c in chunks) if (c.X <= ML) here = c; Scheme = oldScheme = here.Scheme; Mode = here.Mode;
            for (double a = -V.Range(0, 60); a < VW;) { Span s = new Span(); s.X0 = a; a += D.Normal("light.span", 45, 150); s.X1 = a; s.Sag = D.Normal("light.sag", 4, 26); s.Hang = D.Pick("light.hang"); spans.Add(s); for (int k = 0; k < 16; k++) dead.Add(D.Chance("light.dead")); }
        }
        /// 生成一屏宽的新路段。路段只由自己的种子决定，所以记下种子就能重新走到这里
        uint? arrive; void Generate(double startX)
        {
            Chunk ch = new Chunk(); ch.Seed = nextSeed; ch.X = startX; int state = Flow.Decode(ch.Seed); ch.District = state / 2; ch.Dir = state % 2; bool wild = ch.Wild;
            Rng old = D.R, g = new Rng(ch.Seed), v = new Rng(ch.Seed ^ 0x77777777UL); double saveBits = D.Bits; D.Bits = 0;
            if (!wild) { int ai = Zone.Decode(ch.Seed, ch.District); D.Note("area." + ch.District, ai); ch.Area = Zone.In[ch.District][ai]; }
            D.R = new Rng(ch.Seed ^ 0x2222222222UL); nextSeed = Flow.Next(ch.Seed, state, ch.Area); if (arrive != null) nextSeed = arrive.Value; int to = Flow.Decode(nextSeed) / 2; Area toA = Zone.Of(nextSeed, to); D.R = g; // 先看好下一站，才知道往哪儿过渡
            ch.Scheme = D.Pick("light.scheme"); ch.Mode = D.Pick("light.mode"); int n = chunkCols, width = n * B; int[] hh = new int[n]; bool[] ic = new bool[n];
            ch.Deep = wild ? new int[] { 0, 3, 4, 5 }[D.Pick("wild.deep")] : D.Pick(ch.Area.Name == "矿山" ? "deep.mine" : "deep." + ch.District); ch.Air = wild ? (ch.District == 9 && D.Chance("wild.cable") ? 1 : 0) : D.Pick("air." + ch.District); ch.Seed2 = (int)(ch.Seed & 0xFFFFF); ch.L = 8 + v.Int(34); ch.Span = width - ch.L - 24 - v.Int(60); List<Prop> mine = new List<Prop>();
            int cur = 8; for (int i = 0; i < n;) { int run = 2 + (int)D.Exp("terrain.run"); for (int k = 0; k < run && i < n; k++) hh[i++] = cur; int s = D.Pick("terrain.step") - 1; cur += s; if (cur < 7) cur = 8; if (cur > 9) cur = 8; }
            bool big = ch.District >= Flow.Giant, toBig = to >= Flow.Giant; int band = beltCols * B, from = width - band * 3 / 2; if (big) { ch.Air = 0; if (ch.District != 17) ch.Deep = 0; MakeGiant(ch, hh, ic, startX, g, v); from = width - band; }
            if (to == 16 || to == 17) for (int i = n - 6; i < n; i++) if (!ic[i]) hh[i] = Math.Max(hh[i], 9); // 走到崖边和山脚，地势先抬起来
            Plan q = new Plan(); q.Seed = ch.Seed; q.Area = ch.Area; q.Core = wild || big; if (toA != null) { q.Ban.Add(Zone.Kind(Zone.Opening(nextSeed, toA))); foreach (string m in toA.Marks) q.Ban.Add(Zone.Kind(m)); } q.G = g; q.Ch = ch; q.Width = width; int belt = Zone.Belt(ch.District, to), body = from; double heart = v.Range(0.2, 0.5) * body, metro = ch.Deep == 1 ? v.Range(0.62, 0.8) * body : 1e9; bool core = wild || big, placed = big || wild && !D.Chance("wild.xmas"); if (wild) heart = v.Range(0.15, 0.8) * body;
            int last = -1; double x = big ? from + 46 : v.Range(2, 12); double f0 = Zone.Floors(ch.District, ch.Area), f1 = Zone.Floors(to, toA), g0 = Zone.Gap(ch.District, ch.Area), g1 = Zone.Gap(to, toA);
            while (x < width - 12)
            {
                q.Late = x > body * 0.55; Prop p = new Prop(); p.Seed = g.Int(100000); double u = Math.Max(0, (x - from) / (width - from)), e = Ease(u); int room = width - (int)x - 2, cap = u <= 0 ? 99 : Math.Max(1, (int)Math.Round(f0 + (f1 - f0) * e)); bool ok;
                if (!core && x > heart - 30) { core = q.Core = true; string c = ch.Area.Core[ch.Area.Core.Length == 1 ? 0 : D.Pick("core." + ch.Area.Id)]; q.RunLeft = 0; ok = Put(p, c, q, room, 99, 0); if (ok) q.Used[c] = q.Count(c) + 1; else ok = PutArea(p, ch.Area, q, room, 99, false); }
                else if (core && !placed && x > heart - 25)
                { // 圣诞树立在核心建筑旁边的空地上
                    placed = ok = true; p.Kind = 100; int h = (int)(82 * D.Normal("pine.size", 0.8, 1.25)); p.S = Art.Pine(h, 0, p.Seed, true, p.Lamps); p.Top = D.Pick("xmas.top");
                }
                else if (x > metro && u <= 0) { metro = 1e9; q.RunLeft = 0; ok = Put(p, "地铁站", q, room, 99, 0); }
                else if (u <= 0) ok = wild ? PutWild(p, ch.District, q, room, false) : PutArea(p, ch.Area, q, room, 99, false);
                else
                {
                    // 过渡带：先是这边的景物渐渐变少变矮，中间夹着城郊、绿化带、水岸之类，再慢慢变成那边的样子
                    double mid = belt < 0 ? 0 : big ? 1 - 0.8 * e : toBig ? 0.25 + 0.75 * e : 0.75 * Math.Sin(Math.PI * Math.Min(1, u)); if (u > 0.35) q.RunLeft = 0;
                    if (g.U() < mid) { Table t = D.Get("belt." + belt); string c = t.Opts[D.Pick(t.Key)]; if (Clash(q, c, true) || q.Count("带" + c) >= (Zone.Def(c) != null ? 1 : Plants.ContainsKey(c) ? 9 : 2)) c = belt == 2 || belt < 2 ? "小松树" : "灌木"; ok = Put(p, c, q, room, Math.Max(2, cap), 0); if (ok) q.Used["带" + c] = q.Count("带" + c) + 1; }
                    else { bool far = !toBig && (big || g.U() < e); int sc = far ? to : ch.District; ok = sc >= Flow.Giant ? Put(p, "岩石", q, room, 1, 0) : sc >= Flow.City ? PutWild(p, sc, q, room, true) : PutArea(p, far ? toA : ch.Area, q, room, cap, true); }
                }
                if (!ok && !Put(p, "灌木", q, room, 1, 0)) { x += 6; continue; }
                p.X = (int)x; int lv = Level(p, hh, n); if (p.X / B <= last && lv != hh[p.X / B]) { p.X = (last + 1) * B; lv = Level(p, hh, n); } // 和前一件共用一格、高低又不同：往后让一格，免得把前一件埋掉半边
                if (p.X + p.S.W > width) { if (p.Kind != 100) break; p.X = width - p.S.W - 1; lv = p.X / B <= last ? hh[p.X / B] : Level(p, hh, n); }
                int b0 = p.X / B, b1 = Math.Min(n - 1, (p.X + p.S.W - 1) / B); last = b1; for (int i = b0; i <= b1; i++) { hh[i] = lv; if ((p.Kind == 8 || p.Kind == 407) && i > b0 && i < b1) ic[i] = true; }
                p.Y = H - lv * B + 1 - Rise(p); { double gs = g0 + (g1 - g0) * e, gap = D.Normal("struct.gap", 2, 60); x = p.X + p.S.W + (q.RunLeft > 0 ? 2 + gap * gs * 0.35 : wild && u <= 0 ? gap * Nature.Gap[ch.District - Flow.City] : p.Kind < 300 || p.Kind >= 400 ? 2 + gap * Math.Min(1.2, gs) : 3 + gap * gs * 0.7); } p.X += (int)startX; Props.Add(p); mine.Add(p); if (p.B != null) q.Row.Add(p.B.Def.Name); else if (p.Kind == 302) q.Row.Add(CityMore.Big[p.Big]); if (p.B != null) q.Mat = p.B.Mat; if (p.B != null) p.Y = H - lv * B - 1;
            }
            if (!big || ch.District == 17) DigNooks(ch, mine, width, v);
            int ga = Zone.Ground(ch.District), gb = Zone.Ground(to);
            for (int i = 0; i < n; i++)
            {
                Col c = new Col(); c.H = hh[i]; c.Ice = ic[i]; c.Raw = ic[i] && (ch.District == 16 || ch.District == 17); c.Tex = (int)(ch.Seed & 0xFFFF) + i * 131; c.Kinds = new int[c.H]; for (int j = 0; j < c.H; j++) c.Kinds[j] = D.Pick(j < 3 ? "block" : "block.deep");
                double u = Ease((i * B - from) / (double)(width - from)); if (ic[i]) c.Top = 0; else { double r = Pix.Hash(i, 5, ch.Seed2) * 0.7 + 0.15; bool shore = toBig ? u > r * 0.8 : big && 1 - u > r; c.Top = big && i * B < from ? ga : shore ? (toBig ? gb : ga) : big ? (u > r ? gb : 0) : u > r ? (toBig ? 0 : gb) : ga; } ahead.Enqueue(c); // 路面、沙地一格一格地换过去
            }
            ch.Back = Nature.Back(ch.District, width, Math.Min(200, H - 64 - 70), ch.Seed2);
            Moods(ch); ch.Bits = D.Bits; D.Bits = saveBits; D.R = old; chunks.Add(ch);
        }
        static int Level(Prop p, int[] hh, int n) { int lv = hh[(p.X / B + Math.Min(n - 1, (p.X + p.S.W - 1) / B)) / 2]; return p.B != null && p.B.BF > 0 && lv < 8 ? 8 : lv; }
        // 物件脚下的雪是压实的，厚度不变：摆件底下 2 像素，楼房和水面上 1 像素（只盖住地板那一行）
        const int Pack = 2; static bool Afloat(Prop p) { return p.Kind == 302 && (p.Big == 4 || p.Big == 6); }
        /// 物件从地面抬高多少，才正好立在雪面上。石头、树木和灌木的根部往雪里埋一像素
        static int Rise(Prop p)
        {
            if (p.B != null || p.Kind == 8 || p.Kind == 407 || p.Kind == 302) return 0; int r = p.S.H - 1; bool any = false;
            for (; r >= 0 && !any; r--) for (int x = 0; x < p.S.W && !any; x++) any = (uint)p.S.P[r * p.S.W + x] >> 24 > 230; if (!any) return Pack + 1; // 篝火、温泉是现画的
            bool root = p.Kind <= 2 || p.Kind == 9 || p.Kind == 100 || p.Kind >= 400 && p.Kind <= 404 || p.Kind == 408 || p.Kind == 409; return Pack + (root ? 1 : 2) - (p.S.H - 2 - r);
        }
        void Tread()
        {
            foreach (Prop p in Props) { if (p.Kind == 8 || p.Kind == 407) continue; int d = p.B != null || Afloat(p) ? 1 : Pack; for (int x = Math.Max(0, p.X), e = Math.Min(W, p.X + p.S.W); x < e; x++) snow[x] = Math.Max(d + 0.05, Math.Min(d + 0.9, snow[x])); }
        }
        /// 自然场景里的一件景物；沿用原有编号的能和小孩互动
        Pix Wild(Prop p, int k, int scene)
        {
            p.Kind = k; switch (k)
            {
                case 0: case 1: p.Lamps.Clear(); return Art.Pine((k == 0 ? 36 : 62) * D.Normal("pine.size", 0.65, 1.4), D.Pick("pine.tone"), p.Seed, false, null);
                case 2: return Art.Bare(p.Seed); case 3: return Art.House(D.Pick("house.style"), p.Seed, p.Lamps, out p.Door, out p.Chimney);
                case 8: return new Pix(8 * (scene == 10 ? 12 + p.Seed % 13 : 7 + p.Seed % 6), 1); case 9: return Art.Bush(p.Seed); default: return Nature.Make(k, p.Seed);
            }
        }
        void PutColumn(int i, Col c)
        {
            hgt[i] = c.H; ice[i] = c.Ice; for (int y = 0; y < 10 * B; y++) for (int x = 0; x < B; x++) terrain.Erase(i * B + x, y);
            for (int j = 0; j < c.H; j++) Art.Block(terrain, i * B, 10 * B - (c.H - j) * B, c.Kinds[j], c.Tex + j * 17, c.Ice && !c.Raw && j == 0);
            if (c.Top > 0) Art.Paving(terrain, i * B, 10 * B - c.H * B, c.Top, i + absX / B);
            for (int x = i * B; x < (i + 1) * B; x++) snow[x] = 2.4 + Math.Sin((x + absX) * 0.21) * 0.5 + V.Range(-0.4, 0.4);
        }
        /// 整个世界左移一格，最右边接上一列新方块
        void ShiftWorld()
        {
            absX += B; Array.Copy(hgt, 1, hgt, 0, cols - 1); Array.Copy(ice, 1, ice, 0, cols - 1); Array.Copy(snow, B, snow, 0, W - B);
            for (int y = 0; y < terrain.H; y++) Array.Copy(terrain.P, y * W + B, terrain.P, y * W, W - B);
            foreach (Prop p in Props) p.X -= B; foreach (Chunk c in chunks) c.X -= B; foreach (Kid k in Kids) k.Shift(B); foreach (Critter k in Beasts) k.Shift(B); foreach (Snowman m in Men) m.X -= B;
            foreach (Ball b in Balls) { b.X -= B; b.TX -= B; } foreach (Present p in Gifts) p.X -= B; foreach (Spark s in Sparks) s.X -= B; foreach (Flake f in flakes) f.X -= B; foreach (Meteor m in meteors) m.X -= B; ShiftCity(B); ShiftGiants(B); if (Klaus != null) Klaus.X -= B;
            if (ahead.Count == 0) Generate(W - B); PutColumn(cols - 1, ahead.Dequeue()); Sow(W - B, true); // 新的路段生成时，路上原来就有人
            foreach (Kid k in Kids) if (k.X < B || k.X >= W - B) k.Footing(); foreach (Critter k in Beasts) if (k.X < B || k.X >= W - B) k.Footing(); foreach (Person p in People) if ((p.X < B || p.X >= W - B) && p.In == null) p.Footing();
            Props.RemoveAll(delegate(Prop p) { return p.X + p.S.W < 0; }); Men.RemoveAll(delegate(Snowman m) { return m.X < -20; }); Gifts.RemoveAll(delegate(Present p) { return p.X < -20; }); chunks.RemoveAll(delegate(Chunk c) { return c.X + chunkCols * B < 0; });
            Chunk mid = here; foreach (Chunk c in chunks) if (c.X <= ML + VW / 2) mid = c;
            if (mid != here) { here = mid; oldScheme = Scheme; Scheme = here.Scheme; schemeT = 0; Mode = here.Mode; modeT = D.Exp("light.stay"); Giant hg = HereGiant; Say("走进" + Place + (hg == null ? "，种子 " + here.Seed : "，要" + Giant.Way[hg.Kind] + "才能过去。在这里干活的有" + hg.JobText)); }
        }
        public bool Ice(double x) { int i = (int)x / B; return x >= 0 && i < cols && ice[i]; }
        public int Base(double x) { int i = Math.Max(0, Math.Min(cols - 1, (int)Math.Floor(x / B))); return H - hgt[i] * B; }
        public double Ground(double x) { if (x < 0 || x >= W) foreach (Giant g in Giants) if (x <= g.X && g.X < B || x >= g.X1 && g.X1 > W - B) return g.Rim; int i = (int)Math.Max(0, Math.Min(W - 1, x)); return Base(i) - (Ice(i) ? 0 : (int)snow[i]); }
        /// 雪花、礼物会落在哪个高度：山坡和沙丘比地面高
        public double Surface(double x) { Giant g = GiantAt(x); return Ground(x) - (g != null && (g.Kind == 4 || g.Kind == 7) ? g.Up(x) : 0); }
        public void Press(double x, double d) { int i = (int)x; if (i >= 0 && i < W) snow[i] = Math.Max(0.8, snow[i] - d); }
        public void Pile(double x, double d) { int i = (int)x; if (i >= 0 && i < W && !Ice(i)) snow[i] = Math.Min(7, snow[i] + d); }
        public bool Clear(double x, double r)
        {
            if (x < 24 || x > W - 24) return false;
            for (double d = -r; d <= r; d += 4) if (Base(x + d) != Base(x) || Ice(x + d)) return false;
            foreach (Snowman m in Men) if (Math.Abs(m.X - x) < 34) return false;
            foreach (Prop p in Props) if ((p.Kind >= 300 || p.Kind == 3 || p.Kind == 4 || p.Kind == 6 || p.Kind == 100) && x > p.X - 4 && x < p.X + p.S.W + 4) return false;
            return true;
        }
        public void Puff(double x, double y, int n, int c, double sp, double g = 180)
        {
            for (int i = 0; i < n; i++) { Spark s = new Spark(); s.X = x; s.Y = y; s.VX = V.Range(-sp, sp); s.VY = V.Range(-sp * 1.3, sp * 0.2); s.G = g; s.Life = s.Max = V.Range(0.3, 0.9); s.C = c; s.Size = V.U() < 0.3 ? 2 : 1; Sparks.Add(s); }
        }

        // ================= 召唤（托盘菜单，不经过骰子，不计入统计） =================
        public void Summon(string what)
        {
            D.R = rng; if (what == "plane") StartFly(); else if (what == "santa") StartSanta(); else if (what == "star") StartStar(); else if (what == "aurora") StartAurora(); else if (what == "fight") StartFight(); else if (what.Length == 2 && what[0] == 'e') ForceEvent = what[1] - '0'; else if (what.StartsWith("woe")) { if (Sad == null) ForceSad = what.Length > 3 ? int.Parse(what.Substring(3)) : V.Int(Woe.Bitter.Length); } else if (what == "kid") { Prop q = DoorNear(VL + VW / 2); Kid k = new Kid(this, q != null ? q.X + q.Door : Shore(VL + VW / 2)); k.FadeIn(); Kids.Add(k); }
        }
        /// 关掉“天上飞的东西”时，把已经在天上的也收走
        public void ClearSky() { flyers.Clear(); meteors.Clear(); Klaus = null; Gifts.RemoveAll(delegate(Present p) { return !p.Landed; }); }
        void StartSanta() { if (Klaus != null) return; Klaus = new Santa(); Klaus.Dir = V.U() < 0.5 ? 1 : -1; Klaus.Deer = new int[] { 2, 3, 4, 6 }[D.Pick("santa.deer")]; Klaus.Nose = D.Chance("santa.nose"); Klaus.Left = D.Pick("santa.gifts"); Klaus.Wait = V.Range(1, 4); Klaus.V = V.Range(42, 60); Klaus.Y0 = V.Range(0.2, 0.42) * H; Klaus.X = Klaus.Dir > 0 ? -40 : W + 40; Say("圣诞老人驾着 " + Klaus.Deer + " 头驯鹿飞过"); foreach (Kid k in Kids) k.Awe(); }
        void StartStar() { Meteor m = new Meteor(); int d = V.U() < 0.5 ? 1 : -1; m.X = VL + (d > 0 ? V.Range(0, VW * 0.6) : V.Range(VW * 0.4, VW)); m.Y = V.Range(18, H * 0.25); m.VX = d * V.Range(190, 280); m.VY = V.Range(60, 110); m.Life = V.Range(0.7, 1.2); meteors.Add(m); Say("一颗流星划过"); }
        void StartAurora() { if (auroraT >= 0) return; auroraT = 0; auroraLen = V.Range(20, 40); auroraHue = V.Int(3); Say("极光出现了"); }
        void StartFight() { int n = 0; foreach (Kid k in Kids) if (k.JoinFight()) n++; if (n > 0) Say("雪仗开打，" + n + " 人参战"); }

        // ================= 模拟 =================
        public void Step(double dt)
        {
            D.R = rng; T += dt; schemeT += dt; Cam += Cfg.Scroll * dt; while (Cam >= B) { Cam -= B; ShiftWorld(); }
            if ((weatherT -= dt) <= 0) { int o = Weather; Weather = D.Pick("sky." + Weather); weatherT = D.Exp("weather.stay"); if (o != Weather) Say("天气转为" + WeatherName); }
            if ((modeT -= dt) <= 0) { Mode = D.Pick("light.go." + Mode); modeT = D.Exp("light.stay"); }
            if ((nSanta -= dt) <= 0) { nSanta = 300 + D.Exp("santa.wait"); if (Cfg.Sky) StartSanta(); }
            if ((nStar -= dt) <= 0) { nStar = Ev("ev.star"); if (Cfg.Sky) StartStar(); }
            if ((nAurora -= dt) <= 0) { nAurora = Ev("ev.aurora"); StartAurora(); }
            if ((nFight -= dt) <= 0) { nFight = Ev("ev.fight"); StartFight(); }
            StepCrowd(dt);
            // 风：Ornstein-Uhlenbeck 过程，均值与强度由天气决定
            Wind += 0.35 * (WindMu[Weather] - Wind) * dt + WindSd[Weather] * Math.Sqrt(2 * 0.35 * dt) * D.Normal("wind.noise");
            StepFlakes(dt); StepSnow(dt); Tread();
            for (int i = Kids.Count - 1; i >= 0; i--) { Kids[i].Step(dt); if (Kids[i].Gone) { Kids[i].Release(); Kids.RemoveAt(i); } }
            for (int i = Beasts.Count - 1; i >= 0; i--) { Beasts[i].Step(dt); if (Beasts[i].Gone) Beasts.RemoveAt(i); }
            StepCity(dt); StepGiants(dt); StepBalls(dt); StepMen(dt); StepGifts(dt); StepSanta(dt);
            for (int i = Sparks.Count - 1; i >= 0; i--) { Spark s = Sparks[i]; s.Life -= dt; s.VY += s.G * dt; s.X += s.VX * dt; s.Y += s.VY * dt; if (s.Life <= 0) { Sparks[i] = Sparks[Sparks.Count - 1]; Sparks.RemoveAt(Sparks.Count - 1); } }
            for (int i = meteors.Count - 1; i >= 0; i--) { Meteor m = meteors[i]; m.X += m.VX * dt; m.Y += m.VY * dt; m.Life -= dt; if (m.Life <= 0) meteors.RemoveAt(i); }
            if (auroraT >= 0) { auroraT += dt; auroraA = Math.Min(1, Math.Min(auroraT / 4, (auroraLen - auroraT) / 4)); if (auroraT > auroraLen) auroraT = -1; }
            Tread(); // 小孩玩雪、雪花堆积之后再压一次
            foreach (Prop p in Props)
            {
                p.Shake -= dt; p.Shine -= dt; if (p.Kind == 3) StepHouse(p, dt);
                if (p.Kind == 3 && (p.T -= dt) <= 0) { p.T = V.Range(0.25, 0.6); Spark s = new Spark(); s.X = p.X + p.Chimney.X; s.Y = p.Y - p.S.H + p.Chimney.Y; s.VX = Wind * 0.25 + V.Range(-1, 3); s.VY = -V.Range(7, 12); s.Life = s.Max = V.Range(2, 3.4); s.C = 0xC3CBE0; s.Size = 3; Sparks.Add(s); }
                if (p.Kind == 6 && (p.T -= dt) <= 0) { p.T = V.Range(0.1, 0.4); Spark s = new Spark(); s.X = p.X + 10 + V.Range(-3, 3); s.Y = p.Y - 9; s.VX = V.Range(-4, 4) + Wind * 0.2; s.VY = -V.Range(14, 30); s.Life = s.Max = V.Range(0.5, 1.2); s.C = V.U() < 0.5 ? 0xFFB24A : 0xFFE08A; s.Size = 1; Sparks.Add(s); }
            }
        }
        void StepHouse(Prop p, double dt)
        {
            if (p.Who < 0) { p.Who = D.Pick("elder.who"); p.Attic = D.Pick("attic"); p.ElderT = 0; } p.DoorT -= dt;
            if ((p.ElderT -= dt) <= 0) { p.Act1 = D.Pick("elder.act"); if (p.Who == 2) p.Act2 = D.Pick("elder.act"); p.ElderT = 2 + D.Exp("elder.stay"); }
        }
        /// 找一个离 x 不远、可以互动的物件，不管它在不在画面里
        public Prop Toy(double x)
        {
            Prop best = null; double bd = 1e9; foreach (Prop p in Props) { if (p.Kind == 6 || p.Kind == 8 || p.Kind == 9 || p.Kind >= 301 || p.X < 0 || p.X + p.S.W > W || Giants.Count > 0 && Barrier(x, p.CX) != null) continue; double d = Math.Abs(p.CX - x); if (d > 170) continue; d *= V.Range(0.5, 1.5); if (d < bd) { bd = d; best = p; } } return best;
        }
        public string WeatherName { get { return D.Get("sky.0").Opts[Weather]; } }
        /// x 附近能进出的门：木屋，或者开着的楼
        public Prop DoorNear(double x) { Prop best = null; double bd = 160; foreach (Prop p in Props) if (p.Kind == 3 || p.B != null && !p.B.Dead && p.B.Fire <= 0 && p.B.Open(Hour)) { double d = Math.Abs(p.X + p.Door - x); if (d < bd && p.X > 0 && p.X + p.S.W < W && (Giants.Count == 0 || Barrier(x, p.X + p.Door) == null)) { bd = d; best = p; } } return best; }
        public Prop Fire(double x) { Prop best = null; double bd = 400; foreach (Prop p in Props) if (p.Kind == 6 && p.X > 30 && p.X < W - 50 && Math.Abs(p.X - x) < bd) { bd = Math.Abs(p.X - x); best = p; } return best; }
        void AddFlake()
        {
            Flake f = new Flake(); f.X = V.Range(-10, W + 10); f.Y = -4; f.Size = D.Pick("flake.size"); f.V = D.Normal("flake.speed", 9, 60) * (f.Size == 3 ? 0.65 : 1); f.Ph = V.Range(0, 6.28); f.Layer = V.U() < 0.45 ? 0 : 1; if (f.Layer == 0) f.V *= 0.75; flakes.Add(f);
        }
        void StepFlakes(double dt)
        {
            double target = Target(); if (flakes.Count < target) { spawnAcc += target / (H / 24.0) * dt; while (spawnAcc >= 1) { spawnAcc--; AddFlake(); } }
            double blow = Math.Min(1, (Math.Abs(MVX) + Math.Abs(MVY)) / 200);
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                Flake f = flakes[i]; double k = f.Layer == 0 ? 0.7 : 1; f.Ph += dt * 1.7;
                f.X += (Wind * k + Math.Sin(f.Ph) * 5) * dt; f.Y += f.V * dt * (Weather == 4 ? 1.5 : 1);
                double dx = f.X - MX, dy = f.Y - MY; if (blow > 0.05 && dx * dx + dy * dy < 500) { f.X += MVX * dt * 0.6; f.Y += MVY * dt * 0.4; }
                if (f.X < -12) f.X += W + 24; if (f.X > W + 12) f.X -= W + 24;
                if (f.Y >= Surface(f.X)) { Pile(f.X, 0.10 + f.Size * 0.08); flakes[i] = flakes[flakes.Count - 1]; flakes.RemoveAt(flakes.Count - 1); }
            }
        }
        void StepSnow(double dt)
        {
            // 每列积雪缓慢回到平衡厚度，并向邻列扩散
            double eq = 2.2 + Weather * 0.55;
            for (int i = 0; i < W; i++)
            {
                double s = snow[i]; double l = i > 0 && Base(i - 1) == Base(i) ? snow[i - 1] : s, r = i < W - 1 && Base(i + 1) == Base(i) ? snow[i + 1] : s;
                snow[i] = s + ((l + r - 2 * s) * 0.10 + (eq - s) * 0.03) * dt;
            }
        }
        void StepBalls(double dt)
        {
            for (int i = Balls.Count - 1; i >= 0; i--)
            {
                Ball b = Balls[i]; b.VY += Grav * dt; b.X += b.VX * dt; b.Y += b.VY * dt; bool hit = false;
                foreach (Kid k in Kids) if (k != b.Owner && !k.Hidden && k.State != Act.Fall && Math.Abs(k.X - b.X) < 5 && b.Y > k.Y - 20 && b.Y < k.Y) { k.Hit(b); hit = true; break; }
                if (!hit) foreach (Snowman m in Men) if (m.Prog > 0.5 && Math.Abs(m.X - b.X) < m.R(0) && b.Y > Ground(m.X) - 18 && Math.Abs(b.Owner.X - m.X) > 10) { hit = true; m.Hop = 0.3; break; }
                if (!hit && b.AtCursor && Math.Abs(b.X - b.TX) + Math.Abs(b.Y - b.TY) < 7) hit = true;
                if (!hit && b.Y >= Surface(b.X)) { hit = true; Pile(b.X, 0.5); }
                if (hit) Puff(b.X, b.Y, 9, Pal.Snow1, 30); if (hit || b.X < -30 || b.X > W + 30) Balls.RemoveAt(i);
            }
        }
        void StepMen(double dt)
        {
            for (int i = Men.Count - 1; i >= 0; i--)
            {
                Snowman m = Men[i]; m.Hop -= dt; m.Age += dt; if (m.Alive && m.Done && m.Hop < -V.Range(1, 60)) m.Hop = 0.45;
                if (!m.Done) { if (m.Prog >= 1) { m.Done = true; m.Age = 0; Say(m.Skin == 3 ? "稀有！黄金雪人诞生" : m.Alive ? "一个雪人活过来了" : "一个" + D.Get("snowman.hat").Opts[m.Hat] + "雪人堆好了"); } else if (m.Age > 90 && m.Helpers == 0) m.Melt += dt / 8; }
                else if (m.Age > m.Life) m.Melt += dt / 12;
                if (m.Melt >= 1) { for (int k = -8; k <= 8; k++) Pile(m.X + k, 1.5 - Math.Abs(k) * 0.1); Men.RemoveAt(i); }
            }
        }
        void StepGifts(double dt)
        {
            for (int i = Gifts.Count - 1; i >= 0; i--)
            {
                Present p = Gifts[i]; p.Age += dt;
                if (!p.Landed) { p.VY = Math.Min(p.VY + 60 * dt, 26); p.Y += p.VY * dt; p.X += Math.Cos(p.Age * 1.6) * 5 * dt; if (p.Y >= Surface(p.X)) { p.Landed = true; p.Age = 0; Puff(p.X, p.Y, 6, Pal.Snow1, 20); foreach (Kid k in Kids) if (Math.Abs(k.X - p.X) < 220 && k.Free && GiantAt(p.X) == null && Barrier(k.X, p.X) == null) if (D.Chance("gift.chase")) k.Chase(p); } }
                else { p.Y = Surface(p.X); if (p.Age > 120) Gifts.RemoveAt(i); }
            }
        }
        public void Open(Present p)
        {
            if (!Gifts.Remove(p)) return; int k = D.Pick("gift.inside"); int[][] cs = { new int[] { Pal.Red, Pal.Gold, Pal.Teal, Pal.Purple, Pal.Pink }, new int[] { 0xF0606C, 0xF9A0A8 }, new int[] { Pal.Red, Pal.Snow1 }, new int[] { 0xFFD766, 0xFFF0B0 }, new int[] { 0x2B2F45, 0x50566F } };
            for (int i = 0; i < 26; i++) Puff(p.X, p.Y - 6, 1, cs[k][V.Int(cs[k].Length)], 55, 110); Say("礼物里是" + D.Get("gift.inside").Opts[k]);
        }
        /// 正下方是不是空地。礼物只往空地上扔，不会被楼房挡住，也不会从楼里冒出来
        bool Clear(double x) { if (GiantAt(x) != null) return false; foreach (Prop p in Props) if (p.S.H > 26 && p.X < x + 13 && p.X + p.S.W > x - 13) return false; return true; }
        void StepSanta(double dt)
        {
            Santa s = Klaus; if (s == null) return; s.T += dt; s.X += s.Dir * s.V * dt; s.Y = s.Y0 + Math.Sin(s.T * 0.9) * 9;
            if (s.Left > 0 && s.X > VL + 16 && s.X < VR - 16 && (s.Wait -= dt) <= 0 && Clear(s.X)) { s.Left--; s.Wait = V.Range(2.5, 5); Present p = new Present(); p.X = s.X; p.Y = s.Y + 8; p.Color = D.Pick("gift.color"); Gifts.Add(p); }
            if (V.U() < 0.8) { Spark k = new Spark(); k.X = s.X - s.Dir * V.Range(8, 16); k.Y = s.Y + V.Range(2, 9); k.VX = -s.Dir * V.Range(0, 10); k.VY = V.Range(2, 12); k.Life = k.Max = V.Range(0.6, 1.8); k.C = V.U() < 0.6 ? 0xFFE08A : 0xFFFFFF; k.Size = V.U() < 0.2 ? 2 : 1; Sparks.Add(k); }
            double tail = 60 + s.Deer * 20; if (s.Dir > 0 ? s.X > W + 40 : s.X < -40 - 0 * tail) Klaus = null;
        }

        // ================= 绘制 =================
        static readonly int[][] Schemes = { new int[] { 0xFF5B5E, 0xFFC94F, 0x5FD08A, 0x58B4F5, 0xC58AF2 }, new int[] { 0xFFDE9E, 0xFFD085 }, new int[] { 0x9FDCFF, 0xE9F7FF, 0x6FB6FA }, new int[] { 0xFF5F63, 0xFFF4EC }, new int[] { 0xF25A5C, 0x55C07F, 0xFFCB5C } };
        int BulbColor(int i)
        {
            int sc = i < schemeT * 14 ? Scheme : oldScheme; if (sc < 5) return Schemes[sc][i % Schemes[sc].Length]; // 换配色时从左到右逐颗切换
            double h = (i * 0.045 + T * 0.03) % 1 * 6; int k = (int)h; int[] r = { 0xFF6B6B, 0xFFC45A, 0x7ADB86, 0x5CCBE0, 0x7E9BFA, 0xE08AE8, 0xFF6B6B }; return Pix.Mix(r[k], r[k + 1], h - k);
        }
        double Lit(int i)
        {
            switch (Mode)
            {
                case 1: return (i + (int)(T * 1.4)) % 2 == 0 ? 1 : 0.15;
                case 2: return ((i - (int)(T * 6)) % 4 + 4) % 4 == 0 ? 1 : 0.2;
                case 3: return Pix.Hash(i, (int)(T * 2.2 + Pix.Hash(i, 1, 3) * 7), 9) > 0.38 ? 1 : 0.2;
                case 4: return 0.55 + 0.45 * Math.Sin(T * 2.6 - i * 0.5);
                case 5: return 0.6 + 0.4 * Math.Sin(T * 1.6);
                case 6: double d = ((T * 15 - i) % 26 + 26) % 26; return Math.Max(0.15, 1 - d / 8);
                default: return 1;
            }
        }
        public void Render()
        {
            Pix c = Cv; c.Clear(); c.OX = ML + (int)Cam;
            if (Cfg.Aurora && auroraT >= 0) DrawAurora(c);
            foreach (Meteor m in meteors) { double l = Math.Sqrt(m.VX * m.VX + m.VY * m.VY); for (int i = 0; i < 34; i++) { int x = (int)(m.X - m.VX / l * i), y = (int)(m.Y - m.VY / l * i); int a = (int)(240 * (1 - i / 34.0) * Math.Min(1, m.Life * 3)); c.Blend(x, y, i < 6 ? 0xFFFFFF : 0xBFDDFF, a); if (i < 4) { c.Blend(x + 1, y, 0xFFFFFF, a); c.Blend(x, y + 1, 0xFFFFFF, a); } } }
            foreach (Chunk k in chunks) if (k.Back != null) c.Draw(k.Back, (int)k.X - Nature.Over, H - 56 - k.Back.H);
            foreach (Flake f in flakes) if (f.Layer == 0) DrawFlake(c, f);
            foreach (Present p in Gifts) if (!p.Landed) DrawGift(c, p); if (Klaus != null) DrawSanta(c, Klaus); // 圣诞老人和还在空中的礼物同在楼房后面这一层
            DrawAir(c); DrawGiantBehind(c); foreach (Kid k in Kids) if (k.Behind) k.Draw(c);
            foreach (Prop p in Props) DrawProp(c, p); DrawReach(c);
            foreach (Spark s in Sparks) if (s.Size == 3) { double k = s.Life / s.Max; int r = k > 0.6 ? 2 : 3; c.RectA((int)s.X - r / 2, (int)s.Y - r / 2, r, r, s.C, (int)(k * 150)); }
            foreach (Snowman m in Men) DrawMan(c, m);
            foreach (Present p in Gifts) if (p.Landed) DrawGift(c, p);
            DrawRelics(c); foreach (Person p in People) if (p.In == null) p.Draw(c, 0); DrawSad(c); DrawHose(c); DrawTraffic(c);
            foreach (Critter b in Beasts) b.Draw(c);
            foreach (Kid k in Kids) if (!k.Behind) k.Draw(c);
            DrawGiantFront(c);
            foreach (Ball b in Balls) { int x = (int)b.X, y = (int)b.Y; c.RectA(x - 2, y - 2, 5, 5, 0x141B34, 60); c.Rect(x - 1, y - 1, 3, 3, Pal.Snow1); c.Rect(x, y + 1, 2, 1, Pal.Snow3); }
            foreach (Spark s in Sparks) if (s.Size < 3) c.RectA((int)s.X, (int)s.Y, s.Size, s.Size, s.C, (int)(255 * Math.Min(1, s.Life / s.Max * 1.8)));
            DrawTerrain(c); DrawUnder(c); DrawGiantOver(c);
            foreach (Kid k in Kids) k.DrawEmote(c); DrawFeel(c);
            foreach (Flake f in flakes) if (f.Layer == 1) DrawFlake(c, f);
            Top.Clear(); if (Cfg.Lights) DrawLights(Top);
        }
        /// 世界层 + 固定在屏幕上的灯串层，合成一张图（截图与自检用；窗口里由 Overlay 做亚像素合成）
        public Pix Flat() { Pix f = new Pix(VW, H); f.Draw(Cv, 0, 0); f.Draw(Top, 0, 0); return f; }
        void DrawFlake(Pix c, Flake f)
        {
            int x = (int)f.X, y = (int)f.Y, a = f.Layer == 0 ? 170 : 240, w = f.Layer == 0 ? 0xD3E2F5 : 0xFAFDFF;
            switch (f.Size)
            {
                case 0: c.Blend(x, y, w, a); c.Blend(x, y + 1, 0x7F9FCB, a / 4); break;
                case 1: c.RectA(x, y, 2, 2, w, a); c.RectA(x, y + 2, 2, 1, 0x7F9FCB, a / 4); break;
                case 2: c.RectA(x - 1, y, 3, 1, w, a); c.Blend(x, y - 1, w, a); c.Blend(x, y + 1, w, a); break;
                default: for (int i = -3; i <= 3; i++) { c.Blend(x + i, y, 0xDDF0FF, a); if (i != 0) c.Blend(x, y + i, 0xDDF0FF, a); if (Math.Abs(i) == 2) { c.Blend(x + i, y + 2, 0xB4D8F8, a); c.Blend(x + i, y - 2, 0xB4D8F8, a); } if (Math.Abs(i) == 1) { c.Blend(x + i, y + 1, 0xB4D8F8, a); c.Blend(x + i, y - 1, 0xB4D8F8, a); } } break;
            }
        }
        void DrawTerrain(Pix c)
        {
            c.Draw(terrain, 0, H - terrain.H);
            for (int x = 0; x < W; x++)
            {
                int b = Base(x); if (Ice(x)) { if (Giants.Count > 0 && GiantAt(x) != null) continue; if ((x + absX + (int)(T * 3)) % 37 < 2) c.Set(x, b, 0xFFFFFF); continue; }
                int ax = x + absX, d = (int)snow[x], top = b - d; int drip = 1 + (int)(Pix.Hash(ax / 2, 7, 5) * 3);
                for (int y = top; y < b + drip; y++) c.Set(x, y, y == top ? Pal.Snow1 : y < b - 1 ? (Pix.Hash(ax / 2, y / 2, 3) < 0.25 ? Pal.Snow1 : Pal.Snow2) : y < b + drip - 1 ? Pal.Snow2 : Pal.Snow3);
                if (x > 0 && Base(x - 1) < b) for (int y = top; y < b; y++) c.Set(x, y, Pal.Snow3);
                if (Pix.Hash(ax, (int)(T * 1.5 + ax % 1000 * 0.37), 21) > 0.994) c.Set(x, top, 0xFFFFFF);
            }
        }
        void DrawProp(Pix c, Prop p)
        {
            if (p.X > VR + 8 || p.X + p.S.W < VL - 8) return; if (p.B != null) { DrawBuilding(c, p); return; }
            int y = p.Y - p.S.H + 1; if (p.Kind == 302) { DrawBig(c, p); return; } if (p.Kind >= 400) { Nature.Draw(c, p, y, T); return; } if (p.Item != null) { DrawStreetItem(c, p, y); return; }
            if (p.Kind == 6) { DrawFire(c, p.X + 10, p.Y); return; } if (p.Kind == 8) return;
            int sx = p.Shake > 0 ? (int)Math.Round(Math.Sin(T * 38)) : 0; bool lampOff = p.Kind == 5 && p.Shake > 0 && Math.Sin(T * 23) > 0.1;
            if (p.Kind == 5 && !lampOff) c.Glow(p.X + 7, y + 7, 24, 0xFFD98C, (p.Shine > 0 ? 0.9 : 0.55) + 0.04 * Math.Sin(T * 7));
            if (p.Kind == 3) { c.Glow(p.X + 39, y + p.S.H - 12, 26, 0xFFC36B, 0.4); }
            if (p.Kind == 100) c.Glow(p.X + p.S.W / 2, y + p.S.H / 2, p.S.H * 3 / 5, 0xFFD890, 0.22 + 0.3 * Math.Max(0, Math.Min(1, p.Shine)));
            c.Draw(p.S, p.X + (p.Kind == 5 ? 0 : sx), y); if (lampOff) c.Rect(p.X + 4, y + 4, 7, 7, 0x8C7A62);
            if (p.Kind == 3 && p.Who >= 0)
            {
                int by = y + p.S.H - 1; bool atDoor = p.DoorT > 0 && p.DoorWho >= 0; int a1 = atDoor && (p.Who < 2 || p.DoorWho == 0) ? 7 : p.Act1, a2 = atDoor && p.DoorWho == 1 ? 7 : p.Act2; // 去应门的人不会同时出现在窗里
                c.Draw(Art.Room(p.Who, a1, a2, T + p.Seed % 97, p.In), p.X + Art.WX, by - 19); Art.Attic(c, p.X + 27, y + 19, p.Attic, T + p.Seed % 31); if (p.DoorT > 0) Art.Door(c, p.X + 16, by - 17, p.DoorWho, T);
            }
            foreach (int[] o in p.Hung) { int ox = p.X + o[0], oy = y + o[1]; c.Rect(ox, oy, 3, 3, o[2]); c.Set(ox, oy, Pix.Mix(o[2], 0xFFFFFF, 0.6)); c.Set(ox + 2, oy + 2, Pix.Mix(o[2], 0x201838, 0.35)); c.Set(ox + 1, oy - 1, Pal.Gold); }
            int n = 0; foreach (Lamp l in p.Lamps)
            {
                double b = Lit(n); int col = BulbColor(n++), sz = p.Kind == 100 ? 1 : 2; if (b > 0.6) c.Glow(p.X + l.X, y + l.Y, 4, col, 0.9); c.Rect(p.X + l.X, y + l.Y, sz, sz, Pix.Mix(Pix.Mix(col, 0x1A2140, 0.6), Pix.Mix(col, 0xFFFFFF, 0.25), b)); if (p.Kind == 100) c.Set(p.X + l.X, y + l.Y + 1, Pix.Mix(Pix.Mix(col, 0x1A2140, 0.6), col, b));
            }
            if (p.Kind == 100) { if (p.Shine > 0) c.Glow(p.CX, y + 12, 22, 0xFFF0B8, 1.1 * Math.Min(1, p.Shine)); Art.TreeTop(c, p.X + p.S.W / 2, y + 12, p.Top, T); int gx = p.X + p.S.W / 2; c.Draw(Art.Gift(p.Seed % 4), gx - 21, p.Y - 14); c.Draw(Art.Gift((p.Seed + 1) % 4), gx + 6, p.Y - 14); c.Draw(Art.Gift((p.Seed + 2) % 4), gx - 11, p.Y - 13); }
        }
        void DrawFire(Pix c, int x, int y)
        {
            c.Glow(x, y - 7, 30, 0xFFA64F, 0.6 + 0.12 * Math.Sin(T * 9) + 0.06 * Math.Sin(T * 23)); int f = (int)(T * 8);
            for (int i = -5; i <= 5; i++) { double e = 1 - Math.Abs(i) / 6.0; int h = (int)(e * (9 + 6 * Pix.Hash(i / 2, f, 4))); for (int j = 0; j < h; j++) { double q = j / 13.0 + Math.Abs(i) * 0.09; c.Set(x + i, y - 5 - j, q < 0.25 ? 0xFFF2B8 : q < 0.48 ? 0xFFCB57 : q < 0.72 ? 0xF7923D : 0xE4593F); } }
            c.Rect(x - 8, y - 5, 16, 3, Pal.WoodD); c.Rect(x - 6, y - 7, 5, 2, Pal.Wood); c.Rect(x + 2, y - 6, 5, 2, Pal.WoodDD); c.Rect(x - 8, y - 5, 2, 3, 0xD9AE7C); c.Rect(x + 6, y - 5, 2, 3, 0xC0925F); for (int i = -9; i < 9; i += 4) c.Rect(x + i, y - 2, 3, 2, i % 8 == -1 ? 0x7E86A0 : 0x5F6681);
        }
        void DrawAurora(Pix c)
        {
            int[][] pal = { new int[] { 0x7BF0BE, 0x49C9C4, 0x7C78E0 }, new int[] { 0x82EBD9, 0x5E9FF0, 0xB67CE8 }, new int[] { 0xA7F0A0, 0x55D0B0, 0xF08CC0 } };
            for (int x = c.OX / 2 * 2; x < c.OX + VW + 2; x += 2)
            {
                double u = (x + absX) / 46.0; double m = 62 + 16 * Math.Sin(u * 0.8 + T * 0.16) + 9 * Math.Sin(u * 2.1 - T * 0.27), len = 46 + 16 * Math.Sin(u * 1.7 + T * 0.4); double k = 0.55 + 0.45 * Math.Sin(u * 3.3 + T * 0.55) * Math.Sin(u * 0.7 - T * 0.2); double fade = Math.Min(1, Math.Min(x - VL, VR - x) / 90.0);
                for (int j = 0; j < len; j += 3) { double q = j / len; int col = q < 0.5 ? Pix.Mix(pal[auroraHue][0], pal[auroraHue][1], q * 2) : Pix.Mix(pal[auroraHue][1], pal[auroraHue][2], q * 2 - 1); double a = q < 0.12 ? q / 0.12 : 1 - (q - 0.12) / 0.88; c.RectA(x, (int)(m - j) / 3 * 3, 2, 3, col, (int)(125 * a * k * Math.Max(0, fade) * Math.Max(0, auroraA))); }
            }
        }
        void DrawGift(Pix c, Present p)
        {
            if (!p.Landed && p.Age > 0.5) { int x = (int)p.X, y = (int)p.Y - 22; for (int j = 0; j < 6; j++) { int hw = j < 1 ? 4 : j < 3 ? 6 : 7; for (int i = -hw; i <= hw; i++) c.Set(x + i, y + j, (i + 8) / 3 % 2 == 0 ? Pal.Red : Pal.Snow1); } for (int j = 0; j < 6; j++) { c.Blend(x - 6 + j, y + 6 + j, 0xE8E8F0, 200); c.Blend(x + 6 - j, y + 6 + j, 0xE8E8F0, 200); } } // 离开雪橇半秒后开伞
            c.Draw(Art.Gift(p.Color), (int)p.X - 6, (int)p.Y - 12);
        }
        void DrawSanta(Pix c, Santa s)
        {
            Pix sl = Art.Sleigh(); int x = (int)s.X, y = (int)s.Y, d = s.Dir; int f = (int)(s.T * 5);
            for (int i = s.Deer - 1; i >= 0; i--)
            {
                int dx = d * (27 + i * 21), dy = (int)Math.Round(Math.Sin(s.T * 0.9 + 0.35 * (i + 1)) * 5 - Math.Sin(s.T * 0.9) * 5); Pix r = Art.Deer(f + i, s.Nose && i == s.Deer - 1); bool lead = s.Nose && i == s.Deer - 1;
                for (int k = 0; k < 13; k++) c.Set(x + d * (9 + i * 21 + k), y + dy * k / 13, Pal.GoldD);
                c.Draw(r, x + dx - r.W / 2, y + dy - 8, d < 0); if (lead) c.Glow(x + dx + d * 9, y + dy - 2, 8, 0xFF5058, 1.1);
            }
            c.Draw(sl, x - sl.W / 2, y - 14, d < 0);
        }
        void DrawLights(Pix c)
        {
            int n = 0, si = 0;
            foreach (Span s in spans)
            {
                int cnt = Math.Max(4, (int)((s.X1 - s.X0) / 9.5)); for (int x = (int)s.X0; x < (int)s.X1; x++) { int y = Y(s, x), y2 = Y(s, x + 1); for (int k = Math.Min(y, y2); k <= Math.Max(y, y2); k++) c.Set(x, k, 0x24543F); if (x % 3 == 0) c.Set(x, y + 1, 0x3B7D59); }
                for (int i = 0; i < cnt; i++)
                {
                    double u = (i + 0.5) / cnt; int x = (int)(s.X0 + (s.X1 - s.X0) * u), y = Y(s, x); bool dd = dead[(si * 16 + i % 16)]; double b = dd ? 0 : Lit(n); int col = dd ? 0x59607A : BulbColor(n); n++;
                    int on = Pix.Mix(Pix.Mix(col, 0x1A2140, 0.55), col, b); if (b > 0.25) c.Glow(x, y + 4, 9, col, 0.85 * b);
                    c.RectA(x - 2, y + 1, 5, 6, 0x141B34, 60); c.Rect(x - 1, y + 1, 3, 1, 0x1C4437); c.Rect(x - 1, y + 2, 3, 3, on); c.Set(x, y + 5, on); c.Set(x - 1, y + 2, Pix.Mix(on, 0xFFFFFF, 0.3 + 0.5 * b)); c.Set(x + 1, y + 4, Pix.Mix(on, 0x301838, 0.25));
                }
                int hx = (int)s.X0; c.Rect(hx - 2, 0, 5, 3, 0x2F7A54); c.Rect(hx - 1, 1, 3, 3, 0x4FA374); c.Set(hx, 2, Pal.Red); if (s.Hang > 0) { Pix h = Art.Hanging(s.Hang); int sway = (int)Math.Round(Math.Sin(T * 1.3 + si) * 0.8 + Wind * 0.02); c.Rect(hx, 3, 1, 4, 0xC9A45C); c.Draw(h, hx - h.W / 2 + sway, 5); }
                si++;
            }
        }
        static int Y(Span s, double x) { double u = (x - s.X0) / (s.X1 - s.X0) * 2 - 1; return 1 + (int)(s.Sag * (1 - u * u)); }

        void DrawMan(Pix c, Snowman m)
        {
            Pix p = new Pix(56, 66); int cx = 28; double by = 64; int[][] sk = { new int[] { Pal.Snow1, Pal.Snow2, Pal.Snow3 }, new int[] { 0xD6F3FF, 0xA6D8F2, 0x74AEDB }, new int[] { 0xFFE3EA, 0xF9BFCF, 0xDE93AE }, new int[] { 0xFFF0AE, 0xFFD05E, 0xDB9A3C } }; int[] s = sk[m.Skin];
            double y = by, ry = 0, rr = 0, sy = 0, sr = 0; double sq = 1 - m.Melt * 0.75; bool full = m.Prog > 0.88;
            for (int i = 0; i < m.Balls; i++)
            {
                double part = Math.Max(0, Math.Min(1, m.Prog / 0.88 * m.Balls - i)); if (part <= 0.05) break; double r = m.R(i) * (0.35 + 0.65 * part) * (0.6 + 0.4 * sq);
                if (m.Shape == 0) { y -= r * (i == 0 ? 0.92 : 0.8); p.Ball(cx, y, r, s[0], s[1], s[2]); ry = y; rr = r; if (i == m.Balls - 2) { sy = y; sr = r; } y -= r * 0.8; }
                else { int q = (int)Math.Round(r * 0.92), t = (int)y; p.Rect(cx - q, t - 2 * q + 1, 2 * q, 2 * q, s[1]); p.Rect(cx - q, t - 2 * q + 1, 2 * q, 2, s[0]); p.Rect(cx + q - 2, t - 2 * q + 3, 2, 2 * q - 2, s[2]); p.Rect(cx - q, t, 2 * q, 1, s[2]); for (int k = 0; k < q; k++) p.Set(cx - q + (int)(Pix.Hash(k, i, 5) * 2 * q), t - (int)(Pix.Hash(k, i, 6) * (2 * q - 3)), Pix.Mix(s[1], s[2], 0.4)); ry = t - q; rr = q; if (i == m.Balls - 2) { sy = ry; sr = q; } y = t - 2 * q + 1; }
            }
            if (full)
            {
                int hx = cx, hy = (int)ry, r = (int)Math.Round(rr), e = Math.Max(2, r / 2); int top = hy - r;
                // 树枝手臂
                int ay = (int)sy - 1, w = (int)sr, up = m.Alive ? (Math.Sin(T * 6) > 0 ? 6 : 3) : 4; for (int i = 0; i < 8; i++) { p.Set(cx - w - i + 1, ay - i * up / 8, Pal.WoodD); p.Set(cx + w + i - 1, ay - i * up / 8, Pal.WoodD); } p.Set(cx - w - 5, ay - up, Pal.WoodD); p.Set(cx + w + 5, ay - up, Pal.WoodD);
                for (int i = 0; i < 2; i++) p.Rect(cx - 1, (int)sy + i * 4, 2, 2, Pal.Coal);
                p.Rect(hx - e, hy - 2, 2, 2, Pal.Ink); p.Rect(hx + e - 1, hy - 2, 2, 2, Pal.Ink); int[] nc = { 0xF08A3C, Pal.Coal, Pal.WoodD, 0x5B7BD0 }; if (m.Nose == 0) { p.Rect(hx, hy, 4, 2, nc[0]); p.Rect(hx + 4, hy, 2, 1, 0xD26E2C); } else if (m.Nose == 2) p.Rect(hx, hy, 5, 1, nc[2]); else p.Rect(hx, hy, 2, 2, nc[m.Nose]);
                p.Set(hx - 2, hy + 2, Pal.Ink); p.Rect(hx - 1, hy + 3, 3, 1, Pal.Ink); p.Set(hx + 2, hy + 2, Pal.Ink); p.Set(hx - e - 1, hy + 1, Pal.Pink); p.Set(hx + e + 2, hy + 1, Pal.Pink);
                if (m.Scarf < 4) { int q = m.Scarf; int nk = hy + r - 1; p.Rect(hx - r, nk, 2 * r, 3, Pal.Coat[q]); p.Rect(hx - r, nk + 2, 2 * r, 1, Pal.CoatD[q]); p.Rect(hx - r + 1, nk + 3, 3, 5, Pal.Coat[q]); p.Rect(hx - r + 1, nk + 7, 3, 1, Pal.CoatD[q]); }
                switch (m.Hat)
                {
                    case 0: p.Rect(hx - r - 1, top, 2 * r + 2, 2, 0x343A58); p.Rect(hx - r + 1, top - 7, 2 * r - 2, 7, 0x343A58); p.Rect(hx - r + 1, top - 2, 2 * r - 2, 2, Pal.Red); p.Rect(hx - r + 1, top - 7, 1, 5, 0x525A80); break;
                    case 1: p.Rect(hx - r + 1, top - 4, 2 * r - 2, 5, Pal.Teal); p.Rect(hx - r, top, 2 * r, 2, Pal.Cream); p.Rect(hx - 1, top - 6, 3, 3, Pal.Cream); break;
                    case 2: p.Rect(hx - r + 1, top - 5, 2 * r - 2, 7, 0x8C96B4); p.Rect(hx - r, top + 1, 2 * r, 1, 0x646D8C); p.Rect(hx - r + 2, top - 5, 1, 6, 0xC2CBE2); break;
                    case 3: p.Rect(hx - r + 1, top - 3, 2 * r - 2, 4, Pal.Red); p.Rect(hx - r + 2, top - 6, r + 1, 3, Pal.Red); p.Rect(hx - r - 1, top - 5, 3, 3, Pal.RedD); p.Rect(hx - r - 2, top - 2, 3, 3, Pal.Snow1); p.Rect(hx - r, top, 2 * r, 2, Pal.Cream); break;
                    case 4: p.Rect(hx - 3, top - 3, 6, 4, 0xB9694C); p.Rect(hx - 4, top - 4, 8, 2, 0xD08260); p.Rect(hx - 1, top - 9, 2, 5, Pal.Green); p.Rect(hx - 4, top - 9, 3, 2, 0x62B076); p.Rect(hx + 1, top - 11, 3, 2, 0x62B076); p.Rect(hx - 1, top - 12, 2, 2, Pal.Pink); break;
                    default: p.Rect(hx - r + 1, top - 2, 2 * r - 2, 3, Pal.Gold); for (int i = -r + 1; i < r - 1; i += 3) p.Rect(hx + i, top - 5, 2, 3, Pal.Gold); p.Set(hx, top - 1, Pal.Red); break;
                }
            }
            p.Outline(100); int hop = m.Hop > 0 ? (int)(Math.Sin((0.45 - m.Hop) / 0.45 * Math.PI) * 6) : 0; if (hop < 0) hop = 0; int gy = (int)Ground(m.X) + 1;
            if (m.Skin == 3 && m.Done) c.Glow((int)m.X, gy - 14, 24, 0xFFD766, 0.5 + 0.15 * Math.Sin(T * 3)); c.Draw(p, (int)m.X - cx, gy - 64 - (m.Alive ? hop : 0), false, false, m.Melt > 0.7 ? (int)(255 * (1 - m.Melt) / 0.3) : 255);
        }
    }
}
