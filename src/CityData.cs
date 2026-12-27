// 城市数据库：家具 / 房间 / 建筑 / 街道设施 / 车辆 / 飞行物。全部是数据，加一行就多一种
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public class Piece { public string Name; public int W, H, Dx; public char Pose; public List<int[]> Ops = new List<int[]>(); /* 颜色字符,x,离地高,w,h */ public Pix Baked; public bool Anim, Flip; Piece other;
        /// 左右对调的同一件家具：椅子、屏幕、人站的位置一起换边
        public Piece Mirror()
        {
            if (other != null) return other; Piece m = new Piece(); m.Name = Name; m.W = W; m.H = H; m.Pose = Pose; m.Anim = Anim; m.Flip = true; m.Dx = W - 1 - Dx;
            foreach (int[] o in Ops) m.Ops.Add(new int[] { o[0], W - o[1] - o[3], o[2], o[3], o[4] }); return other = m;
        }
    }
    public class RoomDef { public string Key, Name; public int Wall, Floor; public string[] Pieces; }
    public class BldDef { public string Name, Weights, Mat, Roof, Icon, Hours; public int W0, W1, F0, F1, Base; public char Uni; public string[] G, U, L; }

    public static class CityData
    {
        public static readonly Dictionary<string, Piece> Pieces = new Dictionary<string, Piece>();
        public static readonly Dictionary<string, RoomDef> Rooms = new Dictionary<string, RoomDef>();
        public static readonly List<BldDef> Blds = new List<BldDef>();
        public static readonly string[] Districts = { "乡村", "住宅区", "商业街", "公共区", "工业区", "市中心", "景区" }; public const string DKey = "vrcpidt";
        public static readonly List<string> Street = new List<string>(), Cars = new List<string>(), Fly = new List<string>();

        // 颜色字符。1~6 是会动的：1 屏幕 2 火焰 3 警示灯 4 蒸汽 5 水波 6 彩灯
        public static int Col(char c)
        {
            switch (c)
            {
                case 'w': return 0xF4F7FC; case 'W': return 0xD3DCEA; case 'g': return 0x9AA5BD; case 'G': return 0x5E6883; case 'k': return 0x232A47; case 'x': return 0x15182B; case 'b': return 0x9A6A45; case 'B': return 0x6B4532; case 't': return 0xC99A66; case 'c': return 0xF3E6CF;
                case 'r': return Pal.Red; case 'R': return Pal.RedD; case 'n': return Pal.Green; case 'N': return Pal.GreenD; case 'u': return Pal.Blue; case 'U': return Pal.BlueD; case 'y': return Pal.Gold; case 'Y': return Pal.GoldD; case 'p': return Pal.Purple; case 'P': return Pal.PurpleD; case 'i': return Pal.Pink; case 'I': return Pal.PinkD; case 'e': return Pal.Teal; case 'E': return Pal.TealD;
                case 'o': return 0xE58A48; case 'l': return 0xBFE3F5; case 's': return 0xF3CBA9; case 'L': return 0xFFE9A8; default: return 0xFF00FF;
            }
        }
        static void P(string s, List<string> group = null)
        {
            foreach (string raw in s.Split('\n'))
            {
                string line = raw.Trim(); if (line == "") continue; string[] a = line.Split(';'); Piece p = new Piece(); p.Name = a[0]; p.W = int.Parse(a[1]); p.Pose = a[2][0]; p.Dx = a[2].Length > 1 ? int.Parse(a[2].Substring(1)) : p.W / 2;
                foreach (string o in a[3].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { string[] n = o.Substring(1).Split(','); if (n.Length != 4) throw new Exception("家具数据有误 " + p.Name + ": " + o); int[] q = { o[0], int.Parse(n[0]), int.Parse(n[1]), int.Parse(n[2]), int.Parse(n[3]) }; p.Ops.Add(q); p.H = Math.Max(p.H, q[2] + q[4]); if (o[0] >= '1' && o[0] <= '6') p.Anim = true; }
                Pieces.Add(p.Name, p); if (group != null) group.Add(p.Name);
            }
        }
        static void Rm(string s) { foreach (string raw in s.Split('\n')) { string l = raw.Trim(); if (l == "") continue; string[] a = l.Split(';'); RoomDef r = new RoomDef(); r.Key = a[0]; r.Name = a[1]; r.Wall = Convert.ToInt32(a[2], 16); r.Floor = Convert.ToInt32(a[3], 16); r.Pieces = a[4].Split(' '); foreach (string p in r.Pieces) if (!Pieces.ContainsKey(p)) throw new Exception("房间 " + r.Key + " 缺家具 " + p); Rooms.Add(r.Key, r); } }
        static string[] Rs(string s, string who) { if (s == "-") return new string[0]; string[] a = s.Split(' '); foreach (string k in a) if (!Rooms.ContainsKey(k)) throw new Exception("建筑 " + who + " 缺房间 " + k); return a; }
        // 名称;各街区权重;宽;楼层;地下层上限;材质;屋顶;招牌;制服;营业时间(H=住家);一楼;楼上;地下
        static void Bd(string s) { foreach (string raw in s.Split('\n')) { string l = raw.Trim(); if (l == "") continue; string[] a = l.Split(';'); if (a.Length != 13) throw new Exception("建筑字段数不对: " + a[0]); BldDef b = new BldDef(); b.Name = a[0]; b.Weights = a[1]; string[] w = a[2].Split('-'), f = a[3].Split('-'); b.W0 = int.Parse(w[0]); b.W1 = int.Parse(w[1]); b.F0 = int.Parse(f[0]); b.F1 = int.Parse(f[1]); b.Base = int.Parse(a[4]); b.Mat = a[5]; b.Roof = a[6]; b.Icon = a[7]; b.Uni = a[8][0]; b.Hours = a[9]; b.G = Rs(a[10], a[0]); b.U = Rs(a[11], a[0]); b.L = Rs(a[12], a[0]); Blds.Add(b); } }
        public static double Weight(BldDef b, int d) { int i = b.Weights.IndexOf(DKey[d]); if (i < 0) return 0; int j = i + 1; while (j < b.Weights.Length && char.IsDigit(b.Weights[j])) j++; return int.Parse(b.Weights.Substring(i + 1, j - i - 1)); }

        static CityData()
        {
            P(@"bed;18;L;B0,0,18,3 w1,3,16,3 u6,3,11,4 c1,6,4,2 B0,0,1,9
bedr;18;L;b0,0,18,3 w1,3,16,3 r6,3,11,4 w1,6,4,2 b0,0,1,10
bunk;17;L;B0,0,1,21 B16,0,1,21 B0,3,17,2 r1,5,15,2 B0,14,17,2 u1,16,15,2
crib;11;N;w0,0,1,9 w10,0,1,9 w0,3,11,1 i1,4,9,3 w3,4,1,5 w6,4,1,5
sofa;17;T;R0,6,17,5 r0,2,17,4 R0,2,2,6 R15,2,2,6 B1,0,2,2 B14,0,2,2
sofab;17;T;U0,6,17,5 u0,2,17,4 U0,2,2,6 U15,2,2,6
armch;11;T;N0,5,11,7 n0,2,11,4 N0,2,2,6 N9,2,2,6
tv;14;S-3;B0,0,14,5 k0,6,14,9 11,7,12,7
hearth;14;S-3;R0,0,14,13 B0,13,14,2 x3,0,8,8 24,0,6,5 y2,15,2,3 n6,15,5,1
xtree;12;S-3;B5,0,2,3 N0,3,12,4 n1,7,10,4 N2,11,8,3 n4,14,4,3 y5,17,2,2 62,5,1,1 66,8,1,1 69,4,1,1 65,12,1,1
rug;14;S;r0,0,14,1 y2,0,10,1
lampf;5;S-3;G2,0,1,14 L0,14,5,4
plant;6;W;b1,0,4,4 n0,4,6,5 N2,7,3,5
shelf;12;W;B0,0,12,20 x1,1,10,5 x1,7,10,5 x1,13,10,5 r1,1,2,4 y4,1,2,5 e7,1,2,4 u2,7,2,5 n5,7,3,4 p9,7,2,5 o1,13,3,4 i6,13,2,5 w9,13,2,4
desk;14;T5;b0,7,14,2 B1,0,1,7 B12,0,1,7 k8,9,6,5 19,10,4,3 G2,0,5,5
desks;12;T4;t0,7,12,1 G1,0,1,7 G10,0,1,7 w6,8,4,1 G1,0,5,5
piano;16;T4;k3,0,13,12 w3,8,4,1 x3,12,13,2 B0,0,4,5
guitar;5;C;b1,0,3,6 B2,6,1,8 y2,2,1,2
stove;11;W-2;G0,0,11,10 x2,2,7,5 22,3,5,2 g0,10,11,1 k3,11,5,3 44,14,3,6
sink;11;W;W0,0,11,9 g0,9,11,1 G8,10,1,4 G6,13,3,1 53,9,4,1
fridge;8;W-2;w0,0,8,19 W0,11,8,1 G6,4,1,4 G6,13,1,3 r2,15,2,2
table;14;T3;b0,7,14,2 B2,0,1,7 B11,0,1,7 w5,9,4,1 o6,10,2,1 B0,0,1,9
feast;22;T5;r0,7,22,2 R0,5,22,2 B2,0,1,5 B19,0,1,5 w3,9,5,1 o4,10,3,2 y10,9,1,4 210,13,1,2 w14,9,5,1 n15,10,3,2
toilet;7;T;w0,0,7,5 W4,5,3,7
bath;17;S-2;w0,0,17,7 l1,6,15,1 53,7,10,1 G0,7,1,5
shower;9;C;W0,0,9,1 l0,1,1,22 l8,1,1,22 G4,20,3,1 44,4,3,14
washer;10;W-2;w0,0,10,13 g2,2,6,6 53,3,4,4 33,10,1,1
toys;13;S;r0,0,4,4 y4,0,4,4 u2,4,4,4 n9,0,4,3 i10,3,2,3
wardr;12;W;B0,0,12,21 b1,1,5,19 b7,1,4,19 y5,10,1,2 y7,10,1,2
sew;12;T3;b0,7,12,2 B1,0,1,7 B10,0,1,7 k5,9,6,5 r1,9,3,2 G5,9,1,3
easel;9;W-2;B1,0,1,16 B7,0,1,16 w0,6,9,9 u1,7,4,3 y5,11,2,2 n2,7,6,2
counter;18;W;b0,0,18,9 t0,9,18,1 B0,0,18,1 G13,10,4,4 33,10,1,1
till;12;W;R0,0,12,9 w0,9,12,1 k6,10,5,5 17,11,3,3
coffee;13;W;B0,0,13,9 t0,9,13,1 G2,10,8,8 33,15,1,1 x4,11,3,3 w4,11,2,2 410,11,2,7
pastry;16;S-2;W0,0,16,13 l1,1,14,11 t2,2,4,3 i7,2,3,3 y11,2,4,3 o3,7,4,3 r8,7,3,3 c12,7,3,3
oven;14;W-2;R0,0,14,17 x2,4,10,7 23,5,8,3 G2,12,10,1
cafet;13;T3;w0,8,13,1 G6,0,1,8 G4,0,5,1 r7,9,2,2 47,11,2,4 B0,0,3,5
hotpot;16;T4;B0,6,16,3 b2,0,2,6 b12,0,2,6 G5,9,6,3 r6,11,4,1 45,12,6,7 n1,9,2,1 r13,9,2,1
sushi;20;T4;b0,8,20,2 B1,0,18,8 w2,10,3,1 o3,11,1,1 w8,10,3,1 r9,11,1,1 w14,10,3,1 n15,11,1,1
bar;18;W;B0,0,18,10 b0,10,18,1 n2,11,2,5 r5,11,2,6 y8,11,2,4 l13,11,2,3
stool;5;T;G2,0,1,5 r0,5,5,2
goods;15;W;G0,0,15,1 G0,7,15,1 G0,14,15,1 G0,0,1,20 G14,0,1,20 r1,1,3,5 y5,1,3,4 u9,1,4,5 n1,8,4,4 o6,8,3,5 p10,8,3,4 i2,15,3,4 e6,15,4,4 w11,15,2,4
freezer;15;W;W0,0,15,20 l1,2,13,16 r2,3,2,4 y5,3,3,3 n9,3,3,5 o2,10,4,3 w8,10,4,4
fruit;14;S;b0,0,14,6 r1,6,4,3 o5,6,4,3 n9,6,4,3 y3,8,2,2
cloth;14;W;G0,0,1,18 G13,0,1,18 G0,18,14,1 r1,7,3,11 u4,8,3,10 y7,7,3,11 p10,9,3,9
mirror;7;S;y0,3,7,17 l1,4,5,15 w2,12,1,5 B2,0,3,3
manneq;7;N;G3,0,1,5 r1,5,5,9 c2,14,3,4
flowr;13;W;b0,0,13,3 n1,3,11,4 r1,7,3,3 y5,8,3,3 i9,7,3,3 w3,10,2,2 p8,11,2,2
teddy;12;S;t0,0,8,7 t1,7,6,6 k2,10,1,1 k5,10,1,1 c2,2,4,3 r8,0,4,5 y9,5,2,2
barber;11;T;G4,0,3,3 r1,3,9,3 R0,6,2,8 G9,3,1,4 y0,14,2,2
pole;4;N;w0,4,4,14 r0,5,4,2 u0,9,4,2 r0,13,4,2 G0,3,4,1 G0,18,4,1
aquar;16;S;B0,0,16,6 l0,6,16,11 51,14,14,1 o4,10,3,2 y10,8,2,2 n2,6,1,5 n13,6,1,6
cage;11;S;G0,0,11,1 G0,0,1,11 G10,0,1,11 G0,10,11,1 G3,0,1,10 G7,0,1,10 t4,1,4,4 k7,4,1,1
safe;13;W-2;G0,0,13,16 g1,1,11,14 k4,5,5,5 y6,7,1,1 33,13,1,1
gold;14;S;y0,0,4,3 Y5,0,4,3 y10,0,4,3 y2,3,4,3 Y7,3,4,3 y5,6,4,3
mailr;14;W;B0,0,14,20 c1,1,3,3 c5,1,3,3 c9,1,3,3 c1,7,3,3 w5,7,3,3 c9,7,3,3 w1,13,3,3 c5,13,3,3 c9,13,3,3
parcel;13;W;t0,0,7,6 b0,3,7,1 t7,0,6,4 t2,6,6,5 r4,6,1,5
drugs;14;W;w0,0,14,20 W0,6,14,1 W0,13,14,1 r1,1,2,4 e4,1,3,3 u9,1,2,4 y2,8,3,3 n7,8,2,4 i10,8,3,3 e2,15,3,3 r8,15,2,4
screen;24;N;k0,6,24,16 11,7,22,14
seats;20;T4;R0,2,5,4 R0,6,1,5 R7,2,5,4 R7,6,1,5 R14,2,5,4 R14,6,1,5 x1,0,3,2 x8,0,3,2 x15,0,3,2
arcade;9;S-2;P0,0,9,19 x1,9,7,6 12,10,5,4 y0,16,9,2 r2,7,1,1 u4,7,1,1
dance;14;C;60,0,3,1 63,0,3,1 66,0,3,1 69,0,3,1 612,0,2,1
mic;5;C;G2,0,1,13 k1,13,3,3
tread;14;R;G0,0,14,2 x1,2,12,1 G12,2,1,11 k9,12,4,2 310,13,1,1
bench;17;C;k2,3,12,2 G3,0,1,3 G12,0,1,3 G1,0,1,13 G0,12,17,1 x0,9,2,7 x15,9,2,7
weights;13;C;G0,6,13,1 G0,0,1,12 G12,0,1,12 x1,7,3,3 x5,7,3,3 x9,7,3,3 r2,1,2,3 u6,1,2,3
pool;30;W;W0,0,30,1 l0,1,30,6 50,7,30,1 r5,6,3,1 w12,6,3,1 r20,6,3,1
board;20;S-1;b0,7,20,13 N1,8,18,11 w3,15,8,1 w3,12,12,1 y14,15,3,1 w4,10,6,1
globe;7;S;B1,0,5,1 B3,1,1,3 u0,4,7,7 n1,6,3,3 n4,8,2,2
labt;17;W;w0,8,17,1 G1,0,1,8 G15,0,1,8 e2,9,3,4 l7,9,2,6 p11,9,4,3 43,13,2,5 k6,9,1,1
micro;9;W-1;w0,8,9,1 G1,0,1,8 G7,0,1,8 k3,9,4,1 k5,10,1,5 G3,13,3,2
books;17;W;B0,0,17,22 x1,1,15,4 x1,6,15,4 x1,11,15,4 x1,16,15,4 r1,1,2,4 y4,1,1,4 u6,1,3,3 n10,1,2,4 p13,1,2,3 o2,6,3,4 e6,6,1,4 r8,6,3,3 c12,6,3,4 u1,11,2,4 i4,11,2,3 n7,11,2,4 y10,11,3,3 r14,11,2,4 p2,16,2,4 o5,16,3,3 e9,16,2,4 c12,16,3,3
dino;26;S-1;c4,0,2,7 c14,0,2,7 c3,7,14,3 c0,8,4,1 c16,9,2,7 c17,14,6,4 x20,16,1,1 x5,8,1,1 x8,8,1,1 x11,8,1,1 c21,14,4,2
paint;14;S;y0,8,14,11 u1,9,12,9 n1,9,12,3 y9,14,2,2 w3,14,3,1
vase;7;S;W1,0,5,7 e2,7,3,4 E1,8,5,2 e3,11,2,2
armor;8;N;G1,0,2,8 G5,0,2,8 g1,8,6,8 g2,16,4,5 k3,18,2,1 G7,0,1,20
hbed;19;L;G1,0,1,4 G17,0,1,4 w0,4,19,3 e8,5,11,3 w1,7,5,2 G0,4,1,9 G17,7,1,12 l16,14,3,4
monitor;8;W-1;G3,0,1,9 k0,9,8,7 11,10,6,5
xray;12;S;G0,0,12,2 k1,3,10,17 w5,6,1,12 w3,14,5,1 w3,11,5,1 w4,8,3,1
dental;17;T7;W2,3,12,3 W0,6,3,7 G6,0,4,3 G14,0,1,18 L10,17,5,2
bars;18;S;G0,0,1,24 G3,0,1,24 G6,0,1,24 G9,0,1,24 G12,0,1,24 G15,0,1,24 G17,0,1,24 G0,12,18,1
lockers;14;W;U0,0,14,20 u1,1,3,18 u5,1,3,18 u9,1,4,18 k3,10,1,2 k7,10,1,2
firetr;34;W;r0,3,34,12 R0,3,34,2 l26,9,6,5 w2,8,20,1 G2,15,22,2 x4,0,6,5 x24,0,6,5 g6,1,2,2 g26,1,2,2 328,15,3,2
firep;4;N;y1,0,2,27
podium;12;S;b0,0,12,12 B1,1,10,9 y5,5,2,3 G8,12,1,4
flag;8;N;G0,0,1,22 r1,14,7,7 y3,17,2,2
scales;9;S;y4,0,1,14 y0,13,9,1 y0,9,3,1 y6,9,3,1
stage;30;C;B0,0,30,3 R0,3,3,20 R27,3,3,20 r0,21,30,3 y6,0,1,2 y14,0,1,2 y22,0,1,2
hoop;10;C;G8,0,1,20 w4,16,5,6 r3,16,4,1 W3,13,3,3
scope;18;W-1;G7,0,4,8 w2,9,8,4 W8,12,8,4 k15,14,2,4 G3,8,3,1
benchw;18;T5;b0,5,18,2 G2,0,1,5 G15,0,1,5 b0,9,18,2
ticket;11;S;U0,0,11,18 11,10,9,6 y2,5,5,2 w3,3,4,1
gate;12;S;g0,0,3,10 g9,0,3,10 33,7,2,1 r7,6,2,1
altar;16;S;W0,0,16,8 w0,8,16,1 y7,9,2,9 y5,14,6,2 c2,9,1,4 22,13,1,2 c13,9,1,4 213,13,1,2
pew;16;T5;B0,4,16,2 B0,6,2,7 B2,0,1,4 B13,0,1,4
stained;12;N;x0,3,12,20 r1,4,5,6 u6,4,5,6 y1,11,5,6 n6,11,5,6 p3,18,6,4
buddha;16;S-2;R0,0,16,4 y3,4,10,5 y5,9,6,6 Y6,15,4,2 y2,6,2,3 y12,6,2,3 41,4,2,8 413,4,2,8
bell;13;W-2;B0,0,1,20 B12,0,1,20 B0,20,13,2 y3,9,7,9 Y3,9,7,1 k6,7,1,2
conv;28;W;G0,6,28,3 x2,0,2,6 x13,0,2,6 x24,0,2,6 r2,9,5,5 y4,9,1,5 n11,9,5,4 r13,9,1,4 u20,9,5,5 w22,9,1,5
robot;14;N;G0,0,8,3 o3,3,3,9 o3,11,9,3 G11,8,2,4 34,14,1,1
gears;14;W-1;g0,2,8,8 G2,4,4,4 g7,9,7,7 G9,11,3,3 k3,5,2,2
boiler;15;W-1;R0,2,15,14 G2,0,2,2 G11,0,2,2 x4,4,7,6 25,5,5,3 G6,16,3,8 g11,12,2,2
crates;18;W;b0,0,8,8 B0,0,8,1 B0,7,8,1 b9,0,8,8 B9,7,8,1 t4,8,8,8 B4,15,8,1
barrel;17;W;b0,0,8,10 G0,2,8,1 G0,7,8,1 b9,0,8,10 G9,2,8,1 G9,7,8,1 b4,10,8,9 G4,12,8,1
wine;18;W;B0,0,18,22 R1,2,3,3 R5,2,3,3 R9,2,3,3 R13,2,3,3 N1,9,3,3 N5,9,3,3 R9,9,3,3 N13,9,3,3 R1,16,3,3 R5,16,3,3 N9,16,3,3 R13,16,3,3
forkl;18;W;y4,3,9,7 k4,10,1,8 k11,10,1,8 k4,18,8,1 G14,2,1,17 G14,3,4,1 x4,0,4,4 x10,0,4,4
turbine;24;W;g0,0,24,3 W2,3,20,11 u4,5,16,7 g8,14,8,2 319,12,1,1
servers;13;W-1;k0,0,13,22 G1,2,11,3 G1,7,11,3 G1,12,11,3 G1,17,11,3 32,3,1,1 34,8,1,1 32,13,1,1 36,18,1,1 38,3,1,1
crops;18;W;b0,0,18,4 n1,4,3,8 n6,4,3,9 n11,4,3,7 r2,8,1,1 r7,10,1,1 r12,7,2,2 N15,4,2,6
cow;18;W-2;w2,5,13,7 k4,8,4,3 k10,6,3,4 w14,8,4,5 i16,8,2,2 k16,11,1,1 k3,0,2,5 k12,0,2,5
hay;14;S;y0,0,14,7 Y0,2,14,1 Y0,5,14,1 y3,7,8,6 Y3,9,8,1
chick;12;W;w1,1,5,5 r5,6,2,1 y6,4,1,1 w7,0,4,4 r10,4,1,1
millst;17;W;g0,0,17,4 W2,4,13,4 B7,8,2,14 c4,8,3,2
lens;14;W-2;G4,0,6,6 L2,6,10,12 L5,6,4,12 G2,18,10,2
radio;15;T4;b0,7,15,2 B1,0,1,7 B13,0,1,7 k6,9,9,7 37,13,1,1 310,13,1,1 y12,11,2,2 G2,0,4,5
carp;28;N;u0,3,28,6 U0,3,28,1 u6,9,15,5 l8,9,5,4 l14,9,5,4 x3,0,6,5 x19,0,6,5 y26,5,2,2
carr;28;N;r0,3,28,6 R0,3,28,1 r6,9,15,5 l8,9,5,4 l14,9,5,4 x3,0,6,5 x19,0,6,5 y26,5,2,2
lift;18;W;G0,0,2,22 G16,0,2,22 y2,11,14,2 u3,13,12,5 l5,18,8,3
tools;14;W;B0,7,14,1 B0,0,1,20 B13,0,1,20 B0,19,14,1 G2,11,1,7 r2,10,1,3 G5,12,4,1 y5,10,1,5 G10,10,3,3 r1,1,6,5 G8,1,5,4
gaspmp;9;W-2;r0,0,9,16 w1,9,7,4 k2,10,5,2 G8,3,1,9
billi;24;W;B2,0,2,6 B20,0,2,6 b0,6,24,3 n1,9,22,1 r6,10,2,2 y12,10,2,2 w17,10,2,2
chess;12;T2;b0,7,12,1 B5,0,2,7 w3,8,1,3 k6,8,1,4 w8,8,1,2 B0,0,3,5
swing;16;C;G0,0,1,18 G15,0,1,18 G0,18,16,1 y5,6,1,12 y10,6,1,12 r4,5,8,1
slide;20;C;G0,0,1,14 G4,0,1,14 r0,14,6,1 y6,10,3,3 y9,7,3,3 y12,4,3,3 y15,1,4,3
ballp;20;C;u0,0,20,3 r1,3,3,3 y5,3,3,3 n9,3,3,3 p13,3,3,3 r16,3,3,3 y3,5,3,2 i11,5,3,2
cauld;12;W-2;x1,0,10,8 x0,7,12,2 n2,9,8,1 43,10,6,8 23,0,5,1
throne;12;T;y0,0,12,6 r2,5,8,1 Y0,6,3,14 y1,6,10,12 r3,7,6,9
cannon;17;W;b2,0,6,6 k4,5,12,4 x3,0,4,4
sarco;20;S;y0,0,20,7 Y0,0,20,1 u3,3,3,2 r9,3,3,2 u15,3,3,2 y2,7,16,2
bricks;14;W;R0,0,14,4 r1,1,3,2 r6,1,3,2 r10,1,3,2 R2,4,10,4 r4,5,3,2
cement;14;W;G1,0,2,3 G11,0,2,3 o2,3,10,9 x9,6,4,4 Y3,7,5,2
ladder;6;N;b0,0,1,25 b5,0,1,25 b0,5,6,1 b0,10,6,1 b0,15,6,1 b0,20,6,1
pipes;16;W;g0,18,16,2 G4,0,2,18 G11,0,2,18 r2,9,6,1 r9,12,6,1 L4,12,2,2
cans;14;W;G0,0,14,1 G0,8,14,1 G0,16,14,1 r1,1,3,5 y5,1,3,5 n9,1,3,5 n1,9,3,5 r5,9,3,5 o9,9,3,5
telesc;10;S;G4,0,1,10 G2,0,1,4 G7,0,1,4 u1,10,8,3 k0,10,2,3
printer;11;W;w0,0,11,12 G1,8,9,2 w2,12,7,3 38,10,1,1
meet;24;T5;b0,7,24,2 B3,0,2,7 B19,0,2,7 w6,9,3,1 k14,9,5,3 G1,0,4,5 G9,0,4,5
cooler;6;S;W0,0,6,9 l1,9,4,7 51,14,4,1
vend;11;S;u0,0,11,21 l1,8,7,11 r2,9,2,3 y5,9,2,3 n2,14,2,3 o5,14,2,3 k2,3,6,3 39,14,1,1
suitc;11;S;R0,0,6,9 G2,9,2,4 U7,0,4,6 G8,6,2,3
plane2;20;S;w0,8,20,1 11,9,18,10 G9,0,2,8
trophy;13;S;b0,0,13,12 l1,5,11,6 y2,6,3,4 y6,6,2,3 y10,6,2,4 y4,13,4,5
snowg;13;W;G0,4,13,3 r1,7,4,4 w7,7,5,3 x1,0,2,4 x10,0,2,4
camera;11;W-1;G4,0,1,11 G1,0,1,3 G8,0,1,3 k0,11,8,6 l8,12,3,4 32,17,1,1
loom;16;T4;B4,0,1,18 B15,0,1,18 B4,18,12,1 r5,8,10,3 y5,11,10,2 u5,13,10,3 B0,0,4,5
pottery;11;W-2;G2,0,7,5 g0,5,11,1 o3,6,5,5 o4,11,3,1
anvil;16;W-1;G2,0,5,4 G0,4,9,3 R10,0,6,10 211,3,4,5
petri;14;W;l0,0,14,20 G0,0,14,1 e2,2,3,8 e6,2,3,12 e10,2,3,6 53,14,8,1
incub;13;W;w0,0,13,8 l1,8,11,6 s4,8,5,2 w3,8,2,2
coffin;0;N;x0,0,1,1");
            Rm(@"living;客厅;D9B98C;8A5F42;sofa tv xtree lampf rug plant armch hearth aquar
bedroom;卧室;A9BCD8;8A5F42;bed wardr lampf plant mirror desk rug
bedroomr;主卧;DCB6B0;7A5038;bedr wardr mirror crib lampf plant
kids;儿童房;B9DCCB;9A7452;bunk toys teddy globe desks slide
kitchen;厨房;E8DCC0;A79A8C;stove sink fridge table goods
dining;餐厅;E0B890;7A5038;feast plant lampf table hearth
bathr;浴室;BFDCE6;8FA6B8;toilet bath sink shower washer
study;书房;B79A7A;6B4532;shelf desk globe armch lampf books
attic;阁楼;A98764;6B4532;crates telesc teddy sew ladder paint
garage;车库;A9B0BE;6C738A;carp tools crates carr
cellar;储藏室;8D7B70;5B4A48;crates cans barrel washer ladder
wine;酒窖;7D6058;4E3A38;wine barrel wine stool
boiler;锅炉房;7C7F92;4C5068;boiler pipes tools boiler
hallw;门厅;D8C8A8;8A5F42;plant paint bench2 mirror suitc
cafe;咖啡厅;C9A27C;6B4532;coffee cafet cafet pastry plant
bakery;面包房;F0D8B0;A77F58;pastry oven till table
restau;餐厅堂食;D9A08A;7A4438;table table feast bar plant
hotpot;火锅店;C97864;6B3834;hotpot hotpot till hotpot
sushi;寿司店;CFE0D8;8A6B50;sushi sushi aquar bar
barroom;酒吧;6B5478;3E3350;bar stool mic billi guitar
backk;后厨;D5DCE4;8C98A8;stove oven sink fridge stove
shop;便利店;E6EEF4;B4BDCB;till goods freezer vend goods
market;超市;EAF0E4;B9C2C8;fruit goods freezer goods till fruit
clothes;服装店;E8D0DC;A88A9A;cloth manneq mirror cloth till
toyshop;玩具店;FBE3B0;B98A62;toys teddy till toys xtree
flower;花店;CFE4C6;8E9A78;flowr plant flowr till plant
barber;理发店;D3E2EE;7A8AA6;barber mirror barber pole till
pets;宠物店;D7E8D0;9A8A72;cage aquar cage till teddy
pharm;药房;E8F6F2;A6BEBE;drugs counter drugs drugs
bank;银行大厅;D9CDB0;8A7A60;counter plant counter benchw flag
vault;金库;8A93A8;525A74;safe gold safe gold
post;邮局;E6D6B8;8A6A50;mailr counter parcel mailr
cinema;放映厅;4A3E5E;2E2844;screen seats seats
arcade;游戏厅;5A4A86;352E5C;arcade arcade dance arcade vend
ktv;歌厅;6A3E6E;3A2848;sofa tv mic dance sofab
gym;健身房;C5D2DE;5E6880;tread bench weights tread mirror
pool;游泳馆;BFE4EE;7FA6BE;pool benchw pool
laundry;洗衣房;D6E6F0;93A6BA;washer washer washer benchw counter
hard;五金店;D8C49A;7F6A50;tools cans counter tools ladder
books;书店;CDB08A;6B4532;books books till armch books
class;教室;DCE6C8;9A7A58;board desks desks desks globe
music;音乐教室;E4D0B4;8A5F42;piano guitar mic desks
art;美术室;EFE4D2;A08A70;easel easel vase pottery paint
lab;实验室;DDE8F0;8E9CB4;labt micro servers labt petri
lectur;阶梯教室;D2C6B0;7A6248;board seats seats podium
library;图书馆;C2A27E;6B4532;books desks books desk books
canteen;食堂;ECE2C4;A89A80;table counter table table vend
museum;展厅;E6E0D2;9A8E7C;dino vase paint armor sarco
gallery;美术馆;F2F0EA;B0A89A;paint vase paint paint benchw
ward;病房;DCEEF0;9FB6BE;hbed monitor hbed plant hbed
surgery;手术室;C6E2DE;84A29E;hbed monitor labt hbed
xray;放射科;AEBFD2;6A7A94;xray monitor desk
waiting;候诊厅;E4EEEA;A0B0B0;benchw plant counter benchw cooler
dental;牙科;DDF0F4;94AEBC;dental monitor sink dental
baby;新生儿科;F6DEE4;BFA0AA;incub incub crib monitor
police;警务大厅;C4D0E4;6A7896;counter desk lockers benchw flag
jail;看守间;9098AC;565E78;bars benchw toilet bars
firehall;消防车库;D6C2B4;7A7480;firetr firep lockers
dorm;值班宿舍;BCC8D8;7A6A60;bunk bunk lockers desk
office;办公室;D4DCE6;8590A8;desk desk printer desk cooler plant
meeting;会议室;C8D4E2;707C98;meet board plant cooler
boss;总裁室;BFA684;5E4434;desk sofab paint trophy globe
court;法庭;C8AE86;6B4C36;podium scales benchw flag seats
hall;市政大厅;E0D4BC;9A8468;counter flag benchw podium xtree
theater;剧场;5E3444;3A2230;stage seats seats
backst;后台;8A7480;54465A;mirror cloth mirror crates mic
arena;球馆;E2C08E;B87E4A;hoop benchw trophy hoop
observ;观测室;3E4A78;2A3258;scope desk servers globe
lobby;酒店大堂;E6CFA4;8E5E48;counter sofa suitc xtree plant
hotel;客房;D8C2B0;7E5A4C;bed tv lampf bath
station;候车厅;D6DEE4;8894A6;ticket benchw gate vend benchw
platf;站台;C2CCD8;6C7890;benchw vend ticket benchw
church;礼拜堂;BFB4C8;6E5A68;altar stained pew pew piano stained
belfry;钟楼;A89CB0;5E5064;bell ladder
temple;佛殿;C06A54;6E3834;buddha bell rug vase
factory;玩具车间;CBD0D8;6E7488;conv robot gears conv
machine;机加工;B8BEC8;5E6478;gears lift robot anvil
storage;仓库;BDB4A6;6E685E;crates forkl parcel crates cans
power;发电机房;B4C0CC;5A6478;turbine pipes turbine servers
server;机房;4A5678;2C3450;servers servers servers desk
control;控制室;8894B0;4C5674;desk monitor servers radio desk
green;温室;BFE6D0;7A8A5A;crops crops flowr crops
barn;牛棚;B8845C;7E6A48;cow hay cow chick
silo;粮仓;C8A060;8A6A40;hay crates hay
mill;磨坊;C9B08A;7A5E42;millst crates millst ladder
lens;灯室;F4E6B8;7A8298;lens telesc
radio;电台;A8B4CC;5A6484;radio mic servers sofab
tower;塔台;9CC4DC;4E6480;radio desk radio telesc
build;施工层;8E8A88;6C6866;bricks cement ladder bricks tools
repair;修车间;AEB6C2;5E667C;lift tools carr gaspmp
parking;停车层;8E96A8;565E74;carp carr carp
throne;王座厅;9A6A78;5E3E50;throne armor flag armor feast
armory;军械库;8A8490;504A5C;armor cannon armor crates
dungeon;地牢;6C6A78;3E3C4C;bars sarco barrel bars
witch;魔药房;6A5A86;3C3258;cauld shelf globe cauld
secret;秘密实验室;5E7A94;344A66;petri robot servers labt
shelter;避难所;8A8E7C;54584C;bunk cans radio cans
studio;演播室;5A6A92;343E64;camera sofa camera mic lampf
nurse;幼儿活动室;FBE8C0;C09A74;ballp slide toys teddy crib
spa;温泉浴场;D2B8A0;8A6E5C;bath bath plant shower
chessr;棋牌室;C8B088;7A5C40;chess chess chess cooler
snowm;装备间;B9CCE2;6A7C9A;snowg lockers tools snowg
weave;织造坊;DCC0A0;7E5C46;loom sew loom cloth
clay;陶艺坊;D8B094;80583F;pottery oven pottery vase
smith;铁匠铺;8A6A60;4E3C3C;anvil tools anvil barrel
chicken;鸡舍;D8B880;8A6E46;chick hay chick
depart;候机厅;CFE0EC;8090AA;plane2 benchw suitc benchw gate
elf;精灵工坊;B8D8A8;8A5A44;toys conv xtree sew teddy".Replace("bench2", "benchw"));
            Bd(@"农舍;v9r2;60-84;1-2;1;wood;gable;-;r;H;living kitchen;bedroom kids attic;cellar wine
谷仓;v7;64-90;1-2;0;barnr;barn;-;r;5-19;barn chicken;silo;-
温室;v5p1;60-96;1-1;0;glass;arc;flower;r;7-18;green;-;-
风车磨坊;v4t2;40-48;2-3;1;plastw;blades;bread;r;7-18;mill;mill attic;cellar
水塔;v3i3;30-34;2-3;0;metal;tank;-;m;0-24;control;storage;-
独栋小楼;r9v2;66-96;2-3;1;plasty;gable;-;-;H;living kitchen dining garage;bedroom bedroomr kids study bathr attic;cellar boiler wine laundry
联排住宅;r9d1;48-62;3-3;1;brickr;gable;-;-;H;living kitchen;bedroom study bathr kids;cellar laundry
别墅;r5t1;100-130;2-3;2;plastw;gable;-;a;H;living dining kitchen garage;bedroomr study bathr kids music gym;wine cinema pool cellar
公寓楼;r8d5c1;76-104;4-6;2;brickb;flat;bed;-;H;hallw laundry shop;living bedroom kitchen bathr kids study;parking boiler shelter
高层住宅;r4d7;70-92;6-7;2;concr;flat;bed;-;H;hallw shop;living bedroom kitchen bathr bedroomr study;parking boiler
学生宿舍;p4r1;80-110;3-5;1;plastb;flat;bed;-;H;hallw canteen;dorm study laundry;boiler chessr
咖啡馆;c8d3t3p1;50-72;1-2;1;brickr;awn;cup;a;7-22;cafe;cafe books;cellar
面包店;c7r3v1;48-64;1-2;1;plasty;awn;bread;c;6-20;bakery;living bedroom;backk
餐厅;c7d3t2;64-90;1-3;1;brickb;flat;fork;c;10-23;restau;restau dining;backk wine
火锅店;c5d2;62-86;1-3;1;brickr;pagoda;flame;c;10-24;hotpot;hotpot ktv;backk
寿司店;c5d2;54-74;1-2;1;wood;pagoda;fish;c;11-22;sushi;sushi;backk
酒吧;c5d3t1;56-76;1-2;1;dark;flat;note;s;17-26;barroom;barroom;wine barroom
便利店;c7r5d4i2;50-66;1-2;0;concr;sign;P;a;0-24;shop;office storage;-
超市;c6r3;100-140;1-2;1;plastg;flat;tree;a;8-22;market market backk;clothes market;parking storage
百货商场;c5d6;110-140;4-6;2;glass;garden;shirt;s;10-22;clothes toyshop pharm;clothes toyshop cafe cinema arcade books restau;market parking
书店;c6p2t1;52-74;1-3;1;brickg;awn;book;a;9-22;books;books cafe;books
花店;c6r2;46-60;1-2;0;plastp;awn;flower;a;8-20;flower;living flower;-
玩具店;c6t2;54-76;1-3;1;plasty;awn;star;k;9-21;toyshop;toyshop elf;storage
服装店;c6d3;54-78;1-3;1;plastp;flat;shirt;s;10-22;clothes;clothes weave;storage
理发店;c6r3;46-60;1-2;0;plastb;awn;scissor;a;9-20;barber;barber spa;-
宠物店;c5r2;54-70;1-2;0;plastg;awn;paw;a;9-20;pets;pets dental;-
药店;c5r3p2;48-62;1-2;1;plastw;awn;cross;d;8-23;pharm;office storage;storage
银行;c4d5p2;80-110;2-4;2;marble;colum;coin;s;9-17;bank;office meeting boss;vault vault
邮局;p5c4v1;62-86;1-2;1;brickg;flat;mail;p;8-18;post;office storage;storage
电影院;c4d3;90-120;2-3;1;dark;sign;film;s;12-25;hallw arcade;cinema;cinema
游戏厅;c4d2;60-84;1-2;1;dark;sign;ball;-;11-24;arcade;arcade ktv;arcade
歌厅;c4d2;60-84;2-3;1;dark;sign;note;s;14-26;lobby;ktv;ktv
健身中心;c4r3d2;72-100;2-3;1;concr;flat;ball;t;6-23;gym;gym spa arena;pool
洗衣店;r4c4;46-60;1-2;0;plastb;awn;shirt;a;8-22;laundry;living;-
五金店;c4i3v2;52-70;1-2;1;brickg;awn;gear;a;8-19;hard;storage;storage
酒店;d6c3t5;84-116;4-7;2;plasty;flat;bed;s;0-24;lobby restau;hotel hotel hotel spa meeting;pool parking backk
青年旅舍;t5p1;60-80;2-3;1;wood;gable;bed;-;0-24;lobby cafe;dorm;chessr laundry
棋牌社;r3c2;50-66;1-2;1;wood;pagoda;star;-;9-23;chessr;chessr;chessr
小学;p7r2;110-140;2-4;1;brickr;clock;book;s;7-17;class canteen;class music art library;arena storage
幼儿园;p5r4;80-106;1-2;0;plasty;gable;sun;a;7-17;nurse;nurse music;-
大学;p5;110-140;3-5;2;stone;clock;book;l;7-22;lectur hallw;lab library lectur office;lab server
图书馆;p5t1;84-116;2-4;2;marble;colum;book;s;8-21;library;library study;library books
博物馆;p4t5;100-136;2-3;2;marble;dome;star;g;9-18;museum;gallery museum;museum vault
美术馆;p3t4d2;80-110;2-3;1;plastw;flat;sun;s;9-18;gallery;gallery art;gallery
医院;p6d3;110-140;4-6;2;plastw;heli;cross;d;0-24;waiting pharm;ward surgery baby office ward;xray parking
牙科诊所;c3p3r2;54-72;1-2;0;plastb;flat;tooth;d;9-19;waiting dental;dental;-
警察局;p5d2;80-106;2-3;1;concr;siren;star;p;0-24;police;office meeting control;jail
消防站;p5i2;84-110;2-3;0;brickr;siren;flame;f;0-24;firehall;dorm gym canteen;-
市政厅;p4d2;104-136;2-4;1;marble;clock;flag;s;9-17;hall;office meeting court;storage
法院;p3d2;92-120;2-3;1;marble;colum;flag;s;9-17;hallw court;court office;jail
剧院;t3d3p2;100-130;2-3;1;stone;dome;note;s;14-24;theater;music backst;backst
体育馆;p4r1;110-140;1-2;1;concr;arc;ball;t;7-22;arena;gym;pool
天文台;p2t3v1;60-80;2-3;1;concr;scope;star;l;16-30;hallw museum;observ;server
火车站;d4p3i1;116-140;2-3;1;stone;clock;train;p;5-25;station;cafe office;platf
地铁站;d9c5p4r2;50-70;1-1;2;glass;arc;metro;p;5-25;station;-;station platf
机场航站楼;i2p2;120-140;2-3;1;glass;tower;plane;p;0-24;depart;depart shop tower;parking
教堂;t4v3p2r2;64-90;2-2;1;stone;spire;-;n;6-22;church;belfry;dungeon wine
寺庙;t5v2;70-100;1-2;1;templ;pagoda;-;n;5-20;temple;library temple;cellar
城堡;t4v1;100-136;3-5;2;stone;battle;flag;g;0-24;throne armory;bedroomr library dining witch;dungeon wine
玩具工厂;i7;110-140;1-3;1;brickr;saw;gear;m;6-22;factory;factory office machine;storage boiler
机械厂;i6;110-140;1-2;1;metal;saw;gear;m;6-22;machine;control office;boiler
仓库;i6;90-130;1-2;1;metal;arc;-;m;6-22;storage;storage office;storage
发电站;i4;100-130;2-3;2;concr;stack;flame;m;0-24;power;control power;power boiler
数据中心;i3d2;84-110;2-4;2;dark;dish;gear;l;0-24;server control;server;server
修车厂;i4c2r1;76-100;1-2;0;brickg;flat;gear;m;8-19;repair;office;-
加油站;i3v2r2;80-104;1-1;0;metal;canopy;gas;m;0-24;repair shop;-;-
停车楼;d3c2;90-120;3-5;2;concr;flat;P;g;0-24;parking;parking;parking
建筑工地;i4d3r1;84-120;3-6;1;frame;crane;-;m;7-18;build;build;build
写字楼;d9i1;80-116;5-7;2;glass;heli;gear;s;8-20;hallw cafe;office office meeting boss;parking server
电视台;d3;84-110;4-6;1;glass;dish;film;s;0-24;hallw;studio radio office control;server
电台小屋;v2t2;46-60;1-2;1;wood;dish;note;-;6-24;radio;radio;shelter
灯塔;t3v2;32-38;4-6;1;lightb;light;-;g;0-24;hallw;bedroom study lens;cellar
滑雪小屋;t6v2;70-96;2-3;1;wood;gable;tree;t;7-23;snowm lobby;hotel cafe dining;spa
温泉馆;t5v2;80-110;1-2;1;wood;pagoda;flame;a;9-24;spa;spa restau;pool
铁匠铺;v3t2;50-66;1-1;1;stone;gable;gear;m;7-19;smith;-;cellar
手工作坊;t4c2v1;60-84;1-2;1;wood;gable;star;a;8-19;clay weave;weave art;storage
精灵工坊;t4v2;64-90;2-3;2;elfw;gable;star;k;0-24;elf;elf kids;elf secret
女巫小屋;v2t1;46-58;2-2;1;dark;gable;-;n;0-24;witch;bedroom study;secret
");
            P(CityMore.Pieces); Rm(CityMore.Rooms); Bd(CityMore.Blds);
            P(@"长椅;18;N;b0,5,18,2 b0,9,18,2 G2,0,1,9 G15,0,1,9
邮筒;8;N;r0,3,8,13 R0,3,8,1 k2,11,4,1 G3,0,2,3 r1,16,6,1
电话亭;12;N;r0,0,12,26 l2,4,8,16 R2,9,8,1 R2,14,8,1 w2,22,8,2
公交站;34;N;G1,0,1,22 G32,0,1,22 u0,22,34,3 l3,5,20,15 b5,5,14,1 k25,6,6,14 125,8,6,10
红绿灯;7;N;G3,0,1,20 k1,18,5,12 32,27,2,2 y2,23,2,2 n2,19,2,2
消防栓;7;N;r1,0,5,8 r0,4,7,2 y2,8,3,1
垃圾桶;8;N;N0,0,8,10 n0,10,8,2 w3,4,2,2
旗杆;12;N;G0,0,1,40 r1,31,11,8 y3,34,2,2
喷泉;30;N;W0,0,30,5 l2,4,26,1 W13,5,4,8 511,13,8,1 412,5,2,10 418,5,2,10 414,13,3,8
雕像;14;N;g0,0,14,7 G1,6,12,1 W4,7,6,9 W5,16,4,5 W10,12,2,7
热饮摊;34;N;b2,0,30,10 t2,10,30,1 B2,11,1,14 B31,11,1,14 r0,25,34,4 w4,25,4,4 w12,25,4,4 w20,25,4,4 w28,25,4,4 G8,11,6,5 49,16,4,8 o20,11,4,3
报刊亭;26;N;N0,0,26,22 l3,9,20,9 r3,3,4,5 y9,3,4,5 u15,3,4,5 n0,22,26,3 w8,23,10,1
秋千架;26;N;G0,0,1,22 G25,0,1,22 G0,22,26,1 y6,7,1,15 y10,7,1,15 r5,6,7,1 y15,5,1,17 y19,5,1,17 u14,4,7,1
滑梯;30;N;G2,0,1,20 G7,0,1,20 u0,20,9,2 r9,16,5,4 r14,11,5,5 r19,6,5,5 r24,1,6,5
凉亭;44;N;R4,0,2,22 R38,0,2,22 R13,0,1,22 R30,0,1,22 b8,5,28,2 n0,22,44,3 N4,25,36,3 n10,28,24,3 y20,31,4,3
路牌;14;N;G6,0,1,20 n0,15,13,4 u2,10,12,4 w2,17,8,1 w4,12,7,1
自行车;18;N;x0,0,7,7 W2,2,3,3 x11,0,7,7 W13,2,3,3 r4,5,10,1 r6,8,6,1 k4,9,4,1 G12,5,1,6 k11,11,4,1
电线杆;18;N;B8,0,2,46 B0,40,18,2 B3,34,12,1 l1,42,2,2 l15,42,2,2
储物雪堆;26;N;W0,0,26,4 w2,4,22,4 w6,8,14,4 w10,12,6,2 G19,6,1,14 r17,18,5,1
水井;18;N;g0,0,18,8 G0,4,18,1 B1,8,1,12 B16,8,1,12 R0,20,18,2 R3,22,12,2 b8,12,3,4
稻草人;18;N;b8,0,2,10 r5,8,8,8 b0,14,18,1 y6,16,6,6 t3,21,12,2 t6,23,6,3
太阳能板;28;N;G6,0,2,8 G20,0,2,8 U0,8,28,8 u1,9,8,3 u10,9,8,3 u19,9,8,3 u1,13,8,2 u10,13,8,2
变电箱;14;N;g0,0,14,15 G2,2,4,11 G8,2,4,11 y9,8,2,3
路障;20;N;o0,6,20,4 w3,6,4,4 w12,6,4,4 G2,0,1,6 G17,0,1,6 32,10,2,2
投递柜;30;N;y0,0,30,20 Y1,1,6,5 Y8,1,6,5 Y15,1,6,5 Y22,1,7,5 Y1,7,6,5 k8,7,13,11 110,10,9,6 Y22,7,7,5 Y1,13,6,5 Y22,13,7,5
充电桩;10;N;w0,0,8,17 n1,10,6,5 32,12,2,2 k8,4,2,8
墓碑;24;N;g0,0,8,10 g1,10,6,2 G3,5,2,4 G2,7,4,1 g14,0,9,8 g15,8,7,2 r9,0,3,2
圣诞花环门;30;N;n0,0,4,24 n26,0,4,24 n2,22,26,5 r13,20,4,4 61,5,1,1 62,12,1,1 61,19,1,1 67,24,1,1 621,24,1,1 627,18,1,1 628,10,1,1 627,4,1,1
瞭望台;26;N;b2,0,2,34 b22,0,2,34 b4,10,18,1 b4,20,18,1 b0,34,26,2 b0,36,1,7 b25,36,1,7 b2,36,22,1 R0,46,26,3 R5,49,16,3 b2,36,1,10 b23,36,1,10
集装箱;44;N;u0,0,44,15 U4,1,1,13 U10,1,1,13 U16,1,1,13 U22,1,1,13 U28,1,1,13 U34,1,1,13 U40,1,1,13 o6,16,38,14 Y12,17,1,12 Y20,17,1,12 Y28,17,1,12 Y36,17,1,12
篮球架;16;N;G12,0,2,26 w5,22,8,10 r2,23,6,1 W3,19,4,4 r7,25,4,4
船坞小船;40;N;b4,3,32,6 B6,1,28,2 w0,9,40,1 G18,10,1,28 w20,14,12,20 r8,10,8,5", Street);
            P(@"轿车;30;N;r0,3,30,6 R0,3,30,1 r6,9,17,6 l8,9,6,5 l15,9,6,5 x4,0,6,6 g6,2,2,2 x20,0,6,6 g22,2,2,2 y28,6,2,2
出租车;30;N;y0,3,30,6 Y0,3,30,1 y6,9,17,6 l8,9,6,5 l15,9,6,5 k12,15,5,2 k2,6,2,1 k6,6,2,1 k10,6,2,1 x4,0,6,6 g6,2,2,2 x20,0,6,6 g22,2,2,2 L28,6,2,2
公交车;56;N;e0,4,56,20 E0,4,56,2 l3,13,8,7 l13,13,8,7 l23,13,8,7 l33,13,8,7 l45,9,9,11 w0,22,56,1 x8,0,7,7 g10,2,3,3 x40,0,7,7 g42,2,3,3 L54,7,2,2
卡车;50;N;c0,5,34,20 r2,9,30,3 u35,4,14,14 l41,10,7,6 G0,3,50,2 x6,0,7,7 g8,2,3,3 x38,0,7,7 g40,2,3,3 L48,6,2,2
警车;30;N;w0,3,30,6 U0,3,30,3 w6,9,17,6 l8,9,6,5 l15,9,6,5 312,15,5,2 x4,0,6,6 g6,2,2,2 x20,0,6,6 g22,2,2,2 L28,6,2,2
救护车;38;N;w0,4,38,16 r0,8,38,2 r10,11,3,7 r8,13,7,3 l29,11,8,7 330,20,5,2 x6,0,6,6 g8,2,2,2 x27,0,6,6 g29,2,2,2 L36,6,2,2
消防车;50;N;r0,4,50,14 R0,4,50,2 l40,11,8,6 w3,11,30,1 g2,18,32,2 g4,20,30,1 342,18,5,2 x7,0,7,7 g9,2,3,3 x37,0,7,7 g39,2,3,3 L48,6,2,2
铲雪车;42;N;o6,4,26,8 Y6,4,26,1 o20,12,12,9 l24,13,7,6 324,21,4,2 G34,0,3,12 y37,0,3,13 x9,0,7,7 g11,2,3,3 x24,0,7,7 g26,2,3,3
快递三轮;30;N;y0,4,18,14 k3,9,12,4 G18,4,10,2 k19,7,5,2 G26,4,1,9 x2,0,6,6 x22,0,6,6
摩托车;22;N;x0,0,7,7 g2,2,3,3 x15,0,7,7 g17,2,3,3 r5,5,11,3 k4,8,7,2 G15,7,1,5
自行车客;20;N;x0,0,7,7 W2,2,3,3 x12,0,7,7 W14,2,3,3 n4,5,11,1 k4,8,4,1 G13,6,1,6
马拉雪橇;52;N;B2,2,24,2 y0,0,28,1 r3,4,20,7 b32,6,14,6 b44,10,5,7 k47,14,1,1 B33,0,2,6 B43,0,2,6 G26,7,8,1
双层巴士;52;N;r0,4,52,32 R0,19,52,2 l3,22,8,8 l14,22,8,8 l25,22,8,8 l36,22,8,8 l3,9,8,8 l14,9,8,8 l25,9,8,8 l42,9,8,9 x8,0,7,7 g10,2,3,3 x37,0,7,7 g39,2,3,3 L50,7,2,2
垃圾车;44;N;N0,4,28,18 n2,6,24,14 g0,8,3,12 w29,4,14,13 l35,10,7,6 x6,0,7,7 g8,2,3,3 x31,0,7,7 g33,2,3,3 L42,6,2,2", Cars);
            P(@"客机;60;N;w4,6,48,8 W4,6,48,2 u4,10,46,1 w0,12,7,10 r0,17,5,5 l46,10,4,2 g20,2,14,4 l12,11,1,1 l16,11,1,1 l20,11,1,1 l24,11,1,1 l28,11,1,1 l32,11,1,1 l36,11,1,1 324,1,2,1
直升机;36;N;r12,4,18,11 l23,7,7,6 r0,10,13,3 G0,9,2,8 G12,1,18,1 G15,2,1,2 G26,2,1,2 G20,15,1,3 k8,18,26,1
热气球;28;N;r2,20,24,20 y7,20,4,20 y17,20,4,20 r6,40,16,4 r6,16,16,4 b9,0,10,7 G9,7,1,10 G18,7,1,10 213,9,2,4
鸟群;34;N;k0,8,3,1 k3,7,2,1 k5,8,3,1 k10,14,3,1 k13,13,2,1 k15,14,3,1 k22,4,3,1 k25,3,2,1 k27,4,3,1
无人机;18;N;k6,4,6,4 G0,8,18,1 k0,9,6,1 k12,9,6,1 t6,0,6,4 38,7,1,1
飞艇;64;N;c4,8,56,14 c0,11,64,8 r4,14,56,2 b22,3,18,5 l25,4,3,3 l31,4,3,3 r0,8,8,4 r0,18,8,4
滑翔伞;30;N;o0,20,30,3 r3,23,24,3 G4,8,1,12 G25,8,1,12 G10,8,8,1 u13,2,4,7 s13,9,4,4
飞碟;34;N;g0,5,34,4 G6,3,22,2 l11,9,12,6 n15,10,4,4 63,6,2,1 610,6,2,1 617,6,2,1 624,6,2,1 630,6,2,1", Fly);
        }
    }
}
