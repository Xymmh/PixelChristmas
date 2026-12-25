// 地区规划：大区（住宅区、工业区……）→ 具体地区（别墅区、物流港区……）→ 建筑。
// 每个地区有自己的核心建筑、常见建筑、稀有建筑和街道设施；只有居民楼会成排出现，功能相同的店铺和设施不挨在一起；相邻地区之间有过渡带。
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    /// 一个具体地区。Names[0] 花木、Names[1] 街道设施，之后是建筑或大型设施
    public class Area
    {
        public int Id, District; public string Name; public double Share, Gap, Floors; public string[] Core, Names, Street; public double[] CoreW, W, StreetW, Run; public readonly HashSet<string> Marks = new HashSet<string>();
        /// 成排的平均栋数，1 表示不成排
        public double RunOf(string n) { int i = Array.IndexOf(Names, n); return i < 0 ? 1 : Run[i]; }
    }

    public static class Zone
    {
        // 名称;大区;占比;间距倍数;核心;花木和设施权重 建筑*主力程度:权重（居民楼按它成排，其他建筑大于 1.8 时一段路可以有两座，但要隔开）;街道设施
        const string Text = @"农庄;0;28;1.5;谷仓:3 农舍:1;花木:34 设施:12 农舍*2:22 谷仓:7 温室*2.6:12 风车磨坊:5 水塔:3 铁匠铺:2 风力发电机*2.4:3;稻草人:8 水井:5 电线杆:5 路牌:2
村镇集市;0;26;0.8;教堂:3 邮局:1;花木:18 设施:16 农舍*2:20 面包店:7 铁匠铺:5 五金店:6 手工作坊:6 皮具店:4 茶馆:4 邮局:4 加油站:3 小学:2 电台小屋:2 风车磨坊:3;水井:7 路牌:3 电线杆:4 长椅:5 邮筒:4 圣诞花环门:2 热饮摊:3
林场;0;16;1.3;木材厂:1;花木:46 设施:12 农舍*2:14 木材厂:3 家具厂:6 水塔:4 铁匠铺:4 滑雪小屋:2 女巫小屋:1;瞭望台:6 路牌:5 储物雪堆:6 水井:2
渔村;0;14;0.9;渔港:4 灯塔:1;花木:18 设施:22 农舍*3:26 灯塔:5 造船厂:4 寿司店:4 客运码头:3 渔港:5 茶馆:2;船坞小船:10 路牌:2 长椅:4 电线杆:3 水井:2
山野小筑;0;16;1.6;露营地:3 天文台:1;花木:48 设施:10 农舍:12 露营地:4 拱桥与河:5 滑雪小屋:4 电台小屋:3 寺庙:3 天文台:2 女巫小屋:1.5;路牌:6 长椅:4 凉亭:4 瞭望台:3
别墅区;1;20;1.25;别墅:1;花木:26 设施:10 别墅*3:34 独栋小楼*2:14 幼儿园:3 咖啡馆:3 健身中心:3 花店:3;凉亭:4 长椅:4 喷泉:3 秋千架:3 充电桩:3 邮筒:3
老街坊;1;24;0.5;联排住宅:1;花木:10 设施:16 联排住宅*3.4:36 独栋小楼*2:9 棋牌社:6 理发店:6 洗衣店:6 面包店:5 便利店:6 彩票站:4 五金店:4 教堂:1;邮筒:4 电话亭:3 自行车:7 长椅:4 垃圾桶:3 电线杆:4 公交站:3
高层小区;1;22;0.8;高层住宅:1;花木:20 设施:14 高层住宅*3:32 公寓楼*2:12 超市:5 幼儿园:4 便利店:5 药店:4 健身中心:3 停车楼:2 美容院:2;滑梯:5 秋千架:4 充电桩:5 长椅:5 投递柜:5 篮球架:3 凉亭:3
公寓社区;1;22;0.7;公寓楼:1;花木:16 设施:15 公寓楼*2.6:28 联排住宅*2:10 超市:4 小学:3 宠物店:5 花店:4 理发店:5 药店:3 牙科诊所:3 垃圾回收站:1.5;滑梯:4 自行车:6 长椅:5 投递柜:5 公交站:4 垃圾桶:3
新建楼盘;1;12;0.8;售楼处:1;花木:10 设施:16 建筑工地*2.4:22 高层住宅*2:18 公寓楼:8 挖掘机工地:7 便利店:5 修车厂:2 加油站:3;路障:9 变电箱:5 充电桩:3 路牌:2
美食街;2;24;0.45;火锅店:2 餐厅:2;花木:6 设施:16 餐厅*1.6:14 火锅店*1.5:10 寿司店:10 奶茶店:10 咖啡馆:9 面包店:7 酒吧:5 茶馆:4 便利店:4;热饮摊:9 长椅:4 路牌:2 垃圾桶:4 自行车:3 圣诞花环门:3
购物商圈;2;24;0.5;百货商场:1;花木:7 设施:14 服装店*2:14 珠宝店:7 奶茶店:7 咖啡馆:6 美容院:7 玩具店:6 眼镜店:5 手机维修店:4 书店:5 电影院:6 皮具店:4 照相馆:3;长椅:5 喷泉:4 圣诞花环门:5 报刊亭:3 雕像:2 公交站:3
夜生活街;2;14;0.45;歌厅:1 电影院:1;花木:4 设施:14 酒吧*2:17 游戏厅:10 歌厅:8 电影院:6 火锅店:7 奶茶店:6 棋牌社:5 酒店:4 便利店:5;热饮摊:5 自行车:4 报刊亭:3 垃圾桶:4 红绿灯:3
便民老街;2;24;0.45;超市:1;花木:7 设施:16 理发店:8 药店:7 五金店:7 洗衣店:6 文具店:7 花店:6 宠物店:5 面包店:6 手机维修店:5 眼镜店:5 照相馆:4 租赁行:4 通信营业厅:4 邮局:3 牙科诊所:3 彩票站:4;邮筒:4 电话亭:4 自行车:6 报刊亭:4 公交站:4 投递柜:4
批发市场;2;14;0.7;批发市场:1;花木:5 设施:18 批发市场:9 仓库*2:14 五金店:8 汽车展厅:7 租赁行:6 修车厂:5 餐厅:5 便利店:4 银行:3;集装箱:7 路障:4 变电箱:3 公交站:3 红绿灯:3
大学城;3;20;0.9;大学:1;花木:24 设施:14 学生宿舍*2.8:24 图书馆:6 科研所:6 体育馆:5 书店:6 咖啡馆:6 奶茶店:4 文具店:4 足球场:4 便利店:3 天文台:1.5;自行车:9 篮球架:4 长椅:5 雕像:3 公交站:3 喷泉:2
医疗区;3;16;0.8;医院:1;花木:18 设施:14 药店*1.6:15 牙科诊所:11 养老院:9 花店:7 便利店:5 停车楼:5 眼镜店:4 福利院:4 科研所:3 制药厂:1.5;长椅:7 充电桩:3 公交站:5 旗杆:2 红绿灯:3
行政中心;3;18;0.9;市政厅:1;花木:20 设施:16 法院:10 警察局:10 消防站:9 邮局:6 银行:6 律师事务所:7 行业会馆:6 人才市场:6 大使馆:4 监狱:0.6;旗杆:9 喷泉:4 雕像:4 长椅:4 消防栓:3 红绿灯:3
文化广场;3;16;1;博物馆:1 美术馆:1 剧院:1;花木:22 设施:18 图书馆:10 剧院:8 美术馆:8 博物馆:7 咖啡馆:6 书店:6 出版社:4 教堂:3 水族馆:3 寺庙:2 摩天轮:1.5;雕像:8 喷泉:7 长椅:5 凉亭:4 报刊亭:2 旗杆:3
学区;3;16;0.8;小学:1;花木:20 设施:18 幼儿园:12 文具店:9 公寓楼*2:12 体育馆:6 图书馆:5 面包店:5 玩具店:4 书店:4 足球场:6 福利院:2;滑梯:6 篮球架:6 秋千架:5 旗杆:3 公交站:4 红绿灯:4 自行车:4
交通枢纽;3;14;0.7;火车站:1;花木:8 设施:20 长途汽车站:13 酒店*1.6:12 停车楼:9 便利店:7 青年旅舍:6 旅行社:7 餐厅:7 租赁行:5 警察局:2;公交站:10 红绿灯:6 报刊亭:5 路牌:3 电话亭:3 充电桩:3
重工业区;4;18;0.8;钢铁厂:1 石化厂:1 发电站:1;花木:7 设施:14 钢铁厂:10 石化厂*1.5:12 发电站:9 冷却塔*1.6:11 机械厂:12 轮胎厂:8 玻璃陶瓷厂:6 水塔:5 信号塔:2 污水处理厂:4;变电箱:7 集装箱:4 路障:3 电线杆:5
物流港区;4;18;0.6;码头货轮:1;花木:5 设施:22 仓库*3.2:34 造船厂:7 码头货轮:5 修车厂:6 加油站:4 停车楼:4 保安公司:3 客运码头:2 渔港:3;集装箱:16 路障:4 变电箱:3 船坞小船:3
科技园;4;18;0.9;数据中心:1 电子厂:1;花木:22 设施:14 电子厂*1.6:14 科研所*1.5:13 制药厂:9 写字楼*1.6:10 数据中心:7 设计院:6 咖啡馆:5 信号塔:3;太阳能板:7 充电桩:7 长椅:4 旗杆:3 自行车:4
轻工业园;4;18;0.7;玩具工厂:1 纺织制衣厂:1;花木:9 设施:14 食品厂:12 纺织制衣厂*1.4:10 造纸印刷厂:10 家具厂:9 玩具工厂:8 汽车厂:7 酿造厂:6 仓库*2:12 垃圾回收站:3;集装箱:6 变电箱:5 路障:3 公交站:3
矿山;4;10;1.1;矿井:1;花木:16 设施:14 矿井:9 抽油机*2.8:15 挖掘机工地*1.8:12 机械厂:6 木材厂:5 仓库:7 发电站:4 水塔:4 加油站:2;路障:5 电线杆:6 变电箱:4 储物雪堆:3
市政设施区;4;8;0.9;自来水厂:1;花木:16 设施:14 污水处理厂:12 自来水厂:7 垃圾回收站:11 发电站:7 消防站:7 水塔:7 军营:5 仓库:7 信号塔:5 监狱:2;变电箱:7 太阳能板:5 路障:3 电线杆:5 消防栓:3
航空港;4;10;0.9;机场航站楼:1;花木:7 设施:14 机库*2.8:26 仓库*2:9 停车楼:9 酒店:7 加油站:4 信号塔:6 旅行社:3 军营:2;路牌:4 公交站:5 红绿灯:4 充电桩:4 旗杆:2
金融区;5;22;0.55;证券交易所:1;花木:8 设施:12 写字楼*3:36 银行*1.6:12 保险公司:11 律师事务所:8 咖啡馆:6 酒店:4 珠宝店:3;雕像:5 旗杆:4 喷泉:3 红绿灯:4 充电桩:3 长椅:3
商业中心;5;22;0.5;百货商场:1;花木:6 设施:14 百货商场:7 写字楼*1.6:12 酒店:9 电影院:7 服装店:7 珠宝店:6 高层住宅*1.6:8 美容院:4 通信营业厅:5 汽车展厅:4 停车楼:4 摩天轮:1;公交站:5 红绿灯:6 圣诞花环门:5 喷泉:3 报刊亭:3
创意媒体区;5;16;0.65;电视台:1;花木:12 设施:14 广告公司*1.5:14 设计院*1.5:13 出版社:9 写字楼:9 咖啡馆*1.5:9 照相馆:6 美术馆:5 酒吧:5 信号塔:2 电台小屋:1;自行车:6 雕像:5 充电桩:3 长椅:4 热饮摊:4
中央车站;5;14;0.55;火车站:1;花木:5 设施:18 酒店*2:16 写字楼:10 停车楼:8 便利店:7 餐厅:7 公寓楼:6 青年旅舍:4 旅行社:6 保安公司:2;公交站:9 红绿灯:7 报刊亭:5 电话亭:3 路牌:3
使馆老城;5;14;0.8;大使馆:2 剧院:1;花木:18 设施:14 大使馆*2.2:20 行业会馆:9 酒店:7 餐厅:7 律师事务所:7 银行:6 保安公司:4 咖啡馆:5 人才市场:3;旗杆:10 雕像:4 喷泉:3 长椅:4 凉亭:2
城市更新区;5;12;0.6;建筑工地:1;花木:5 设施:18 建筑工地*2.2:20 写字楼:11 高层住宅*1.6:11 公寓楼:7 挖掘机工地:8 售楼处:6 停车楼:4 便利店:4;路障:12 变电箱:5 红绿灯:4 公交站:3
滑雪度假村;6;18;1.1;滑雪小屋:1;花木:28 设施:12 滑雪小屋*2.4:20 酒店:6 租赁行:8 温泉馆:5 青年旅舍:6 咖啡馆:5 酒吧:3 城堡酒店:2;储物雪堆:7 热饮摊:5 路牌:4 长椅:3
温泉小镇;6;16;0.9;温泉馆:1;花木:26 设施:14 温泉馆*2.2:20 茶馆:11 寿司店:7 手工作坊:7 青年旅舍:5 寺庙:4 皮具店:3;凉亭:6 长椅:5 水井:4 喷泉:2
游乐园;6;18;0.7;过山车:1 摩天轮:1;花木:14 设施:18 旋转木马:13 摩天轮:9 过山车:9 动物园:6 水族馆:5 玩具店:7 奶茶店:7 照相馆:5 餐厅:5;热饮摊:9 圣诞花环门:6 长椅:5 喷泉:4 报刊亭:2
古城;6;18;0.8;城堡:1;花木:20 设施:16 手工作坊*1.6:12 茶馆:7 教堂:6 博物馆:5 铁匠铺:6 皮具店:5 寺庙:4 剧院:3 玻璃陶瓷厂:2 城堡酒店:3 拱桥与河:4 女巫小屋:1;水井:7 雕像:5 旗杆:4 墓碑:2 凉亭:3
海滨小镇;6;16;0.9;灯塔:1 水族馆:1;花木:12 设施:22 客运码头:9 水族馆:5 寿司店:8 餐厅:8 酒店:7 旅行社:5 渔港:5 咖啡馆:6 码头货轮:3 灯塔:4;船坞小船:10 长椅:6 凉亭:3 热饮摊:4 瞭望台:2
圣诞村;6;14;0.8;精灵工坊:1;花木:26 设施:20 精灵工坊*2:14 玩具店:8 手工作坊:7 面包店:6 旋转木马:6 农舍*2:8 咖啡馆:4 教堂:3 玩具工厂:2 照相馆:3;圣诞花环门:10 热饮摊:8 储物雪堆:4 长椅:4 路牌:2";
        /// 现实里常挨在一起的地区，互相出现在隔壁的机会乘以 4
        const string Near = "渔村-大江 渔村-大海 渔村-大湖 渔村-海滨小镇 海滨小镇-大海 海滨小镇-大湖 物流港区-大江 物流港区-大海 林场-针叶林 林场-白桦林 林场-雪原 矿山-高山 矿山-大峡谷 矿山-雪山 矿山-重工业区 矿山-沙漠 农庄-雪原 农庄-白桦林 农庄-村镇集市 农庄-大江 山野小筑-针叶林 山野小筑-大湖 山野小筑-冰湖 滑雪度假村-雪山 滑雪度假村-冰川 滑雪度假村-高山 温泉小镇-温泉谷 温泉小镇-雪山 古城-高山 古城-大峡谷 古城-村镇集市 圣诞村-针叶林 圣诞村-雪原 圣诞村-冰湖 游乐园-购物商圈 游乐园-公寓社区 金融区-购物商圈 金融区-商业中心 金融区-交通枢纽 大学城-公寓社区 大学城-科技园 大学城-美食街 学区-老街坊 学区-公寓社区 学区-高层小区 医疗区-公寓社区 便民老街-老街坊 便民老街-公寓社区 夜生活街-美食街 夜生活街-商业中心 批发市场-物流港区 批发市场-轻工业园 交通枢纽-批发市场 交通枢纽-商业中心 别墅区-大湖 别墅区-农庄 别墅区-山野小筑 高层小区-购物商圈 高层小区-商业中心 新建楼盘-城市更新区 新建楼盘-轻工业园 航空港-科技园 航空港-物流港区 行政中心-使馆老城 文化广场-使馆老城 文化广场-商业中心 创意媒体区-科技园 创意媒体区-购物商圈 市政设施区-重工业区 市政设施区-老街坊 重工业区-大江 金融区-大海 中央车站-批发市场";
        /// 现实里会互相避开的地区，机会乘以 0.12
        const string Far = "重工业区-别墅区 重工业区-温泉小镇 重工业区-滑雪度假村 重工业区-海滨小镇 重工业区-学区 重工业区-医疗区 矿山-别墅区 矿山-海滨小镇 矿山-金融区 市政设施区-游乐园 市政设施区-使馆老城 物流港区-高山 物流港区-雪山 物流港区-沙漠 航空港-老街坊 渔村-沙漠 渔村-高山 渔村-雪山 海滨小镇-沙漠 海滨小镇-高山 海滨小镇-雪山 滑雪度假村-沙漠 滑雪度假村-大海 温泉小镇-沙漠 林场-沙漠 夜生活街-学区 夜生活街-医疗区 矿山-商业中心 矿山-购物商圈 矿山-便民老街 矿山-美食街 重工业区-商业中心 重工业区-美食街 重工业区-购物商圈 重工业区-金融区 轻工业园-金融区 市政设施区-金融区 市政设施区-美食街";
        public static readonly List<Area> All = Parse(); public static readonly List<Area>[] In = Group();

        static void Split(string s, out string[] n, out double[] w, out double[] run)
        {
            List<string> a = new List<string>(); List<double> b = new List<double>(), c = new List<double>(); foreach (string t in s.Split(' ')) { string[] q = t.Split(':'); double v = double.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); if (v <= 0) continue; int i = q[0].IndexOf('*'); a.Add(i < 0 ? q[0] : q[0].Substring(0, i)); c.Add(i < 0 ? 1 : double.Parse(q[0].Substring(i + 1), System.Globalization.CultureInfo.InvariantCulture)); b.Add(v); }
            n = a.ToArray(); w = b.ToArray(); run = c.ToArray();
        }
        static List<Area> Parse()
        {
            List<Area> l = new List<Area>(); double[] none; foreach (string raw in Text.Split('\n'))
            {
                string[] f = raw.Trim().Split(';'); Area a = new Area(); a.Id = l.Count; a.Name = f[0]; a.District = int.Parse(f[1]); a.Share = double.Parse(f[2]); a.Gap = double.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture); Split(f[4], out a.Core, out a.CoreW, out none); Split(f[5], out a.Names, out a.W, out a.Run); Split(f[6], out a.Street, out a.StreetW, out none); foreach (string c in a.Core) a.Marks.Add(c);
                double s = 0, z = 0; for (int i = 2; i < a.Names.Length; i++) { BldDef d = Def(a.Names[i]); if (d == null && BigOf(a.Names[i]) < 0) throw new Exception("没有这种建筑: " + a.Names[i]); if (d == null) continue; s += a.W[i] * (d.F0 + d.F1) / 2.0; z += a.W[i]; } a.Floors = s / z; foreach (string c in a.Core) if (Def(c) == null && BigOf(c) < 0) throw new Exception("没有这种建筑: " + c); foreach (string c in a.Street) if (!CityData.Street.Contains(c)) throw new Exception("没有这种设施: " + c); l.Add(a);
            }
            return l;
        }
        static List<Area>[] Group() { List<Area>[] g = new List<Area>[7]; for (int i = 0; i < 7; i++) g[i] = new List<Area>(); foreach (Area a in All) g[a.District].Add(a); return g; }
        static Dictionary<string, BldDef> defs; public static BldDef Def(string n) { if (defs == null) { defs = new Dictionary<string, BldDef>(); foreach (BldDef d in CityData.Blds) defs[d.Name] = d; } BldDef r; return defs.TryGetValue(n, out r) ? r : null; }
        /// 居民楼可以一栋挨一栋
        public static readonly HashSet<string> Homes = new HashSet<string>("农舍 别墅 独栋小楼 联排住宅 高层住宅 公寓楼 学生宿舍".Split(' '));
        /// 名字不同但功能差不多的，也不挨在一起
        static readonly string[] Alike = { "理发店 美容院", "餐厅 火锅店 寿司店", "咖啡馆 奶茶店 茶馆", "便利店 超市", "酒店 青年旅舍 城堡酒店", "建筑工地 挖掘机工地", "加油站 修车厂 汽车展厅", "警察局 保安公司", "书店 图书馆 文具店", "博物馆 美术馆", "剧院 电影院", "酒吧 歌厅", "游戏厅 棋牌社", "药店 医院 牙科诊所", "银行 证券交易所", "服装店 皮具店", "手机维修店 通信营业厅", "火车站 长途汽车站", "幼儿园 小学", "教堂 寺庙", "码头货轮 渔港 客运码头", "城堡 城堡酒店", "健身中心 体育馆", "电台小屋 信号塔 电视台", "水塔 自来水厂", "仓库 批发市场", "手工作坊 精灵工坊" };
        static Dictionary<string, string> kinds;
        public static string Kind(string n) { if (kinds == null) { kinds = new Dictionary<string, string>(); foreach (string a in Alike) foreach (string b in a.Split(' ')) if (!kinds.ContainsKey(b)) kinds[b] = a; } string r; return kinds.TryGetValue(n, out r) ? r : n; }
        /// 一段路的第一栋建筑只由种子决定，这样上一段路收尾时就知道该避开什么
        public static string Opening(uint seed, Area a)
        {
            double[] w = (double[])D.Get("in." + a.Id).W.Clone(); double z = 0; w[0] = w[1] = 0; for (int i = 2; i < w.Length; i++) { foreach (string m in a.Marks) if (Kind(m) == Kind(a.Names[i]) && !Homes.Contains(m)) w[i] = 0; z += w[i]; }
            return z <= 0 ? "" : a.Names[Draw(w, new Rng(seed ^ 0x0FE10FE1UL).U())];
        }
        public static int BigOf(string n) { return Array.IndexOf(CityMore.Big, n); }

        // ---------- 相邻地区怎么选 ----------
        // 两层马尔可夫链：先由场景转移矩阵定大区，再由上一个地方 c 定具体地区 a：P(a|c) = u_a·W_a·A(c,a) / Z_c。
        // A 是亲疏程度，u 用迭代比例拟合解出，使长期占比仍然等于 W
        public static int Units { get { return All.Count + Flow.N - Flow.City; } } public static int Unit(int scene, int area) { return scene < Flow.City ? area : All.Count + scene - Flow.City; }
        static string UnitName(int u) { return u < All.Count ? All[u].Name : Flow.Names[u - All.Count + Flow.City]; }
        static double[][][] row; static double[,] kin;
        static double[,] Kin()
        {
            if (kin != null) return kin; int n = Units; Dictionary<string, int> id = new Dictionary<string, int>(); for (int i = 0; i < n; i++) id[UnitName(i)] = i; double[,] k = new double[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) k[i, j] = i == j ? 0.6 : 1;
            foreach (string s in Near.Split(' ')) { string[] q = s.Split('-'); int a = id[q[0]], b = id[q[1]]; k[a, b] = k[b, a] = 4; } foreach (string s in Far.Split(' ')) { string[] q = s.Split('-'); int a = id[q[0]], b = id[q[1]]; k[a, b] = k[b, a] = 0.12; } return kin = k;
        }
        public static double[] Weights(int d) { return D.Get("area." + d).W; }
        /// 场景转移表或地区占比改动后重新求解。pi 是场景链的平稳分布
        public static void Solve(double[] pi)
        {
            int n = Units; double[,] k = Kin(); double[] f = new double[n]; double[][][] r = new double[7][][];
            for (int d = 0; d < 7; d++)
            {
                double[] w = Weights(d); int m = w.Length; double sum = 0; foreach (double v in w) sum += v; double tot = 0; for (int c = 0; c < n; c++) f[c] = 0;
                for (int s = 0; s < 2 * Flow.N; s++) if (pi[s] > 0) { double p = D.Get(Flow.Key(s / 2, s % 2)).P(d) * pi[s]; if (p <= 0) continue; tot += p; if (s / 2 >= Flow.City) f[Unit(s / 2, 0)] += p; else { double[] q = Weights(s / 2); double z = 0; foreach (double v in q) z += v; for (int i = 0; i < q.Length; i++) f[In[s / 2][i].Id] += p * q[i] / z; } }
                double[] u = new double[m]; for (int i = 0; i < m; i++) u[i] = 1; r[d] = new double[n][];
                for (int it = 0; it < 60; it++)
                {
                    double[] got = new double[m]; for (int c = 0; c < n; c++) { double z = 0; double[] x = new double[m]; for (int i = 0; i < m; i++) z += x[i] = u[i] * w[i] * k[c, In[d][i].Id]; for (int i = 0; i < m; i++) { x[i] /= z; got[i] += f[c] * x[i]; } r[d][c] = x; }
                    if (tot <= 0) break; for (int i = 0; i < m; i++) if (got[i] > 0) u[i] *= w[i] / sum * tot / got[i];
                }
            }
            row = r;
        }
        static int Draw(double[] w, double u) { double s = 0; foreach (double v in w) s += v; u *= s; int i = 0; while (i < w.Length - 1 && u >= w[i]) { u -= w[i]; i++; } while (w[i] <= 0) i--; return i; }
        /// 种子自带的具体地区（大区内的序号）
        public static int Decode(uint seed, int d) { return Draw(Weights(d), new Rng(seed ^ 0x51A7E5A7E5UL).U()); }
        public static int NextIn(int d, int unit, Rng r) { return Draw(row[d][unit], r.U()); }
        public static Area Of(uint seed, int d) { return d >= Flow.City ? null : In[d][Decode(seed, d)]; }

        // ---------- 过渡带 ----------
        public static readonly string[] Belts = { "城郊", "绿化带", "防护林", "水岸", "崖边", "山脚", "冰缘", "湿地边", "沙地边" };
        public static readonly string[] BeltText = {
            "农舍:13 加油站:7 温室:6 谷仓:5 修车厂:3 水塔:3 电线杆:11 路牌:7 灌木:11 小松树:15 大松树:8 枯树:5 白桦:6",
            "路灯:14 长椅:12 灌木:15 小松树:19 大松树:9 喷泉:4 凉亭:5 雕像:3 公交站:7 自行车:5 红绿灯:4 报刊亭:3",
            "小松树:24 大松树:21 灌木:13 变电箱:9 电线杆:11 太阳能板:6 路障:5 仓库:7 加油站:4",
            "芦苇:23 船坞小船:15 长椅:8 路灯:8 枯树:7 灌木:11 岩石:11 凉亭:5 路牌:5 渔港:4 灯塔:3",
            "岩石:36 枯树:13 灌木:13 路标:12 小松树:14 瞭望台:7 树桩:5",
            "岩石:28 大松树:20 小松树:19 路标:9 倒木:8 露营帐篷:5 木屋:5 树桩:6",
            "岩石:32 储物雪堆:13 路标:12 露营帐篷:10 小松树:13 灌木:12 冰瀑:8",
            "芦苇:36 枯树:19 白桦:10 倒木:11 树桩:9 冰面:7 路标:8",
            "灌木:28 岩石:26 枯树:20 路标:13 水井:6 树桩:7" };
        /// 两个场景之间铺哪种过渡带；-1 表示只靠两边的景物互相渗透
        public static int Belt(int a, int b)
        {
            int g = a >= Flow.Giant ? a : b >= Flow.Giant ? b : -1; if (g >= 0) return new int[] { 3, 3, 3, 4, 5, 6, 7, 8 }[g - Flow.Giant];
            bool ca = a < Flow.City, cb = b < Flow.City; if (!ca && !cb) return -1; bool ra = a == 0 || a >= 6, rb = b == 0 || b >= 6; // 乡村、景区、自然场景都算城外
            if (ra != rb) return 0; if (ra) return -1; return a == 4 || b == 4 ? a == b ? -1 : 2 : 1;
        }
        /// 天际线：这个场景的建筑平均几层
        public static double Floors(int scene, Area a) { return a != null ? a.Floors : 1; }
        public static double Gap(int scene, Area a) { return a != null ? a.Gap : scene < Flow.Giant ? Nature.Gap[scene - Flow.City] * 1.6 : 1.4; }
        /// 地面：0 雪和土，1 铺石板的街道，2 沙，3 裸岩
        public static int Ground(int scene) { return scene >= 1 && scene <= 5 ? 1 : scene == 14 || scene == 20 ? 2 : scene == 16 || scene == 17 ? 3 : 0; }

        /// 规律性报告：长期占比是否等于目标、常见邻居
        public static string Report(int steps, uint seed)
        {
            System.Text.StringBuilder s = new System.Text.StringBuilder(); int st = Flow.Decode(seed); Rng r = new Rng(seed + 9); int n = Units; int unit = Unit(st / 2, st / 2 < Flow.City ? Of(seed, st / 2).Id : 0); double[] c = new double[n], tot = new double[7]; Dictionary<int, double[]> near = new Dictionary<int, double[]>(); for (int i = 0; i < n; i++) near[i] = new double[n];
            for (int i = 0; i < steps; i++) { int b = Draw(D.Get(Flow.Key(st / 2, st % 2)).W, r.U()), a = b < Flow.City ? In[b][NextIn(b, unit, r)].Id : 0, u = Unit(b, a); near[unit][u]++; near[u][unit]++; c[u]++; if (b < 7) tot[b]++; unit = u; st = b * 2 + Flow.Turn(b, st % 2); }
            s.AppendFormat("具体地区：走 {0} 屏\r\n", steps); double worst = 0; foreach (Area a in All) { double sum = 0; foreach (double v in Weights(a.District)) sum += v; double want = Weights(a.District)[In[a.District].IndexOf(a)] / sum, got = c[a.Id] / tot[a.District]; worst = Math.Max(worst, Math.Abs(want - got)); List<int> o = new List<int>(); for (int i = 0; i < n; i++) o.Add(i); double[] q = near[a.Id]; o.Sort(delegate(int x, int y) { return q[y].CompareTo(q[x]); }); s.AppendFormat("    {0}·{1}: 目标 {2:0.0}%  实测 {3:0.0}%  常见邻居 {4} {5} {6}\r\n", CityData.Districts[a.District], a.Name, want * 100, got * 100, UnitName(o[0]), UnitName(o[1]), UnitName(o[2])); }
            s.AppendFormat("    最大偏差 {0:0.00} 个百分点\r\n", worst * 100); return s.ToString();
        }
    }

    public partial class Scene
    {
        static readonly Dictionary<string, int> Plants = new Dictionary<string, int> { { "小松树", 0 }, { "大松树", 1 }, { "枯树", 2 }, { "木屋", 3 }, { "冰屋", 4 }, { "路灯", 5 }, { "篝火", 6 }, { "糖果手杖", 7 }, { "冰湖", 8 }, { "冰面", 8 }, { "灌木", 9 }, { "白桦", 401 }, { "岩石", 402 }, { "倒木", 403 }, { "树桩", 404 }, { "露营帐篷", 405 }, { "芦苇", 408 }, { "冰瀑", 409 }, { "路标", 411 } };
        /// 一段路的施工状态：哪些建筑已经有了、正在排哪一排
        class Plan { public Rng G; public Chunk Ch; public int Width, Houses, Igloos, Fires, RunLeft, RunF; public string Run, Mat; public uint Seed; public Area Area; public bool Core, Late; public readonly List<string> Row = new List<string>(); public readonly HashSet<string> Ban = new HashSet<string>(); public readonly Dictionary<string, int> Used = new Dictionary<string, int>(); public int Count(string n) { int v; return Used.TryGetValue(n, out v) ? v : 0; } }
        /// 放在这里会不会和旁边的建筑功能重复。后半段还要避开下一段路开头的建筑
        static bool Clash(Plan q, string n, bool edge)
        {
            if (Zone.Def(n) == null && Zone.BigOf(n) < 0 || Zone.Homes.Contains(n)) return false; string k = Zone.Kind(n); int c = q.Row.Count;
            if (c > 0 && Zone.Kind(q.Row[c - 1]) == k || (edge || q.Late) && q.Ban.Contains(k)) return true; for (int i = Math.Max(0, c - 3); i < c; i++) if (q.Row[i] == n) return true;
            if (!q.Core) foreach (string m in q.Area.Marks) if (Zone.Kind(m) == k) return true; return false; // 核心建筑还没盖，先给它留着
        }
        /// 按名字放一件东西；放不下返回 false
        bool Put(Prop p, string name, Plan q, int room, int cap, int same)
        {
            Rng g = q.G; int k; BldDef d = Zone.Def(name); p.B = null; p.Item = null; p.Lamps.Clear();
            if (d != null)
            {
                int maxF = Math.Max(1, Math.Min(cap, (H - 64 - 95) / Bld.FH)); Bld b = new Bld(d, maxF, q.Ch.Deep == 0 || q.Ch.Deep == 1 && name == "地铁站" ? 2 : 1, g, room, same, q.Mat); if (b.W > room) return false; p.Kind = 300; p.B = b; b.P = p; p.S = b.Upper; p.Door = b.Door; return true;
            }
            if ((k = Zone.BigOf(name)) >= 0) { if (CityMore.BW[k] > room) return false; p.Big = k; p.Kind = 302; p.S = new Pix(CityMore.BW[k], CityMore.BH[k]); return true; }
            if (Plants.TryGetValue(name, out k))
            {
                if (k == 3 && q.Houses >= 2 || k == 4 && q.Igloos >= 1 || k == 6 && q.Fires >= 2) k = 0; if (k == 3) q.Houses++; if (k == 4) q.Igloos++; if (k == 6) q.Fires++; // 放不下就退回小松树
                p.Kind = k; if (k == 4) p.S = Art.Igloo(p.Seed); else if (k == 5) p.S = Art.LampPost(); else if (k == 6) p.S = new Pix(20, 14); else if (k == 7) p.S = Art.Cane(); else p.S = Wild(p, k, 7); return p.S.W <= room;
            }
            Piece t = CityData.Pieces[name]; if (t.W + 2 > room) return false; p.Kind = 301; p.Item = t; Pix s = Gfx.Bake(t), z = new Pix(s.W, s.H + 1); z.Draw(s, 0, 1); z.SnowCap(p.Seed, 1); p.S = z; return true;
        }
        /// 从某个地区里挑一件：花木、街道设施或建筑。edge 表示在过渡带里，不放核心建筑和大型设施
        bool PutArea(Prop p, Area a, Plan q, int room, int cap, bool edge)
        {
            if (q.RunLeft > 0) { q.RunLeft--; if (a.RunOf(q.Run) > 1 && Put(p, q.Run, q, room, cap, q.RunF)) return true; q.RunLeft = 0; }
            string key = "in." + a.Id; int i = D.Pick(key);
            if (i > 1 && !edge && q.Row.Count == 0) { int o = Array.IndexOf(a.Names, Zone.Opening(q.Seed, a)); if (o > 1) i = o; }
            for (int t = 0; t < 12 && i > 1; t++, i = D.Pick(key))
            {
                string n = a.Names[i]; BldDef d = Zone.Def(n); double run = a.Run[i]; bool home = Zone.Homes.Contains(n); if (Clash(q, n, edge) || q.Count(n) >= (run > 1.8 ? 2 : 1) || edge && (a.Marks.Contains(n) || d == null || d.F0 > cap)) continue; // 同类店一段路只开一家，居民楼最多两排
                if (!Put(p, n, q, room, cap, 0)) continue; q.Used[n] = q.Count(n) + 1; if (run > 1 && home) { q.Run = n; q.RunLeft = Math.Min(5, (int)Math.Round(D.Exp("row.len") * (run - 1))); q.RunF = p.B == null ? 0 : p.B.F; } return true;
            }
            if (i == 1) { string n = a.Street[D.Pick("st." + a.Id)]; if (q.Count(n) < 2 && Put(p, n, q, room, cap, 0)) { q.Used[n] = q.Count(n) + 1; return true; } }
            Table pl = D.Get("plant." + a.District); return Put(p, pl.Opts[D.Pick(pl.Key)], q, room, cap, 0) || Put(p, "小松树", q, room, cap, 0) || Put(p, "灌木", q, 999, cap, 0);
        }
        bool PutWild(Prop p, int scene, Plan q, int room, bool edge)
        {
            int k = Nature.Kind[D.Pick("wild." + scene)]; if (k == 3 && q.Houses >= 1) k = 1; if (edge && (k == 400 || k == 409 || k == 410 || k == 407)) k = 0; // 边上只有零散的小树，越往里才越有大景
            p.B = null; p.Item = null; p.Lamps.Clear(); Pix s = Wild(p, k, scene); if (s.W > room) s = Wild(p, 0, scene); if (p.Kind == 3) q.Houses++; p.S = s; return true;
        }
        /// 过渡带走到了哪里：0 还没进，1 完全到了下一个场景
        static double Ease(double u) { return u <= 0 ? 0 : u >= 1 ? 1 : u * u * (3 - 2 * u); }
    }
}
