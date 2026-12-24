// 第二批场景：补齐各行各业。Isic 是联合国 ISIC 第 4 版的 88 个行业大类对照表，用来量化覆盖率
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public static class CityMore
    {
        public const string Pieces = @"logs;18;W;b0,0,6,6 t2,2,2,2 b6,0,6,6 t8,2,2,2 b12,0,6,6 t14,2,2,2 b3,6,6,6 t5,8,2,2 b9,6,6,6 t11,8,2,2
sawb;20;W;G0,0,20,7 g7,5,8,8 W9,7,4,4 b0,8,8,3 49,13,4,4
netb;14;W;e0,0,14,3 b2,3,1,16 b11,3,1,16 l3,12,8,1 l3,9,8,1 l3,6,8,1 l5,5,1,13 l8,5,1,13
fishb;16;W;W0,0,16,6 u1,6,5,2 o7,6,4,2 g11,6,4,2 u4,8,5,2 g9,8,4,2
cart;18;W;G0,3,18,8 k1,11,16,3 y5,12,2,2 l10,12,2,2 x2,0,4,4 x12,0,4,4
drill;16;W-1;y0,2,10,9 x0,0,10,3 G10,5,3,4 g13,6,3,2 32,11,2,1
vat;16;S;o0,2,16,17 Y0,8,16,1 Y0,14,16,1 G2,0,2,2 G12,0,2,2 y5,19,6,3 45,22,6,3
bottl;20;W;G0,6,20,2 x1,0,2,6 x17,0,2,6 n2,8,2,5 n6,8,2,5 n10,8,2,5 n14,8,2,5 y2,10,2,1 y6,10,2,1 y10,10,2,1 y14,10,2,1
press;22;W;G0,0,22,8 g2,8,7,7 g12,8,7,7 k4,10,3,3 k14,10,3,3 w0,15,22,1 316,5,2,1
rolls;15;S;w0,0,7,7 G3,3,1,1 w8,0,7,7 G11,3,1,1 w4,7,7,7 G7,10,1,1
flask;17;W;w0,8,17,1 G1,0,1,8 G15,0,1,8 l2,9,5,3 e2,9,5,2 l4,12,1,4 l9,9,4,7 p9,9,4,4 42,16,5,5
reactr;15;W-1;g2,4,11,16 W2,16,11,1 G3,0,2,4 G10,0,2,4 l5,9,5,5 56,11,3,1 r6,20,3,3
tires;14;W;x0,0,9,4 G2,1,5,1 x0,4,9,4 G2,5,5,1 x0,8,9,4 G2,9,5,1 x9,0,5,5
ladle;18;W-1;G2,0,14,3 R3,3,12,9 26,12,7,4 o4,5,10,2 k0,18,18,2 G8,12,1,6
pcb;19;T5;w0,7,19,2 G1,0,1,7 G17,0,1,7 n3,9,6,2 y4,11,1,1 n11,9,6,2 314,11,1,1 k0,0,3,5
carbd;30;W;G0,0,30,3 u2,5,26,6 g8,11,12,5 o26,8,3,10 o22,17,6,2 222,10,1,2
hull;34;W;R3,3,28,8 r0,8,34,4 G4,0,3,3 G26,0,3,3 w8,12,14,6 218,7,1,2
filtr;18;S;u0,0,8,16 U0,12,8,1 u10,0,8,16 U10,12,8,1 g3,16,1,4 g13,16,1,4 g3,19,11,1 52,6,4,1 512,6,4,1
valve;12;W-1;G5,0,2,9 r1,9,10,2 r5,6,2,8 g0,3,12,2
bale;18;W;n0,0,8,7 e1,2,3,2 u9,0,8,7 y11,3,3,2 g4,7,9,6 r6,9,3,2
sortb;18;W;n0,0,5,9 w1,5,3,2 u6,0,5,9 w7,5,3,2 y12,0,5,9 w13,5,3,2
showc;32;W;W0,0,32,2 r1,5,30,6 r7,11,15,5 l9,11,5,4 l15,11,5,4 x4,2,6,5 x21,2,6,5 w12,7,8,2
chart;24;N;k0,6,24,16 11,7,22,7 r2,16,1,3 n5,15,1,5 r8,17,1,3 n11,16,1,4 n14,18,1,3 r17,16,1,4 n20,17,1,4
model;20;S;b0,0,20,7 n0,7,20,1 w2,8,4,7 c8,8,4,10 w14,8,4,5 r2,15,4,2
phones;16;W;w0,0,16,9 l1,2,14,5 k2,9,3,5 12,10,3,3 k7,9,3,5 17,10,3,3 k12,9,2,5
backdr;22;C;l0,2,22,20 u0,2,22,3 w4,14,5,2 w12,17,6,2 G0,0,1,22 G21,0,1,22
flash;9;W;G4,0,1,14 w1,14,7,6 y2,15,5,4 G2,0,5,1
wheelc;11;T5;x0,0,8,8 W2,2,4,4 U2,7,7,2 U1,8,2,7 G8,2,2,5
tankb;34;S;u0,0,34,22 l1,2,32,19 b1,1,32,2 o6,12,5,3 y11,13,2,1 r18,7,4,3 p26,15,4,2 n4,3,1,8 n14,3,1,5 n29,3,1,9 51,20,32,1
milkt;16;W;p0,0,16,9 w0,9,16,1 o2,10,3,5 w2,15,3,1 i7,10,3,5 w7,15,3,1 n12,10,3,5 w12,15,3,1
teas;15;T4;b0,6,15,2 B1,0,1,6 B13,0,1,6 R5,8,5,4 R10,9,2,1 w2,8,2,2 w12,8,2,2 46,12,3,5
gems;17;W;y0,0,17,1 w0,1,17,8 l1,9,15,5 r2,10,2,2 l6,10,2,2 n10,10,2,2 y13,10,2,2 64,12,1,1 612,12,1,1
pens;13;W;b0,0,13,2 b0,8,13,1 b0,14,13,1 b0,0,1,18 b12,0,1,18 r1,2,2,5 u4,2,2,4 y7,2,2,5 n10,2,1,4 w1,9,4,4 i6,9,5,3 u2,15,3,2 y7,15,4,2
eyech;10;S-2;w0,8,10,14 k4,18,2,2 k2,15,2,1 k6,15,2,1 k1,12,1,1 k4,12,1,1 k7,12,1,1
scratch;14;W;R0,0,14,9 y0,9,14,1 w1,3,5,4 y8,3,5,4 r3,10,8,6 y5,12,4,2
ballot;11;W;r0,0,11,9 k3,8,5,1 w4,9,3,4
globeb;12;S;b2,0,8,3 u0,3,12,12 n2,7,4,5 n7,5,4,4 w3,14,5,1
lionc;18;S;G0,0,18,1 o4,2,9,6 o11,5,6,6 Y10,4,3,8 k15,8,1,1 o5,0,2,2 o11,0,2,2 G0,0,1,20 G6,0,1,20 G17,0,1,20 G0,19,18,1
hanger;30;S;g0,0,30,1 W4,5,22,6 u6,8,3,2 r24,9,4,8 G8,0,2,5 G19,0,2,5 W10,3,9,2";
        public const string Rooms = @"saw;锯木车间;D4B48C;8A6A48;sawb logs tools logs
dock;渔获码头;B8D0D8;6A7E8C;fishb netb hull fishb
mine;井口;8A8078;5C524E;cart drill crates ladder cart
minelo;采掘面;6A5E5A;453C3C;drill cart ladder cart
food;食品车间;E8ECE8;98A4B0;conv oven vat parcel
brew;酿造间;C8A888;6E5646;vat vat bottl barrel
print;印刷车间;D0D4DC;747C94;press rolls printer rolls
chem;化工车间;C8D4CC;6A7A7C;reactr pipes flask reactr valve
tire;橡胶车间;BEC2CC;5C6278;tires lift tires gears
steel;炼钢车间;8A6660;4C3A40;ladle anvil gears ladle
elec;电子车间;DCE8F0;8494B0;pcb pcb robot pcb servers
carf;整车车间;C4CCD8;687088;carbd robot carbd lift
shipy;船坞;AABCCC;5A6C80;hull crates hull ladder
water;滤水间;C0E0EC;6A8EA4;filtr valve pipes filtr
sewage;污水处理;A8B8A8;5C6E68;filtr valve pipes monitor
recyc;分拣间;C4D0B8;6E7C6C;sortb bale conv bale
carsh;汽车展厅;E8EEF4;A0AABC;showc plant desk showc
whole;批发大厅;DCCFB4;8C7C64;crates fruit goods cloth parcel
teleco;营业厅;D4E4F4;7C90B4;phones counter benchw phones
trade;交易大厅;5A6488;343C60;chart desk desk chart desk
estate;沙盘展厅;F0E4D0;A08C74;model sofa plant model
photo;摄影棚;D4CCDC;7E7490;backdr camera flash mirror
care;休养室;E8DCC8;9A8468;wheelc hbed tv chess plant
charity;救助大厅;E4DCD0;94866E;table counter bed parcel toys
aquah;海底长廊;5A9CC4;2E5C88;tankb benchw tankb
animal;动物馆;B8CC9C;6E7C58;lionc cage hay lionc
milk;奶茶店;F2D4E0;A8809A;milkt cafet milkt cafet
tea;茶室;C8B894;6A5440;teas teas vase shelf teas
jewel;珠宝店;ECDCF0;8C7498;gems mirror gems safe
pen;文具店;E0E8C8;8C9470;pens counter pens globe
optic;眼镜店;DCECF4;8CA0B4;eyech counter mirror eyech
lotto;彩票站;F4D8A8;A47C50;scratch tv scratch benchw
embas;签证厅;DCE0EC;78809C;flag counter benchw globeb
vote;会馆大厅;E4D0B4;886C54;ballot podium benchw flag
rent;租赁柜台;D8E4D4;7E9080;counter cloth suitc tools snowg
travel;旅行社;CCE8F0;7494A8;globeb desk counter suitc plane2
barrk;营房;A8B098;5E6654;bunk lockers bunk radio
hangar;机库;B8C4D4;626E88;hanger tools crates hanger
beauty;美容院;F4DCE4;A88490;mirror barber mirror shower hbed
design;设计室;E8EAF0;8088A0;easel model desk easel printer
roof;天台;8FA2C4;8C96B2;coffin";
        public const string Blds = @"木材厂;i4v3;90-120;1-1;0;wood;saw;tree;m;6-20;saw;-;-
渔港;t5v3i2;84-110;1-2;0;plastb;gable;fish;m;0-24;dock;dock office;-
矿井;i5v2;70-90;1-2;2;metal;crane;gear;m;0-24;mine;control;minelo
食品厂;i4;100-130;1-2;1;plastw;saw;bread;c;0-24;food;food office;storage
酿造厂;i4v2;80-110;1-3;2;brickr;stack;cup;m;7-20;brew;brew cafe;wine
纺织制衣厂;i4;100-130;2-3;1;brickg;saw;shirt;m;7-21;weave;weave clothes office;storage
皮具店;c3t2;50-66;1-2;1;wood;awn;scissor;a;9-20;clothes;weave;storage
造纸印刷厂;i4;100-130;1-2;1;concr;saw;book;m;0-24;print;print office;storage
石化厂;i4;110-140;2-3;1;metal;stack;flame;m;0-24;chem;chem control lab;boiler
制药厂;i3;90-120;2-3;1;plastw;flat;cross;l;0-24;chem;lab pharm office;storage
轮胎厂;i3;84-110;1-2;0;metal;saw;ball;m;7-22;tire;tire office;-
玻璃陶瓷厂;i3t1;84-110;1-2;1;brickr;stack;cup;m;7-21;clay;clay art;boiler
钢铁厂;i4;110-140;1-2;1;dark;stack;flame;m;0-24;steel;steel control;boiler
电子厂;i4;100-130;2-4;1;concr;flat;gear;l;0-24;elec;elec server office;storage
汽车厂;i4;116-140;1-2;1;metal;arc;gear;m;0-24;carf;carf office;parking
造船厂;i3t2;110-140;1-2;0;metal;crane;boat;m;6-22;shipy;office control;-
家具厂;i3v1;90-116;1-2;1;wood;saw;bed;m;7-20;saw;saw smith;storage
自来水厂;i3p2;84-110;1-2;2;concr;tank;fish;m;0-24;water;control water;water
污水处理厂;i3p1;84-110;1-1;2;concr;arc;tree;m;0-24;sewage;-;sewage
垃圾回收站;i4r2;80-104;1-1;1;plastg;canopy;tree;m;6-20;recyc;-;recyc
汽车展厅;c4i2;90-120;1-2;1;glass;arc;gear;s;9-20;carsh;office carsh;parking
批发市场;c4i3;110-140;1-2;1;metal;arc;coin;a;4-18;whole;whole storage;storage
客运码头;t4d1;90-120;1-2;0;glass;arc;boat;p;6-22;station;cafe depart;-
出版社;d3p2;80-104;3-5;1;brickg;flat;book;s;9-19;hallw books;office print;storage
通信营业厅;c4d2;56-74;1-3;1;plastb;dish;mail;s;9-20;teleco;teleco server;server
证券交易所;d4;90-120;2-4;2;marble;colum;coin;s;9-16;trade;trade office boss;vault server
保险公司;d4;80-104;3-6;1;glass;flat;cross;s;9-18;hallw;office meeting;parking
售楼处;c3d2r2;70-94;1-2;0;glass;flat;P;s;9-20;estate;office estate;-
律师事务所;d4;66-90;2-4;1;brickb;flat;flag;s;9-19;hallw;study office meeting;storage
设计院;d3p2;80-104;2-5;1;concr;flat;star;s;9-20;design;design meeting office;storage
科研所;p4i2;90-120;2-4;2;glass;dish;gear;l;0-24;lab;lab chem server observ;secret server
广告公司;d4;74-96;2-4;1;dark;sign;sun;s;9-21;design;studio design meeting;server
照相馆;c4t2;50-68;1-2;1;plastp;awn;film;a;9-20;photo;photo clothes;storage
租赁行;c3t3;54-72;1-2;1;plastg;awn;flag;a;8-20;rent;storage;storage
人才市场;c2d2p2;74-96;1-2;0;concr;flat;star;s;9-17;embas;meeting office;-
旅行社;c4t3;52-70;1-2;0;plastb;awn;plane;s;9-20;travel;travel office;-
保安公司;d2i2;66-88;1-3;1;dark;siren;star;g;0-24;police;control barrk;armory
养老院;r4p2;90-120;2-3;0;plasty;gable;heart;d;0-24;care;care chessr canteen bathr;-
福利院;p4r1;84-110;1-2;1;brickr;gable;heart;a;0-24;charity;dorm nurse canteen;storage
彩票站;c4r2;46-58;1-1;0;brickr;awn;star;a;9-21;lotto;-;-
水族馆;t5c1;100-136;1-2;2;glass;dome;fish;s;9-18;aquah;aquah pets;aquah
动物园;t6;104-136;1-1;0;plastg;canopy;paw;r;8-18;animal animal chicken;-;-
行业会馆;p3d1;84-110;2-3;1;stone;colum;flag;s;9-21;vote;meeting library;storage
手机维修店;c4d1;46-60;1-2;0;plastb;sign;gear;a;9-21;teleco;elec;-
美容院;c4r2;50-68;1-3;0;plastp;awn;scissor;a;10-21;beauty;beauty spa;-
大使馆;d2p2;84-110;2-3;1;marble;colum;flag;g;9-17;embas;office meeting boss;shelter
奶茶店;c6d2t2;46-58;1-2;0;plastp;awn;cup;a;10-23;milk;milk;-
茶馆;t4c3;60-80;1-2;1;wood;pagoda;cup;a;9-22;tea;tea chessr;cellar
珠宝店;c4d2;48-64;1-2;1;marble;awn;star;s;10-21;jewel;office jewel;vault
文具店;c4p2;46-60;1-2;0;plasty;awn;book;a;8-20;pen;pen art;-
眼镜店;c4d1;46-60;1-2;0;plastw;awn;sun;d;9-21;optic;optic;-
监狱;p1i1;110-140;2-4;1;concr;battle;flag;p;0-24;police jail;jail jail canteen;jail
军营;p2i1;96-124;1-3;2;plastg;siren;star;g;0-24;barrk armory;barrk control canteen;shelter armory
机库;i5t2;110-140;1-1;1;metal;arc;plane;m;0-24;hangar;-;storage
长途汽车站;p3i2;90-120;1-2;1;concr;clock;P;p;5-24;station;office cafe;parking
城堡酒店;t3;100-130;4-6;2;stone;battle;bed;s;0-24;lobby restau;hotel hotel spa cinema;wine pool";
        public static readonly string[] Big = { "摩天轮", "旋转木马", "风力发电机", "抽油机", "码头货轮", "冷却塔", "拱桥与河", "挖掘机工地", "足球场", "露营地", "过山车", "信号塔" };
        public static readonly int[] BW = { 96, 64, 30, 60, 130, 90, 120, 70, 120, 76, 130, 30 }, BH = { 104, 48, 110, 46, 60, 60, 34, 40, 30, 28, 76, 120 };
        public const string Isic = "01种植养殖:农舍 谷仓 温室|02林业:木材厂|03渔业:渔港|05煤炭:矿井|06油气:抽油机|07金属矿:矿井|08采石:挖掘机工地|09采矿服务:矿井|10食品制造:食品厂 风车磨坊|11饮料:酿造厂|12烟草:|13纺织:纺织制衣厂 手工作坊|14服装:纺织制衣厂|15皮革:皮具店|16木材加工:木材厂|17造纸:造纸印刷厂|18印刷:造纸印刷厂|19炼油:石化厂|20化工:石化厂|21制药:制药厂|22橡胶塑料:轮胎厂|23玻璃陶瓷:玻璃陶瓷厂|24钢铁:钢铁厂|25金属制品:铁匠铺|26电子:电子厂|27电气设备:电子厂|28机械:机械厂|29汽车制造:汽车厂|30船舶制造:造船厂|31家具:家具厂|32玩具首饰:玩具工厂 精灵工坊|33设备维修:机库|35电力:发电站 风力发电机 冷却塔|36供水:自来水厂 水塔|37污水:污水处理厂|38垃圾回收:垃圾回收站|39环境修复:污水处理厂|41房屋建筑:建筑工地|42土木工程:拱桥与河 挖掘机工地|43专业施工:建筑工地|45汽车销售:汽车展厅 修车厂|46批发:批发市场|47零售:便利店 超市 百货商场|49陆路运输:火车站 地铁站 长途汽车站|50水运:客运码头 码头货轮|51航空:机场航站楼|52仓储:仓库 停车楼|53邮政:邮局|55住宿:酒店 青年旅舍 露营地|56餐饮:餐厅 咖啡馆 奶茶店|58出版:出版社|59影视:电影院|60广播电视:电视台 电台小屋|61电信:通信营业厅 信号塔|62软件:写字楼|63信息服务:数据中心|64银行:银行|65保险:保险公司|66证券:证券交易所|68房地产:售楼处|69法律会计:律师事务所|70企业总部:写字楼|71建筑设计:设计院|72科研:科研所|73广告:广告公司|74摄影设计:照相馆|75兽医:宠物店|77租赁:租赁行|78人力资源:人才市场|79旅行社:旅行社|80安保:保安公司|81楼宇服务:洗衣店|82办公服务:写字楼|84公共管理:市政厅 警察局 消防站 法院 监狱 军营|85教育:小学 幼儿园 大学|86医疗:医院 牙科诊所|87养老照护:养老院|88社会救助:福利院|90艺术演出:剧院|91图书馆博物馆:图书馆 博物馆 动物园 水族馆|92彩票:彩票站|93体育娱乐:体育馆 健身中心 摩天轮 足球场|94社团宗教:行业会馆 教堂 寺庙|95日用品维修:手机维修店|96个人服务:理发店 美容院|97家政:别墅|98自给生产:农舍|99国际组织:大使馆";
    }
}
