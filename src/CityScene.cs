// Scene 的城市部分：街区生成、地下、高空、车辆的模拟与绘制
using System;
using System.Collections.Generic;

namespace PixelXmas
{
    public partial class Scene
    {
        public static double FixedHour = -1; public double Hour { get { if (FixedHour >= 0) return FixedHour; if (!Cfg.Clock) return 19; DateTime n = DateTime.Now; return n.Hour + n.Minute / 60.0; } }
        public List<Person> People = new List<Person>(); List<Car> cars = new List<Car>(); List<Flyer> flyers = new List<Flyer>(); List<Nook> nooks = new List<Nook>(); double nCar, nFly, nWalk = 2;
        public int District { get { return here.District; } } public bool InWild { get { return here.Wild; } } public int Heading { get { return here.Dir; } } public int Deep { get { return here.Deep; } }

        /// 地表定型后，在没有地下室的地方挖出浅层空间
        static readonly int[] NookMin = { 0, 0, 0, 70, 58, 50, 56, 0, 0, 44, 48, 0, 0 }; // 每种洞至少多宽，里面的动物和东西才放得下
        void DigNooks(Chunk ch, List<Prop> mine, int width, Rng v)
        {
            int x = 6; while (x < width - 40)
            {
                int w = 40 + v.Int(38); Prop hit = null; foreach (Prop p in mine) if (p.B != null && p.B.BF > 0) { int a = p.X - (int)ch.X; if (x < a + p.S.W + 6 && x + w > a - 6) hit = p; }
                if (hit != null) { x = hit.X - (int)ch.X + hit.S.W + 7; continue; } if (x + w > width - 4) break; int k = D.Pick(ch.Wild ? "wild.under" : "under"); w = Math.Max(w, NookMin[k]); bool fit = k > 0 && x + w <= width - 4 && !mine.Exists(delegate(Prop p) { int a = p.X - (int)ch.X; return p.B != null && p.B.BF > 0 && x < a + p.S.W + 6 && x + w > a - 6; }); if (fit) { Nook n = new Nook(); n.Kind = k; n.X = ch.X + x; n.W = w; n.Seed = v.Int(9999); nooks.Add(n); } x += w + 26 + v.Int(60);
            }
        }
        void ShiftCity(int d)
        {
            ShiftSad(d); foreach (Person p in People) p.Shift(d); foreach (Car c in cars) { c.X -= d; c.StopX -= d; } foreach (Flyer f in flyers) f.X -= d; foreach (Nook n in nooks) n.X -= d; nooks.RemoveAll(delegate(Nook n) { return n.X + n.W < 0; }); foreach (Prop p in Props) if (p.B != null && p.X + p.S.W < 0) p.B.Dead = true;
        }
        void StepCity(double dt)
        {
            foreach (Prop p in Props) if (p.B != null) p.B.StepLift(dt);
            foreach (Prop p in Props) if (p.B != null && !p.B.Inited && p.X < W + 40) { p.B.Inited = true; int n = D.Poisson("bld.people", p.B.Load(Hour) * Inside(p)); if (p.B.Def.Uni != '-' && n == 0 && p.B.Open(Hour)) n = 1; for (int i = 0; i < n && People.Count < 240; i++) People.Add(new Person(this, p.B, p.B.Def.Uni != '-' && (i == 0 || V.U() < 0.3))); }
            for (int i = People.Count - 1; i >= 0; i--) { People[i].Step(dt); if (People[i].Gone) { People[i].Remove(); People.RemoveAt(i); } }
            StepWalkers(dt);
            if ((nCar -= dt) <= 0) { nCar = D.Exp("ev.car") * (here.Wild ? 3 : Math.Max(0.8, Math.Min(2.5, 2.6 / (WantWalk + 0.6)))); if (cars.Count < 4) { Car c = new Car(); c.P = CityData.Pieces[here.Wild ? D.Get("wild.car").Opts[D.Pick("wild.car")] : CityData.Cars[D.Pick("car.kind")]]; c.S = Gfx.Bake(c.P); double ex = Entry(-c.P.W, W + 10); c.Dir = ex < 0 ? 1 : -1; c.V = V.Range(38, 70); if (!double.IsNaN(ex) && GiantAt(ex + c.P.W) == null) { c.X = ex; c.Y = Ground(c.X); c.Seed = V.Int(99); cars.Add(c); } } }
            if ((nFly -= dt) <= 0) { nFly = D.Exp("ev.fly"); if (Cfg.Sky && flyers.Count < 3) StartFly(); }
            StepEvent(dt); StepSad(dt); StepCars(dt);
            foreach (Flyer f in flyers) { f.T += dt; f.X += f.Dir * f.V * dt; } flyers.RemoveAll(delegate(Flyer f) { return f.X < -90 || f.X > W + 60; });
            foreach (Chunk c in chunks) if (c.Deep == 1) StepTrain(c, dt);
            foreach (Prop p in Props) if (p.B != null && p.B.Def.Roof == "stack" && V.U() < dt * 5) { Spark s = new Spark(); s.X = p.X + p.S.W / 5 + 6 + (V.U() < 0.5 ? p.S.W / 2 : 0); s.Y = Base(p.X + 4) - p.S.H + 2; s.VX = Wind * 0.3 + 2; s.VY = -11; s.Life = s.Max = 3.2; s.C = 0xD5DCEA; s.Size = 3; Sparks.Add(s); }
        }
        void StartFly() { Flyer f = new Flyer(); f.P = CityData.Pieces[CityData.Fly[D.Pick("fly.kind")]]; f.S = Gfx.Bake(f.P); f.Dir = V.U() < 0.5 ? 1 : -1; f.V = V.Range(12, 30); f.X = f.Dir > 0 ? -f.P.W : W + 5; f.Y = V.Range(62, Math.Max(70, H * 0.38)); flyers.Add(f); }
        /// 前面横着大型地形时：江海上渡轮，高山走隧道，别处没有路，只能掉头。返回 true 表示停在岸边
        bool AtShore(Car c, double dt)
        {
            if (c.At != null) { if (Giants.Contains(c.At)) return true; c.At = null; }
            foreach (Giant g in Giants)
            {
                if (g.Kind == 4) continue; bool r = c.Dir > 0; int wait = 0; foreach (Car o in cars) if (o.At == g && o.Side == (r ? 0 : 1)) wait++;
                double gap = ((r ? g.X : g.X1) - (r ? c.X + c.P.W : c.X)) * c.Dir; if (gap < -14 || gap - wait * 48 > c.V * dt + 1) continue;
                c.StopX = double.NaN; if (g.Kind < 2 && wait < 2 && c.P.W < g.Len / 2) { c.At = g; c.Side = r ? 0 : 1; return true; } c.Dir = -c.Dir; return false;
            }
            return false;
        }
        void StepCars(double dt)
        {
            foreach (Car c in cars)
            {
                if (c.Boat != null || AtShore(c, dt)) continue; if (!double.IsNaN(c.StopX) && (c.StopX - c.X) * c.Dir <= 0) { c.Held = true; c.StopT -= dt; if (c.StopT > 0) continue; c.StopX = double.NaN; c.Held = false; }
                c.X += c.Dir * c.V * dt; double g = Math.Min(Ground(c.X + 6), Ground(c.X + c.P.W - 6)), m = 70 * dt; c.Y += Math.Max(-m, Math.Min(m, g - c.Y)); if (Weather > 1 && V.U() < 0.2) Puff(c.X + (c.Dir > 0 ? 4 : c.P.W - 4), c.Y, 1, Pal.Snow1, 10);
            }
            cars.RemoveAll(delegate(Car c) { return c.X < -80 || c.X > W + 40 && c.Boat == null || c.Boat != null && !Giants.Contains(c.Boat.G); });
        }
        void StepTrain(Chunk c, double dt)
        {
            double w = c.Span; if (c.TrainWait > 0) { c.TrainWait -= dt; if (c.TrainWait <= 0) { c.TrainX = -190; c.Stopped = 0; } return; }
            Prop st = null; foreach (Prop p in Props) if (p.B != null && p.B.Def.Name == "地铁站" && p.B.BF == 2 && p.X >= c.X && p.X < c.X + chunkCols * B) st = p;
            if (st != null && c.Stopped >= 0 && c.Stopped < 5) { double stop = st.X - c.X - c.L + st.S.W / 2 - 92; if (c.TrainX >= stop)
                {
                    if (c.Stopped == 0)
                    {
                        // 站台上的人走到最近的车门上车，车里的人从车门出来再上楼
                        c.TrainX = stop; List<double> door = new List<double>(); for (int i = 0; i < 3; i++) { double x = st.S.W / 2 - 62 + i * 62; if (x > 8 && x < st.S.W - 8) door.Add(x); }
                        foreach (Person p in st.B.People) if (p.F == -2 && p.Up == -2 * Bld.FH && V.U() < 0.6) { double b = 1e9; foreach (double x in door) if (Math.Abs(x - p.LX) < Math.Abs(b - p.LX)) b = x; if (Math.Abs(b - p.LX) < 90) p.Board(b); }
                        int n = D.Poisson("metro.off", 2); for (int i = 0; i < n && People.Count < 240; i++) People.Add(Person.Alight(this, st.B, door[V.Int(door.Count)] + V.Range(-2, 2)));
                    }
                    c.Stopped += dt; return;
                }
            }
            c.TrainX += 95 * dt; if (c.TrainX > w + 10) { c.TrainWait = D.Exp("ev.train"); }
        }
        public Prop BuildingNear(double x) { return null; }

        // ================= 绘制 =================
        /// 楼上部分：室内、居民、外墙、屋顶动画
        void DrawBuilding(Pix c, Prop p)
        {
            Bld b = p.B; int sy = Base(p.X + 4), top = sy - b.Upper.H; c.Draw(b.Upper, p.X, top); double hour = Hour; bool open = b.Open(hour);
            foreach (Room r in b.Rooms) if (r.F >= 0) foreach (Placed q in r.Items) Gfx.Anim(c, q.P, p.X + q.X, sy - r.F * Bld.FH - 1, T, q.X + r.F * 7 + b.Seed % 50, false);
            if (b.RoofTop) { int hx = p.X + b.Shaft - 7, hy = sy - b.F * Bld.FH - 4; c.Rect(hx, hy - Hut - 4, 15, Hut + 4, Gfx.Dark(b.Mat)); c.Rect(hx + 1, hy - Hut - 3, 13, Hut + 3, Gfx.Light(b.Mat)); c.Rect(hx + 1, hy - Hut - 1, 13, Hut + 1, Gfx.Dark(b.Mat)); c.Rect(hx + 2, hy - Hut, 11, Hut, 0x565E7C); c.Rect(hx - 1, hy - Hut - 6, 17, 2, Pal.Snow1); }
            DrawShaft(c, p, sy, true); foreach (Person q in b.People) if (!q.Between && q.F >= 0) q.Draw(c, sy); Shade(c, p, sy, true, open);
            c.Draw(b.Over, p.X - 3, top); int cx = p.X + b.W / 2;
            switch (b.Def.Roof)
            {
                case "blades": for (int k = 0; k < 4; k++) { double a = T * 0.7 + k * Math.PI / 2; for (int i = 2; i < 24; i++) { int x = cx + (int)Math.Round(Math.Cos(a) * i), y = top + 14 + (int)Math.Round(Math.Sin(a) * i); c.Rect(x, y, 2, 2, i % 5 == 0 ? Pal.WoodD : i > 6 ? Pal.Cream : Pal.Wood); } } c.Rect(cx - 1, top + 13, 4, 4, Pal.WoodDD); break;
                case "light": c.Glow(cx, top + 12, 14, 0xFFE9A8, 1); break;
                case "crane": int hx = p.X + 8 + (int)((Math.Sin(T * 0.25) * 0.5 + 0.5) * (b.W / 2 - 16)), len = 10 + (int)(8 * Math.Sin(T * 0.4)); c.Rect(hx, top + 10, 1, len, 0x2A3052); c.Rect(hx - 3, top + 10 + len, 7, 4, Pal.RedD); break;
                case "siren": bool on = Math.Sin(T * 5) > 0; c.Rect(cx - 4, top + b.RoofH - 7, 4, 2, on ? 0xFF4A55 : 0x7A2A3A); c.Rect(cx, top + b.RoofH - 7, 4, 2, on ? 0x2A3E7A : 0x5AA0FF); break;
                case "clock": double hh = Hour; Hand(c, cx, top + 16, 3, hh / 12 * Math.PI * 2, Pal.Ink); Hand(c, cx, top + 16, 5, (hh % 1) * Math.PI * 2, Pal.RedD); break;
                case "tower": case "dish": if (Math.Sin(T * 3) > 0) c.Rect(b.Def.Roof == "tower" ? p.X + b.W - 21 : cx + 2, top + (b.Def.Roof == "tower" ? 0 : b.RoofH - 13), 1, 1, 0xFF4A55); break;
            }
            if (b.Fire > 0) DrawFire(c, p, sy); if (b.Party > 0) for (int i = 0; i < b.F * 2; i++) c.Glow(p.X + 10 + (int)(Pix.Hash(i, (int)(T * 3), 3) * (b.W - 20)), sy - i / 2 * Bld.FH - 14, 20, BulbColor(i + (int)(T * 3)), 0.9);
            int n = 0; if (b.F <= 3) for (int x = 2; x < b.W - 1; x += 6) { double l = Lit(n); int col = BulbColor(n++), yy = top + b.RoofH + (n % 2); c.Rect(p.X + x, yy, 2, 2, Pix.Mix(Pix.Mix(col, 0x1A2140, 0.6), col, l)); }
        }
        /// 井道里的东西（轿厢、坐电梯和爬楼梯的人）。跨过地面或屋顶时分段画：每段只露出井道里看得见的那一截，被地面、楼板和屋顶小屋挡住的部分不画
        const int Hut = 27; // 屋顶小屋门洞的高度
        void DrawShaft(Pix c, Prop p, int g, bool upper)
        {
            Bld b = p.B; if (b.F + b.BF < 2) return; bool lift = b.ShaftKind == 1; int mx = p.X + b.Shaft, top = g - b.F * Bld.FH;
            for (int k = 0; k < (upper && b.RoofTop ? 2 : 1); k++)
            {
                int y0 = !upper ? g + 2 : k == 0 ? top + 1 : top - 4 - Hut, y1 = !upper ? g + b.BF * Bld.FH : k == 0 ? g : top - 4; bool on = false;
                if (lift) { double cy = b.Car + b.Raise(b.Car); int y = g - (int)Math.Round(cy); if (y > y0 && y - 28 < y1) { Slot(c, mx, 5, y0, y1); on = true; DrawLift(c, mx, y, true); } }
                foreach (Person q in b.People) if (q.Between) { if (!on) { Slot(c, mx, lift || k == 1 ? 5 : 12, y0, y1); on = true; } q.Draw(c, g); }
                if (on) c.NoMask();
            }
        }
        static void Slot(Pix c, int mx, int half, int y0, int y1) { int[] t = new int[half * 2 + 1], b = new int[half * 2 + 1]; for (int i = 0; i < t.Length; i++) { t[i] = y0; b[i] = y1; } c.Mask(mx - half, t, b); }
        static void Hand(Pix c, int x, int y, int len, double a, int rgb) { for (int i = 0; i <= len; i++) c.Set(x + (int)Math.Round(Math.Sin(a) * i), y - (int)Math.Round(Math.Cos(a) * i), rgb); }
        void DrawLift(Pix c, int x, int y, bool cable) { c.Rect(x - 5, y - 27, 11, 27, 0xC6CEDC); c.Rect(x - 4, y - 26, 9, 25, 0xF2DFB0); if (cable) c.Rect(x, y - 40, 1, 13, 0x3C435E); }
        /// 没人的房间关灯变暗，打烊的店整体熄灯
        void Shade(Pix c, Prop p, int sy, bool upper, bool open, int only = 0, int skip = 0)
        {
            Bld b = p.B; foreach (Room r in b.Rooms)
            {
                if (r.F >= 0 != upper || r.F == b.F || only != 0 && r.F != only || skip != 0 && r.F == skip) continue; if (b.Dark > 0) { c.RectA(p.X + r.X, sy - r.F * Bld.FH - Bld.FH + 2, r.W, Bld.FH - 2, 0x0A0F28, 190); continue; } bool lit = open && b.Def.Hours != "H"; if (!lit) foreach (Person q in b.People) if (q.F == r.F && q.LX >= r.X && q.LX < r.X + r.W) { lit = true; break; }
                if (lit && b.Def.Hours == "H" && (Hour >= 23 || Hour < 6) && r.Spots.Exists(delegate(Spot s) { return s.Pose == 'L' && s.User != null; })) lit = false;
                int fy = sy - r.F * Bld.FH; if (!lit)
                {
                    // 白天没人的房间有天光，只稍微暗一点；晚上一部分窗户留着暖色小灯
                    double h = Hour, day = Math.Max(0, Math.Min(1, Math.Min(h - 6.5, 18 - h) / 1.5)), odds = h >= 17 && h < 23 ? (b.Def.Hours == "H" ? 0.5 : 0.28) : 0.12; bool lamp = day < 0.5 && b.Dark <= 0 && Pix.Hash(r.X + r.F * 131, b.Seed, 77) < odds;
                    if (lamp) { c.RectA(p.X + r.X, fy - Bld.FH + 2, r.W, Bld.FH - 2, 0x3A2A3E, 70); c.Glow(p.X + r.X + r.W / 2, fy - Bld.FH + 8, Math.Min(20, r.W / 2 + 4), 0xFFD48A, 0.6); } else c.RectA(p.X + r.X, fy - Bld.FH + 2, r.W, Bld.FH - 2, 0x1A2348, (int)(125 - 90 * day));
                }
                else c.Glow(p.X + r.X + r.W / 2, fy - Bld.FH + 6, Math.Min(18, r.W / 2), 0xFFE2A0, 0.35);
            }
        }
        void DrawStreetItem(Pix c, Prop p, int y) { c.Draw(p.S, p.X, y); Gfx.Anim(c, p.Item, p.X + 1, y + p.S.H, T, p.Seed % 60, false); }
        /// 露天坐在车上的人：车名、横坐标、脚离地多高、衣着
        static readonly object[][] Seats = { new object[] { "快递三轮", 21, 4, 'r' }, new object[] { "摩托车", 8, 5, '-' }, new object[] { "自行车客", 8, 4, '-' }, new object[] { "马拉雪橇", 9, 3, '-' }, new object[] { "马拉雪橇", 18, 3, '-' } };
        void DrawRiders(Pix c, Car k, int x, int y, bool inside) { foreach (object[] o in Seats) if ((string)o[0] == k.P.Name && inside == (k.P.Name == "马拉雪橇")) { int lx = (int)o[1]; Person v = Person.Extra(k.Seed * 7 + lx, (char)o[3]); int px = k.Dir > 0 ? x + lx : x + k.P.W - 1 - lx, fy = y - (int)o[2]; Person.Put(c, v.Figure('T'), px, fy, k.Dir); if (k.P.Name == "摩托车") { c.Rect(k.Dir > 0 ? px - 2 : px - 5, fy - 20, 8, 3, Pal.Red); c.Rect(k.Dir > 0 ? px - 3 : px + 2, fy - 18, 2, 5, Pal.Red); } } }
        void DrawTraffic(Pix c) { foreach (Car k in cars) { int x = (int)k.X, y = (int)Math.Round(k.Y); DrawRiders(c, k, x, y, true); c.Draw(k.S, x - 1, y - k.S.H + 1, k.Dir < 0); Gfx.Anim(c, k.P, x, y + 1, T, k.Seed, k.Dir < 0); DrawRiders(c, k, x, y, false); c.Glow(k.Dir > 0 ? x + k.P.W + 4 : x - 4, y - 6, 9, 0xFFF0B8, 0.7); } }
        void DrawAir(Pix c)
        {
            foreach (Flyer f in flyers) { int y = (int)(f.Y + Math.Sin(f.T * 0.9) * 4); if (f.P.Name == "滑翔伞") { DrawGlider(c, (int)f.X + 15, y, f); continue; } c.Draw(f.S, (int)f.X, y - f.S.H, f.Dir < 0); Gfx.Anim(c, f.P, (int)f.X + 1, y, T, 3, f.Dir < 0); }
            foreach (Chunk k in chunks)
            {
                if (k.Air == 0) continue; int w = k.Span, x0 = (int)k.X + k.L, y = H - 64 - (k.Air == 1 ? 150 : 108);
                for (int s = 0; s < 2; s++) { int ex = s == 0 ? x0 + 14 : x0 + w - 28; c.Rect(ex + 2, y, 10, H - y, 0x5E6A8C); c.Rect(ex + 2, y, 2, H - y, 0x7D89A8); for (int q = y + 30; q < H - 60; q += 9) c.Rect(ex + 5, q, 5, 4, 0xFFE0A0); }
                if (k.Air == 1) { for (int x = 20; x < w - 20; x += 1) { double u = x % 160 / 160.0 * 2 - 1; c.Blend(x0 + x, y + (int)(7 * (1 - u * u)), 0x94A2C2, 235); } for (int x = 160; x < w - 60; x += 160) { c.Rect(x0 + x, y - 2, 3, H - y, 0x55607F); c.Rect(x0 + x - 4, y - 2, 11, 2, 0x7D89A8); } for (int i = 0; i < 6; i++) { double q = 18 + (T * 9 + i * (w - 36) / 6.0) % (w - 36), u = q % 160 / 160 * 2 - 1; int gx = x0 + (int)q, gy = y + (int)(7 * (1 - u * u)); c.Rect(gx, gy, 1, 6, 0x94A2C2); int col = Pal.Coat[i % 7]; c.Rect(gx - 7, gy + 6, 15, 12, col); c.Rect(gx - 5, gy + 7, 11, 7, 0xCDEBFF); c.Rect(gx - 7, gy + 5, 15, 1, Pal.Snow1); Person v = Person.Extra(k.Seed2 + i, '-', i % 3); Person.Part(c, v.Still, 7, v.HeadY, 8, 7, gx - 4, gy + 7); } }
                else {
                     c.Rect(x0, y, w, 5, 0x7D89A8); c.Rect(x0, y, w, 1, Pal.Snow1); c.Rect(x0, y + 4, w, 1, 0x55607F); for (int x = 40; x < w; x += 100) { c.Rect(x0 + x, y + 5, 6, H - y - 5, 0x6C7896); c.Rect(x0 + x - 4, y + 5, 14, 3, 0x6C7896); } double q = (T * 46 + k.Seed % 500) % (w + 700) - 160; TrainBody(c, x0 + (int)q, y, 3, 48, 17, Pal.Coat[k.Seed % 7], x0 + 12, x0 + w - 12); }
                Station(c, x0 + 2, y, k.Air, 1, k.Seed2); Station(c, x0 + w - 42, y, k.Air, -1, k.Seed2 + 5);
            }
        }
        /// 高架两头的站房：车和吊厢从侧面的门洞开进去，被正面的墙挡住，不会半空消失
        void Station(Pix c, int x, int y, int air, int d, int seed)
        {
            int top = air == 1 ? y - 9 : y - 25, bot = air == 1 ? y + 25 : y + 5, w = 40, wall = 0xD9C4A4, dk = 0xA98C6C; c.Rect(x, top, w, bot - top, wall); for (int i = 6; i < bot - top; i += 6) c.Rect(x, top + i, w, 1, Pix.Mix(wall, dk, 0.35)); int mx = d > 0 ? x + w - 3 : x; c.Rect(mx, top + 5, 3, bot - top - 8, 0x3A3448); c.Rect(d > 0 ? mx - 1 : mx + 3, top + 4, 1, bot - top - 6, dk);
            c.Rect(x - 1, bot, w + 2, 3, 0x6C7896); c.Rect(x - 1, bot, w + 2, 1, 0x94A2C2); for (int i = 0; i < 6; i++) c.Rect(x - 3 + i * 2, top - 1 - i, w + 6 - i * 4, 1, i > 3 ? Pal.Snow2 : i > 0 ? Pal.Red : Pal.RedD); c.Rect(x + 6, top - 7, w - 12, 1, Pal.Snow1); c.Rect(x - 3, top - 2, 2, 1, Pal.Snow1); c.Rect(x + w + 1, top - 2, 2, 1, Pal.Snow1);
            if (air == 1)
            { // 窗里是带动缆绳的大轮
                int cx = x + w / 2 - d * 3, cy = y + 8; c.Rect(cx - 12, cy - 11, 24, 21, 0x2E3654); for (int i = 0; i < 48; i++) { double a = i * Math.PI / 24; c.Rect(cx + (int)Math.Round(Math.Cos(a) * 8) - 1, cy + (int)Math.Round(Math.Sin(a) * 8) - 1, 2, 2, i % 2 == 0 ? 0xC6CEDC : 0x94A2C2); } for (int i = 0; i < 3; i++) { double a = T * 1.1 * d + i * Math.PI / 3; int ax = (int)Math.Round(Math.Cos(a) * 7), ay = (int)Math.Round(Math.Sin(a) * 7); c.Line(cx - ax, cy - ay, cx + ax, cy + ay, 0x7D89A8); } c.Rect(cx - 1, cy - 1, 3, 3, Pal.Gold);
            }
            else for (int i = 0; i < 3; i++)
                { // 候车的人，都望着门洞外车来的方向
                    int wx = x + 4 + i * 11 + (d < 0 ? 3 : 0); c.Rect(wx, top + 6, 8, 17, 0xFFE6A8); c.Rect(wx, top + 6, 8, 1, dk); c.Rect(wx + 3, top + 6, 1, 17, Pix.Mix(0xFFE6A8, dk, 0.5)); if (Pix.Hash(i, 3, seed) > 0.4) { Person v = Person.Extra(seed + i * 7); Person.Part(c, v.Still, 7, v.HeadY - 1, 8, 16, wx, top + 7, d < 0); }
                }
        }
        /// 滑翔伞：四根伞绳都收到两只手上，手臂举着握住绳头
        public void DrawGlider(Pix c, int x, int y, Flyer f)
        {
            int d = f.Dir, sway = (int)Math.Round(Math.Sin(f.T * 1.3) * 1.4), px = x + sway; Person who = Person.Extra((int)(f.V * 331)); Pix s = who.Figure('C'); int a = Pal.Coat[(int)(f.V * 7) % 7], b = Pix.Mix(a, 0xFFFFFF, 0.65); int lift = who.Up2 ? 2 : 0, lx = d > 0 ? px - 3 : px + 3, rx = d > 0 ? px + 5 : px - 5, ly = y - 21 - lift, ry = y - 23 + lift;
            foreach (int i in new int[] { -15, -6, 6, 15 }) c.Line(x + i, y - 35 + i * i / 30 + 4, i < 0 == d > 0 ? lx : rx, i < 0 == d > 0 ? ly : ry, 0xE8ECF6, 210);
            for (int i = -17; i <= 17; i++) { int ty = y - 37 + i * i / 30; int col = (i + 17) / 5 % 2 == 0 ? a : b; c.Rect(x + i, ty, 1, 5, col); c.Set(x + i, ty, Pix.Mix(col, 0xFFFFFF, 0.5)); c.Set(x + i, ty + 4, Pix.Mix(col, 0x201C40, 0.3)); }
            c.Draw(s, d > 0 ? px - 10 : px - 11, y - 29, d < 0);
        }
        void TrainBody(Pix c, int x, int bottom, int n, int cw, int h, int col, int lo, int hi, bool open = false)
        {
            Action<int, int, int, int, int> R = delegate(int rx, int ry, int rw, int rh, int rgb) { int a = Math.Max(rx, lo), b = Math.Min(rx + rw, hi); if (b > a) c.Rect(a, ry, b - a, rh, rgb); };
            for (int i = 0; i < n; i++) { int cx = x + i * (cw + 2); R(cx, bottom - h, cw, h - 1, 0xE4E9F2); R(cx, bottom - 7, cw, 3, col); R(cx, bottom - h, cw, 1, 0xF9FBFF); R(cx, bottom - 2, cw, 2, 0x39425F); for (int k = 3; k < cw - 8; k += 11) { R(cx + k, bottom - h + 3, 8, 6, 0xFFE6A0); if (Pix.Hash(i, k, 8) > 0.35) { Person v = Person.Extra((col & 0xFFF) + i * 64 + k, '-', (i + k) % 5 == 0 ? 2 : 0); Person.Part(c, v.Still, 7, v.HeadY, 8, 6, cx + k, bottom - h + 3, k % 2 == 0, lo, hi); } } R(cx + cw, bottom - 6, 2, 2, 0x39425F); if (cw == 60) { R(cx + 25, bottom - h + 2, 10, h - 4, 0x94A2C2); if (open) R(cx + 26, bottom - h + 3, 8, h - 5, 0xFFF0C4); else { R(cx + 26, bottom - h + 3, 8, h - 5, 0xD3DCEA); R(cx + 29, bottom - h + 3, 1, h - 5, 0x94A2C2); } } }
        }

        /// 地表以下：深层贯通空间、浅层洞穴、建筑地下室
        void DrawUnder(Pix c)
        {
            foreach (Nook n in nooks) if (n.X < VR && n.X + n.W > VL) DrawNook(c, n); foreach (Chunk k in chunks) if (k.Deep > 0 && k.X < VR + 2) DrawDeep(c, k);
            foreach (Prop p in Props) if (p.Kind == 302 && (p.Big == 4 || p.Big == 6) && p.X < VR + 5) { int g = Base(p.X + 4) + 1; Water(c, p.X, g + 1, p.S.W, 9); for (int x = 0; x < p.S.W; x++) if ((x + p.Seed) % 13 < 5) c.Rect(p.X + x, g, 1, 2, x % 13 == 0 ? Pal.Snow3 : Pal.Snow1); }
            foreach (Prop p in Props)
            {
                if (p.B == null || p.B.BF == 0 || p.X > VR || p.X + p.S.W < VL) continue; Bld b = p.B; int sy = Base(p.X + 4) + 1; for (int y = 0; y < b.Lower.H; y++) for (int x = 0; x < b.W; x++) if (y > 1) { int v = b.Lower.P[y * b.W + x]; if (v != 0) c.Set(p.X + x, sy - 1 + y, v); }
                foreach (Room r in b.Rooms) if (r.F < 0) foreach (Placed q in r.Items) Gfx.Anim(c, q.P, p.X + q.X, sy - 1 - r.F * Bld.FH - 1, T, q.X + b.Seed % 50, false);
                // 从后到前：站台后墙 → 列车 → 站台上的一切（侧柱、井道、长椅、机器、乘客）。列车只挡住后墙
                int lit = 0; bool open = b.Open(Hour); if (b.BF == 2 && b.Def.Name == "地铁站") foreach (Chunk k in chunks) if (k.Deep == 1 && p.X >= k.X && p.X < k.X + chunkCols * B && TrainAt(k, p.X, p.X + b.W)) { Shade(c, p, sy - 1, false, open, -2); lit = -2; Pix near = Platform(c, p, sy - 1); DrawTrain(c, k, p.X, p.X + b.W); c.Draw(near, p.X, sy - 1 + Bld.FH + 2); }
                DrawShaft(c, p, sy - 1, false); foreach (Person q in b.People) if (!q.Between && q.F < 0) q.Draw(c, sy - 1); Shade(c, p, sy - 1, false, open, 0, lit);
            }
        }
        /// 列车前面的东西：把站台这一层刚画好的侧柱、井道和家具抠下来，画完列车再放回去
        Pix Platform(Pix c, Prop p, int g)
        {
            Bld b = p.B; int top = Bld.FH + 2, h = b.Lower.H - top; Pix cover = new Pix(b.W, h), near = new Pix(b.W, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < b.W; x++) if (x < 2 || x >= b.W - 2 || b.F + b.BF > 1 && Math.Abs(x - b.Shaft) <= 6) cover.Set(x, y, 1);
            foreach (Room r in b.Rooms) if (r.F == -2) foreach (Placed q in r.Items) { Pix s = Gfx.Bake(q.P); cover.Draw(s, q.X - 1, b.BF * Bld.FH - 1 - s.H + 1 - top); }
            for (int y = 0; y < h; y++) for (int x = 0; x < b.W; x++) { int gx = p.X + x - c.OX, gy = g + top + y; if (cover.Has(x, y) && gx >= 0 && gx < c.W && gy >= 0 && gy < c.H) near.P[y * b.W + x] = c.P[gy * c.W + gx]; }
            return near;
        }
        static bool TrainAt(Chunk k, int lo, int hi) { double x = k.X + k.L + k.TrainX; return k.TrainWait <= 0 && x < hi && x + 186 > lo; }
        void DrawTrain(Pix c, Chunk k, int lo, int hi) { if (k.TrainWait > 0) return; TrainBody(c, (int)(k.X + k.L + k.TrainX), H - 7, 3, 60, 19, Pal.Coat[k.Seed % 7], Math.Max(lo, (int)k.X + k.L + 6), Math.Min(hi, (int)k.X + k.L + k.Span - 6), k.Stopped > 0.3 && k.Stopped < 4.6); }
        void DrawDeep(Pix c, Chunk k)
        {
            int x0 = (int)k.X + k.L, w = k.Span, top = H - 28, bot = H - 4, a = Math.Max(x0, c.OX), e = Math.Min(x0 + w, c.OX + c.W); int[][] wall = { null, new int[] { 0x55607F, 0x6A7698 }, new int[] { 0x5B6B62, 0x6F8274 }, new int[] { 0x3E4668, 0x525C84 }, new int[] { 0x5E4B48, 0x755F58 }, new int[] { 0x4A2F3A, 0x643C42 } }; int[] col = wall[k.Deep];
            if (k.MT == null) { k.MT = new int[w]; k.MB = new int[w]; for (int i = 0; i < w; i++) { k.MT[i] = Math.Max(Mouth(i, w, top), top + (k.Deep >= 3 ? (int)(Pix.Hash(i / 5, 3, k.Seed2) * 5) : 0)); k.MB[i] = bot; } }
            c.Mask(x0, k.MT, k.MB); // 船、列车、水、老鼠、矿车和灯光都只画在洞里
            for (int x = a; x < e; x++)
            {
                int wx = x - x0; bool rough = k.Deep >= 3; int t = k.MT[wx];
                for (int y = t; y < bot; y++) { bool seam = k.Deep == 1 ? (y - top) % 6 == 0 || wx % 8 == 0 : k.Deep == 2 ? (y - top) % 4 == 0 || (wx + (y / 4 % 2) * 4) % 8 == 0 : Pix.Hash(wx / 2, y / 2, k.Seed2) < 0.25; c.Set(x, y, Pix.Mix(col[0], col[1], seam ? 0.35 : 0.75 - (y - top) / 40.0)); }
                if (rough && Pix.Hash(wx / 4, 9, k.Seed2) > 0.72) for (int i = 0; i < 3 + wx % 4; i++) c.Set(x, t + i, col[0]);
            }
            Action<int, int, int, int, int> R = delegate(int rx, int ry, int rw, int rh, int rgb) { c.Rect(x0 + rx, ry, rw, rh, rgb); };
            switch (k.Deep)
            {
                case 1: for (int x = 50; x < w - 44; x += 92) { R(x, top + 2, 9, 2, 0xFFF3C4); c.Glow(x0 + x + 4, top + 5, 10, 0xFFE9A8, 0.4); } R(0, bot - 3, w, 3, 0x4A5270); for (int x = 0; x < w; x += 6) R(x, bot - 3, 3, 2, 0x6B4532); R(0, bot - 4, w, 1, 0xC6CEDC); DrawTrain(c, k, x0, x0 + w); break;
                case 2: for (int x = 0; x < w; x++) { int q = (x + (int)(T * 8)) % 23; c.Set(x0 + x, bot - 6, q < 5 ? 0xA8D8B0 : 0x6FAE86); R(x, bot - 5, 1, 5, 0x4F8A6E); } for (int x = 50; x < w; x += 130) { R(x, top + 6, 9, 9, 0x39424E); R(x + 1, top + 7, 7, 7, 0x20262F); for (int j = 0; j < 9; j++) R(x + 3 + (j + (int)(T * 9)) % 2, top + 11 + j, 2, 1, 0x8CC8A0); } int rx1 = (int)((T * 22 + k.Seed % 300) % (w + 80)) - 40; R(rx1, bot - 9, 7, 3, 0x7A6A72); R(rx1 + 6, bot - 10, 3, 3, 0x7A6A72); c.Set(x0 + rx1 + 8, bot - 9, Pal.Ink); R(rx1 - 4, bot - 8, 4, 1, 0xE0A0A8); int tx = (int)((T * 5 + k.Seed % 900) % (w + 60)) - 30; R(tx, bot - 10, 9, 5, Pal.Green); R(tx + 1, bot - 11, 7, 2, Pal.GreenD); R(tx + 9, bot - 9, 3, 3, 0x8CCB7E); c.Set(x0 + tx + 11, bot - 8, Pal.Ink); break;
                case 3: for (int x = 0; x < w; x++) { int h = 7 + (int)(Math.Sin(x * 0.12 + T * 1.4) * 1.2); R(x, bot - h, 1, h, 0x3F86B8); c.Set(x0 + x, bot - h, (x + (int)(T * 6)) % 11 < 3 ? 0xE0F6FF : 0x86C8EA); } for (int x = 40; x < w; x += 120) { int mx = x + (int)(Pix.Hash(x, 1, k.Seed2) * 20), my = top + 6; int gc = Pix.Hash(x, 2, k.Seed2) < 0.5 ? 0x7FF0D8 : 0xB49AF5; R(mx, my, 5, 2, gc); R(mx + 2, my + 2, 1, 3, 0xD8E6F0); c.Glow(x0 + mx + 2, my + 1, 9, gc, 0.6); } int bx = (int)((T * 7 + k.Seed % 700) % (w + 90)) - 45; Person.Put(c, Person.Extra(k.Seed2 % 9973).Figure('T'), x0 + bx + 9, bot - 1, 1); R(bx, bot - 10, 22, 4, Pal.Wood); R(bx + 2, bot - 7, 18, 2, Pal.WoodDD); R(bx + 3, bot - 6, 16, 1, Pal.WoodDD); for (int x = Math.Max(0, bx); x < Math.Min(w, bx + 22); x++) R(x, bot - 5, 1, 5, 0x3F86B8); R(bx + 21, bot - 16, 1, 7, Pal.WoodD); R(bx + 20, bot - 18, 3, 3, 0xFFE08A); c.Glow(x0 + bx + 21, bot - 17, 11, 0xFFD98A, 0.8); break;
                case 4: for (int x = 30; x < w; x += 64) { R(x, top + 2, 3, 22, Pal.Wood); R(x - 4, top + 2, 11, 2, Pal.WoodD); if (x / 64 % 2 == 0) { R(x + 14, top + 4, 3, 4, 0xFFE08A); c.Glow(x0 + x + 15, top + 6, 11, 0xFFC86A, 0.8); } } for (int i = 0; i < w / 80; i++) { int ox = (int)(Pix.Hash(i, 4, k.Seed2) * w), oy = top + 7 + (int)(Pix.Hash(i, 5, k.Seed2) * 9), oc = new int[] { 0xFFCF63, 0x74E3E6, 0xE4566A, 0x7ADB86 }[(int)(Pix.Hash(i, 6, k.Seed2) * 4)]; R(ox, oy, 2, 2, oc); R(ox + 3, oy + 2, 1, 1, oc); } R(0, bot - 2, w, 2, 0x4A3A38); R(0, bot - 3, w, 1, 0xB8C0D0); double cp = (T * 16 + k.Seed % 400) % (2 * w); int mx1 = (int)(cp < w ? cp : 2 * w - cp) - 10; R(mx1, bot - 11, 16, 7, 0x6C7896); R(mx1 + 1, bot - 14, 14, 3, 0xFFCF63); R(mx1 + 5, bot - 13, 4, 2, 0x74E3E6); R(mx1 + 2, bot - 4, 3, 2, Pal.Ink); R(mx1 + 11, bot - 4, 3, 2, Pal.Ink);
                    for (int x = 90; x < w - 30; x += 170) { bool up = Math.Sin(T * 5 + x) > 0; int hx = x0 + x + 9, hy = bot - 10; Person.Put(c, Person.Extra(k.Seed2 % 9973 + x, 'm').Figure('G'), x0 + x + 3, bot - 4, 1); c.Line(hx, hy, hx + (up ? 4 : 6), hy + (up ? -6 : 2), Pal.Wood); c.Rect(hx + (up ? 2 : 6), hy + (up ? -7 : -1), up ? 5 : 1, up ? 1 : 5, 0xC6CEDC); if (!up) c.Set(hx + 8, bot - 10 - (int)(T * 10) % 4, 0xFFE08A); } break;
                case 5: for (int x = 0; x < w; x++) { int h = 6 + (int)(Math.Sin(x * 0.09 + T * 0.8) * 1.5 + Math.Sin(x * 0.31 - T) * 0.8); R(x, bot - h, 1, h, 0xE4593F); c.Set(x0 + x, bot - h, 0xFFE08A); c.Set(x0 + x, bot - h + 1, 0xFFA64F); if (Pix.Hash(x / 3, (int)(T * 0.8 + x * 0.01), 4) > 0.9) R(x, bot - 3, 1, 1, 0xFFCB57); } for (int x = 20; x < w; x += 40) c.Glow(x0 + x, bot - 6, 22, 0xFF8A3C, 0.55); for (int i = 0; i < 12; i++) { double q = (T * 0.4 + i * 0.083) % 1; c.Set(x0 + (int)(Pix.Hash(i, (int)(T * 0.4 + i * 0.083), 7) * w), bot - 7 - (int)(q * 14), 0xFFB648); } break;
            }
            // 两头渐渐没入黑暗：列车是开进隧道深处，水和矿道也都通向看不见的地方
            for (int x = a; x < e; x++) { int wx = x - x0, m = Math.Min(wx, w - 1 - wx); if (m >= 44) continue; int al = m < 9 ? 255 : (int)(255 * Math.Pow((44 - m) / 35.0, 1.3)); for (int y = Mouth(wx, w, top); y < bot; y++) c.Blend(x, y, 0x171A2E, al); }
            c.NoMask();
        }
        /// 洞口的拱形：越靠边洞顶越低
        static int Mouth(int wx, int w, int top) { int m = Math.Min(wx, w - 1 - wx); if (m >= 12) return top; double u = (12 - m) / 12.0; return top + (int)(22 * (1 - Math.Sqrt(1 - u * u))); }
        void DrawNook(Pix c, Nook n)
        {
            int x0 = (int)n.X, top = H - 51, bot = H - 33, m = x0 + n.W / 2; int[] bg = n.Kind == 2 ? new int[] { 0x3A3560, 0x4E4880 } : n.Kind == 7 ? new int[] { 0x33475A, 0x456074 } : n.Kind == 11 ? new int[] { 0x5E6883, 0x7C87A4 } : new int[] { 0x4A3A3E, 0x61504F };
            if (n.T == null) { n.T = new int[n.W]; n.B = new int[n.W]; for (int x = 0; x < n.W; x++) { double u = Math.Min(x, n.W - 1 - x) / 9.0; int sh = n.Kind == 11 || n.Kind == 9 ? 0 : (int)(Math.Max(0, 1 - u) * 7 + Pix.Hash(x / 3, 1, n.Seed) * 3); n.T[x] = top + sh; n.B[x] = bot - (sh > 4 ? sh - 4 : 0); } }
            c.Mask(x0, n.T, n.B);
            for (int x = 0; x < n.W; x++) { for (int y = n.T[x]; y < n.B[x]; y++) c.Set(x0 + x, y, Pix.Mix(bg[0], bg[1], (y - top) / 18.0 + (Pix.Hash(x / 2, y / 2, n.Seed) - 0.5) * 0.4)); }
            switch (n.Kind)
            {
                case 1: for (int i = 6; i < n.W - 6; i += 7) { int l = 3 + (int)(Pix.Hash(i, 2, n.Seed) * 7); for (int j = 0; j < l; j++) c.Rect(x0 + i, top + 2 + j, Math.Max(1, 3 - j / 2), 1, 0x9A8C90); if (i % 2 == 0) for (int j = 0; j < l / 2; j++) c.Rect(x0 + i, bot - 1 - j, Math.Max(1, 3 - j), 1, 0x8A7C80); } int dr = (int)(T * 14 + n.Seed) % 30; if (dr < 12) c.Set(m, top + 5 + dr, 0xBFE3F5); break;
                case 2: for (int i = 0; i < n.W / 7; i++) { int x = x0 + 6 + (int)(Pix.Hash(i, 3, n.Seed) * (n.W - 14)), h = 4 + (int)(Pix.Hash(i, 4, n.Seed) * 8), k = new int[] { 0x8FE3F0, 0xC9A6F5, 0xF5A6CF }[i % 3]; for (int j = 0; j < h; j++) c.Rect(x + j / 4, bot - 1 - j, j > h - 3 ? 1 : 3, 1, j % 3 == 0 ? Pix.Mix(k, 0xFFFFFF, 0.5) : k); if (Math.Sin(T * 2 + i * 1.7) > 0.8) c.Set(x + 1, bot - h, 0xFFFFFF); c.Glow(x + 1, bot - h / 2, 7, k, 0.45); } break;
                case 3: Pix rb = Art.Animal(1, 0); c.Draw(rb, m - 16, bot - rb.H + 1); c.Draw(rb, m + 2, bot - rb.H + 1 + (Math.Sin(T * 2) > 0 ? 0 : 1), true); c.Rect(m - 2, bot - 3, 6, 3, 0xE0B45C); c.Rect(m - 22, bot - 4, 2, 4, 0xF08A3C); c.Rect(m - 22, bot - 6, 2, 2, Pal.Green); c.Rect(m - 26, bot - 4, 2, 4, 0xF08A3C); c.Rect(m - 26, bot - 6, 2, 2, Pal.Green); break;
                case 4: int br = Math.Sin(T * 1.2) > 0 ? 1 : 0; c.Ball(m, bot - 5, 7 + br * 0.6, 0x9A7258, 0x7E5A46, 0x5F4236); c.Rect(m - 14, bot - 6, 8, 6, 0x8A654E); c.Rect(m - 14, bot - 8, 2, 2, 0x8A654E); c.Rect(m - 9, bot - 8, 2, 2, 0x8A654E); c.Rect(m - 16, bot - 3, 3, 2, 0xC9A07C); c.Rect(m - 12, bot - 4, 2, 1, Pal.Ink); double z = T * 0.4 % 1; c.Rect(m - 16 - (int)(z * 6), bot - 10 - (int)(z * 6), 3, 1, 0xFFFFFF); c.Rect(m - 15 - (int)(z * 6), bot - 9 - (int)(z * 6), 1, 1, 0xFFFFFF); c.Rect(m - 16 - (int)(z * 6), bot - 8 - (int)(z * 6), 3, 1, 0xFFFFFF); break;
                case 5: Piece di = CityData.Pieces["dino"]; Pix dp = Gfx.Bake(di); c.Draw(dp, m - 13, bot - dp.H + 1); c.Rect(x0 + 8, bot - 5, 5, 5, 0xD8CDB4); c.Rect(x0 + 10, bot - 3, 1, 1, 0x8A7C60); break;
                case 6: c.Rect(m - 7, bot - 6, 14, 6, Pal.WoodD); c.Rect(m - 7, bot - 11, 14, 4, Pal.Wood); c.Rect(m - 6, bot - 7, 12, 2, Pal.Gold); c.Rect(m - 1, bot - 5, 2, 3, Pal.Gold); for (int i = 0; i < 9; i++) c.Rect(m - 20 + i * 5, bot - 1 - i % 2, 3, 2, i % 3 == 0 ? 0xFFE9A8 : Pal.Gold); c.Glow(m, bot - 8, 16, 0xFFD766, 0.7); if (Math.Sin(T * 3) > 0.6) c.Set(m - 3, bot - 9, 0xFFFFFF); break;
                case 7: for (int i = 5; i < n.W - 8; i += 9) { int h = 4 + (int)(Pix.Hash(i, 5, n.Seed) * 7), k = i % 2 == 0 ? 0x7FF0D8 : 0xF08E94; c.Rect(x0 + i + 2, bot - h, 2, h, 0xE6E0D0); c.Rect(x0 + i, bot - h - 2, 6, 2, k); c.Rect(x0 + i + 1, bot - h - 3, 4, 1, k); c.Glow(x0 + i + 3, bot - h, 9, k, 0.35 + 0.2 * Math.Sin(T + i)); } break;
                case 8: for (int i = 0; i < 5; i++) { int x = x0 + 5 + i * (n.W - 12) / 5; c.Rect(x, top + 5 + i % 3 * 4, n.W / 6, 4, 0x2E2230); c.Rect(x + n.W / 8, top + 3, 2, 14, 0x2E2230); } for (int i = 0; i < 10; i++) { double q = (T * 0.09 + i * 0.1) % 1; int ax = x0 + 6 + (int)(q * (n.W - 14)); c.Rect(ax, top + 8 + i % 3 * 4, 2, 1, 0x15101C); if (i % 3 == 0) c.Set(ax + 1, top + 7 + i % 3 * 4, 0x9FD08A); } break;
                case 9: Pix sa = Gfx.Bake(CityData.Pieces["sarco"]); for (int x = 0; x < n.W; x += 12) c.Rect(x0 + x, top, 3, 18, 0xB59A6A); c.Draw(sa, m - 11, bot - sa.H); for (int i = 0; i < 2; i++) { int x = i == 0 ? x0 + 7 : x0 + n.W - 9; c.Rect(x, bot - 10, 2, 5, Pal.Wood); c.Rect(x, bot - 13 + (Math.Sin(T * 9 + i) > 0 ? 0 : 1), 2, 3, 0xFFB648); c.Glow(x + 1, bot - 12, 10, 0xFFA64F, 0.8); } break;
                case 10: for (int i = 0; i < 2; i++) { Person v = Person.Extra(n.Seed % 9973 + i, 'b', (n.Seed + i) % 4 == 0 ? 2 : 0); int x = m - 7 + i * 14, y = bot + 8 + (Math.Sin(T * 0.9 + i * 2) > 0.7 ? 1 : 0); Person.Put(c, v.Still, x, y, i == 0 ? 1 : -1); c.Rect(x - 1 - i, y - 28 + v.HeadY - 1, 4, 2, 0xF4F7FC); } /* 顶着小毛巾，肩膀以下在水里 */ for (int x = 8; x < n.W - 8; x++) { c.Rect(x0 + x, bot - 6, 1, 6, 0x5FB6C8); c.Set(x0 + x, bot - 6, (x + (int)(T * 5)) % 7 < 2 ? 0xFFFFFF : 0xA8E4EC); } for (int i = 0; i < 6; i++) { double q = (T * 0.35 + i / 6.0) % 1; c.RectA(x0 + 12 + i * (n.W - 26) / 6, bot - 7 - (int)(q * 9), 3, 1, 0xFFFFFF, (int)(150 * (1 - q))); } break;
                case 11: for (int i = 0; i < 4; i++) { int k = new int[] { Pal.Red, Pal.Blue, Pal.Gold, 0x9AA5BD }[i]; c.Rect(x0, top + 2 + i * 4, n.W, 2, k); c.Rect(x0 + 8 + i * 9, top + 1 + i * 4, 3, 4, Pix.Mix(k, 0x202040, 0.3)); int f = (int)(T * 20 + i * 30) % n.W; c.Rect(x0 + f, top + 2 + i * 4, 3, 1, 0xFFFFFF); } break;
                default: for (int i = 0; i < n.W / 13; i++) { int x = x0 + 6 + i * 13; c.Rect(x, bot - 13, 5, 4, 0xB08A68); c.Rect(x, bot - 14, 5, 1, 0x7A5C48); c.Rect(x - 1, bot - 9, 7, 6, 0x9A7456); c.Rect(x, bot - 3, 2, 3, 0x7A5C48); c.Rect(x + 3, bot - 3, 2, 3, 0x7A5C48); c.Set(x + 1, bot - 12, Pal.Ink); c.Set(x + 3, bot - 12, Pal.Ink); } break;
            }
            c.NoMask();
        }

        // ================= 突发事件 =================
        double nEvent; int evKind = -1; double evT; Prop evP; Person evA, evB; bool evMet; int evDir = 1; double X4() { return evDir > 0 ? W + 200 : -200; } Car evCar;
        public int ForceEvent = -1; public string EventName { get { return evKind < 0 ? "" : D.Get("event").Opts[evKind]; } }
        Prop EventTarget(bool open) { List<Prop> l = new List<Prop>(); foreach (Prop p in Props) if (p.B != null && p.X > VL + 20 && p.X + p.S.W < VR - 10 && (!open || p.B.Open(Hour))) l.Add(p); return l.Count == 0 ? null : l[V.Int(l.Count)]; }
        Car Send(string kind, Prop to, double hold) { Car c = new Car(); c.P = CityData.Pieces[kind]; c.S = Gfx.Bake(c.P); c.Dir = V.U() < 0.5 ? 1 : -1; for (int i = 0; i < 2; i++) { c.X = c.Dir > 0 ? VL - c.P.W : VR + 5; double nose = c.Dir > 0 ? VL : VR + 5; if (GiantAt(nose) == null && Barrier(nose, to.X + to.B.Door) == null) break; c.Dir = -c.Dir; } c.V = 95; c.Y = Ground(c.X); c.StopX = to.X + to.B.Door - c.P.W / 2 + (c.Dir > 0 ? -24 : 24); c.StopT = hold; cars.Add(c); return c; }
        void StepEvent(double dt)
        {
            foreach (Prop p in Props) if (p.B != null) { p.B.Dark -= dt; p.B.Party -= dt; }
            if (evKind < 0)
            {
                if ((nEvent -= dt) > 0 && ForceEvent < 0) return; nEvent = D.Exp("ev.city"); if ((T < 4 || here.Wild) && ForceEvent < 0) return; int k = D.Pick("event"); if (ForceEvent >= 0) { k = ForceEvent; ForceEvent = -1; } evP = null; if (k != 4 && k != 5) { evP = EventTarget(k != 0); if (evP == null) return; } evKind = k; evT = 0; evA = evB = null;
                switch (k)
                {
                    case 0: evP.B.Dark = 11; break;
                    case 1: evP.B.Fire = 1; evP.B.FireF = V.Int(evP.B.F); evP.B.FireX = 12 + V.Int(Math.Max(1, evP.B.W - 40)); foreach (Person p in evP.B.People.ToArray()) p.Evacuate(); evCar = Send("消防车", evP, 9); break;
                    case 2: evCar = Send("救护车", evP, 6); break;
                    case 3: evP.B.Party = 24; { int n = 0; foreach (Person p in People) if (n < 5 && p.Idle && Math.Abs(p.X - evP.X - evP.B.Door) < 260) { p.Visit(evP.B); n++; } } break;
                    case 4: double ex = Entry(VL - 8, VR + 8); if (double.IsNaN(ex)) { evKind = -1; return; } evDir = ex < VL ? 1 : -1; evA = new Person(this, ex); evB = new Person(this, GiantAt(ex - evDir * 20) == null ? ex - evDir * 20 : ex); evA.L.Uni = 'z'; evA.L.Age = 0; evA.Hold = 20; evB.L.Uni = 'p'; evB.L.Age = 0; evB.Hold = 0; bool caught = D.Chance("event.caught"); evA.RunTo(X4(), 42); evB.RunTo(X4(), caught ? 46 : 38); evA.Foe = evB; People.Add(evA); People.Add(evB); break;
                    case 5: { double en = Entry(VL - 8, VR + 8); if (double.IsNaN(en)) { evKind = -1; return; } int dir = en < VL ? 1 : -1; double x = en + dir * V.Range(60, 200); Giant pg = Barrier(en, x + dir * 20); if (pg != null) x = dir > 0 ? pg.X - 40 : pg.X1 + 40; evA = new Person(this, GiantAt(en - dir * 15) == null ? en - dir * 15 : en); evB = new Person(this, en); evA.L.Age = evB.L.Age = 0; evA.Hold = evB.Hold = 0; evA.WalkTo(x - dir * 15, 20); evB.WalkTo(x, 20); People.Add(evA); People.Add(evB); evMet = false; break; }
                    case 6: evCar = Send("快递三轮", evP, 5); break;
                }
                Say("城里有动静：" + EventName + (evP == null ? "" : "（" + evP.B.Def.Name + "）")); return;
            }
            evT += dt; bool done = evT > 45;
            switch (evKind)
            {
                case 0: done |= evT > 11; break;
                case 1: if (evP.B.Dead) { done = true; break; } if (evCar != null && evCar.Held && evT > 1) evP.B.Fire -= dt / 7; else evP.B.Fire = Math.Min(1, evP.B.Fire + dt * 0.1); if (V.U() < dt * 9) { Spark s = new Spark(); s.X = evP.X + evP.B.FireX + V.Range(0, 16); s.Y = Base(evP.X + 4) - evP.B.FireF * Bld.FH - 20; s.VX = Wind * 0.3 + V.Range(-3, 3); s.VY = -17; s.Life = s.Max = 2.4; s.C = 0x6A6E84; s.Size = 3; Sparks.Add(s); } if (evP.B.Fire <= 0 || done) { evP.B.Fire = 0; done = true; } break;
                case 2: Courier('d', 20); done |= evCar.Held == false && evT > 2 && double.IsNaN(evCar.StopX); break;
                case 3: if (V.U() < dt * 1.3) Burst(evP.X + V.Range(0, evP.B.W), Base(evP.X + 4) - evP.S.H - V.Range(20, 60)); done |= evT > 24; break;
                case 4: if (evA.Gone || evB.Gone) done = true; else if ((evA.X - evB.X) * evDir < 9) { evA.Hold = 0; evA.RunTo(X4(), 14); evB.RunTo(X4(), 13.4); Say("小偷被抓住了"); done = true; } break;
                case 5: if (evA.Gone || evB.Gone) { done = true; break; } if (!evMet) { if (evA.There && evB.There) { evMet = true; evT = 0; evA.Stand(14, 'W'); evB.Stand(14, 'S'); evA.Dir = evB.X > evA.X ? 1 : -1; evB.Dir = -evA.Dir; evB.Follow(evA, 15); } break; } if (V.U() < dt * 3 && evT > 4) { Spark s = new Spark(); s.X = evA.X + V.Range(0, 14); s.Y = evA.Y - 30; s.VY = -9; s.VX = V.Range(-5, 5); s.Life = s.Max = 1.6; s.C = V.U() < 0.5 ? Pal.Pink : Pal.Red; s.Size = 2; Sparks.Add(s); } done |= evT > 13; break;
                case 6: Courier('-', 21); done |= evT > 4 && double.IsNaN(evCar.StopX); break;
            }
            if (done) { evKind = -1; evA = evB = null; evCar = null; evP = null; }
        }
        public bool Parked(Car c) { return cars.Contains(c) && c.Held; }
        /// 车停稳后，车上的人下来进楼跑一趟，回到车上车才走
        void Courier(char uni, int hold)
        {
            if (evCar.Held && evCar.StopT < 4 && evA == null && !evP.B.Dead && People.Count < 240) { evA = new Person(this, evCar.X + evCar.P.W / 2); evA.L.Uni = uni; evA.L.Age = 0; evA.Hold = hold; if (uni == '-') evA.L.Coat = 3; evA.Errand(evP.B, evCar); People.Add(evA); }
            if (evCar.Held && evA != null && !evA.Gone && evT < 38) evCar.StopT = Math.Max(evCar.StopT, 0.6);
        }
        void Burst(double x, double y) { int c = BulbColor(V.Int(9)); for (int i = 0; i < 22; i++) { double a = i * Math.PI * 2 / 22, v = V.Range(16, 30); Spark s = new Spark(); s.X = x; s.Y = y; s.VX = Math.Cos(a) * v; s.VY = Math.Sin(a) * v; s.Life = s.Max = V.Range(0.8, 1.4); s.C = c; s.Size = 1; Sparks.Add(s); } }
        void DrawFire(Pix c, Prop p, int sy)
        {
            Bld b = p.B; int fy = sy - b.FireF * Bld.FH - 2, x0 = p.X + b.FireX, h = (int)(5 + 17 * b.Fire); for (int i = 0; i < 20; i++) { int fh = (int)(Pix.Hash(i / 2, (int)(T * 9), 3) * h) + 2; for (int j = 0; j < fh; j++) c.Set(x0 + i, fy - j, j < fh / 3 ? 0xFFF0A8 : j < fh * 2 / 3 ? 0xFFB648 : 0xF0713C); } c.Glow(x0 + 10, fy - 8, 30, 0xFF8A3C, 0.7);
        }
        /// 伸到自己这栋楼外面去的东西：等所有房子都画完再画，不会被右边的邻居切断
        void DrawReach(Pix c)
        {
            foreach (Prop p in Props) if (p.B != null && p.B.Def.Roof == "light" && p.X < VR + 90 && p.X + p.B.W > VL - 90)
                { int cx = p.X + p.B.W / 2, top = Base(p.X + 4) - p.B.Upper.H; double u = Math.Sin(T * 0.6); for (int i = 6; i < 90; i++) { int hw = 1 + i / 9; for (int j = -hw; j <= hw; j++) c.Blend(cx + (int)(i * u), top + 12 + j - (int)(i * 0.06), 0xFFF2B8, (int)(70 * (1 - i / 90.0) * (0.35 + 0.65 * Math.Abs(u)))); if (Math.Abs(u) < 0.05) break; } }
        }
        /// 消防车的水柱：在房子和行人前面，在车身后面
        void DrawHose(Pix c)
        {
            if (evP == null || evP.B == null || evP.B.Fire <= 0) return; Prop p = evP; Bld b = p.B; int fy = Base(p.X + 4) - b.FireF * Bld.FH - 2, x0 = p.X + b.FireX;
            if (evCar != null && evCar.Held) { double ax = evCar.X + evCar.P.W / 2, ay = evCar.Y - 20, bx = x0 + 10, by = fy - 5; for (int i = 0; i < 60; i++) { double u = (i + T * 40 % 1) / 60; int wx = (int)(ax + (bx - ax) * u), wy = (int)(ay + (by - ay) * u - Math.Sin(u * Math.PI) * 26); c.Rect(wx, wy, 2, 2, i % 3 == (int)(T * 12) % 3 ? 0xFFFFFF : 0x9FD8F0); } }
        }

        // ================= 大型设施 =================
        int sheetG; public void BigSheet(Pix c, Prop p, int g) { sheetG = g; T = 2.7; DrawBig(c, p); sheetG = 0; }
        void DrawBig(Pix c, Prop p)
        {
            int w = p.S.W, x0 = p.X, g = sheetG > 0 ? sheetG : Base(p.X + 4) - (Afloat(p) ? 0 : Pack), cx = x0 + w / 2; double t = T + p.Seed % 50;
            Action<int, int, int, int, int> R = delegate(int x, int up, int rw, int rh, int rgb) { c.Rect(x0 + x, g - up - rh, rw, rh, rgb); };
            Action<double, double, double, double, int, int> Ln = delegate(double ax, double ay, double bx, double by, int th, int rgb) { int n = (int)Math.Max(1, Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay))); for (int i = 0; i <= n; i++) c.Rect((int)Math.Round(ax + (bx - ax) * i / n), (int)Math.Round(ay + (by - ay) * i / n), th, th, rgb); };
            switch (p.Big)
            {
                case 0: int hy = g - 56; Ln(cx - 1, hy, cx - 24, g - 2, 3, 0x7D89A8); Ln(cx - 1, hy, cx + 22, g - 2, 3, 0x7D89A8); for (int i = 0; i < 150; i++) { double a = i * Math.PI * 2 / 150; c.Set(cx + (int)(Math.Cos(a) * 42), hy + (int)(Math.Sin(a) * 42), 0xE4E9F2); c.Set(cx + (int)(Math.Cos(a) * 34), hy + (int)(Math.Sin(a) * 34), 0x9AA5BD); } for (int i = 0; i < 10; i++) { double a = t * 0.16 + i * Math.PI / 5; double ex = cx + Math.Cos(a) * 42, ey = hy + Math.Sin(a) * 42; Ln(cx, hy, ex, ey, 1, 0x8894B4); int col = BulbColor(i), l = Lit(i) > 0.5 ? 1 : 0; c.Glow((int)ex, (int)ey, 7, col, 0.3 + 0.5 * l); int gx = (int)ex - 5, gy = (int)ey; c.Rect(gx, gy + 1, 11, 10, Pal.Coat[i % 7]); c.Rect(gx + 1, gy + 2, 9, 7, 0xDDF2FF); if (i % 3 != 0) { Person v = Person.Extra(p.Seed % 9973 + i, '-', i % 3 - 1); Person.Part(c, v.Still, 7, v.HeadY, 8, 7, gx + 1, gy + (v.L.Age == 1 ? 3 : 2), i % 2 == 0); } c.Rect(gx, gy, 11, 1, Pal.Snow1); } c.Ball(cx, hy, 5, 0xFFE9A8, Pal.Gold, Pal.GoldD); R(w / 2 - 20, 0, 40, 3, 0x5E6883); break;
                case 1: R(4, 0, w - 8, 4, Pal.RedD); R(4, 4, w - 8, 1, Pal.Gold); R(w / 2 - 4, 5, 8, 26, Pal.Cream); for (int i = 0; i < 6; i++) { double a = t * 0.7 + i * Math.PI / 3; int hx = cx + (int)(Math.Cos(a) * 25), dir = Math.Sin(a) > 0 ? 1 : -1, up = 9 + (int)(Math.Sin(t * 3 + i) * 3); if (Math.Sin(a) < 0 && Math.Abs(hx - cx) < 5) continue; int hc = Math.Sin(a) < 0 ? 0xB8BED0 : Pal.Snow1; c.Rect(hx, g - 32, 1, 28, Pal.Gold); c.Rect(hx - 5, g - up - 6, 10, 4, hc); c.Rect(hx + (dir > 0 ? 3 : -6), g - up - 10, 4, 6, hc); c.Rect(hx - 4, g - up - 2, 1, 3, hc); c.Rect(hx + 3, g - up - 2, 1, 3, hc); c.Rect(hx - 1, g - up - 7, 3, 1, Pal.Coat[i]); if (i % 2 == 0) Person.Put(c, Person.Extra(p.Seed % 9973 + i, '-', 1).Figure('T'), hx, g - up - 3, dir); } for (int y = 0; y < 13; y++) { int hw = 4 + y * (w / 2 - 6) / 12; for (int x = -hw; x < hw; x++) c.Set(cx + x, g - 45 + y, y < 2 ? Pal.Snow1 : (x * 12 / hw + 24) / 3 % 2 == 0 ? Pal.Red : Pal.Cream); } for (int x = 4; x < w - 4; x += 4) R(x, 30, 2, 2, Pix.Mix(0x4A3A50, BulbColor(x / 4), Lit(x / 4))); R(w / 2, 45, 1, 5, Pal.Gold); break;
                case 2: for (int y = 0; y < 78; y++) { int hw = 1 + y / 30; c.Rect(cx - hw, g - 78 + y, hw * 2 + 1, 1, y % 78 > 66 ? Pal.Red : 0xE4E9F2); c.Set(cx + hw, g - 78 + y, 0xB4BED2); } for (int k = 0; k < 3; k++) { double a = t * 1.1 + k * Math.PI * 2 / 3; Ln(cx, g - 79, cx + Math.Cos(a) * 30, g - 79 + Math.Sin(a) * 30, 2, 0xF4F7FC); } c.Rect(cx - 2, g - 81, 5, 4, 0x9AA5BD); if (Math.Sin(t * 3) > 0) c.Set(cx, g - 82, 0xFF4A55); break;
                case 3: double r = Math.Sin(t * 1.4) * 0.28; R(4, 0, 52, 3, 0x5E6883); Ln(cx, g - 32, cx - 9, g - 3, 2, 0xE58A48); Ln(cx, g - 32, cx + 9, g - 3, 2, 0xE58A48); double lx = cx - Math.Cos(r) * 22, ly = g - 34 - Math.Sin(r) * 22, qx = cx + Math.Cos(r) * 20, qy = g - 34 + Math.Sin(r) * 20; Ln(lx, ly, qx, qy, 3, Pal.Gold); c.Rect((int)lx - 3, (int)ly - 4, 6, 12, Pal.GoldD); Ln(lx, ly + 7, lx, g - 6, 1, 0x2A3052); c.Rect((int)qx - 2, (int)qy, 7, 9, 0x5E6883); R(5, 3, 7, 6, Pal.Red); break;
                case 4: Water(c, x0, g, w, 7); int bob = (int)(Math.Sin(t) * 1.3); for (int y = 0; y < 14; y++) R(10 + y / 2, 14 - y + bob, 104 - y, 1, y > 9 ? Pal.RedD : 0x3A4A78); R(10, 14 + bob, 106, 1, Pal.Snow1); for (int i = 0; i < 6; i++) for (int j = 0; j < 1 + (i * 7 + p.Seed) % 3; j++) { R(14 + i * 12, 15 + j * 7 + bob, 11, 6, Pal.Coat[(i * 3 + j + p.Seed) % 7]); R(14 + i * 12, 20 + j * 7 + bob, 11, 1, Pal.Snow2); } R(90, 15 + bob, 18, 18, Pal.Snow2); for (int j = 0; j < 2; j++) for (int i = 0; i < 3; i++) R(92 + i * 5, 19 + j * 7 + bob, 3, 3, 0xFFE0A0); R(95, 33 + bob, 6, 8, Pal.Red); R(95, 38 + bob, 6, 1, Pal.Snow1); R(121, 0, 9, 10, 0x6C7896); R(124, 10, 3, 44, Pal.GoldD); R(60, 52, 68, 3, Pal.Gold); int ck = 62 + (int)((Math.Sin(t * 0.5) * 0.5 + 0.5) * 40); R(ck, 40, 1, 12, 0x2A3052); R(ck - 4, 35, 10, 5, Pal.Blue); break;
                case 5: for (int k = 0; k < 2; k++) for (int y = 0; y < 48; y++) { double u = (y - 14) / 34.0; int hw = (int)(13 + 8 * u * u), tx = x0 + 23 + k * 44; for (int x = -hw; x < hw; x++) c.Set(tx + x, g - 48 + y, y < 2 ? Pal.Snow1 : Pix.Mix(0xD8DEEA, 0x8792AE, (x + hw) / (2.0 * hw))); } for (int k = 0; k < 2; k++) for (int i = 0; i < 6; i++) { double q = (t * 0.12 + i / 6.0) % 1; c.Ball(x0 + 23 + k * 44 + q * 14, g - 50 - q * 34, 5 + q * 6, 0xDCE3F0, 0xC6D0E2, 0xB0BCD4); } break;
                case 6: Water(c, x0, g, w, 7); for (int x = 0; x < w; x++) { double u = (x - w / 2.0) / (w / 2.0); int top = (int)(24 * (1 - u * u)); double ar = (x % 40 - 20) / 17.0; int arch = Math.Abs(ar) < 1 ? (int)(Math.Sqrt(1 - ar * ar) * Math.Max(3, top - 5)) : 0; for (int y = arch; y < top; y++) c.Set(x0 + x, g - y, Pix.Mix(0x9AA3B8, 0x757F98, Pix.Hash(x / 5, y / 3, 3) * 0.8)); c.Rect(x0 + x, g - top - 1, 1, 2, Pal.Snow1); if (x % 6 == 0) c.Rect(x0 + x, g - top - 7, 1, 6, 0xC6CEDC); c.Set(x0 + x, g - top - 7, 0xE4E9F2); } double bp = (t * 9 + p.Seed) % (w + 10) - 5, bu = (bp - w / 2.0) / (w / 2.0); if (bp > 4 && bp < w - 6) { int bt = g - (int)(24 * (1 - bu * bu)) - 1; Person.Put(c, Person.Extra(p.Seed % 9973).Figure('1', t * 7), x0 + (int)bp + 3, bt - 1, 1); } break;
                case 7: for (int y = 0; y < 16; y++) R(38 + y, y, 32 - y * 2, 1, y > 12 ? Pal.Snow1 : Pix.Mix(0x8A5A44, 0x9A6B52, Pix.Hash(y, 2, 1))); R(4, 0, 26, 6, Pal.Ink); R(6, 2, 22, 2, 0x5E6883); R(5, 6, 22, 9, Pal.Gold); R(17, 9, 8, 8, 0xCDEBFF); R(5, 15, 22, 1, Pal.Snow1); double ea = -0.75 + Math.Sin(t * 0.8) * 0.22, eb = 0.75 + Math.Sin(t * 0.8 + 1) * 0.35; double jx = x0 + 24 + Math.Cos(ea) * 24, jy = g - 12 + Math.Sin(ea) * 24, kx = jx + Math.Cos(eb) * 17, ky = jy + Math.Sin(eb) * 17; Ln(x0 + 24, g - 12, jx, jy, 3, Pal.Gold); Ln(jx, jy, kx, ky, 3, Pal.GoldD); c.Rect((int)kx - 3, (int)ky, 8, 5, 0x5E6883); break;
                case 8: R(0, 0, w, 2, 0x5FA06C); for (int x = 0; x < w; x += 20) R(x, 0, 10, 2, 0x74B47F); for (int s = 0; s < 2; s++) { int gx = s == 0 ? 3 : w - 11; R(gx, 2, 1, 16, Pal.Snow1); R(gx + 7, 2, 1, 16, Pal.Snow1); R(gx, 17, 8, 1, Pal.Snow1); for (int k = 2; k < 7; k += 2) R(gx + k, 2, 1, 15, 0xA9B4CC); } double bx = w / 2 + Math.Sin(t * 0.6) * 38 + Math.Sin(t * 1.7) * 8; for (int i = 0; i < 6; i++) { int px = (int)(14 + i * 18 + (bx - 14 - i * 18) * 0.3 + Math.Sin(t * 1.3 + i * 2) * 5), jm = Math.Abs(px - bx) < 7 ? 3 : 0; Person.Put(c, Person.Extra(p.Seed % 9973 + i, '-', 0, i % 2 == 0 ? 0 : 2).Figure('R', t * 8 + i), x0 + px + 3, g - 3 - jm, bx > px + 3 ? 1 : -1); } R((int)bx, 2 + (int)(Math.Abs(Math.Sin(t * 3)) * 8), 4, 4, Pal.Snow1); for (int s = 0; s < 2; s++) { R(s == 0 ? 24 : w - 26, 2, 1, 26, 0x5E6883); R(s == 0 ? 21 : w - 29, 27, 7, 3, 0xFFF3C4); c.Glow(x0 + (s == 0 ? 24 : w - 26), g - 27, 16, 0xFFF3C4, 0.6); } break;
                case 9: for (int k = 0; k < 2; k++) for (int y = 0; y < 20; y++) R((k == 0 ? 14 : 58) - y * 14 / 20, 19 - y, 2 + y * 28 / 20, 1, y < 2 ? Pal.Snow1 : y % 5 == 4 ? Pix.Mix(Pal.Coat[(p.Seed + k * 3) % 7], 0x201C40, 0.2) : Pal.Coat[(p.Seed + k * 3) % 7]); R(11, 0, 7, 11, 0xFFD98A); c.Glow(x0 + 14, g - 6, 13, 0xFFD98A, 0.8); R(55, 0, 7, 11, 0x3A3052); R(34, 0, 9, 2, Pal.WoodD); for (int i = 0; i < 6; i++) { int fh = 2 + (int)(Pix.Hash(i, (int)(T * 9), 4) * 7); R(35 + i, 2, 1, fh, fh > 5 ? 0xFFB648 : 0xF0713C); } c.Glow(x0 + 38, g - 5, 18, 0xFFA64F, 0.9); break;
                case 10: for (int x = 0; x < w; x++) { int h = Coaster(x, w); if (x % 9 == 0) R(x, 0, 1, h, 0x8894B4); if (x % 18 == 0 && h > 16) Ln(x0 + x, g - 1, x0 + Math.Min(w - 1, x + 9), g - Coaster(Math.Min(w - 1, x + 9), w), 1, 0x6C7896); R(x, h, 1, 2, Pal.Red); if (x % 3 == 0) R(x, h + 2, 1, 1, Pal.Snow1); } double cp = t * 26 % (w + 60) - 30; for (int i = 0; i < 4; i++) { int x = (int)cp - i * 12; if (x < 1 || x > w - 9) continue; int h = Coaster(x + 3, w) + 2; Person.Part(c, Person.Extra(p.Seed % 9973 + i, '-', 1).Figure('C', t * 4), 4, 8, 14, 15, x0 + x - 3, g - h - 19); R(x, h, 8, 5, Pal.Coat[i + 1]); } break;
                default: for (int y = 0; y < 100; y++) { int hw = 1 + y / 9; int col = y / 14 % 2 == 0 ? Pal.Red : 0xE4E9F2; c.Set(cx - hw, g - 100 + y, col); c.Set(cx + hw, g - 100 + y, col); int zz = y % 14; int zx = (int)(-hw + 2 * hw * (y / 14 % 2 == 0 ? zz / 14.0 : 1 - zz / 14.0)); c.Set(cx + zx, g - 100 + y, col); if (zz == 0) c.Rect(cx - hw, g - 100 + y, hw * 2 + 1, 1, col); } c.Rect(cx, g - 112, 1, 12, 0xC6CEDC); c.Ball(cx - 5, g - 78, 4, 0xF4F7FC, 0xD3DCEA, 0x9AA5BD); c.Ball(cx + 6, g - 66, 4, 0xF4F7FC, 0xD3DCEA, 0x9AA5BD); if (Math.Sin(t * 3) > 0) c.Glow(cx, g - 112, 8, 0xFF4A55, 1); double rr = t % 2; if (rr < 1) for (int i = 0; i < 40; i++) { double a = i * Math.PI / 20; c.Blend(cx + (int)(Math.Cos(a) * rr * 20), g - 112 + (int)(Math.Sin(a) * rr * 20), 0xBFE3F5, (int)(150 * (1 - rr))); } break;
            }
        }
        static int Coaster(int x, int w) { double u = x / (double)w; return (int)(10 + 26 * Math.Sin(u * Math.PI) + 26 * Math.Exp(-Math.Pow((u - 0.24) * 8, 2)) + 9 * Math.Sin(u * 19) * u); }
        void Water(Pix c, int x0, int g, int w, int d) { for (int x = 0; x < w; x++) { c.Rect(x0 + x, g - 1, 1, d, 0x3F86B8); c.Set(x0 + x, g - 1 + (int)(Math.Sin(x * 0.3 + T * 2) + 1) / 2, (x + (int)(T * 6)) % 9 < 3 ? 0xE0F6FF : 0x86C8EA); if ((x * 7 + (int)(T * 3)) % 31 == 0) c.Rect(x0 + x, g + 3, 3, 1, 0x86C8EA); } }
    }
}
