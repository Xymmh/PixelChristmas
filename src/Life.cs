// 居民的日程：先有身份和打算，再决定去哪、做多久。只在一件事做完时才想下一步，平时每帧只走计时器
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    /// 八类活动。家具决定做什么，活动决定做多久、做完接着想做什么
    public static class Life
    {
        public static readonly string[] Names = { "睡觉", "伏案", "用餐", "休息", "干活", "锻炼", "洗漱", "看看" };
        /// 典型时长（秒）
        public static readonly double[] Mean = { 900, 260, 160, 210, 100, 110, 40, 34 };
        static readonly string[] Pieces = { "", " desk desks sew easel loom pottery pcb radio labt micro petri meet scope lens ", " table feast cafet hotpot sushi bar stool teas ", " sofa sofab armch seats benchw pew chess piano arcade scratch ", "", " tread bench weights pool hoop dance ballp slide swing mic guitar billi ", " toilet bath shower sink mirror ", " shelf books goods freezer fruit cloth wardr flowr teddy manneq vend cooler tv xtree phones model showc gems " };
        public static int Of(string piece, char pose)
        {
            if (pose == 'L') return 0; string k = " " + piece + " "; for (int i = 1; i < 8; i++) if (Pieces[i].Contains(k)) return i;
            return pose == 'T' ? 3 : pose == 'R' || pose == 'C' || pose == 'H' ? 5 : pose == 'W' ? 4 : 7;
        }
        /// 在家时做完一件事接着想做什么：起床先洗漱，做好饭就吃，吃完去坐着，忙久了要歇
        public static readonly double[][] Home = {
            new double[] { 0, 8, 26, 6, 16, 6, 34, 4 }, new double[] { 5, 0, 20, 32, 12, 10, 12, 9 }, new double[] { 3, 22, 0, 42, 12, 3, 13, 5 }, new double[] { 9, 22, 15, 0, 24, 8, 10, 12 },
            new double[] { 2, 10, 44, 24, 4, 4, 8, 4 }, new double[] { 5, 4, 16, 27, 5, 0, 39, 4 }, new double[] { 18, 20, 15, 28, 11, 3, 0, 5 }, new double[] { 4, 22, 10, 38, 16, 7, 3, 0 } };
        public static bool Counter(string piece) { return piece == "till" || piece == "counter" || piece == "ticket" || piece == "podium"; }
    }

    public partial class Person
    {
        int role; /* 0 住户 1 员工 2 客人 */ Spot post, last; int act = 7, errands; double wait, fadeV; public double Fade = 1; bool boarding, quick; Bld from, back; Car car; Person lead, mate; int look, head = 1, plan, seen = -1, then; double gap;
        public int Doing { get { return go || spot == null || In == null ? -1 : act; } }
        public bool Idle { get { return In == null && !run && !quick && goal == null && back == null && Ride == null && WaitAt == null && L.Uni == '-' && !Cast; } }
        /// 在街上站着，没有要去的地方
        public bool Lingers { get { return lead == null && mate == null && (t > 0 || then == 2); } }
        /// 逗留够了，继续往前走
        public void MoveOn() { chat = look = 0; if (S.Giants.Count > 0) { t = 0; return; } t = 0; Pass(); }
        public bool Outside { get { return In == null; } }

        public Person(Scene s, double x) : base(s, x) { Roll('-', -1); speed = s.V.Range(12, 19); target = x; t = 0.1; head = s.V.U() < 0.5 ? 1 : -1; }
        /// 本来就在楼里的人：直接在自己的位置上，而且已经做了一阵子
        public Person(Scene s, Bld b, bool staff) : base(s, b.P.X + b.Door)
        {
            In = b; b.People.Add(this); Roll(staff ? b.Def.Uni : '-', staff ? 0 : -1); speed = s.V.Range(12, 19); head = s.V.U() < 0.5 ? 1 : -1; Settle(); Spot q = First(); if (q == null) { F = 0; LX = tx = b.Door; t = 20; return; }
            if (role == 1) { post = q; q.Owner = this; } Take(q); F = q.R.F; Up = F * Bld.FH; LX = q.X; go = false; wait = 0; act = ActOf(q); t = Span() * s.V.U() + 3; Face();
            // 本来就在屋里的人手边只有平常东西，不会一出门就多出一辆婴儿车
            if (role == 1 || role == 0 && Hold != 1 && Hold != 3 && Hold != 8 && Hold != 10 || F != 0 && Bulky) Hold = 0;
        }
        /// 从门口走进来的人
        public static Person Enter(Scene s, Bld b, KidLook k) { Person p = new Person(s, b.P.X + b.Door); p.Guest = true; p.L.Age = 1; p.Hold = 0; p.Kl = k; p.Go(b); return p; }
        /// 玩够了回屋的小孩：真的走进来接着过日子，下回再从这扇门出来时还是同一个人
        public bool Home; public bool Inside { get { return Home && In != null && !leaving && !Gone; } }
        public void Follow(Person p, double g) { lead = p; gap = g; seen = p.plan; }
        void Settle() { role = L.Uni != '-' ? 1 : In.Def.Hours == "H" ? 0 : 2; errands = 1 + S.V.Int(3); }
        int ActOf(Spot q) { int a = Life.Of(q.Name, q.Pose); return role == 1 && a == 7 ? 4 : a; }
        /// 这件事做多久：六成是保底，其余按指数分布，所以不会刚坐下就走
        double Span() { double m = D.GetC("life.stay." + act).A; return 0.6 * m + 0.4 * D.Exp("life.stay." + act); }
        bool Sleepy { get { double h = S.Hour; return In != null && (In.Def.Hours == "H" || In.Def.Icon == "bed") && (h >= 22 || h < 7); } }
        bool Open(Spot q) { return q.User == null && (q.Owner == null || q.Owner == this); }
        /// 开场站在哪：员工守岗位，夜里的住户在床上，其余的人多半在做耗时长的事
        Spot First()
        {
            Spot best = null; double bs = -9; foreach (Room r in In.Rooms) { double rs = S.V.U(); foreach (Spot s in r.Spots) { if (!Open(s)) continue; int a = Life.Of(s.Name, s.Pose); double q = rs + S.V.U() * 0.4; if (role == 1) q += (Life.Counter(s.Name) ? 1.2 : a == 4 ? 0.7 : a == 1 ? 0.4 : 0) + (r.F == 0 ? 0.3 : r.F == In.F ? -1 : 0); else if (a == 0) q += Sleepy ? 1.4 : role == 0 ? -0.9 : 0; else q += (a == 1 || a == 2 || a == 3 ? 0.35 : a == 6 ? -0.4 : 0) - (role == 2 && Life.Counter(s.Name) ? 0.8 : 0) - (Sleepy && r.F == In.F ? 1.5 : 0); if (q > bs) { bs = q; best = s; } } } return best;
        }
        /// 找最顺路的一处做某类事：同屋优先，不回刚离开的地方
        Spot Find(int a, bool counter = false)
        {
            Spot best = null; double bs = 1e9; foreach (Room r in In.Rooms) { if ((Guest || Bulky) && r.F != 0 || r.F == In.F && (Sleepy || role == 1)) continue; foreach (Spot s in r.Spots) { if (!Open(s) || s == last || Kl != null && s.Pose == 'L' || (counter ? !Life.Counter(s.Name) : Life.Of(s.Name, s.Pose) != a)) continue; double q = Math.Abs(r.F - F) * 70 + Math.Abs(s.X - LX) + S.V.U() * 40; if (q < bs) { bs = q; best = s; } } } return best;
        }
        /// 面向自己正在用的家具；没有家具的空地就朝屋子中间
        void Face() { if (spot == null) return; Dir = spot.Dir != 0 ? spot.Dir : spot.X < spot.R.X + spot.R.W / 2 ? 1 : -1; }
        void Take(Spot q) { bool sat = spot != null && (pose == 'T' || pose == 'L'); Free(); last = spot0; spot0 = q; spot = q; room = q.R; q.User = this; tf = q.R.F; tx = q.X; go = true; wait = sat ? S.V.Range(0.7, 1.3) : S.V.Range(0.2, 0.6); } Spot spot0;
        void Free() { if (spot != null) { spot.User = null; spot = null; } }
        void Quit() { if (post != null) { post.Owner = null; post = null; } }
        void Exit() { if (leaving) return; Free(); room = null; tf = 0; tx = In.Door; go = leaving = true; wait = S.V.Range(0.2, 0.8); }
        /// 主动离开（带进店的小孩要回家了）
        public void Bye() { Guest = false; if (In != null) Exit(); }
        void Go(Bld b) { goal = null; In = b; b.People.Add(this); LX = b.Door; X = b.P.X + LX; Up = 0; F = 0; go = false; leaving = false; last = spot0 = null; lead = null; run = false; Fade = 1; Settle(); if (speed > 20) speed = S.V.Range(13, 19); Spot q = Welcome(); if (q == null) { t = 1; pose = 'S'; errands = 0; } else Take(q); }
        /// 进门第一件事
        Spot Welcome()
        {
            if (Sleepy) { Spot b = Find(0); if (b != null) return b; } if (quick) { Spot c = Find(0, true); if (c != null && c.R.F == 0) return c; foreach (Room r in In.Rooms) if (r.F == 0) foreach (Spot s in r.Spots) if (Open(s) && s.Pose != 'L') return s; return null; }
            int[] o = role == 0 ? new int[] { 3, 2, 6, 7, 4, 1 } : new int[] { 7, 2, 3, 5, 1, 4 }; int k = S.V.Int(3); for (int i = 0; i < 6; i++) { Spot q = Find(o[i < 3 ? (i + k) % 3 : i]); if (q != null) return q; } return null;
        }
        public void Leave() { Free(); Quit(); if (In != null) { In.People.Remove(this); from = In; X = In.P.X + LX; Y = S.Ground(X); In = null; } if (Home) { S.Return(this); return; } go = false; leaving = false; wait = 0; t = back != null ? 0 : S.V.Range(0.6, 1.6); target = X; then = 0; head = S.V.U() < 0.5 ? 1 : -1; }
        public void Evacuate() { if (In == null || leaving) return; Bld b = In; Exit(); wait = S.V.Range(0, 0.6); speed = 34; back = b; }
        public void RunTo(double x, double v) { target = x; speed = v; run = true; t = 0; goal = null; head = x > X ? 1 : -1; plan++; }
        /// 从画面外走进来，结伴的人跟着领头的走
        public void Begin(int dir, double v, Person leader, double behind) { speed = v; head = dir; lead = leader; gap = behind; t = 0; target = X; if (leader == null) Plan(); }
        public void Stand(double sec, char p) { t = sec; target = X; chat = p == 'W' ? 1 : 0; run = false; goal = null; then = 0; }
        public void WalkTo(double x, double v) { target = x; speed = v; run = false; goal = null; t = 0; then = 9; head = x > X ? 1 : -1; plan++; }
        public bool There { get { return In == null && Math.Abs(target - X) < 2; } }
        public void Visit(Bld b, double v = 24) { goal = b; t = 0; speed = v; run = false; lead = null; }
        /// 跑一趟：进楼办完事就回到车上
        public void Errand(Bld b, Car c) { quick = true; car = c; Fade = 0; fadeV = 3; Visit(b, 26); }
        /// 走到车门口上地铁 / 从车门里出来
        public bool Board(double lx) { if (go || leaving || Guest || F != -2) return false; Free(); Quit(); tf = -2; tx = lx; go = boarding = true; wait = S.V.Range(0, 0.4); speed = 26; return true; }
        public static Person Alight(Scene s, Bld b, double lx) { Person p = new Person(s, b.P.X + lx); if (p.Bulky) p.Hold = 2; p.In = b; b.People.Add(p); p.F = -2; p.Up = -2 * Bld.FH; p.LX = lx; p.Fade = 0; p.fadeV = 2.5; p.Settle(); p.Exit(); p.wait = s.V.Range(0.5, 1.6); return p; }
        public override void Arrive(int dir) { WaitAt = null; t = 0; head = dir; if (goal == null && (target - X) * dir < 20) { target = X + dir * S.V.Range(20, 70); then = 0; } }
        public void Remove() { Free(); Quit(); if (In != null) In.People.Remove(this); In = null; Gone = true; }
        double Phase { get { return (L.Coat * 5 + L.Skin * 3 + L.Hair * 7 + L.Pants * 11) % 20 / 20.0; } }

        public void Step(double dt)
        {
            bool step = pose == '1' || pose == 'U'; if (Ride != null) { ph += dt * (step ? 6 : 4); return; } if (In == null && S.Giants.Count > 0 && S.GiantAt(X) != null) { X = S.Bank(X); Y = S.Ground(X); }
            t -= dt; ph += dt * (step ? 8 : 4); if (fadeV != 0) { Fade += fadeV * dt; if (Fade >= 1) { Fade = 1; fadeV = 0; } else if (Fade <= 0 && fadeV < 0) { Gone = true; return; } }
            if (In == null) { StepStreet(dt); return; } if (In.Dead) { Gone = true; return; } X = In.P.X + LX;
            if (InLift > 0) { Lift(dt); X = In.P.X + LX; return; }
            if (go) { if (wait > 0) { wait -= dt; pose = 'S'; double w = (F != tf ? In.Shaft : tx) - LX; if (Math.Abs(w) > 1) Dir = w > 0 ? 1 : -1; } else Walk(dt); return; }
            pose = boarding || spot == null ? 'S' : spot.Pose; if (boarding) return;
            if (pose != 'L' && In.Party > -3 * Phase && In.Party < 22 - 4 * Phase) { pose = 'C'; t = Math.Max(t, 2); return; } if (t <= 0) Next();
        }
        // ---- 坐电梯：走到门口排队，等轿厢停在这一层再进去，到了才出来 ----
        public int InLift; /* 0 不在 1 正走进轿厢 2 在轿厢里 */ bool called; double since;
        public int Goal { get { return tf; } }
        /// 正在井道里、两层楼之间（或站在轿厢里）
        public bool Between { get { return In != null && (InLift == 2 || Math.Abs(Up - F * Bld.FH) > 0.01); } }
        public bool Calls { get { return called && go && InLift == 0 && F != tf; } }
        /// 快走到电梯口了
        public bool Coming { get { return go && InLift == 0 && F != tf && wait < 0.5 && In.At(F) && Math.Abs(LX - In.Shaft) < 45; } }
        int Inward { get { return In.Shaft < In.W / 2 ? 1 : -1; } }
        void Hail(double dt)
        {
            int rank = 0; foreach (Person p in In.People) if (p != this && p.F == F && p.Calls && (!called || p.since < since)) rank++;
            double q = Math.Max(4, Math.Min(In.W - 4, In.Shaft + Inward * (11 + 8 * rank))), d = q - LX; if (Math.Abs(d) > speed * dt) { LX += Math.Sign(d) * speed * dt; Dir = d > 0 ? 1 : -1; pose = '1'; if (!called || rank > 0) return; } else { LX = q; Dir = -Inward; pose = 'S'; if (!called) { called = true; since = S.T; } }
            if (rank < Bld.Lift - In.Riders.Count && In.Boards(F)) { In.Riders.Add(this); InLift = 1; called = false; }
        }
        void Lift(double dt)
        {
            int k = In.Riders.IndexOf(this); double q = In.Shaft + (In.Riders.Count < 2 ? 0 : k == 0 ? -Inward * 2.5 : Inward * 2.5), d = q - LX, v = (InLift == 1 ? Math.Max(16, speed) : 9) * dt; LX = Math.Abs(d) <= v ? q : LX + Math.Sign(d) * v;
            if (InLift == 1) { pose = '1'; Dir = -Inward; if (LX == q) InLift = 2; return; }
            pose = 'S'; Dir = Inward; Up = In.Car; F = (int)Math.Floor((Up + 0.01) / Bld.FH); if (In.At(tf)) { F = tf; In.Riders.Remove(this); InLift = 0; wait = 0; }
        }
        void Walk(double dt)
        {
            if (F != tf && In.ShaftKind == 1) { Hail(dt); return; } called = false; pose = '1'; double goalX = F != tf ? In.Shaft : tx;
            if (Math.Abs(Up - F * Bld.FH) > 0.01 || (F != tf && Math.Abs(LX - In.Shaft) < 0.6))
            {
                double sp = In.ShaftKind == 0 ? 20 : 17, want = tf * Bld.FH, d = want - Up; pose = 'U'; if (Math.Abs(d) <= sp * dt) { Up = want; F = tf; } else { Up += Math.Sign(d) * sp * dt; F = tf > Up / Bld.FH ? (int)Math.Floor(Up / Bld.FH) : (int)Math.Ceiling(Up / Bld.FH); if (F == tf) F = tf + (d > 0 ? -1 : 1); } return;
            }
            double dx = goalX - LX; if (Math.Abs(dx) > speed * dt) { LX += Math.Sign(dx) * speed * dt; Dir = dx > 0 ? 1 : -1; return; }
            LX = goalX; if (F != tf) return; go = false; if (boarding) { fadeV = -2.5; pose = 'S'; return; } if (leaving) { Leave(); return; }
            act = ActOf(spot); t = quick ? 2.5 : Span(); pose = spot.Pose; Face();
        }
        void Stay() { t = Span(); }
        /// 一件事做完了，接下来呢
        void Next()
        {
            if (Home && !In.Open(S.Hour)) { Exit(); return; } /* 打烊了 */ if (spot == null) { if (Guest) t = 5; else Exit(); return; } if (quick) { if (Hold == 21) Hold = 0; /* 快递送到了 */ Exit(); return; } Spot q = null;
            if (role == 1)
            {
                if (spot != post) { if (post != null && post.User == null) Take(post); else Stay(); return; }
                int k = D.Pick("life.staff"); if (k == 1) { q = Find(4); if (q == null) q = Find(7); } else if (k == 2) { q = Find(3); if (q == null) q = Find(6); if (q == null) q = Find(2); }
                if (q == null || Math.Abs(q.R.F - F) > 1) Stay(); else Take(q); return;
            }
            if (Sleepy) { if (act != 0) q = Find(0); if (q == null) Stay(); else Take(q); return; }
            if (role == 0)
            {
                if (!Guest && D.Chance("life.out")) { Exit(); return; } for (int i = 0; i < 3 && q == null; i++) q = Find(D.Pick("life.next." + act));
            }
            else
            {
                if (!Guest && (!In.Open(S.Hour) || errands-- <= 0)) { Exit(); return; } int k = D.Pick("life.guest"); if (k == 3 && !Guest) { Exit(); return; }
                if (k == 2) { q = Find(0, true); if (q != null) errands = 0; } if (k == 1) { q = Find(2); if (q == null) q = Find(3); } if (q == null) q = Find(7); if (q == null) q = Find(5); if (q == null && !Guest) { Exit(); return; }
            }
            if (q == null) Stay(); else Take(q);
        }

        // ---- 街上 ----
        void StepStreet(double dt)
        {
            if (run && t < -30) { run = false; speed = 15; } if (X < -56 || X > S.W + 56) { Gone = true; return; }
            if (lead != null) { if (lead.Gone || lead.Ride != null) lead = null; else if (lead.In != null) { goal = lead.In; lead = null; t = 0; } else if (seen != lead.plan) { seen = lead.plan; over = lead.over; no = lead.no; goal = lead.goal; head = lead.head; target = lead.target - head * gap; then = 0; t = 0; look = 0; } }
            if (goal != null && goal.Dead) { goal = null; target = X; } if (goal != null) target = goal.P.X + goal.Door; if (quick && from != null) { if (car == null || !S.Parked(car)) quick = false; else target = car.X + car.P.W / 2; }
            double d = target - X; Giant g; int side; double e = Edge(target, out g, out side); if (g != null)
            {
                if (over != g)
                {
                    if (run || quick || back != null || L.Uni != '-') over = g; // 有要紧事的人不犹豫
                    else if (lead != null) { goal = null; target = e; return; }
                    else { if (no != g) { no = g; int party = 1; foreach (Person p in S.People) if (p.lead == this) party++; if (S.Room(g, side, party) && D.Chance("giant.adult")) { over = g; plan++; return; } } Linger(g, side); return; }
                }
                t = 0; double q = e - X; if (Math.Abs(q) > 2.5) { WaitAt = null; pose = '1'; Move(dt, Math.Sign(q) * Math.Max(speed, 12)); return; }
                Move(dt, 0); Dir = side == 0 ? 1 : -1; pose = 'S'; Queue(g, side); if (lead == null && !run && !quick && back == null && L.Uni == '-' && S.T - Since > 40 + Slot) { over = null; WaitAt = null; Linger(g, side); } return; // 等久了就不等了
            }
            WaitAt = null; if (Math.Abs(d) > 1.5) { if (!run && t < -90) { t = 0; Pass(); } pose = '1'; Move(dt, Math.Sign(d) * speed); return; }
            Move(dt, 0); if (quick && from != null) { pose = 'S'; if (fadeV == 0) fadeV = -3; return; }
            if (goal != null) { if (back == goal) back = null; Go(goal); return; }
            if (t > 0) { if (mate != null) { if (mate.Gone || mate.In != null) mate = null; else { bool mine = (S.T * 0.22 + (mate.Slot > Slot ? 0 : 0.5)) % 1 < 0.45; Dir = mate.X > X ? 1 : -1; pose = mine ? 'W' : 'S'; return; } } pose = chat == 1 ? 'W' : 'S'; if (look != 0) Dir = look; return; }
            pose = 'S'; if (then == 9) { if (Cast && Act != '\0') { pose = Act; Dir = ActDir; } return; } chat = look = 0; mate = null;
            if (back != null) { if (back.Dead) back = null; else if (back.Fire > 0) { double door = back.P.X + back.Door; if (Math.Abs(door - X) < 20) { target = X + head * S.V.Range(24, 70); speed = 20; } else { Dir = door > X ? 1 : -1; t = 1; } return; } else { Visit(back, S.V.Range(13, 18)); return; } }
            if (lead != null) { t = Math.Max(0.4, lead.t); Dir = lead.X > X ? 1 : -1; return; }
            int k = then; then = 0; if (k == 2) { t = S.V.Range(9, 22); return; }
            if (k == 4 || k == 5) { t = k == 4 ? S.V.Range(10, 26) : S.V.Range(4, 8); chat = k == 5 ? 1 : 0; look = head; return; }
            if (k == 3) { Person o = Near(); if (o != null) { double sec = S.V.Range(10, 24); Talk(o, sec); o.Talk(this, sec); return; } } if (k > 0) { Pass(); return; } Plan();
        }
        void Talk(Person o, double sec) { mate = o; t = sec; target = X; then = 1; goal = null; Dir = o.X > X ? 1 : -1; plan++; }
        Person Near() { foreach (Person o in S.People) if (o != this && o.Idle && o.lead == null && o.mate == null && o.L.Age != 1 && Math.Abs(o.X - X) > 9 && Math.Abs(o.X - X) < 45) return o; return null; }
        /// 走到大型地形跟前又不打算过去：在这一岸看看风景、聊聊天、走一走，想走了再往回走
        void Linger(Giant g, int side)
        {
            goal = null; chat = look = 0; WaitAt = null; head = side == 0 ? 1 : -1; int k = D.Pick("shore.do"); double e = side == 0 ? g.X : g.X1, room = Math.Max(Slot + 2, Math.Min(k == 3 ? 220 : 110, side == 0 ? e - 10 : S.W - 10 - e));
            if (k == 4 || k == 5) { head = -head; if (k == 4) Seek(); else Pass(); return; }
            double far = -1; for (int i = 0; i < 4; i++) { double x = e - head * S.V.Range(5, room), near = 1e9; foreach (Person p in S.People) if (p != this && p.In == null && p.Ride == null) near = Math.Min(near, Math.Min(Math.Abs(p.X - x), Math.Abs(p.target - x))); if (near > far) { far = near; target = x; } } /* 找个不挤的地方 */ then = k == 0 || k == 3 ? 4 : k == 1 ? 5 : 3; plan++;
        }
        /// 去前面的楼里；没有合适的就一路走过去
        void Seek()
        {
            Bld best = null; double bd = 1e9; foreach (Prop p in S.Props) if (p.B != null && p.B != from) { double q = (p.X + p.B.Door - X) * head; if (q < 30 || q > 460 || !p.B.Open(S.Hour) || S.Giants.Count > 0 && S.Barrier(X, p.X + p.B.Door) != null) continue; q *= S.V.Range(0.4, 1.6); if (q < bd) { bd = q; best = p.B; } } if (best == null) Pass(); else { goal = best; plan++; }
        }
        /// 一路走出画面
        void Pass() { target = head > 0 ? S.W + 60 : -60; then = 1; plan++; }
        /// 在街上的打算：始终朝一个方向走，路上最多停一次
        void Plan()
        {
            goal = null; if (speed > 20) speed = S.V.Range(13, 19); switch (D.Pick("street.plan"))
            {
                case 0: Seek(); break;
                case 1: Pass(); break;
                case 2: target = X + head * S.V.Range(50, 220); then = 2; plan++; break;
                default: target = X + head * S.V.Range(40, 160); then = 3; plan++; break;
            }
        }
    }
}
