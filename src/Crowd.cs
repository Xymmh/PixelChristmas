// 疏密：每个地方有多少小孩、行人、屋里的人和小动物，各不相同。
// 人和动物住在世界里，不是为画面准备的：每段路有自己的密度，画面只是一扇移动的窗，路过谁就看见谁。
// 路上的密度 λ(x) = 全局密度 × 这个地方的系数 × 这段路今天的冷热 × 时段 × 天气。新的路段生成时人已经在那里了，
// 之后各走各的；画面里多一个或少一个人，只会是有人从门里出来、回屋去，或者走出了视野。
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    /// 一个地方的疏密。Kids 是小孩密度的系数，100 就是热闹处：设置里的数字就是那里画面中平均有几个，Walk 是街上大人，Inside 是屋里人数的比例，Beasts 是动物只数，Fauna 是动物种类表
    public class Density
    {
        public double Kids, Walk, Inside, Beasts; public int Fauna;
        // 名称;小孩%;行人;屋里%;动物;动物表
        const string Text = @"农庄;15;0.7;65;4.5;1
村镇集市;45;3;75;1.2;1
林场;8;0.6;55;2.5;2
渔村;20;1.2;65;0.8;4
山野小筑;15;0.6;55;3;2
别墅区;30;0.8;55;0.8;0
老街坊;40;2.2;80;0.4;0
高层小区;45;2;65;0.3;0
公寓社区;50;2;65;0.3;0
新建楼盘;5;1;40;0.1;0
美食街;45;5;100;0.1;0
购物商圈;40;5.5;85;0.1;0
夜生活街;5;4.5;85;0.1;0
便民老街;30;3;75;0.3;0
批发市场;5;2.2;65;0.1;0
大学城;25;3.5;70;0.8;0
医疗区;8;1.8;70;0.3;0
行政中心;10;1.8;60;0.3;0
文化广场;45;3;70;0.5;0
学区;90;2;70;0.3;0
交通枢纽;20;5.5;85;0.1;0
重工业区;2;0.8;55;0.1;0
物流港区;2;0.8;55;0.2;0
科技园;5;1.5;50;0.6;0
轻工业园;3;1;55;0.2;0
矿山;3;0.6;55;0.6;3
市政设施区;3;0.5;45;0.5;0
航空港;10;2.5;65;0.1;0
金融区;4;3.8;60;0.1;0
商业中心;30;5.5;75;0.1;0
创意媒体区;12;2.5;60;0.3;0
中央车站;20;6;80;0.1;0
使馆老城;8;1.2;50;0.4;0
城市更新区;3;1.2;45;0.1;0
滑雪度假村;70;2.5;75;1;3
温泉小镇;20;1.5;65;1.5;2
游乐园;100;5;80;1;5
古城;30;2.5;65;0.8;1
海滨小镇;35;2.2;70;1.2;4
圣诞村;85;2.5;75;2;2
针叶林;10;0.4;60;3.5;2
白桦林;12;0.5;60;3.5;2
雪山;10;0.6;60;1;3
冰湖;45;0.6;60;1.5;4
雪原;8;0.3;60;5;3
温泉谷;12;0.8;60;3;2
大江;15;1;60;1.2;2
大海;12;1;60;1.5;4
大湖;20;1.2;60;2;2
大峡谷;4;0.6;60;0.8;3
高山;4;0.7;60;0.8;3
冰川;2;0.3;60;3.5;4
沼泽;4;0.4;60;2.5;2
沙漠;3;0.6;60;0.3;0";
        public const string Beast = "狐狸 雪兔 企鹅 绵羊 小白熊 麋鹿"; // 顺序和 Critter.Kind 一致
        /// 动物表：城里、农牧、林地、雪地、冰海、动物园
        public static readonly string[] Lands = { "城里", "农牧地", "林地", "雪地", "冰海边", "游乐园" };
        public static readonly double[][] Share = { new double[] { 38, 62, 0, 0, 0, 0 }, new double[] { 14, 22, 0, 64, 0, 0 }, new double[] { 24, 36, 0, 0, 0, 40 }, new double[] { 24, 42, 0, 0, 14, 20 }, new double[] { 0, 10, 62, 0, 28, 0 }, new double[] { 5, 20, 35, 25, 5, 10 } };
        static readonly Dictionary<string, Density> all = Parse(); public static readonly double[] Mood = { 0.35, 1, 1.6 }, Herd = { 0.2, 1, 2.2 };
        static Dictionary<string, Density> Parse()
        {
            Dictionary<string, Density> d = new Dictionary<string, Density>(); System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
            foreach (string l in Text.Split('\n')) { string[] f = l.Trim().Split(';'); Density q = new Density(); q.Kids = double.Parse(f[1], c) / 100; q.Walk = double.Parse(f[2], c); q.Inside = double.Parse(f[3], c) / 100; q.Beasts = double.Parse(f[4], c); q.Fauna = int.Parse(f[5]); d[f[0]] = q; }
            return d;
        }
        public static Density Of(Area a, int district) { return all[a != null ? a.Name : Flow.Names[district]]; }
        static double Curve(double h, double[] at, double[] v) { for (int i = 1; i < at.Length; i++) if (h <= at[i]) return v[i - 1] + (v[i] - v[i - 1]) * (h - at[i - 1]) / (at[i] - at[i - 1]); return v[v.Length - 1]; }
        /// 街上的人随时段变化：清早渐多，傍晚最多，深夜很少；夜市一带晚上才热闹
        public static double WalkAt(double h, bool night) { return night ? Curve(h, new double[] { 0, 2, 5, 11, 17, 20, 23, 24 }, new double[] { 0.7, 0.2, 0.05, 0.4, 0.8, 1.3, 1, 0.7 }) : Curve(h, new double[] { 0, 5, 8, 12, 18, 20, 22, 24 }, new double[] { 0.08, 0.05, 0.9, 1, 1.15, 0.9, 0.4, 0.08 }); }
        public static double KidsAt(double h) { return Curve(h, new double[] { 0, 6, 9, 15, 19, 21, 23, 24 }, new double[] { 0.2, 0.2, 0.8, 1, 1.1, 0.7, 0.25, 0.2 }); }
        /// 动物清晨和黄昏最活跃
        public static double BeastsAt(double h) { return Curve(h, new double[] { 0, 5, 7, 12, 16, 18, 22, 24 }, new double[] { 0.7, 1.1, 1.3, 0.8, 1, 1.3, 0.8, 0.7 }); }
        public static readonly double[] Sky = { 1, 1, 0.9, 0.65, 0.3 }, BeastSky = { 1, 1, 1, 0.8, 0.5 };
    }

    public partial class Scene
    {
        /// 按密度算，此刻画面里平均该有多少
        public double WantKids, WantWalk, WantBeasts; double wantT, thinT = 6;
        double sumKids, sumBeasts, topKids, topBeasts, kidEnv, beastEnv, moodAvg = 1, stripK, stripB, lastKids = -1;
        /// 小孩累得多快：平时大约是 1。天黑、下大雪时该在外面的少了，整条路上的小孩都早些想回屋，出门的也少；反过来就多出来几个。不分画面内外
        public double Tired = 1; double wake = 1;
        Chunk At(double x) { Chunk c = chunks.Count > 0 ? chunks[0] : here; foreach (Chunk k in chunks) if (k.X <= x) c = k; return c; }
        void Moods(Chunk c) { c.Crowd = Density.Of(c.Area, c.District); c.Mood = Density.Mood[D.Pick("crowd.mood")]; c.Herd = Density.Herd[D.Pick("crowd.herd")]; }
        static bool Late(Chunk c) { return c.Area != null && (c.Area.Name == "夜生活街" || c.Area.Name == "美食街"); }
        /// 在画面外，看不见
        public bool Unseen(double x) { return x < VL - 20 || x > VR + 20; }
        bool Beyond(double x) { return x < 0 || x >= W; }
        /// 每像素的路上有几个小孩 / 几只这种动物（kind < 0 表示全部）
        public double KidsPer(double x) { if (Beyond(x)) return 0; Chunk c = At(x); return Cfg.Kids * c.Crowd.Kids * c.Mood / moodAvg * kidEnv / VW; }
        public double BeastsPer(double x, int kind) { if (Beyond(x) || GiantAt(x) != null) return 0; Chunk c = At(x); double q = c.Crowd.Beasts * c.Herd * beastEnv / 640; if (kind < 0) return q; double[] w = D.Get("fauna." + c.Crowd.Fauna).W; double s = 0; foreach (double v in w) s += v; return s > 0 ? q * w[kind] / s : 0; }
        static double Share(string key) { double[] w = D.Get(key).W; return w[0] + w[1] > 0 ? w[0] / (w[0] + w[1]) : 0; }
        void Weigh()
        {
            double[] m = D.Get("crowd.mood").W; double q = 0, s = 0; for (int i = 0; i < m.Length; i++) { q += m[i] * Density.Mood[i]; s += m[i]; } moodAvg = s > 0 && q > 0 ? q / s : 1;
            double h = Hour; kidEnv = Density.KidsAt(h) * Density.Sky[Weather]; beastEnv = Density.BeastsAt(h) * Density.BeastSky[Weather]; WantKids = WantWalk = WantBeasts = 0; const int n = 16;
            for (int i = 0; i < n; i++) { double x = VL + VW * (i + 0.5) / n; Chunk c = At(x); WantKids += KidsPer(x) * VW / n; WantBeasts += BeastsPer(x, -1) * VW / n; WantWalk += WalkPer(x) * VW / n; }
            sumKids = sumBeasts = topKids = topBeasts = 0; for (double x = 10; x < W; x += 20) { double a = KidsPer(x), b = BeastsPer(x, -1); sumKids += a * 20; sumBeasts += b * 20; topKids = Math.Max(topKids, a); topBeasts = Math.Max(topBeasts, b); }
            int k = 0; foreach (Kid c in Kids) if (!c.Going) k++; double r = (k + 3) / (sumKids + 3); Tired = Math.Max(0.3, Math.Min(4, r * r)); wake = Math.Max(0.3, Math.Min(3, 1 / r));
        }
        double WalkPer(double x) { Chunk c = At(x); return c.Crowd.Walk * c.Mood * Density.WalkAt(Hour, Late(c)) * Density.Sky[Weather] / 640; }
        /// 每段路上的房子里住着多少人，也跟着这个地方的疏密走
        double Inside(Prop p) { Chunk c = At(p.X); return c.Crowd.Inside * (0.65 + 0.35 * c.Mood); }
        public int Species(double x) { return D.Pick("fauna." + At(x).Crowd.Fauna); }
        /// 开场：世界里已经住着这些人和动物
        void Settle()
        {
            stripK = -Math.Log(1 - V.U()); stripB = -Math.Log(1 - V.U()); lastKids = Cfg.Kids;
            int n = Math.Min(90, D.Poisson("kid.count", sumKids)); for (int i = 0; i < n; i++) AddKid(Somewhere(true)); n = Math.Min(40, D.Poisson("animal.count", sumBeasts)); for (int i = 0; i < n; i++) AddBeast(Somewhere(false));
            double h = -Math.Log(1 - V.U()); for (double x = 0; x < W; x += 8) { h -= WalkPer(x) * 8 / Party; if (h <= 0) { h = -Math.Log(1 - V.U()); double q = x + V.Range(1, 7); if (Firm(q)) Walkers(q, V.U() < 0.5 ? 1 : -1); } }
        }
        bool Firm(double x) { return GiantAt(x - 6) == null && GiantAt(x + 6) == null; }
        /// 按密度抽一个位置
        double Somewhere(bool kid) { double x = 0; for (int i = 0; i < 60; i++) { x = V.Range(1, W - 1); if (V.U() * (kid ? topKids : topBeasts) <= (kid ? KidsPer(x) : BeastsPer(x, -1))) break; } return x; }
        /// 落在大型地形上的只可能是正在坐船、过桥的
        /// 从屋里走出来的小孩，还是进屋时那身打扮
        public void Return(Person p) { p.Gone = true; if (Cfg.Kids < 0.5) return; Kid k = AddKid(p.X); if (k != null) k.Look = p.Kl; }
        Kid AddKid(double x) { if (Kids.Count >= 120) return null; Kid k = new Kid(this, x); if (GiantAt(x) != null) { Embark(k, x); if (k.Ride == null || T > 1 && !Unseen(k.X)) { k.Release(); k.Gone = true; return null; } } Kids.Add(k); return k; }
        void AddBeast(double x) { if (Beasts.Count < 40 && GiantAt(x) == null) Beasts.Add(new Critter(this, x)); }
        void Resettle(double a, double b) { for (int i = Kids.Count - 1; i >= 0; i--) { Kid k = Kids[i]; if (k.X >= a && k.X < b && k.Ride == null) { k.Release(); k.Gone = true; Kids.RemoveAt(i); } } }
        void Sow(double x, bool beasts)
        {
            stripK -= KidsPer(x + B / 2) * B; while (stripK <= 0) { stripK += Math.Max(1e-6, -Math.Log(1 - V.U())); AddKid(x + V.U() * B); }
            if (beasts) { stripB -= BeastsPer(x + B / 2, -1) * B; while (stripB <= 0) { stripB += Math.Max(1e-6, -Math.Log(1 - V.U())); AddBeast(x + V.U() * B); } }
        }
        void StepCrowd(double dt)
        {
            if ((wantT -= dt) <= 0)
            {
                wantT = 1; Weigh(); if (Cfg.Kids != lastKids) { lastKids = Cfg.Kids; Resettle(-1e9, VL - 30); Resettle(VR + 30, 1e9); for (double x = 0; x < W; x += B) if (x + B < VL - 30 || x > VR + 30) Sow(x, false); } // 调了密度：看不见的地方马上按新的来，画面里的人慢慢变
            }
            // 有人玩够了回屋，就有人从门里出来。两边的速率相等，所以人数稳定在密度上
            if ((nKid -= dt * wake * sumKids * Share("kid.home") / (D.GetC("kid.stay").A + 15) * D.GetC("kid.arrive").A) <= 0)
            {
                nKid = D.Exp("kid.arrive"); double x = Somewhere(true); if (Cfg.Kids >= 0.5 && GiantAt(x) == null) { if (Unseen(x)) AddKid(x); else { Person g = null; double bd = 400; foreach (Person p in People) if (p.Inside && Math.Abs(p.X - x) < bd && Barrier(x, p.In.P.X + p.In.Door) == null) { bd = Math.Abs(p.X - x); g = p; } Prop h = g != null ? null : DoorNear(x); if (g != null) g.Bye(); /* 先前进屋的那个又出来玩了 */ else if (h != null) { Kid k = AddKid(h.X + h.Door); if (k != null) { k.FadeIn(); if (h.Kind == 3) h.Open(1, -1); } } } }
            }
            if ((nAnimal -= dt * sumBeasts / D.GetC("animal.stay").A * D.GetC("ev.animal").A) <= 0) { nAnimal = D.Exp("ev.animal"); double x = Somewhere(false); if (Unseen(x)) AddBeast(x); }
            if ((thinT -= dt) > 0) return; thinT = 4; int n = 0; Person idle = null; foreach (Person p in People) { if (!p.Outside || p.Ride != null) continue; n++; if (idle == null && p.Idle && p.Lingers) idle = p; } if (idle != null && n > WantWalk * W / VW * 1.3 + 3) idle.MoveOn(); // 街上站着不走的人太多了
        }
        const double Party = 1.75; // 一拨人平均几个
        /// 街上的大人从世界两头走进来，走到画面里之前已经走了一段路。画面往前走，迎面遇到的就比后面赶上来的多
        void StepWalkers(double dt)
        {
            double v = 15, a = GiantAt(-10) == null ? WalkPer(0) * Math.Max(0, v - Cfg.Scroll) : 0, b = GiantAt(W + 10) == null ? WalkPer(W) * (v + Cfg.Scroll) : 0; if ((nWalk -= dt * (a + b) / 2 / Party * D.GetC("ev.walker").A) > 0) return;
            nWalk = D.Exp("ev.walker"); if (a + b <= 0) return; bool left = V.U() * (a + b) < a; Walkers(left ? -10 : W + 10, left ? 1 : -1);
        }
        void Walkers(double x, int dir)
        {
            Chunk at = At(x); int g = D.Pick("walker.group"), n = g == 0 ? 1 : g == 1 || at.Crowd.Walk < 1 ? 2 : g == 2 ? 3 : 4; if (People.Count + n > 240) return; double v = V.Range(12, 18); int coat = V.Int(7); Person lead = null;
            for (int i = 0; i < n; i++)
            {
                double px = x - dir * i * 13; Person p = new Person(this, Firm(px) ? px : x); if (g == 2) p.L.Age = i == 1 ? 1 : 0; if (g == 3) { p.L.Age = i == 0 ? 0 : 1; p.L.Coat = i == 0 ? p.L.Coat : coat; }
                if (at.Wild) p.Hold = new int[] { 0, 10, 11, 9, 8, 4 }[D.Pick("wild.hold")]; if (i > 0 && !at.Wild) p.Hold = 0; p.Begin(dir, v, lead, i * 13); if (i == 0) lead = p; People.Add(p);
            }
        }
    }
}
