// 会动的角色：小孩（随机行为状态机）与小动物
using System;

namespace PixelXmas
{
    public enum Act { Walk, Run, Idle, Build, Fight, Angel, Catch, Sled, Jump, Fire, Wave, Fall, Laugh, Daze, Gift, Leave, Cheer, Play }

    public abstract class Body
    {
        public double X, Y, VX, VY; public int Dir = 1; public bool Air, Gone; protected Scene S;
        public Carrier Ride; public Giant WaitAt; public int WaitSide; public double Slot, HopX, HopY, HopT, HopLen; public bool Off; public int Place; protected Giant over, no; /* 决定要过的地形；已经想过要不要过的地形 */ double since; public double Since { get { return since; } } protected void Queue(Giant g, int side) { if (WaitAt != g) since = S.T; WaitAt = g; WaitSide = side; } // 坐在谁身上；在哪片地形的哪一岸等；排队的位置；上下船的过渡
        protected Body(Scene s, double x) { S = s; X = x; Y = s.Ground(x); Slot = s.V.Range(4, 34); }
        /// 到对岸了
        public virtual void Arrive(int dir) { }
        /// 目标在大型地形对面：返回岸边的站位；没有阻挡时返回 NaN
        protected double Edge(double target, out Giant g, out int side) { g = S.Giants.Count == 0 ? null : S.Barrier(X, target); side = target > X ? 0 : 1; return g == null ? double.NaN : side == 0 ? g.X - Slot : g.X1 + Slot; }
        public virtual void Shift(double d) { X -= d; }
        /// 水平移动 + 自动跳上方块台阶
        protected void Move(double dt, double speed)
        {
            if (speed != 0)
            {
                Dir = speed > 0 ? 1 : -1; double ahead = S.Ground(X + Dir * 5);
                if (ahead < Y - 3.5) { if (!Air) { VY = -Math.Sqrt(2 * Scene.Grav * (Y - ahead + 6)); Air = true; } }
                if (S.Ground(X + Dir * 4) >= Y - 3.5) X += speed * dt;
            }
            double g = S.Ground(X);
            if (Air || g > Y + 3.5) { Air = true; VY += Scene.Grav * dt; Y += VY * dt; if (VY > 0 && Y >= g) { Y = g; VY = 0; Air = false; Landed(); } }
            else Y = g;
        }
        protected virtual void Landed() { S.Puff(X, Y, 3, Pal.Snow1, 14); }
    }

    public class Kid : Body
    {
        public KidLook Look = KidLook.Roll(); public Act State = Act.Idle; double t, target, speed, life, ph, blinkT, emoT = -1, sec, cool; int emo, phase, rounds; Kid foe; bool cursor; Snowman man; double ball, x0; Present gift; Prop home, fire, toy; bool stepL; int play, treat, lastAct = -1, head; double hold;
        static readonly string[] Plays = { "挂彩球", "围树跳舞", "许愿", "摇礼物", "敲门", "进屋取暖", "窗边招呼", "躲冰屋", "舔糖杖", "摇树", "躲猫猫", "拍路灯", "进店逛逛" }; Person guest;
        public int Phase { get { return phase; } }
        public bool Hidden { get { return State == Act.Play && phase == 2 && (play == 5 || play == 7 || play == 12); } }
        public bool Behind { get { return State == Act.Play && phase > 0 && (play == 10 || (play == 1 && Math.Sin(ph) < 0)); } }
        public Kid(Scene s, double x) : base(s, x) { speed = D.Normal("kid.speed", 9, 28); life = D.Exp("kid.stay"); blinkT = S.V.Range(1, 4); ph = S.V.Range(0, 6); if (x < 0 || x > s.W) { State = Act.Walk; target = s.Bound(x, s.V.Range(s.VL + 30, s.VR - 30)); t = 60; } else Decide(); }
        public bool Free { get { return Ride == null && WaitAt == null && (State == Act.Walk || State == Act.Run || State == Act.Idle || State == Act.Catch || State == Act.Wave || State == Act.Jump || State == Act.Cheer); } }
        public string Doing { get { string[] n = { "散步", "奔跑", "发呆", "堆雪人", "打雪仗", "躺雪天使", "接雪花", "滑雪橇", "蹦跳", "烤火", "挥手", "摔倒", "大笑", "愣住", "追礼物", "回家", "欢呼" }; return State == Act.Play ? Plays[play] : n[(int)State]; } }
        public override void Shift(double d) { X -= d; target -= d; if (State != Act.Play) x0 -= d; } // 互动时 x0 是相对物件的偏移
        void Emote(int i, double d) { emo = i; emoT = d; }
        public void Release() { if (man != null) { man.Helpers--; man = null; } foe = null; gift = null; if (toy != null) { toy.In.Remove(this); toy = null; } if (guest != null) { guest.Remove(); guest = null; } }
        void Set(Act a, double time) { Release(); State = a; t = time; phase = 0; ph = 0; WaitAt = null; }
        public void Aboard() { if (State != Act.Leave) Set(Act.Walk, 60); }
        public override void Arrive(int dir) { if (X < -8 || X > S.W + 8) { Gone = true; return; } if (State != Act.Leave) { Set(Act.Walk, 12); target = X + dir * S.V.Range(15, 60); } else t = Math.Max(t, 30); }

        void Decide()
        {
            if (life <= 0) { Leave(); return; }
            if (Behindhand && X < S.VL + 25) { Catchup(); return; } // 落在镜头后面了，先跑上来
            if (D.Chance("kid.interact")) { Prop q = S.Toy(X); if (q != null) { Interact(q); return; } } // 附近没有物件就照常往下掷
            int a = D.Pick(lastAct < 0 ? "kid.act" : "kid.next." + lastAct); lastAct = a; double dur = 3 + D.Exp("kid.do");
            if (D.Chance("kid.emote.on")) Emote(D.Pick("kid.emote"), 1.8);
            // 条件不满足（没有篝火、没地方堆雪人）时退回散步；骰子结果照样记账
            switch (a)
            {
                case 0: Go(Act.Walk); break;
                case 1: Go(Act.Run); break;
                case 2: Set(Act.Idle, dur); break;
                case 3: if (!StartBuild()) Go(Act.Walk); break;
                case 4: if (!StartFight(null)) Go(Act.Run); break;
                case 5: if (S.Ice(X) || S.Base(X - 12) != S.Base(X) || S.Base(X + 12) != S.Base(X)) Go(Act.Walk); else Set(Act.Angel, dur + 2); break;
                case 6: Set(Act.Catch, dur); break;
                case 7: Set(Act.Sled, 9); target = X > (S.VL + S.VR) / 2 ? X - S.V.Range(120, 300) : X + S.V.Range(120, 300); target = S.Bound(X, Math.Max(S.VL + 15, Math.Min(S.VR - 15, target))); break;
                case 8: Set(Act.Jump, dur * 0.7); break;
                case 9: fire = S.Fire(); if (fire == null || S.Barrier(X, fire.X + 10) != null) Go(Act.Walk); else { Set(Act.Fire, 40); target = fire.X + 10 + (X < fire.X + 10 ? -1 : 1) * S.V.Range(17, 27); ball = dur + 4; } break;
                default: Set(Act.Wave, dur * 0.7); break;
            }
        }
        void Catchup() { Set(Act.Run, 30); target = S.Bound(X, S.VL + S.V.Range(0.2, 0.85) * S.VW); }
        /// 镜头往前走时要不要追：前面横着大型地形就不追了，留在这一岸接着玩
        bool Behindhand { get { return S.Moving && (S.Giants.Count == 0 || S.Barrier(X, S.VL + S.VW * 0.5) == null); } }
        /// 要不要过去，每片地形只想一次；排队的人多了就不去
        bool Cross(Giant g, int side) { if (over == g) return true; if (no == g) return false; no = g; if (!S.Room(g, side, 1) || !D.Chance("giant.kid")) return false; over = g; return true; }
        void Interact(Prop q)
        {
            int k; switch (q.Kind) { case 100: k = D.Pick("play.tree"); break; case 3: k = 4 + D.Pick("play.house"); break; case 4: k = 7; break; case 7: k = 8; break; case 5: k = 11; break; case 300: k = 12; break; default: k = q.Kind == 2 ? 9 : 9 + D.Pick("play.pine"); break; }
            StartPlay(q, k); if (k == 1) foreach (Kid o in S.Kids) if (o != this && o.Free && Math.Abs(o.X - q.CX) < 130 && D.Chance("play.join")) o.StartPlay(q, 1);
        }
        public void StartPlay(Prop q, int k)
        {
            Set(Act.Play, 45); toy = q; play = k; double h = q.S.W / 2.0; int side = X < q.CX ? -1 : 1;
            // x0：站位相对物件中心的偏移
            x0 = k == 0 || k == 2 ? S.V.Range(-0.45, 0.45) * h : k == 1 ? side * (h - 3) : k == 3 ? side * h * 0.7 : k == 4 ? q.Door - h - 13 : k == 5 || k == 12 ? q.Door - h : k == 6 ? h - 5 : k == 7 ? 42 - h : k == 10 ? 0 : side * (k == 9 ? 7 : 8);
        }
        void DoPlay(double dt)
        {
            Prop q = toy; if (q == null || !S.Props.Contains(q) || (phase == 0 && t < 0)) { Decide(); return; } double cx = q.CX;
            if (phase == 0)
            {
                target = cx + x0; if (!Toward(dt, speed * 1.4)) return; phase = 1; ph = 0; Dir = play == 6 ? -1 : play == 4 ? 1 : x0 > 0 ? -1 : 1;
                t = play == 1 ? S.V.Range(7, 12) : play == 4 ? 1.3 : play == 5 || play == 12 ? 0.5 : play == 7 ? 0.4 : play == 10 ? S.V.Range(5, 9) : S.V.Range(2.2, 3.6);
                if (play == 1) { ph = x0 > 0 ? 0 : Math.PI; Emote(1, 3); } if (play == 2) Emote(5, 3); if (play == 5) q.Open(1.2, -1); if (play == 6) { q.Act1 = 6; if (q.Who == 2) q.Act2 = 6; q.ElderT = Math.Max(q.ElderT, t + 1); Emote(0, 2); } if (play == 9 || play == 11) q.Shake = t; return;
            }
            if (play == 1) { ph += dt * 1.5; double r = q.S.W / 2.0 - 3; X = cx + Math.Cos(ph) * r; Dir = Math.Sin(ph) > 0 ? -1 : 1; Y = S.Ground(X) - Math.Abs(Math.Sin(t * 7)) * 3; if (emoT <= 0 && S.V.U() < dt * 0.4) Emote(1, 1.6); }
            else if (play == 10) { ph += dt; X = cx + Math.Sin(ph * 1.3) * (q.S.W / 2.0 * 0.55); Dir = Math.Cos(ph * 1.3) > 0 ? 1 : -1; Y = S.Ground(X); }
            else { ph += dt * 8; Move(dt, 0); if (phase == 2) X = cx + x0; }
            if (play == 9 && S.V.U() < dt * 26) { double w = S.V.Range(-1, 1); Spark s = new Spark(); s.X = cx + w * q.S.W * 0.4; s.Y = q.Y - q.S.H * (0.9 - 0.55 * Math.Abs(w)); s.VY = 6; s.G = 90; s.Life = s.Max = 1.4; s.C = Pal.Snow1; s.Size = 2; S.Sparks.Add(s); S.Pile(s.X, 0.4); }
            if (t >= 0) return;
            switch (play)
            {
                case 0: if (q.Hung.Count >= 24) q.Hung.RemoveAt(0); q.Hung.Add(new int[] { (int)X - q.X - 1 + S.V.Int(5) - 2, q.S.H - 24 - S.V.Int(8), Pal.Coat[S.V.Int(7)] }); S.Puff(X, Y - 25, 5, 0xFFE08A, 18, 40); break;
                case 2: q.Shine = 4; for (int i = 0; i < 14; i++) S.Puff(cx, q.Y - q.S.H + 12, 1, 0xFFE9A8, 30, 50); S.Say("有小孩对着圣诞树许了愿"); break;
                case 4: if (phase == 1) { phase = 2; t = 2.6; ph = 0; q.Open(3, q.Who == 1 ? 1 : q.Who == 0 ? 0 : S.V.Int(2)); treat = D.Pick("knock.treat"); return; } hold = 9; Emote(0, 1.8); S.Say("长辈开门送了" + D.Get("knock.treat").Opts[treat]); break;
                case 5: if (phase == 1) { phase = 2; t = 2 + D.Exp("kid.warm"); q.In.Add(this); return; } if (phase == 2) { phase = 3; t = 0.5; q.In.Remove(this); q.Open(1, -1); return; } Emote(4, 1.6); break;
                case 12: if (phase == 1) { phase = 2; t = 4 + D.Exp("kid.warm"); guest = Person.Enter(S, q.B, true); guest.L.Coat = Look.Coat; guest.L.Hair = Look.Hair; guest.L.Skin = Look.Skin; S.People.Add(guest); return; } if (guest != null && !guest.Gone) { if (!guest.Outside) { guest.Bye(); t = 0.1; return; } X = guest.X; Y = S.Ground(X); guest.Remove(); guest = null; } S.Say("有小孩从" + q.B.Def.Name + "里跑出来"); break;
                case 7: if (phase == 1) { phase = 2; t = S.V.Range(4, 10); return; } break;
                case 9: Emote(4, 1.4); Set(Act.Laugh, 1.4); return;
                case 11: q.Shine = 5; break;
            }
            Set(Act.Cheer, 1.1);
        }
        /// 认准一个方向走，走到画面边上才折回来
        void Go(Act a)
        {
            double d = 25 + Math.Abs(D.Normal("kid.go")) * (a == Act.Run ? 1.7 : 1); Set(a, 25); double lo = S.VL + (S.Moving ? S.VW * 0.12 : 12), hi = S.VR - 12; if (head == 0) head = X < (S.VL + S.VR) / 2 ? 1 : -1; if (head > 0 ? X + d > hi : X - d < lo) head = X - lo > hi - X ? -1 : 1; target = Math.Max(S.VL + 12, Math.Min(hi, X + head * d));
            Giant g = S.Giants.Count == 0 ? null : S.Barrier(X, target); if (g == null) return; int side = X <= g.X ? 0 : 1; if (Cross(g, side)) return;
            // 不过去：先走到岸边；已经在岸边就看一会儿，或者掉头沿岸往回走
            target = S.Bound(X, target); if (Math.Abs(target - X) > 14) return; head = side == 0 ? -1 : 1; double back = Math.Max(S.VL + 12, Math.Min(hi, X + head * d));
            if (Math.Abs(back - X) < 14 || (back - X) * head < 0 || D.Chance("shore.look")) { Set(D.R.U() < 0.25 ? Act.Wave : Act.Idle, 3 + D.Exp("kid.do") * 0.7); Dir = -head; } else target = back;
        }
        void Leave()
        {
            Set(Act.Leave, 90); home = D.Chance("kid.home") ? S.House() : null; target = home != null ? home.X + home.Door : X < S.W / 2 ? -14 : S.W + 14; if (S.Giants.Count == 0 || S.Barrier(X, target) == null) return;
            home = null; target = X < S.W / 2 ? -14 : S.W + 14; if (S.Barrier(X, target) != null) target = S.W - target; over = S.Barrier(X, target); // 回家不用过河；两头都拦着才过去
        }
        public bool Going { get { return life <= 0 || State == Act.Leave; } }
        /// 这里人太多了，玩完手上这件事就回去
        public void GoHome() { life = 0; }
        public void Awe() { if (Free) { Set(Act.Wave, S.V.Range(2, 4.5)); Emote(3, 1.6); } }
        public void Chase(Present p) { Set(Act.Gift, 40); gift = p; Emote(3, 1.2); }
        public bool JoinFight() { return Free && StartFight(null); }

        bool StartBuild()
        {
            Snowman m = null; foreach (Snowman k in S.Men) if (!k.Done && k.Melt == 0 && k.Helpers < 3 && Math.Abs(k.X - X) < 170 && S.Barrier(X, k.X) == null) { m = k; break; }
            if (m != null && D.Chance("snowman.join")) { Set(Act.Build, 90); man = m; m.Helpers++; phase = 2; return true; }
            if (S.Men.Count > S.W / 90) return false;
            for (int i = 0; i < 14; i++)
            {
                double x = X + S.V.Range(-150, 150); if (!S.Clear(x, 14) || S.Giants.Count > 0 && (S.Barrier(X, x) != null || S.Barrier(X, x - 40) != null || S.Barrier(X, x + 40) != null)) continue;
                m = new Snowman(); m.X = x; m.Balls = 2 + D.Pick("snowman.balls"); m.Shape = D.Pick("snowman.shape"); m.Size = D.Normal("snowman.size", 0.75, 1.3) * (m.Balls == 4 ? 0.88 : 1); m.Hat = D.Pick("snowman.hat"); m.Nose = D.Pick("snowman.nose"); m.Scarf = D.Pick("snowman.scarf"); m.Skin = D.Pick("snowman.skin");
                m.BuildT = D.Normal("snowman.build", 5, 25); m.Life = D.Exp("snowman.life"); m.Alive = D.Chance("snowman.alive"); m.Helpers = 1; S.Men.Add(m); Set(Act.Build, 90); man = m; phase = 0; x0 = x + (X < x ? -1 : 1) * 36; x0 = Math.Max(10, Math.Min(S.W - 10, x0)); return true;
            }
            return false;
        }
        bool StartFight(Kid who)
        {
            foe = who; cursor = false; bool near = Math.Abs(S.MX - X) < 200 && S.MY > S.H * 0.35 && S.MY < Y;
            if (who == null)
            {
                if (near && D.Chance("fight.cursor")) cursor = true;
                else { double best = 1e9; foreach (Kid k in S.Kids) { double d = Math.Abs(k.X - X); if (k != this && d > 22 && d < 190 && !k.Hidden && k.State != Act.Leave) { d += S.V.Range(0, 90); if (d < best) { best = d; foe = k; } } } if (foe == null) return false; }
            }
            Kid f = foe; Set(Act.Fight, 30); foe = f; rounds = 1 + D.Pick("fight.rounds"); cool = S.V.Range(0.2, 0.7); return true;
        }
        void Throw()
        {
            double tx = cursor ? S.MX : foe.X, ty = cursor ? S.MY : foe.Y - 11; double sx = X + Dir * 4, sy = Y - 14, dx = tx - sx, dy = ty - sy, T = 0.42 + Math.Abs(dx) / 190; double err = 1 + D.Normal("fight.aim");
            Ball b = new Ball(); b.X = sx; b.Y = sy; b.VX = dx / T * err; b.VY = dy / T - Scene.Grav * T / 2; b.Owner = this; b.AtCursor = cursor; b.TX = tx; b.TY = ty; S.Balls.Add(b);
        }
        public void Hit(Ball b)
        {
            if (State == Act.Leave || Ride != null) return; Kid by = b.Owner; Dir = b.VX > 0 ? -1 : 1;
            switch (D.Pick("hit.react"))
            {
                case 0: Set(Act.Laugh, 1.6); Emote(4, 1.6); break;
                case 1: if (!StartFight(by)) Set(Act.Laugh, 1); Emote(3, 1); break;
                case 2: Set(Act.Fall, 1.7); break;
                default: Set(Act.Daze, 1.2); break;
            }
        }
        void Steps(double sp) { ph += Math.Abs(sp) * 0.42 * 0.04; bool l = Math.Sin(ph) > 0; if (l != stepL && !Air) { stepL = l; S.Press(X, 0.5); S.Press(X + 1, 0.4); } }
        bool Toward(double dt, double sp)
        {
            Giant g; int side; double e = Edge(target, out g, out side); if (g != null)
            {
                if (State != Act.Walk && State != Act.Run && State != Act.Leave) { Decide(); return false; } // 只为了玩，不值得过去
                if (over != g) { if (State == Act.Leave) Leave(); else target = S.Bound(X, target); return false; }
                double q = e - X; if (Math.Abs(q) > 2.5) { WaitAt = null; Move(dt, Math.Sign(q) * sp); Steps(sp * 1.6); return false; } Move(dt, 0); Dir = side == 0 ? 1 : -1;
                if (WaitAt != g) { Queue(g, side); t = 90; } else if (State != Act.Leave && S.T - Since > 25 + Slot) { over = null; Decide(); } return false; // 等久了就不等了，接着玩
            }
            double d = target - X; if (Math.Abs(d) < 2) { Move(dt, 0); return true; }
            bool ice = S.Ice(X); Move(dt, Math.Sign(d) * sp * (ice ? 1.6 : 1)); if (!ice) Steps(sp * 1.6); return false;
        }
        public void Step(double dt)
        {
            if (Ride != null) { ph += dt * 6; life -= dt; if (emoT > 0) emoT -= dt; if ((blinkT -= dt) < -0.13) blinkT = S.V.Range(1.5, 5); return; } if (S.Giants.Count > 0 && S.GiantAt(X) != null) { X = S.Bank(X); Y = S.Ground(X); }
            if (X > S.W + 50) { Gone = true; return; } if (X < 24 && Behindhand && State != Act.Leave && State != Act.Run && State != Act.Walk && !Air) Catchup(); if (X < -60) { Gone = true; return; }
            hold -= dt; life -= dt; t -= dt; if (emoT > 0) emoT -= dt; if ((blinkT -= dt) < -0.13) blinkT = S.V.Range(1.5, 5);
            if ((sec += dt) >= 1) { sec -= 1; if (S.Ice(X) && (State == Act.Walk || State == Act.Run) && D.Chance("ice.slip")) { Set(Act.Fall, 1.6); return; } }
            switch (State)
            {
                case Act.Walk: case Act.Run: if (Toward(dt, State == Act.Run ? speed * 2.3 : speed) || t < 0) Decide(); return;
                case Act.Leave: if (X < -12 || X > S.W + 12) { Gone = true; return; }
                    if (Toward(dt, speed * 1.4) || t < 0) { Gone = true; if (home != null) home.Open(0.9, -1); } return;
                case Act.Gift:
                    if (!S.Gifts.Contains(gift)) { Set(Act.Idle, 0.8); return; } target = gift.X; if (Math.Abs(X - target) < 7) { S.Open(gift); Set(Act.Cheer, 2.2); Emote(0, 2); } else Toward(dt, speed * 2.5); return;
                case Act.Play: DoPlay(dt); return;
                case Act.Build: DoBuild(dt); return;
                case Act.Fight:
                    Move(dt, 0); if (!cursor && (foe == null || foe.Gone || foe.Hidden)) { Decide(); return; } Dir = (cursor ? S.MX : foe.X) >= X ? 1 : -1; double o = cool; cool -= dt; if (o > 0 && cool <= 0) { Throw(); rounds--; }
                    if (cool < -0.35) { if (rounds <= 0) Decide(); else cool = S.V.Range(0.5, 1.1); } return;
                case Act.Sled:
                    { double d = target - X; if (Math.Abs(d) < 5 || t < 0) { Set(Act.Cheer, 1.2); return; } Move(dt, Math.Sign(d) * Math.Min(85, 25 + (9 - t) * 60)); if (!Air && S.V.U() < 0.5) S.Puff(X - Dir * 8, Y, 1, Pal.Snow1, 16); if (!Air) S.Press(X, 0.15); return; }
                case Act.Jump: ph += dt * 9; if (!Air) { VY = -Math.Sqrt(2 * Scene.Grav * 9); Air = true; } Move(dt, 0); if (t < 0 && !Air) Decide(); return;
                case Act.Fire: if (phase == 0) { if (Toward(dt, speed * 1.3)) { phase = 1; t = ball; Dir = fire.X + 10 > X ? 1 : -1; } else if (t < 0) Decide(); } else { Move(dt, 0); if (t < 0) Decide(); } return;
                default: ph += dt * 8; Move(dt, 0); if (State == Act.Angel) for (int i = -8; i <= 8; i += 4) S.Press(X + i, dt * 0.2); if (t < 0) Decide(); return;
            }
        }
        void DoBuild(double dt)
        {
            Snowman m = man; if (m == null || !S.Men.Contains(m) || t < 0) { Decide(); return; }
            if (phase == 0) { target = x0; if (Toward(dt, speed * 1.5)) { phase = 1; ball = 0; } }
            else if (phase == 1)
            {
                double goal = m.X - Math.Sign(m.X - x0) * 7; target = goal; ball = Math.Min(1, ball + dt * 0.4); if (Toward(dt, speed * 0.75)) { m.Prog = Math.Max(m.Prog, 0.88 / m.Balls); phase = 2; }
            }
            else
            {
                double side = X < m.X ? -1 : 1; target = m.X + side * (m.R(0) + 6); if (Math.Abs(target - X) > 2.5) { Toward(dt, speed * 1.4); return; }
                Move(dt, 0); Dir = -(int)side; ph += dt * 10; m.Prog = Math.Min(1, m.Prog + dt / m.BuildT); if (S.V.U() < 0.08) S.Puff(X + Dir * 7, Y - 8, 2, Pal.Snow1, 14);
                if (m.Prog >= 1) { Set(Act.Cheer, 2.4); Emote(0, 2.2); }
            }
        }
        public void Pose(Act a, int i) { Release(); State = a; phase = 1; ph = 1.2; emoT = 0; cool = 1; Dir = i % 2 == 0 ? 1 : -1; Air = false; blinkT = 1; }
        public void Draw(Pix c)
        {
            if (Hidden) { if (play == 12 || play == 5) return; if (play == 7 && !(blinkT < 0)) { int ex = (int)X, ey = (int)Y - 5; c.Rect(ex - 2, ey, 2, 2, 0xF4F8FF); c.Rect(ex + 1, ey, 2, 2, 0xF4F8FF); c.Set(ex - 1, ey + 1, Pal.Ink); c.Set(ex + 2, ey + 1, Pal.Ink); } return; }
            bool blink = blinkT < 0; PixelXmas.Pose p = PixelXmas.Pose.Stand; bool rot = false, happy = true; double a = ph; int oy = 0;
            switch (State)
            {
                case Act.Walk: case Act.Run: case Act.Leave: case Act.Gift: p = S.Ice(X) ? PixelXmas.Pose.Cheer : PixelXmas.Pose.Walk; happy = State != Act.Walk || Look.Skin % 2 == 0; break;
                case Act.Play: p = phase == 0 ? PixelXmas.Pose.Walk : play == 0 || play == 1 || play == 3 || play == 11 ? PixelXmas.Pose.Cheer : play == 6 ? PixelXmas.Pose.Wave : play == 4 || play == 8 || play == 9 ? PixelXmas.Pose.Push : play == 10 ? PixelXmas.Pose.Walk : PixelXmas.Pose.Stand; if (play == 1) a = t * 7; if (play == 10) a = ph * 6; break;
                case Act.Build: p = phase == 1 ? PixelXmas.Pose.Push : phase == 2 && Math.Abs(target - X) <= 2.5 ? PixelXmas.Pose.Push : PixelXmas.Pose.Walk; break;
                case Act.Fight: p = PixelXmas.Pose.Throw; a = cool > 0 ? 0 : 1; break;
                case Act.Angel: p = PixelXmas.Pose.Angel; rot = true; break;
                case Act.Catch: case Act.Jump: case Act.Cheer: p = PixelXmas.Pose.Cheer; break;
                case Act.Sled: p = PixelXmas.Pose.Sit; oy = -3; break;
                case Act.Fire: p = phase == 1 ? PixelXmas.Pose.Sit : PixelXmas.Pose.Walk; break;
                case Act.Wave: p = PixelXmas.Pose.Wave; break;
                case Act.Fall: rot = true; p = PixelXmas.Pose.Cheer; happy = false; blink = true; break;
                case Act.Laugh: oy = Math.Sin(ph * 2) > 0 ? -1 : 0; blink = true; break;
                case Act.Daze: happy = false; break;
            }
            if (WaitAt != null && !Air) p = PixelXmas.Pose.Stand; if (Ride != null) { int k = Ride.G.Kind; p = k == 3 ? PixelXmas.Pose.Cheer : Off || HopT < 1 || (k == 4 || k == 5) && Ride.Go ? PixelXmas.Pose.Walk : k == 7 ? PixelXmas.Pose.Sit : k == 2 || Look.Skin % 2 == 0 ? PixelXmas.Pose.Stand : PixelXmas.Pose.Wave; }
            if (Air && (p == PixelXmas.Pose.Walk || p == PixelXmas.Pose.Stand)) p = PixelXmas.Pose.Cheer;
            Pix s = Art.Kid(Look, p, a, blink, happy); int x = (int)Math.Round(X), y = (int)Math.Round(Y) + oy;
            if (rot) { c.Draw(s, x - Art.KH / 2, y - 21, Dir < 0, true); return; }
            if (State == Act.Sled) { int d = Dir; c.Rect(x - 9, y + 1, 18, 2, Pal.Red); c.Rect(x - 9, y + 2, 18, 1, Pal.RedD); c.Rect(x - 8, y + 4 - 1, 17, 1, Pal.Gold); c.Rect(d > 0 ? x + 9 : x - 11, y - 1, 2, 3, Pal.Gold); }
            if (State == Act.Build && phase == 1) { double r = 2 + ball * 4.5; int bx = x + Dir * (int)(7 + r); c.Ball(bx, y - r + 1, r + 0.8, 0x7F9FCB, 0x7F9FCB, 0x7F9FCB); c.Ball(bx, y - r + 1, r, Pal.Snow1, Pal.Snow2, Pal.Snow3); double q = X * 0.35; c.Set(bx + (int)(Math.Cos(q) * r * 0.6), y - (int)r + 1 + (int)(Math.Sin(q) * r * 0.6), Pal.Snow4); }
            c.Draw(s, Dir > 0 ? x - Art.KX : x - (Art.KW - 1 - Art.KX), y - Art.KY + 1, Dir < 0);
            if (State == Act.Play && phase == 1 && play == 0) { c.Rect(x - 2, y - 28, 4, 4, Pal.Coat[(Look.Coat + 3) % 7]); c.Set(x - 1, y - 27, 0xFFFFFF); c.Rect(x - 1, y - 29, 2, 1, Pal.Gold); }
            if (State == Act.Play && phase == 1 && play == 3) c.Draw(Art.Gift(Look.Coat % 4), x - 6 + (Math.Sin(ph * 2.5) > 0 ? 1 : -1), y - 37);
            if (hold > 0 && !rot && (State == Act.Walk || State == Act.Run || State == Act.Idle || State == Act.Cheer)) Art.Treat(c, x + (Dir > 0 ? 5 : -8), y - 11, treat);
            if (State == Act.Fire && phase == 1) { for (int i = 0; i < 9; i++) c.Set(x + Dir * (6 + i), y - 5 - i / 3, 0x8A5A3C); c.Rect(x + Dir * 15 - 1, y - 9, 3, 3, Math.Sin(blinkT) > 0.5 ? 0xF3D3A0 : 0xFFF8EC); }
        }
        public void DrawEmote(Pix c)
        {
            if (emoT <= 0 || Hidden) return; Pix e = Art.Emote(emo); int up = State == Act.Fall || State == Act.Angel ? 24 : 36; c.Draw(e, (int)X - e.W / 2, (int)Y - up - (int)(Math.Sin(emoT * 5) * 1.5), false, false, (int)(255 * Math.Min(1, emoT * 3)));
        }
    }

    public class Critter : Body
    {
        public int Kind; double t, target, life = D.Exp("animal.stay"), ph; bool go; static readonly double[] Sp = { 24, 30, 9, 11, 13, 19 };
        public override void Shift(double d) { X -= d; target -= d; }
        public Critter(Scene s, double x) : base(s, x) { Kind = s.Species(x); go = true; target = s.V.Range(s.VL + 20, s.VR - 20); t = 40; if (x > 0 && x < s.W) target = x + s.V.Range(-40, 40); target = s.Bound(x, target); }
        public void Step(double dt)
        {
            life -= dt; t -= dt; if (X < -40) { Gone = true; return; } if (S.Giants.Count > 0) { if (S.GiantAt(X) != null) { X = S.Bank(X); Y = S.Ground(X); } target = S.Bound(X, target); }
            if (go)
            {
                double d = target - X; if (Math.Abs(d) < 2 || t < 0) { if (life <= 0) { Gone = true; return; } go = false; t = S.V.Range(1, 6); return; }
                if (Kind == 1 && !Air && S.Ground(X + Math.Sign(d) * 5) >= Y - 3.5) { // 前面是台阶时不小跳，交给 Move 用足够的高度跳上去
                    VY = -52; Air = true; }
                Move(dt, Math.Sign(d) * Sp[Kind]); ph += dt * Sp[Kind] * 0.35;
            }
            else { Move(dt, 0); if (t < 0) { go = true; t = 40; if (life <= 0) target = X < S.W / 2 ? -20 : S.W + 20; else target = Math.Max(S.VL + 12, Math.Min(S.VR - 12, X + S.V.Range(-90, 90) + (S.Moving ? 25 : 0))); } }
        }
        public bool Going { get { return life <= 0; } } public void GoHome() { life = 0; }
        public void March(double x) { go = true; target = x; t = 1e6; life = 1e6; }
        protected override void Landed() { }
        public void Draw(Pix c) { Pix p = Kind == 5 ? Art.Deer(go ? (int)ph : 0, false) : Art.Animal(Kind, go ? (int)ph : 0); c.Draw(p, (int)Math.Round(X) - p.W / 2, (int)Math.Round(Y) - p.H + 2, Dir < 0); }
    }
}
