// 疏密：每个地方有多少小孩、行人、屋里的人和小动物，各不相同。
// 画面里应有的数量 N = 沿画面取平均( 这个地方的常数 × 这段路今天的冷热 ) × 时段 × 天气。镜头慢慢走过去，N 也慢慢变，不会突然多出或少掉一群。
// 到来是泊松过程，速率跟着 N 走；比 N 多出来时，由离镜头中心最远的人先回家，所以热闹地段的人不会一路跟到雪山上。
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    /// 一个地方的疏密。Kids 是相对设置里人数的比例，Walk 是街上大人，Inside 是屋里人数的比例，Beasts 是动物只数，Fauna 是动物种类表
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
        /// 此刻画面里应有多少
        public double WantKids, WantWalk, WantBeasts; double wantT, thinT = 6;
        Chunk At(double x) { Chunk c = here; foreach (Chunk k in chunks) if (k.X <= x) c = k; return c; }
        void Moods(Chunk c) { c.Crowd = Density.Of(c.Area, c.District); c.Mood = Density.Mood[D.Pick("crowd.mood")]; c.Herd = Density.Herd[D.Pick("crowd.herd")]; }
        void Weigh()
        {
            double k = 0, w = 0, b = 0, h = Hour; const int n = 16; for (int i = 0; i < n; i++) { Chunk c = At(VL + VW * (i + 0.5) / n); k += c.Crowd.Kids * c.Mood; w += c.Crowd.Walk * c.Mood * Density.WalkAt(h, c.Area != null && (c.Area.Name == "夜生活街" || c.Area.Name == "美食街")); b += c.Crowd.Beasts * c.Herd; }
            double wide = Math.Max(0.6, Math.Min(2, VW / 640.0)); WantKids = Cfg.Kids * Math.Min(1.3, k / n) * Density.KidsAt(h) * Density.Sky[Weather]; WantWalk = w / n * Density.Sky[Weather] * wide; WantBeasts = Math.Min(9, b / n * Density.BeastsAt(h) * Density.BeastSky[Weather] * wide);
        }
        /// 每段路上的房子里住着多少人，也跟着这个地方的疏密走
        double Inside(Prop p) { Chunk c = At(p.X); return c.Crowd.Inside * (0.65 + 0.35 * c.Mood); }
        int Fauna(double x) { return At(Math.Max(VL, Math.Min(VR, x))).Crowd.Fauna; }
        public int Species(double x) { return D.Pick("fauna." + Fauna(x)); }
        /// 每秒来几个：平时是 应有数量 ÷ 停留时长，正好补上离开的；镜头刚走进热闹地方、还差得多时来得快些，大约一分钟补齐
        static double Haste(double want, int have, double stay) { return want / stay + Math.Max(0, want - have) / 60; }
        /// 比应有的多出来时，一次请一位先走：优先是离画面中心最远的
        void Thin(double dt)
        {
            if ((wantT -= dt) <= 0) { wantT = 1; Weigh(); } if ((thinT -= dt) > 0) return; thinT = 4; double mid = (VL + VR) / 2;
            int n = 0; Kid far = null; foreach (Kid k in Kids) { if (k.Going) continue; n++; if (k.Free && (far == null || Math.Abs(k.X - mid) > Math.Abs(far.X - mid))) far = k; } if (far != null && n > WantKids + 1 + Math.Sqrt(WantKids)) far.GoHome();
            n = 0; Critter odd = null; foreach (Critter c in Beasts) { if (c.Going) continue; n++; if (odd == null || Math.Abs(c.X - mid) > Math.Abs(odd.X - mid)) odd = c; } if (odd != null && n > WantBeasts + 1 + Math.Sqrt(WantBeasts)) odd.GoHome();
            foreach (Critter c in Beasts) if (!c.Going && D.Get("fauna." + Fauna(c.X)).W[c.Kind] <= 0) { c.GoHome(); break; } // 走出了自己的地盘
            n = 0; Person idle = null; foreach (Person p in People) { if (!p.Outside || p.Ride != null || p.X < VL || p.X > VR) continue; n++; if (p.Idle && p.Lingers && (idle == null || Math.Abs(p.X - mid) > Math.Abs(idle.X - mid))) idle = p; } if (idle != null && n > WantWalk * 1.3 + 2) idle.MoveOn();
        }
    }
}
