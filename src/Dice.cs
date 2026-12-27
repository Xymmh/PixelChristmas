// 概率引擎：所有影响画面的随机都从这里掷出，并记账（理论 vs 实测）。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PixelXmas
{
    /// SplitMix64：同一种子给出同一序列，所以世界可以按种子复现。
    public class Rng
    {
        ulong s;
        public Rng(ulong seed) { s = seed; }
        public ulong Next()
        {
            unchecked
            {
                s += 0x9E3779B97F4A7C15UL;
                ulong z = s;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
        public double U() { return (Next() >> 11) * (1.0 / 9007199254740992.0); }
        public double Range(double a, double b) { return a + (b - a) * U(); }
        public int Int(int n) { return (int)(U() * n); }
    }

    /// 离散分布（分类 / 伯努利 / 马尔可夫链的一行）
    public class Table
    {
        public string Key, Title, Group; public string[] Opts; public double[] W, Def; public long[] Obs; public long N; public bool Bool;
        public double Sum() { double s = 0; foreach (double d in W) s += d; return s; }
        public double P(int i) { return W[i] / Sum(); }
        public void Reset() { N = 0; Array.Clear(Obs, 0, Obs.Length); }
        /// 皮尔逊卡方；期望次数不足 5 的格子合并后再算
        public double Chi2(out int df)
        {
            double x = 0, poolE = 0, poolO = 0, minE = 1e300, minO = 0; int cells = 0; double sum = Sum();
            for (int i = 0; i < W.Length; i++)
            {
                double e = N * W[i] / sum; if (e < 5) { poolE += e; poolO += Obs[i]; continue; }
                x += (Obs[i] - e) * (Obs[i] - e) / e; cells++; if (e < minE) { minE = e; minO = Obs[i]; }
            }
            if (poolE >= 5) { x += (poolO - poolE) * (poolO - poolE) / poolE; cells++; }
            else if (poolE > 0 && cells > 0) { x -= (minO - minE) * (minO - minE) / minE; minE += poolE; minO += poolO; x += (minO - minE) * (minO - minE) / minE; } // 仍不足 5 就并入期望最小的一格
            df = cells - 1; return x;
        }
        public double PValue() { int df; double x = Chi2(out df); return df < 1 ? double.NaN : D.ChiQ(x, df); }
    }

    /// 连续分布 / 计数分布。样本先标准化再累计，因此参数随时变也能检验。
    public class Cont
    {
        public string Key, Title, Kind, Group; public double A, B, DefA, DefB; public long N; public double S, S2;
        public double Mu0 { get { return Kind == "指数" ? 1 : 0; } }
        public double Mean { get { return N == 0 ? 0 : S / N; } }
        public double Sd { get { return N < 2 ? 0 : Math.Sqrt(Math.Max(0, (S2 - S * S / N) / (N - 1))); } }
        public double PValue() { if (N < 20) return double.NaN; double z = (Mean - Mu0) * Math.Sqrt(N); return D.ChiQ(z * z, 1); }
        public void Add(double v) { N++; S += v; S2 += v * v; }
        public void Reset() { N = 0; S = S2 = 0; }
    }

    public static class D
    {
        public static Rng R = new Rng(1);
        public static double Bits; // 累计信息量 -log2 P，用来算“稀有度”
        public static readonly List<Table> Tables = new List<Table>();
        public static readonly List<Cont> Conts = new List<Cont>();
        static readonly Dictionary<string, Table> T = new Dictionary<string, Table>();
        static readonly Dictionary<string, Cont> C = new Dictionary<string, Cont>();
        static string grp = "";

        static void Tab(string key, string title, string opts, params double[] w)
        {
            Table t = new Table(); t.Key = key; t.Title = title; t.Group = grp; t.Opts = opts.Split(' ');
            t.W = (double[])w.Clone(); t.Def = w; t.Obs = new long[w.Length];
            if (t.Opts.Length != w.Length) throw new Exception("概率表长度不符: " + key);
            Tables.Add(t); T[key] = t;
        }
        static void Bern(string key, string title, double pct) { Tab(key, title, "是 否", pct, 100 - pct); T[key].Bool = true; }
        static void Con(string key, string title, string kind, double a, double b)
        {
            Cont c = new Cont(); c.Key = key; c.Title = title; c.Kind = kind; c.Group = grp; c.A = c.DefA = a; c.B = c.DefB = b; Conts.Add(c); C[key] = c;
        }

        static D()
        {
            grp = "天气";
            { double[][] m = Flow.Sky(); string[] o = { "晴", "小雪", "中雪", "大雪", "暴雪" }; for (int i = 0; i < 5; i++) Tab("sky." + i, "天气转移·从" + o[i], string.Join(" ", o), m[i]); }
            Con("weather.stay", "每种天气持续秒数", "指数", 80, 0);
            Tab("flake.size", "雪花大小", "单点 方块 十字 六角冰晶", 60, 28, 10, 2);
            Con("flake.speed", "雪花下落速度", "正态", 26, 7);
            Con("wind.noise", "风的随机扰动(OU过程)", "正态", 0, 1);

            grp = "世界";
            Tab("terrain.step", "地形起伏", "下降 平坦 上升", 27, 46, 27);
            Con("terrain.run", "台阶长度(方块)", "指数", 7, 0);
            Tab("block", "地下方块", "泥土 碎石 煤矿 金矿 红宝石 钻石", 94, 4, 1, 0.5, 0.3, 0.2);
            Tab("block.deep", "深处方块", "泥土 碎石 煤矿 金矿 红宝石 钻石", 5, 92, 1.4, 0.8, 0.4, 0.4);
            Con("struct.gap", "物件间距(像素)", "正态", 17, 10);
            Tab("pine.tone", "松树颜色", "翠绿 蓝杉 墨绿 雪白 粉樱", 46, 26, 18, 8, 2);
            Con("pine.size", "松树高度系数", "正态", 1, 0.13);
            Tab("house.style", "木屋样式", "橡木 云杉 红砖 姜饼", 38, 30, 21, 11);
            Tab("xmas.top", "圣诞树顶饰", "金星 雪花 红星", 65, 22, 13);

            grp = "彩灯";
            Tab("light.scheme", "彩灯配色", "经典多彩 暖白 冰蓝 红白 红绿金 彩虹渐变", 34, 18, 15, 12, 14, 7);
            Tab("light.mode", "每段路开场的闪烁模式", "常亮 交替 追逐 星闪 波浪 呼吸 流星", 10, 16, 16, 22, 16, 10, 10);
            { double[][] m = Flow.Light(T["light.mode"].W); string[] o = T["light.mode"].Opts; for (int i = 0; i < o.Length; i++) Tab("light.go." + i, "闪烁转移·从" + o[i], string.Join(" ", o), m[i]); }
            Con("light.stay", "每种闪烁持续秒数", "指数", 30, 0);
            Con("light.span", "灯串跨度(像素)", "正态", 88, 16);
            Con("light.sag", "灯串下垂(像素)", "正态", 13, 4);
            Tab("light.hang", "灯串挂饰", "无 星星 铃铛 圣诞袜 彩球 雪花 糖果", 30, 16, 14, 13, 14, 8, 5);
            Bern("light.dead", "某颗灯泡坏掉", 2);

            grp = "小孩";
            Con("kid.count", "开场世界里的小孩", "泊松", 7, 0);
            Con("kid.arrive", "有小孩从屋里出来的间隔(秒)", "指数", 26, 0);
            Con("kid.stay", "小孩玩多久才想回屋(秒)", "指数", 180, 0);
            Tab("kid.skin", "肤色", "瓷白 浅杏 蜜色 棕色 深棕", 20, 32, 22, 15, 11);
            Tab("kid.hair", "发色", "黑 深棕 栗色 金色 红棕 银白", 30, 25, 18, 14, 9, 4);
            Tab("kid.cut", "发型", "短发 长发 双马尾", 50, 28, 22);
            Tab("kid.hat", "帽子", "毛线帽 圣诞帽 耳罩 熊耳帽 不戴 鹿角 皇冠", 34, 22, 13, 12, 11, 7, 1);
            Tab("kid.coat", "外套颜色", "绯红 松绿 湖蓝 金黄 藕紫 珊瑚粉 青碧 米白", 19, 15, 16, 12, 11, 12, 10, 5);
            Tab("kid.scarf", "围巾颜色", "奶白 金黄 绯红 青碧 无", 26, 21, 23, 16, 14);
            Tab("kid.pants", "裤子颜色", "牛仔蓝 可可 炭灰 墨绿", 36, 25, 25, 14);
            Con("kid.speed", "走路速度", "正态", 17, 3);
            Tab("kid.act", "来到之后先做什么", "散步 奔跑 发呆 堆雪人 打雪仗 躺雪天使 接雪花 滑雪橇 蹦跳 烤火 挥手", 19, 11, 8, 18, 15, 6, 6, 6, 5, 3, 3);
            { double[][] m = Flow.Kid(T["kid.act"].W); string[] o = T["kid.act"].Opts; for (int i = 0; i < o.Length; i++) Tab("kid.next." + i, "刚做完“" + o[i] + "”之后", string.Join(" ", o), m[i]); }
            Con("kid.go", "想走多远(像素)", "正态", 0, 95);
            Con("kid.do", "一件事做多久(秒)", "指数", 7, 0);
            Tab("kid.emote", "头顶表情", "爱心 音符 雪花 感叹 笑脸 星星", 24, 24, 16, 10, 18, 8);
            Bern("kid.emote.on", "做事时冒出表情", 35);
            Bern("kid.home", "玩够了就回屋(否则接着玩)", 55);

            grp = "互动";
            Bern("kid.interact", "先去和附近的物件互动", 32);
            Tab("play.tree", "在圣诞树旁", "挂彩球 围树跳舞 许愿 摇礼物", 34, 27, 19, 20);
            Tab("play.house", "在木屋旁", "敲门 进屋取暖 窗边打招呼", 38, 34, 28);
            Tab("play.pine", "在松树旁", "摇落积雪 躲猫猫", 60, 40);
            Bern("play.join", "旁边的小孩加入跳舞", 45);
            Tab("knock.treat", "敲门得到的点心", "姜饼人 热可可 棒棒糖 烤红薯", 32, 30, 23, 15);
            Con("kid.warm", "在屋里待多久(秒)", "指数", 12, 0);

            grp = "窗里的长辈";
            Tab("elder.who", "谁在家", "奶奶 爷爷 两位都在", 38, 30, 32);
            Tab("elder.act", "长辈在忙什么", "搅汤 擀面 织毛衣 端菜 包礼物 擦窗 招手 走开一会", 19, 16, 14, 15, 14, 9, 6, 7);
            Con("elder.stay", "每件事忙多久(秒)", "指数", 11, 0);
            Tab("attic", "阁楼窗口", "空着 猫咪 烛光", 45, 33, 22);

            grp = "场景转移";
            { double[][] m = Flow.World(); for (int i = 0; i < 2 * Flow.N; i++) if (Flow.Exists(i / 2, i % 2)) Tab(Flow.Key(i / 2, i % 2), "从" + Flow.Names[i / 2] + (i % 2 == 0 ? "往城里走" : "往野外走"), string.Join(" ", Flow.Names), m[i]); }

            grp = "自然场景";
            for (int i = 0; i < 6; i++) Tab("wild." + (i + 7), Flow.Names[i + 7] + "里有什么", Nature.Items, Nature.W[i]);
            Bern("wild.xmas", "野外这一段有圣诞树", 40);
            Tab("wild.deep", "野外地下深层", "实土 地下河 矿道 熔岩河", 68, 16, 10, 6);
            Tab("wild.under", "野外地下浅层", "实土 钟乳石洞 水晶洞 兔子窝 冬眠的熊 化石层 宝藏 蘑菇洞 蚁穴 古墓 地热温泉 管线井 陶俑坑", 68, 6, 4, 6, 5, 3, 1, 3, 2, 0.5, 1.5, 0, 0);
            Bern("wild.cable", "雪山上有缆车", 45);
            Tab("wild.hold", "徒步的人带什么", "空手 背包 登山杖 滑雪板 热咖啡 遛狗", 14, 30, 26, 14, 8, 8);
            Tab("wild.car", "野外路过的车辆", "马拉雪橇 铲雪车 卡车", 62, 24, 14);

            grp = "大型地形";
            for (int i = 0; i < Giant.N; i++) { double[] w = new double[6]; for (int j = 0; j < 6; j++) w[j] = 6 - j * 0.6; Tab("job." + (Flow.Giant + i), Giant.Names[i] + "的职业", Giant.Jobs[i], w); }
            Bern("giant.kid", "小孩想去对岸看看（每片地形只想一次）", 20); Bern("giant.adult", "大人有事要去对岸（每片地形只想一次）", 26); Bern("shore.look", "小孩走到岸边先停下来看看", 45);
            Tab("shore.do", "大人不过去，在岸边做什么", "看风景 朝对岸挥手 找人聊几句 沿岸走走 去附近的楼里 往回走", 30, 8, 18, 20, 12, 12);

            grp = "街区";
            foreach (List<Area> l in Zone.In) { List<string> n = new List<string>(); List<double> w = new List<double>(); foreach (Area a in l) { n.Add(a.Name); w.Add(a.Share); } Tab("area." + l[0].District, CityData.Districts[l[0].District] + "分成哪些地区", string.Join(" ", n.ToArray()), w.ToArray()); }
            foreach (Area a in Zone.All) { if (a.Core.Length > 1) Tab("core." + a.Id, a.Name + "的核心", string.Join(" ", a.Core), a.CoreW); Tab("in." + a.Id, a.Name + "里有什么", string.Join(" ", a.Names), a.W); Tab("st." + a.Id, a.Name + "的街道设施", string.Join(" ", a.Street), a.StreetW); }
            Con("row.len", "同类建筑成排的长度(倍数)", "指数", 1, 0);
            // 花木：越靠近市中心越整齐，木屋、冰屋、篝火只在乡村和景区出现
            double[][] plant = { new double[] { 24, 20, 10, 14, 5, 1, 7, 1, 6, 12 }, new double[] { 27, 18, 7, 2, 3, 17, 0, 5, 2, 19 }, new double[] { 20, 6, 3, 0, 0, 34, 0, 20, 0, 17 }, new double[] { 26, 22, 6, 0, 1, 20, 0, 5, 2, 18 }, new double[] { 26, 18, 12, 0, 0, 24, 0, 1, 0, 19 }, new double[] { 22, 9, 4, 0, 0, 36, 0, 12, 0, 17 }, new double[] { 21, 19, 5, 10, 7, 9, 8, 8, 5, 8 } };
            for (int i = 0; i < 7; i++) Tab("plant." + i, CityData.Districts[i] + "的花木", "小松树 大松树 枯树 木屋 冰屋 路灯 篝火 糖果手杖 冰湖 灌木", plant[i]);
            for (int i = 0; i < Zone.Belts.Length; i++) { List<string> n = new List<string>(); List<double> w = new List<double>(); foreach (string t in Zone.BeltText[i].Split(' ')) { string[] q = t.Split(':'); n.Add(q[0]); w.Add(double.Parse(q[1])); } Tab("belt." + i, "过渡带·" + Zone.Belts[i], string.Join(" ", n.ToArray()), w.ToArray()); }
            { double[] w = new double[CityData.Street.Count]; w = new double[CityData.Cars.Count]; for (int i = 0; i < w.Length; i++) w[i] = i < 4 ? 14 : 5; Tab("car.kind", "路过的车辆", string.Join(" ", CityData.Cars.ToArray()), w); Tab("fly.kind", "天上飞过的", string.Join(" ", CityData.Fly.ToArray()), 18, 15, 16, 24, 11, 9, 5, 2); }

            grp = "建筑与上下层";
            Tab("bld.height", "楼层高度", "最矮 偏矮 偏高 最高", 28, 28, 26, 18);
            Tab("bld.base", "地下层数", "没有 一层 两层", 56, 34, 10);
            Tab("bld.view", "外观", "剖面 落地窗 普通窗", 52, 28, 20);
            Tab("bld.paint", "外墙颜色", "本色 第2色 第3色 第4色 第5色", 28, 18, 18, 18, 18);
            Tab("bld.shaft", "上下楼方式", "楼梯 电梯 梯子", 50, 32, 18);
            Tab("bld.roof", "平屋顶上的东西", "空着 水箱 空调外机 天线 充气雪人 太阳能板", 22, 18, 20, 16, 10, 14);
            double[][] deep = { new double[] { 72, 0, 0, 20, 8, 0 }, new double[] { 62, 20, 14, 4, 0, 0 }, new double[] { 54, 30, 16, 0, 0, 0 }, new double[] { 58, 26, 12, 4, 0, 0 }, new double[] { 68, 4, 21, 0, 7, 0 }, new double[] { 44, 40, 16, 0, 0, 0 }, new double[] { 66, 0, 0, 22, 4, 8 } }, air = { new double[] { 94, 6, 0 }, new double[] { 80, 0, 20 }, new double[] { 72, 0, 28 }, new double[] { 74, 0, 26 }, new double[] { 88, 0, 12 }, new double[] { 62, 0, 38 }, new double[] { 60, 40, 0 } };
            for (int i = 0; i < 7; i++) { Tab("deep." + i, CityData.Districts[i] + "的地下深层", "实土 地铁 下水道 地下河 矿道 熔岩河", deep[i]); Tab("air." + i, CityData.Districts[i] + "的高架层", "没有 缆车 高架轻轨", air[i]); }
            Tab("deep.mine", "矿山的地下深层", "实土 地铁 下水道 地下河 矿道 熔岩河", 22, 0, 0, 4, 68, 6);
            Tab("under", "地下浅层", "实土 钟乳石洞 水晶洞 兔子窝 冬眠的熊 化石层 宝藏 蘑菇洞 蚁穴 古墓 地热温泉 管线井 陶俑坑", 66, 3.5, 2, 4, 3, 3, 1.5, 3, 2.5, 2, 2.5, 4, 3);

            grp = "突发事件";
            Tab("event", "城里发生的事", "停电 火警 急救 派对 抓小偷 求婚 送快递", 14, 13, 14, 19, 12, 12, 16);
            Con("ev.city", "事件间隔(秒)", "指数", 55, 0); Bern("event.caught", "小偷被抓住", 72);

            grp = "人间的苦";
            Tab("sorrow", "难过的事", "收工后累得坐在路边 老人一个人看旧照片 坐着轮椅去看病 在雪地里悼念亲人 埋葬陪了很久的小动物 大吵一架背过身去 送亲人出远门 恋人分手 气球飞走了 在橱窗前看了很久没舍得买 丢了工作抱着纸箱出来 一个人坐在雪里哭 寻找走失的小狗", 9, 10, 9, 8, 6, 9, 11, 7, 10, 9, 7, 7, 8);
            Tab("sorrow.after", "难过之后", "有人过来陪着 自己慢慢缓过来 默默走开", 58, 28, 14); Con("ev.sorrow", "难过的事间隔(秒，另加 120 秒)", "指数", 420, 0);

            grp = "居民";
            Tab("walker.group", "结伴出行", "独自 两人 一家三口 老师带孩子", 52, 27, 15, 6); Con("ev.walker", "路人间隔(秒)", "指数", 11, 0);
            Tab("person.hold", "出门带什么", "空手 雨伞 购物袋 手机 遛狗 气球 婴儿车 行李箱 热咖啡 滑雪板", 30, 11, 13, 12, 9, 6, 5, 6, 6, 2);
            Con("bld.people", "一栋楼里的人数", "泊松", 0, 0); Con("metro.off", "每班地铁下车人数", "泊松", 2, 0);
            Tab("person.age", "居民年龄", "成人 孩子 老人", 62, 20, 18);
            for (int i = 0; i < 8; i++) Con("life.stay." + i, "做一次“" + Life.Names[i] + "”的典型秒数", "指数", Life.Mean[i], 0);
            for (int i = 0; i < 8; i++) Tab("life.next." + i, "住户刚做完“" + Life.Names[i] + "”之后", string.Join(" ", Life.Names), Life.Home[i]);
            Bern("life.out", "住户忙完一件事就出门", 9);
            Tab("life.staff", "店员忙完手上的事", "继续守着 去旁边忙一趟 歇口气", 60, 29, 11);
            Tab("life.guest", "客人看完一处", "再看一处 找地方坐坐 去柜台 走了", 46, 20, 18, 16);
            Tab("street.plan", "街上的人有什么打算", "去前面的楼里 一路走过 停下看风景 遇到人聊几句", 50, 28, 11, 11);
            Con("ev.car", "车辆间隔(秒)", "指数", 13, 0); Con("ev.fly", "飞行物间隔(秒)", "指数", 45, 0); Con("ev.train", "地铁间隔(秒)", "指数", 12, 0);

            grp = "雪仗与冰面";
            Tab("fight.rounds", "连续扔几个雪球", "1个 2个 3个 4个 5个", 30, 30, 20, 13, 7);
            Con("fight.aim", "雪球瞄准误差", "正态", 0, 0.11);
            Bern("fight.cursor", "改为瞄准鼠标指针", 12);
            Tab("hit.react", "被砸中后的反应", "大笑 反击 摔倒 愣住", 30, 38, 20, 12);
            Bern("ice.slip", "冰面上每秒滑倒", 14);

            grp = "雪人";
            Bern("snowman.join", "加入别人的雪人", 60);
            Tab("snowman.balls", "雪人节数", "2节 3节 4节", 24, 70, 6);
            Tab("snowman.shape", "雪人形状", "圆滚滚 方块", 60, 40);
            Con("snowman.size", "雪人体型系数", "正态", 1, 0.12);
            Tab("snowman.hat", "雪人帽子", "黑礼帽 毛线帽 铁桶 圣诞帽 盆栽 皇冠", 30, 22, 16, 22, 7, 3);
            Tab("snowman.nose", "雪人鼻子", "胡萝卜 煤球 树枝 蓝莓", 76, 11, 8, 5);
            Tab("snowman.scarf", "雪人围巾", "绯红 松绿 湖蓝 金黄 无", 32, 20, 20, 16, 12);
            Tab("snowman.skin", "雪人材质", "白雪 蓝冰 草莓 黄金", 91, 5, 3, 1);
            Con("snowman.build", "堆完所需秒数", "正态", 13, 3);
            Con("snowman.life", "雪人寿命(秒)", "指数", 200, 0);
            Bern("snowman.alive", "雪人活过来", 6);

            grp = "事件";
            Con("santa.wait", "圣诞老人间隔(秒，另加固定的 300)", "指数", 600, 0);
            Con("ev.star", "流星间隔(秒)", "指数", 50, 0);
            Con("ev.aurora", "极光间隔(秒)", "指数", 210, 0);
            Con("ev.fight", "全员雪仗间隔(秒)", "指数", 130, 0);
            Con("ev.animal", "小动物到来间隔(秒)", "指数", 35, 0);
            Con("animal.count", "开场小动物数量", "泊松", 2, 0);
            Con("animal.stay", "小动物停留时长(秒)", "指数", 80, 0);
            for (int i = 0; i < Density.Share.Length; i++) Tab("fauna." + i, Density.Lands[i] + "的小动物", Density.Beast, Density.Share[i]);
            Tab("crowd.mood", "这段路今天的人气", "冷清 平常 热闹", 30, 48, 22); Tab("crowd.herd", "这段路上的动物", "少见 平常 成群", 36, 44, 20);
            Tab("santa.deer", "驯鹿数量", "2头 3头 4头 6头", 28, 38, 25, 9);
            Bern("santa.nose", "领头鹿是红鼻子", 40);
            Tab("santa.gifts", "每趟扔下几件礼物", "不扔 1件 2件 3件", 20, 50, 23, 7);
            Tab("gift.color", "礼物颜色", "红金 绿红 蓝白 紫金", 34, 28, 24, 14);
            Bern("gift.chase", "小孩去追礼物", 40);
            Tab("gift.inside", "礼物里的东西", "彩带 爱心 糖果 星星 煤球", 34, 24, 22, 14, 6);
        }

        static void Must(bool ok, string key) { if (!ok) throw new Exception("未知概率项 " + key); }
        public static Table Get(string key) { Table t; Must(T.TryGetValue(key, out t), key); return t; }
        public static Cont GetC(string key) { Cont c; Must(C.TryGetValue(key, out c), key); return c; }

        /// 按权重抽一项
        public static int Pick(string key)
        {
            Table t = Get(key); double sum = t.Sum(), u = R.U() * sum; int i = 0;
            while (i < t.W.Length - 1 && u >= t.W[i]) { u -= t.W[i]; i++; }
            while (t.W[i] <= 0) i--; // 浮点误差落到零权重末项时退回
            t.Obs[i]++; t.N++; Bits -= Math.Log(t.W[i] / sum, 2);
            return i;
        }
        /// 结果由种子决定的抽选，只记账
        public static void Note(string key, int i) { Table t = Get(key); t.Obs[i]++; t.N++; Bits -= Math.Log(t.W[i] / t.Sum(), 2); }
        public static bool Chance(string key) { return Pick(key) == 0; }
        public static double Exp(string key, double scale = 1)
        {
            Cont c = GetC(key); double e = -Math.Log(1 - R.U()); c.Add(e); return e * c.A * scale;
        }
        static double Gauss() { return Math.Sqrt(-2 * Math.Log(1 - R.U())) * Math.Cos(2 * Math.PI * R.U()); }
        public static double Normal(string key) { Cont c = GetC(key); double z = Gauss(); c.Add(z); return c.A + z * c.B; }
        /// 截断只作用于返回值，记账用的是截断前的原始样本
        public static double Normal(string key, double lo, double hi) { return Math.Max(lo, Math.Min(hi, Normal(key))); }
        public static int Poisson(string key, double lambda)
        {
            Cont c = GetC(key); double L = Math.Exp(-lambda), p = 1; int k = -1;
            do { k++; p *= R.U(); } while (p > L);
            if (lambda > 0) c.Add((k - lambda) / Math.Sqrt(lambda));
            return k;
        }

        // ---- 卡方分布上尾概率 Q(df/2, x/2) ----
        static double LnGamma(double x)
        {
            double[] g = { 76.18009172947146, -86.50532032941677, 24.01409824083091, -1.231739572450155, 0.1208650973866179e-2, -0.5395239384953e-5 };
            double y = x, tmp = x + 5.5; tmp -= (x + 0.5) * Math.Log(tmp); double ser = 1.000000000190015;
            for (int j = 0; j < 6; j++) ser += g[j] / ++y;
            return -tmp + Math.Log(2.5066282746310005 * ser / x);
        }
        public static double ChiQ(double chi, int df)
        {
            double a = df / 2.0, x = chi / 2; if (x <= 0) return 1;
            double pre = Math.Exp(-x + a * Math.Log(x) - LnGamma(a));
            if (x < a + 1)
            {
                double ap = a, del = 1 / a, s = del;
                for (int n = 0; n < 500; n++) { ap++; del *= x / ap; s += del; if (del < s * 1e-12) break; }
                return Math.Max(0, 1 - s * pre);
            }
            double b = x + 1 - a, c = 1e300, d = 1 / b, h = d;
            for (int i = 1; i < 500; i++)
            {
                double an = -i * (i - a); b += 2; d = an * d + b; if (Math.Abs(d) < 1e-300) d = 1e-300;
                c = b + an / c; if (Math.Abs(c) < 1e-300) c = 1e-300; d = 1 / d; double e = d * c; h *= e; if (Math.Abs(e - 1) < 1e-12) break;
            }
            return pre * h;
        }

        public static void ResetStats() { foreach (Table t in Tables) t.Reset(); foreach (Cont c in Conts) c.Reset(); }

        // ---- 概率配置文件 ----
        static string F(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
        /// 全部概率项的文本，接在配置文件的界面设置后面
        public static string IniText()
        {
            StringBuilder b = new StringBuilder(); string g = null;
            foreach (Table t in Tables)
            {
                if (t.Group != g) { g = t.Group; b.AppendLine().AppendLine("# ======== " + g + " ========"); }
                b.AppendLine("# " + t.Title + (t.Bool ? "（发生的百分比）" : "：" + string.Join(" / ", t.Opts)));
                if (t.Bool) b.AppendLine(t.Key + " = " + F(t.W[0]));
                else { string[] s = new string[t.W.Length]; for (int i = 0; i < s.Length; i++) s[i] = F(t.W[i]); b.AppendLine(t.Key + " = " + string.Join(", ", s)); }
            }
            b.AppendLine().AppendLine("# ======== 连续分布 ========");
            foreach (Cont c in Conts)
            {
                if (c.Kind == "泊松" || c.Key == "kid.arrive" || c.Key == "wind.noise") continue; // 由滑块 / 标准正态决定
                b.AppendLine("# " + c.Title + (c.Kind == "指数" ? "（指数分布：平均值）" : "（正态分布：平均值, 标准差）"));
                b.AppendLine(c.Key + " = " + F(c.A) + (c.Kind == "指数" ? "" : ", " + F(c.B)));
            }
            return b.ToString();
        }
        /// 新版本增加的概率项，补在已有配置的末尾；没有缺的就返回空串
        public static string MissingText(string old)
        {
            StringBuilder b = new StringBuilder(); Predicate<string> has = delegate(string k) { return System.Text.RegularExpressions.Regex.IsMatch(old, @"(?m)^\s*" + System.Text.RegularExpressions.Regex.Escape(k) + @"\s*="); };
            foreach (Table t in Tables) if (!has(t.Key)) { string[] s = new string[t.Bool ? 1 : t.W.Length]; for (int i = 0; i < s.Length; i++) s[i] = F(t.Def[i]); b.AppendLine("# " + t.Title + (t.Bool ? "（发生的百分比）" : "：" + string.Join(" / ", t.Opts))).AppendLine(t.Key + " = " + string.Join(", ", s)); }
            foreach (Cont c in Conts) if (c.Kind != "泊松" && c.Key != "kid.arrive" && c.Key != "wind.noise" && !has(c.Key)) b.AppendLine("# " + c.Title + (c.Kind == "指数" ? "（指数分布：平均值）" : "（正态分布：平均值, 标准差）")).AppendLine(c.Key + " = " + F(c.DefA) + (c.Kind == "指数" ? "" : ", " + F(c.DefB)));
            return b.ToString();
        }
        /// 旧版的默认值。从旧配置升级时，用户没改过的项目跟着换成新默认值，改过的保留
        static readonly Dictionary<string, string> Before = new Dictionary<string, string> { { "kid.do", "4" }, { "block", "81,10,4.5,2.2,1.5,0.8" }, { "block.deep", "22,62,7.5,4,2.5,2" }, { "wild.deep", "46,26,18,10" }, { "wild.under", "34,12,9,11,10,7,2,7,5,1,2,0,0" }, { "bld.base", "30,40,30" }, { "deep", "30,24,13,13,14,6" }, { "under", "28,8,6,7,6,6,4,7,6,4,6,7,5" } };
        /// 返回无法识别的行，供界面提示
        static readonly System.Text.RegularExpressions.Regex Retired = new System.Text.RegularExpressions.Regex(@"^(weather\.[0-4]|giant\.cross|animal\.kind|wild\.animal|district|go\..*|person\.next|person\.stay|street\.next|struct|deep|air|street\.item|ev\.santa|santa\.drop|(place|bld|big)\.[0-6])$"); // 旧版本的项目，已被新的转移矩阵取代
        /// 去掉已经不用的旧项目和它上面那行说明
        public static string Prune(string t)
        {
            List<string> o = new List<string>(); bool cut = false; foreach (string l in t.Split('\n')) { int e = l.IndexOf('='); string s = l.TrimStart(); if (e > 0 && s != "" && s[0] != '#' && Retired.IsMatch(l.Substring(0, e).Trim())) { cut = true; if (o.Count > 0 && o[o.Count - 1].StartsWith("# ") && o[o.Count - 1].IndexOf("====") < 0) o.RemoveAt(o.Count - 1); } else o.Add(l); }
            return cut ? string.Join("\n", o.ToArray()) : t;
        }
        public static List<string> LoadIni(string path, bool legacy = false)
        {
            List<string> bad = new List<string>(); HashSet<string> set = new HashSet<string>(); if (!File.Exists(path)) { Defaults(set); return bad; }
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim(); if (line == "" || line[0] == '#') continue;
                int eq = line.IndexOf('='); if (eq < 0) { bad.Add(line); continue; }
                string key = line.Substring(0, eq).Trim(); if (key.StartsWith("set.") || Retired.IsMatch(key)) continue; string was; if (legacy && Before.TryGetValue(key, out was) && was == line.Substring(eq + 1).Replace(" ", "")) continue; string[] parts = line.Substring(eq + 1).Split(',');
                double[] v = new double[parts.Length]; bool ok = true; double sum = 0;
                for (int i = 0; i < v.Length; i++)
                {
                    ok &= double.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) && !double.IsNaN(v[i]) && !double.IsInfinity(v[i]);
                    sum += v[i];
                }
                Table t; Cont c;
                if (ok && T.TryGetValue(key, out t))
                {
                    if (t.Bool) { ok = v.Length == 1 && v[0] >= 0 && v[0] <= 100; if (ok) v = new double[] { v[0], 100 - v[0] }; }
                    else { ok = v.Length == t.W.Length && sum > 0 && sum < 1e12; foreach (double d in v) ok &= d >= 0; }
                    if (ok)
                    {
                        bool diff = false; for (int i = 0; i < v.Length; i++) diff |= v[i] != t.W[i];
                        if (diff) { t.W = v; t.Reset(); }
                    }
                }
                else if (ok && C.TryGetValue(key, out c))
                {
                    ok = c.Kind == "指数" ? v.Length == 1 && v[0] > 0 : v.Length == 2 && v[1] >= 0;
                    if (ok) { c.A = v[0]; if (v.Length > 1) c.B = v[1]; }
                }
                else ok = false;
                if (!ok) bad.Add(line); else set.Add(key);
            }
            Defaults(set); return bad;
        }
        /// 文件里没写（或写错）的项目回到默认值
        static void Defaults(HashSet<string> set)
        {
            foreach (Table t in Tables) if (!set.Contains(t.Key)) { bool diff = false; for (int i = 0; i < t.W.Length; i++) diff |= t.W[i] != t.Def[i]; if (diff) { t.W = (double[])t.Def.Clone(); t.Reset(); } }
            foreach (Cont c in Conts) if (!set.Contains(c.Key)) { c.A = c.DefA; c.B = c.DefB; }
        }

        public static string Report()
        {
            StringBuilder b = new StringBuilder(); int tests = 0, low = 0;
            b.AppendLine("像素圣诞 · 概率检验报告").AppendLine("p 值 = 若程序完全按设定概率掷骰，出现当前偏差（或更大）的可能性。p < 0.01 才值得怀疑。").AppendLine();
            foreach (Table t in Tables)
            {
                int df; double x = t.Chi2(out df), p = t.PValue(); if (!double.IsNaN(p)) { tests++; if (p < 0.01) low++; }
                b.AppendFormat("[{0}] {1}  n={2}  χ²={3:0.00} df={4} p={5}\r\n", t.Group, t.Title, t.N, x, Math.Max(0, df), double.IsNaN(p) ? "样本不足" : p.ToString("0.000"));
                for (int i = 0; i < t.W.Length; i++) b.AppendFormat("    {0}: 理论 {1:0.00}%  实测 {2:0.00}%\r\n", t.Opts[i], t.P(i) * 100, t.N == 0 ? 0 : 100.0 * t.Obs[i] / t.N);
            }
            foreach (Cont c in Conts)
            {
                double p = c.PValue(); if (!double.IsNaN(p)) { tests++; if (p < 0.01) low++; }
                b.AppendFormat("[{0}] {1}  {2}  n={3}  标准化均值 理论 {4} 实测 {5:0.000}  标准差 理论 1 实测 {6:0.000}  p={7}\r\n", c.Group, c.Title, c.Kind, c.N, c.Mu0, c.Mean, c.Sd, double.IsNaN(p) ? "样本不足" : p.ToString("0.000"));
            }
            b.AppendLine().AppendFormat("共检验 {0} 项，p<0.01 的有 {1} 项（纯随机下预期约 {2:0.0} 项）。\r\n", tests, low, tests * 0.01);
            return b.ToString();
        }
    }
}
