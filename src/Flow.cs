// 状态转移方程：先定“长期占比”和“相邻程度”，再反解出转移矩阵，保证占比准确、变化平缓
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public static class Flow
    {
        // 21 种场景：0-6 城乡街区（顺序同 CityData.Districts），7-12 自然场景，13-20 大型地形（见 Giant.cs）
        public static readonly string[] Names = { "乡村", "住宅区", "商业街", "公共区", "工业区", "市中心", "景区", "针叶林", "白桦林", "雪山", "冰湖", "雪原", "温泉谷", "大江", "大海", "大湖", "大峡谷", "高山", "冰川", "沼泽", "沙漠" };
        public const int N = 21, City = 7, Giant = 13;
        /// 热闹程度 ρ：0 是无人雪山，1 是市中心
        public static readonly double[] Rho = { 0.42, 0.65, 0.85, 0.74, 0.68, 1.00, 0.50, 0.08, 0.20, 0.00, 0.12, 0.15, 0.30, 0.45, 0.40, 0.30, 0.10, 0.05, 0.00, 0.22, 0.15 };
        /// 长期占比 π*（%）：大型地形 20，自然 28，乡村景区 16，城市 36
        public static readonly double[] Share = { 10, 9, 8, 7, 5, 7, 6, 8, 5, 6, 4, 3, 2, 3, 3, 3, 2.5, 3, 2, 1.5, 2 };
        // 状态 = 场景 + 行进方向（0 往城里走，1 往野外走）。到了深山老林（ρ≤0.1）必然转向进城，到了闹市（ρ≥0.85）必然转向出城
        public static int Turn(int scene, int dir) { return Rho[scene] <= 0.1 ? 0 : Rho[scene] >= 0.85 ? 1 : dir; }
        public static bool Exists(int scene, int dir) { return Turn(scene, dir) == dir; }
        public static string Key(int scene, int dir) { return "to." + scene + (dir == 0 ? ".in" : ".out"); }
        /// P(s→s') ∝ w(s')·A(s,s')·exp(-((ρ'-ρ)·方向 - δ)² / 2σ²)。δ 是每屏想推进的热闹程度，A 是相邻偏好；w 用迭代解出，使长期占比等于 π*
        const double Delta = 0.25, Sigma = 0.19, Same = 0.16;
        static double Near(int a, int b)
        {
            if (a == b) return a >= Giant ? 0 : Same; if (a > b) { int t = a; a = b; b = t; } if (a >= Giant) return 0; // 两片大型地形之间总隔着别的路段
            if (b >= Giant) { if (a == 4) return b == 13 || b == 14 ? 1.4 : 0.4; if (b == 17 && (a == 9 || a == 6) || b == 18 && a == 9 || b == 15 && (a == 6 || a == 10) || b == 19 && a == 10 || b == 14 && a == 5) return 1.5; if (b == 20 && (a == 10 || a == 12)) return 0.4; return 1; } // 江海边常有工厂和闹市，高山冰川接着雪山
            if (a == 4 && (b == 6 || b == 12 || b == 9)) return 0.3; // 工业区不挨着景区、温泉、雪山
            if (b == 9 && (a == 7 || a == 6)) return 1.5; if (a == 9 && (b == 10 || b == 12)) return 1.5; // 雪山边上常有森林、景区、冰湖、温泉
            if (a == 0 && (b == 8 || b == 11 || b == 10)) return 1.4; if (a == 7 && b == 8) return 1.4; return 1; // 乡村边上常有白桦林、雪原、冰湖
        }
        static double Kernel(int a, int dir, int b) { double d = (Rho[b] - Rho[a]) * (dir == 0 ? 1 : -1) - Delta; return Near(a, b) * Math.Exp(-d * d / (2 * Sigma * Sigma)); }

        /// 反解世界转移矩阵，下标 [场景*2+方向][下一场景]，单位 %
        public static double[][] World()
        {
            double[] w = new double[N], goal = new double[N]; double tot = 0; foreach (double s in Share) tot += s; for (int i = 0; i < N; i++) { w[i] = 1; goal[i] = Share[i] / tot; }
            double[][] p = null; double[] pi = null;
            for (int it = 0; it < 160; it++)
            {
                p = new double[2 * N][]; for (int a = 0; a < 2 * N; a++) { p[a] = new double[N]; if (!Exists(a / 2, a % 2)) continue; double z = 0; for (int b = 0; b < N; b++) z += p[a][b] = w[b] * Kernel(a / 2, a % 2, b); for (int b = 0; b < N; b++) p[a][b] /= z; }
                pi = Stationary(p, pi, 40); double[] m = Marginal(pi); for (int b = 0; b < N; b++) w[b] *= Math.Pow(goal[b] / Math.Max(1e-9, m[b]), 0.8);
            }
            foreach (double[] r in p) for (int b = 0; b < N; b++) { r[b] = Math.Round(r[b] * 100, 1); if (r[b] < 0.2) r[b] = 0; }
            return p;
        }
        public static double[] Marginal(double[] pi) { double[] m = new double[N]; for (int i = 0; i < 2 * N; i++) m[i / 2] += pi[i]; return m; }
        /// 平稳分布（幂迭代，取相邻两步平均以消除周期性）
        public static double[] Stationary(double[][] p, double[] start, int steps)
        {
            double[] x = start; if (x == null) { x = new double[2 * N]; for (int i = 0; i < 2 * N; i++) if (Exists(i / 2, i % 2)) x[i] = 1; }
            for (int k = 0; k < steps; k++)
            {
                double[] y = new double[2 * N]; double s = 0;
                for (int a = 0; a < 2 * N; a++) { double z = 0; for (int b = 0; b < N; b++) z += p[a][b]; if (z <= 0 || x[a] <= 0) continue; for (int b = 0; b < N; b++) if (p[a][b] > 0) y[b * 2 + Turn(b, a % 2)] += x[a] * p[a][b] / z; }
                for (int i = 0; i < 2 * N; i++) s += y[i] = (x[i] + y[i]) / 2; for (int i = 0; i < 2 * N; i++) y[i] /= s; x = y;
            }
            return x;
        }
        static double[] cum; static double sig;
        /// 当前生效的转移表（可能被用户改过）对应的平稳分布
        public static double[] Current() { double[][] p = new double[2 * N][]; for (int a = 0; a < 2 * N; a++) p[a] = Exists(a / 2, a % 2) ? D.Get(Key(a / 2, a % 2)).W : new double[N]; return Stationary(p, null, 500); }
        static void Refresh()
        {
            double h = 0; for (int a = 0; a < 2 * N; a++) if (Exists(a / 2, a % 2)) { double[] w = D.Get(Key(a / 2, a % 2)).W; for (int b = 0; b < N; b++) h = h * 1.000917 + w[b] * (a * 31 + b + 1); }
            for (int d = 0; d < City; d++) foreach (double w in Zone.Weights(d)) h = h * 1.000917 + w * (d + 3); if (cum != null && h == sig) return; sig = h; double[] pi = Current(); cum = new double[2 * N]; double s = 0; for (int i = 0; i < 2 * N; i++) cum[i] = s += pi[i]; Zone.Solve(pi);
        }
        /// 种子自带场景：由种子的散列按平稳分布解码。所以只记种子就能回到同一段路，随机开局也符合长期占比
        public static int Decode(uint seed) { Refresh(); return Raw(seed); }
        static int Raw(uint seed) { double u = new Rng(seed ^ 0x3C6EF372A5A5UL).U() * cum[2 * N - 1]; int i = 0; while (i < 2 * N - 1 && u >= cum[i]) i++; while (i > 0 && !Exists(i / 2, i % 2)) i--; return i; }
        /// 掷出下一个场景，再从本段种子派生的候选里挑第一个能解码成它的种子
        public static uint Next(uint seed, int state, Area from)
        {
            int b = D.Pick(Key(state / 2, state % 2)), want = b * 2 + Turn(b, state % 2); Rng r = new Rng(seed ^ 0x5EEDUL); uint c = 0, fit = 0; bool any = false; Refresh(); int area = b < City ? Zone.NextIn(b, Zone.Unit(state / 2, from == null ? 0 : from.Id), r) : -1; // 大区之内，再按亲疏程度挑具体地区
            for (int i = 0; i < 60000; i++) { c = (uint)(r.Next() >> 32); if (Raw(c) != want) continue; if (area < 0 || Zone.Decode(c, b) == area) return c; if (!any) { any = true; fit = c; } } return any ? fit : c;
        }

        /// 对称核 + 对角缩放：P(i→j) = u_i·K(i,j)·u_j / π_i，解出的矩阵长期占比恰好是 π，且满足细致平衡
        public static double[][] Balanced(double[] share, Func<int, int, double> k)
        {
            int n = share.Length; double tot = 0; foreach (double s in share) tot += s; double[] pi = new double[n], u = new double[n]; for (int i = 0; i < n; i++) { pi[i] = share[i] / tot; u[i] = Math.Sqrt(pi[i]); }
            for (int it = 0; it < 800; it++) for (int i = 0; i < n; i++) { double z = 0; for (int j = 0; j < n; j++) if (j != i) z += k(i, j) * u[j]; double d = k(i, i); u[i] = d < 1e-9 ? 0.5 * u[i] + 0.5 * pi[i] / z : (-z + Math.Sqrt(z * z + 4 * d * pi[i])) / (2 * d); }
            double[][] p = new double[n][]; for (int i = 0; i < n; i++) { p[i] = new double[n]; for (int j = 0; j < n; j++) { p[i][j] = Math.Round(u[i] * k(i, j) * u[j] / pi[i] * 100, 1); if (p[i][j] < 0.2) p[i][j] = 0; } }
            return p;
        }
        static double Bell(double d, double s) { return Math.Exp(-d * d / (2 * s * s)); }
        // 天气：晴 小雪 中雪 大雪 暴雪，每次基本只变一档
        public static readonly double[] SkyShare = { 14, 30, 32, 17, 7 };
        public static double[][] Sky() { return Balanced(SkyShare, delegate(int i, int j) { return i == j ? 0.35 : Bell(i - j, 0.72); }); }
        // 彩灯：按动静排队，安静的灯先过渡到柔和的，再到热闹的；从不原地重复
        static readonly double[] LightE = { 0, 3, 4, 1.6, 2, 0.8, 3.4 };
        public static double[][] Light(double[] share) { return Balanced(share, delegate(int i, int j) { return i == j ? 0 : Bell(LightE[i] - LightE[j], 1.5); }); }
        // 小孩：动静交替。能量差越大越容易接上，连续做同一件事很少见
        static readonly double[] KidE = { 0.4, 1, 0, 0.5, 0.9, 0.1, 0.15, 0.9, 0.85, 0, 0.3 };
        public static double[][] Kid(double[] share) { return Balanced(share, delegate(int i, int j) { return i == j ? 0.2 : 0.45 + 0.9 * Math.Abs(KidE[i] - KidE[j]); }); }

        /// 长期行为报告：理论占比、每屏变化幅度、连续城市 / 自然的长度
        public static string Report(int steps, uint seed)
        {
            System.Text.StringBuilder s = new System.Text.StringBuilder(); double[] m = Marginal(Current()); long[] c = new long[N]; double jump = 0; long big = 0, same = 0; int[] zone = new int[4]; Rng old = D.R; D.R = new Rng(seed); int st = Decode(seed), last = -1, run = 0; Dictionary<int, List<int>> runs = new Dictionary<int, List<int>>(); for (int z = 0; z < 4; z++) runs[z] = new List<int>();
            for (int i = 0; i < steps; i++) { int a = st / 2; c[a]++; int z = a >= Giant ? 3 : a >= City ? 0 : a == 0 || a == 6 ? 1 : 2; zone[z]++; if (z == last) run++; else { if (last >= 0) runs[last].Add(run); last = z; run = 1; } int b = D.Pick(Key(a, st % 2)); double d = Math.Abs(Rho[a] - Rho[b]); jump += d; if (d > 0.5) big++; if (a == b) same++; st = b * 2 + Turn(b, st % 2); }
            D.R = old; s.AppendFormat("场景转移：走 {0} 屏\r\n", steps); for (int i = 0; i < N; i++) s.AppendFormat("    {0}: 目标 {1:0.0}%  矩阵平稳分布 {2:0.0}%  实测 {3:0.0}%\r\n", Names[i], Share[i], m[i] * 100, 100.0 * c[i] / steps);
            string[] zn = { "自然", "乡村与景区", "城市", "大型地形" }; for (int z = 0; z < 4; z++) { runs[z].Sort(); double sum = 0; foreach (int r in runs[z]) sum += r; int n = runs[z].Count; s.AppendFormat("    {0}: 占 {1:0.0}%  连续长度 平均 {2:0.0} 屏，95% 不超过 {3} 屏，最长 {4} 屏\r\n", zn[z], 100.0 * zone[z] / steps, sum / Math.Max(1, n), n == 0 ? 0 : runs[z][(int)(n * 0.95)], n == 0 ? 0 : runs[z][n - 1]); }
            s.AppendFormat("    每屏热闹程度平均变化 {0:0.000}，突变（超过 0.5）占 {1:0.00}%，连续两屏相同占 {2:0.0}%\r\n", jump / steps, 100.0 * big / steps, 100.0 * same / steps); s.Append(Zone.Report(steps, seed)); return s.ToString();
        }
    }
}
