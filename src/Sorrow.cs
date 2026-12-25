// 人间的苦：生、老、病、死、怨憎会、爱别离、求不得。很少发生，也不张扬；多半会有人过来陪一会儿
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    /// 一段正在发生的伤心事
    public class Woe
    {
        public int K, Phase, After = -1, Side = 1; public double X, T, Tear, DogX = double.NaN; public Person A, B, C; public Relic R; public Bld Shop; public bool Given;
        public Person EmoOf; public int Emo; public double EmoT;
        public static readonly string[] Bitter = { "生", "老", "病", "死", "死", "怨憎会", "爱别离", "爱别离", "求不得", "求不得", "求不得", "心里苦", "失去" };
    }
    /// 留在雪地里的东西：花和蜡烛、小雪堆、放在脚边的纸箱
    public class Relic { public int Kind, Seed; public double X, Grow, Age; }

    public partial class Person
    {
        /// 正在一段故事里，别人不来打扰；Act 是站定后的姿势
        public bool Cast; public char Act; public int ActDir = 1; public Person Load; // Load：轮椅上的人
        public bool Loner { get { if (!Idle || Cast || lead != null || mate != null || Hold != 0) return false; foreach (Person p in S.People) if (p.lead == this) return false; return true; } }
        public void Play(char p, int dir) { Act = p; ActDir = dir; }
        public void FadeIn() { Fade = 0; fadeV = 2; }
        /// 故事演完，各走各的路
        public void Release(int dir, Person with = null) { Cast = false; Act = '\0'; Begin(dir, S.V.Range(12, 15), with, 13); }
    }

    public partial class Scene
    {
        public Woe Sad; double nSad = -1; public readonly List<Relic> Relics = new List<Relic>(); public int ForceSad = -1; double flyX, flyY = double.NaN; int flyC; // 飞走的气球
        void ShiftSad(int d) { flyX -= d; foreach (Relic r in Relics) r.X -= d; if (Sad != null) { Sad.X -= d; Sad.DogX -= d; } }

        /// 找人来演：先请附近闲着的路人，再是从附近门里出来的人，最后才从画面外走来
        Person Bring(int age, double x, bool passer, Bld door = null, double skip = 16)
        {
            if (People.Count >= 170) return null; Person best = null; double bd = 150;
            if (passer) foreach (Person p in People) if (p.L.Age == age && p.Loner && p.X > VL && p.X < VR) { double d = Math.Abs(p.X - x); if (d < bd && Barrier(p.X, x) == null) { bd = d; best = p; } }
            if (best == null)
            {
                double from = double.NaN; bd = 210; if (door != null) from = door.P.X + door.Door; else foreach (Prop p in Props) if (p.B != null && (p.B.Def.Hours == "H" || p.B.Open(Hour))) { double q = p.X + p.B.Door, d = Math.Abs(q - x); if (d > skip && d < bd && q > VL + 5 && q < VR - 5 && Barrier(q, x) == null) { bd = d; from = q; } }
                bool home = !double.IsNaN(from); if (!home) { double l = VL - 8, r = VR + 8; bool okL = GiantAt(l) == null && Barrier(l, x) == null, okR = GiantAt(r) == null && Barrier(r, x) == null; if (!okL && !okR) return null; from = okL && (!okR || x - l < r - x) ? l : r; }
                best = new Person(this, from); best.L.Age = age; if (best.L.Hair == 5) best.L.Hair = 0; if (age == 2) best.L.Hair = 5; best.Hold = 0; if (home) best.FadeIn(); People.Add(best);
            }
            best.Cast = true; return best;
        }
        /// 平整、不在水上、不在路的尽头；要在地上放东西时还得避开别的物件
        bool Quiet(double x, bool ground) { if (GiantAt(x) != null || GiantAt(x - 26) != null || GiantAt(x + 26) != null) return false; for (int d = -20; d <= 20; d += 5) if (Base(x + d) != Base(x) || ground && Ice(x + d)) return false; foreach (Relic r in Relics) if (Math.Abs(r.X - x) < 40) return false; if (ground) foreach (Snowman m in Men) if (Math.Abs(m.X - x) < 30) return false; return true; }
        void Drop() { if (Sad == null) return; foreach (Person p in new Person[] { Sad.A, Sad.B, Sad.C }) if (p != null && p.Cast) p.Release(V.U() < 0.5 ? 1 : -1); if (Sad.R != null && Sad.R.Kind == 2) Relics.Remove(Sad.R); Sad = null; }

        bool BeginSad(int k)
        {
            Woe w = new Woe(); w.K = k; w.Side = V.U() < 0.5 ? 1 : -1; bool ground = k == 0 || k == 3 || k == 4 || k == 10 || k == 11; Prop at = null;
            if (k == 9 || k == 10) { List<Prop> l = new List<Prop>(); foreach (Prop p in Props) if (p.B != null && p.B.Def.Uni != '-' && p.B.Open(Hour) && p.X + p.B.Door > VL + VW * 0.3 && p.X + p.B.Door < VR - 40) l.Add(p); if (l.Count == 0) return false; at = l[V.Int(l.Count)]; w.Shop = at.B; }
            bool ok = false; for (int i = 0; i < 30 && !ok; i++) { w.X = at == null ? V.Range(VL + VW * (Moving ? 0.38 : 0.2), VR - 60) : at.X + at.B.Door + (k == 9 ? w.Side * V.Range(9, 16) : w.Side * V.Range(30, 75)); if (w.X > VR - 25 || w.X < VL + 25) continue; ok = Quiet(w.X, ground); } if (!ok) return false;
            double x = w.X; int kid = k == 4 || k == 8 ? 1 : k == 1 ? 2 : k == 6 ? (V.U() < 0.6 ? 2 : 0) : k == 9 ? (V.U() < 0.6 ? 1 : 0) : 0;
            w.A = Bring(kid, x, k == 5 || k == 7 || k == 9 || k == 11 || k == 1, k == 10 ? at.B : null); if (w.A == null) return false; Sad = w;
            if (k == 5 || k == 6 || k == 7 || k == 3 && V.U() < 0.5) { w.B = Bring(0, x, k != 6); if (w.B == null && k != 3) { Drop(); return false; } }
            if (k == 0) w.A.L.Uni = 'm'; if (k == 1) w.A.Hold = 25; if (k == 3) w.A.Hold = 22; if (k == 8) w.A.Hold = 5; if (k == 10) w.A.Hold = 23; if (k == 12) w.A.Hold = 26; if (k == 6) w.B.Hold = 7;
            if (k == 2) { w.A.Hold = 24; Person s = new Person(this, x); s.L.Age = V.U() < 0.6 ? 2 : 0; if (s.L.Age == 2) s.L.Hair = 5; else if (s.L.Hair == 5) s.L.Hair = 0; s.Hold = 0; w.A.Load = s; }
            double gap = k == 6 ? 5 : k == 3 ? 6 : 9, v = V.Range(17, 21); w.A.WalkTo(w.B == null ? x : x - w.Side * gap, k == 10 || k == 2 ? 14 : v); if (w.B != null) w.B.WalkTo(x + w.Side * gap, v); return true;
        }
        void Feel(Person p, int e, double t) { Sad.EmoOf = p; Sad.Emo = e; Sad.EmoT = t; }
        /// 掉眼泪
        void Weep(Person p, double dt) { if (p == null || (Sad.Tear -= dt) > 0) return; Sad.Tear = V.Range(0.5, 1.1); Spark s = new Spark(); s.X = p.X + p.ActDir * (p.Act == 'G' ? 5 : 4); s.Y = p.Y - (p.Act == 'G' ? 9 : p.L.Age == 1 ? 12 : 17); s.VY = 5; s.G = 50; s.Life = s.Max = 0.7; s.C = 0x8FD0F4; s.Size = 1; Sparks.Add(s); }

        void StepSad(double dt)
        {
            for (int i = Relics.Count - 1; i >= 0; i--) { Relic r = Relics[i]; if (r.Kind != 2) r.Age += dt; if (r.X < -20 || r.Age > 260) Relics.RemoveAt(i); } // 过一阵子被新雪盖住
            if (!double.IsNaN(flyY)) { flyY -= 17 * dt; flyX += (Wind * 0.25 + 3) * dt; if (flyY < -30) flyY = double.NaN; }
            if (Sad == null)
            {
                if (nSad < 0) nSad = 60 + D.Exp("ev.sorrow"); if ((nSad -= dt) > 0 && ForceSad < 0) return; if (ForceSad < 0 && evKind >= 0) { nSad = 15; return; }
                int k = ForceSad >= 0 ? ForceSad : D.Pick("sorrow"); bool forced = ForceSad >= 0; ForceSad = -1; bool ok = BeginSad(k); nSad = ok ? 120 + D.Exp("ev.sorrow") : 25; if (!ok && forced) Say("这会儿没有合适的地方"); return; // 地方不合适就过一会儿再说
            }
            Woe w = Sad; double was = w.T; w.T += dt; if (w.EmoT > 0) w.EmoT -= dt; Person a = w.A, b = w.B, c = w.C; int s = w.Side;
            if (a.Gone || !a.Outside || a.X < VL - 20 || b != null && b.Cast && b.Gone) { Drop(); return; }
            Func<double, bool> On = delegate(double q) { return was < q && w.T >= q; };
            if (w.Phase == 0) { if (w.T > 45) { Drop(); return; } if (!a.There || b != null && !b.There) { if (a.There) a.Play('S', s); if (b != null && b.There) b.Play('S', -s); return; } w.Phase = 1; w.T = 0; Say(Woe.Bitter[w.K] + "：" + D.Get("sorrow").Opts[w.K]); return; }
            if (w.Phase == 1)
            {
                double t = w.T, end = 15; switch (w.K)
                {
                    case 0: a.Play(t < 1.4 ? 'D' : 'G', s); break;
                    case 1: a.Play('D', s); end = 17; if (On(5)) Feel(a, 0, 3.5); break;
                    case 2: a.Play(t < 5 ? 'D' : 'S', a.Dir); if (On(1) || On(1.8) || On(3.4)) Puff(a.X + a.Dir * 21, a.Y - 14, 2, 0xE8EEF8, 9, 10); end = 6.5; break;
                    case 3: a.Play(t > 1 && t < 3.4 ? 'G' : 'D', s); if (b != null) b.Play('D', -s); if (On(2.4)) { a.Hold = 0; w.R = Leave(0, w.X); w.R.Grow = 1; } if (t > 7 && t < 14) Weep(a, dt); end = 19; break;
                    case 4: if (On(0.5)) w.R = Leave(1, w.X + s * 11); if (w.R != null) w.R.Grow = Math.Min(1, t / 5); a.Play(t < 5.2 ? 'G' : t < 8 ? 'D' : 'B', s); if (t > 7) Weep(a, dt); end = 16; break;
                    case 5: if (t < 7) { bool m = (int)(t / 1.4) % 2 == 0; a.Play(m ? 'W' : 'S', s); b.Play(m ? 'S' : 'W', -s); if (On(1.4) || On(4.2)) Feel(b, 3, 1.1); if (On(0.1) || On(2.8) || On(5.6)) Feel(a, 3, 1.1); } else { a.Play('D', -s); b.Play('D', s); } end = 15; break;
                    case 6: if (t < 5) { a.Play('H', s); b.Play('H', -s); } else { if (On(5)) { b.Release(s); b.Hold = 7; b.WalkTo(s > 0 ? W + 60 : -60, 15); w.B = null; } a.Play(t < 13 ? 'W' : 'D', s); if (t > 14) Weep(a, dt); } end = 21; break;
                    case 7: if (t < 5) { a.Play('S', s); b.Play('D', -s); if (On(2.4)) Feel(a, 10, 3); } else { if (On(5)) { b.Release(s); b.WalkTo(s > 0 ? W + 60 : -60, 16); w.B = null; } a.Play(t < 8 ? 'D' : 'B', s); if (t > 8) Weep(a, dt); } end = 18; break;
                    case 8: if (On(1.2)) { a.Hold = 0; flyX = a.X + s * 5; flyY = a.Y - 26; flyC = (a.L.Coat + 2) % 7; Feel(a, 3, 1.4); } a.Play(t < 1.2 ? 'S' : t < 5 ? 'C' : 'B', s); if (t > 5.5) Weep(a, dt); break;
                    case 9: a.Play(t < 9 ? 'H' : 'D', -s); if (On(4)) Feel(a, 5, 2.4); end = 14; break;
                    case 10: if (On(1.6)) { a.Hold = 0; w.R = Leave(2, a.X + s * 12); w.R.Grow = 1; } a.Play(t < 1.6 ? 'S' : t < 3 ? 'D' : 'G', s); break;
                    case 11: a.Play('G', s); if (t > 3) Weep(a, dt); end = 17; break;
                    default: int turn = (int)(t / 2.6) % 2 == 0 ? s : -s; a.Play(t < 10 ? 'W' : 'D', t < 10 ? turn : s); if (On(0.6) || On(5)) Feel(a, 3, 1.2); end = 14; break;
                }
                if (w.T < end) return; w.T = 0; if (w.K == 2) { a.Release(a.Dir); Sad = null; return; }
                w.After = D.Pick("sorrow.after"); w.Phase = 2; if (w.After != 0) return;
                if (w.K == 5) { w.Phase = 3; return; }
                if (w.K == 12) { double l = VL - 14, r = VR + 14; bool okL = GiantAt(l) == null && Barrier(l, a.X) == null, okR = GiantAt(r) == null && Barrier(r, a.X) == null; if (okL || okR) w.DogX = okR && (!okL || r - a.X < a.X - l) ? r : l; else w.After = 1; return; }
                int age = a.L.Age == 2 ? 1 : a.L.Age == 1 ? (V.U() < 0.7 ? 0 : 2) : V.U() < 0.75 ? 0 : 1; w.C = c = Bring(age, a.X, w.K != 0 && w.K != 8 && w.K != 9, w.K == 9 ? w.Shop : null, 30); if (c == null) { w.After = 1; return; }
                c.Hold = w.K == 0 ? 8 : w.K == 8 ? 5 : w.K == 9 ? 21 : 0; if (w.K == 0 || w.K == 8 || w.K == 9) c.L.Age = 0; c.WalkTo(a.X + (c.X > a.X ? 11 : -11), V.Range(20, 24)); return;
            }
            if (w.Phase == 2)
            {
                bool low = w.K == 0 || w.K == 10 || w.K == 11; if (w.T < 8 || w.After == 0) { if ((w.K == 4 || w.K == 7 || w.K == 8 || w.K == 11) && w.T < 5) Weep(a, dt); }
                if (w.After == 0) { if (w.K == 12) { double d = a.X - w.DogX; w.DogX += Math.Sign(d) * Math.Min(Math.Abs(d), 62 * dt); a.Play(Math.Abs(d) < 120 ? 'C' : 'D', d > 0 ? -1 : 1); if (Math.Abs(d) < 12) { w.Phase = 3; w.T = 0; } } else if (c.Gone || w.T > 40) { if (!c.Gone) c.Release(s); w.C = null; w.After = 1; w.T = 0; } else if (c.There) { w.Phase = 3; w.T = 0; } return; }
                double stay = w.After == 1 ? 9 : 2; if (w.T < stay) { if (w.After == 1 && w.T > 5) a.Play(w.T > 6.5 ? 'S' : 'D', s); else if (!low && w.T > 1) a.Play('D', s); return; }
                Say(w.After == 1 ? "缓过来了，接着往前走" : "默默地走开了"); Part(w); return;
            }
            // 有人过来陪着
            double u = w.T; if (w.K == 5) { a.Play(u < 2 ? 'D' : u < 4 ? 'S' : 'H', u < 2 ? -s : s); b.Play(u < 3 ? 'D' : u < 5 ? 'S' : 'H', u < 3 ? s : -s); if (On(5.5)) Feel(a, 0, 3); if (u > 9.5) { Say("吵过了，还是和好了"); Part(w); } return; }
            if (w.K == 12) { a.Play(u < 3 ? 'G' : 'S', w.DogX > a.X ? 1 : -1); if (On(0.2)) Feel(a, 0, 3.5); if (u > 5) { a.Hold = 4; w.DogX = double.NaN; Say("小狗自己找回来了"); Part(w); } return; }
            if (c == null || c.Gone) { Drop(); return; } int to = c.X > a.X ? 1 : -1; bool give = w.K == 0 || w.K == 8 || w.K == 9; c.Play(u < 6 && c.Hold == 0 ? 'H' : 'S', -to); if (On(3)) { Feel(c, 0, 3); if (give) { a.Hold = c.Hold; c.Hold = 0; w.Given = true; } }
            if (u > 3.6) a.Play('S', to); else if (w.K != 0 && w.K != 10 && w.K != 11) a.Play('D', to); if (u > 9) { Say(give ? "有人送来了一点温暖" : "有人过来陪着，一起走了"); Part(w); }
        }
        Relic Leave(int kind, double x) { Relic r = new Relic(); r.Kind = kind; r.X = x; r.Seed = V.Int(999); Relics.Add(r); return r; }
        /// 散场：来安慰的人陪着一起走
        void Part(Woe w)
        {
            int dir = V.U() < 0.5 ? 1 : -1; if (Barrier(w.A.X, dir > 0 ? VR : VL) != null) dir = -dir; if (w.R != null && w.R.Kind == 2) { Relics.Remove(w.R); w.A.Hold = 23; } if (w.K == 8 && !w.Given) dir = w.Side;
            w.A.Release(dir); if (w.B != null && w.B.Cast) { if (w.K == 5 && w.After != 0) { w.A.Release(-w.Side); w.B.Release(w.Side); } else w.B.Release(dir, w.A); } if (w.C != null) w.C.Release(dir, w.A); Sad = null;
        }

        void DrawRelics(Pix c)
        {
            foreach (Relic r in Relics)
            {
                int x = (int)Math.Round(r.X), y = (int)Ground(r.X) + (int)Math.Max(0, (r.Age - 235) * 0.5); if (r.Kind == 0)
                { c.Rect(x - 7, y - 4, 2, 4, 0xF6EBD0); int f = (int)(T * 7 + r.Seed) % 3; c.Rect(x - 7, y - 6, 2, 2, 0xFFD27A); c.Set(x - 7 + f % 2, y - 7, 0xFFF3C4); c.Glow(x - 6, y - 6, 13, 0xFFC873, 0.55); for (int i = 0; i < 4; i++) { c.Rect(x - 2 + i * 2, y - 3, 1, 3, 0x5E9C6E); c.Rect(x - 3 + i * 2, y - 5 - i % 2, 2, 2, i % 2 == 0 ? 0xFFFFFF : 0xF3E3A0); } c.Rect(x - 2, y - 2, 7, 1, 0xC9B8D8); }
                else if (r.Kind == 1)
                { int h = (int)(7 * r.Grow); for (int i = -8; i <= 8; i++) { int k = (int)(h * (1 - i * i / 70.0)); if (k > 0) { c.Rect(x + i, y - k, 1, k, i < 2 ? Pal.Snow1 : Pal.Snow2); } } if (r.Grow >= 1) { c.Rect(x, y - h - 6, 1, 6, 0x8A5A3C); c.Rect(x - 2, y - h - 5, 5, 1, 0x8A5A3C); c.Rect(x - 2, y - h - 1, 5, 1, Pal.Red); c.Set(x, y - h, Pal.Gold); c.Rect(x - 6, y - 4, 2, 2, 0xF3E3A0); } }
                else { c.Rect(x - 4, y - 7, 9, 7, 0xC99A66); c.Rect(x - 5, y - 8, 11, 1, 0xDDB27E); c.Rect(x - 2, y - 13, 1, 5, 0x5E9C6E); c.Rect(x - 4, y - 13, 2, 2, 0x6CB87F); c.Rect(x - 1, y - 14, 3, 2, 0x6CB87F); c.Rect(x + 2, y - 11, 3, 3, 0xE9E2D8); c.Set(x + 3, y - 10, 0x8FC4DC); }
            }
        }
        void DrawSad(Pix c)
        {
            if (!double.IsNaN(flyY)) { double sw = Math.Sin(T * 1.7) * 3; int x = (int)(flyX + sw), y = (int)flyY, col = Pal.Coat[flyC], dark = Pix.Mix(col, 0x201C40, 0.28); c.Line(x, y + 5, x - (int)(sw * 0.8), y + 16, 0xE8ECF6, 200); c.Ball(x + 0.5, y, 5, Pix.Mix(col, 0xFFFFFF, 0.4), col, dark); }
            Woe w = Sad; if (w == null) return;
            if (!double.IsNaN(w.DogX)) { int d = w.A.X > w.DogX ? 1 : -1, x = (int)w.DogX, y = (int)Ground(w.DogX), f = w.Phase == 2 ? (int)(T * 11) % 2 : 0, hop = w.Phase == 3 ? (int)(Math.Abs(Math.Sin(T * 7)) * 2) : f; int dc = new int[] { 0x9A6A45, 0xE9E2D8, 0x4A4458, 0xD9A05A }[w.A.L.Pants]; Action<int, int, int, int, int> R = delegate(int ax, int up, int rw, int rh, int rgb) { c.Rect(d > 0 ? x + ax : x - ax - rw + 1, y - hop - up - rh, rw, rh, rgb); }; R(-5, 3, 9, 4, dc); R(2, 5, 5, 5, dc); R(6, 6, 2, 2, Pix.Mix(dc, 0xFFFFFF, 0.3)); R(5, 8, 1, 1, Pal.Ink); R(2, 9, 1, 2, Pix.Mix(dc, 0x201C40, 0.3)); R(-5 + f, 0, 2, 3, dc); R(2 - f, 0, 2, 3, dc); R(-6, 6 + (int)(T * 9) % 2, 1, 3, dc); R(2, 4, 2, 1, Pal.Red); }
        }
        /// 头顶的心情，和小孩的表情在同一层，不会被车挡住
        void DrawFeel(Pix c)
        {
            Woe w = Sad; if (w == null) return; if (w.EmoT > 0 && w.EmoOf != null && !w.EmoOf.Gone) { Pix e = Art.Emote(w.Emo == 10 ? 0 : w.Emo); int al = (int)(255 * Math.Min(1, w.EmoT * 2)), ex = (int)w.EmoOf.X - 3, ey = (int)w.EmoOf.Y - (w.EmoOf.Act == 'G' ? 28 : w.EmoOf.L.Age == 1 ? 32 : 37); c.Draw(e, ex, ey, false, false, al); if (w.Emo == 10) for (int i = 0; i < 6; i++) c.Blend(ex + 3 + (i % 2), ey + i + 1, 0x2A2440, al); }
        }
    }
}
