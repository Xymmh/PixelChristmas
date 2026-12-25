// 控制台：左边调参数，右边实时对账（理论概率 vs 实测频率）
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PixelXmas
{
    static class Ui
    {
        public static Color Bg = Color.FromArgb(22, 28, 52), Card = Color.FromArgb(31, 40, 70), Line = Color.FromArgb(58, 70, 112), Text = Color.FromArgb(236, 242, 252), Dim = Color.FromArgb(160, 174, 208), Gold = Color.FromArgb(255, 208, 106), Red = Color.FromArgb(214, 69, 79), Green = Color.FromArgb(98, 184, 130);
        public static float S = 1; public static int P(double v) { return (int)Math.Round(v * S); }
    }
    class Slider : Control
    {
        public double Max = 1, Val; public Action Changed;
        public Slider() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true); Cursor = Cursors.Hand; TabStop = true; }
        void At(int x) { double pad = Ui.P(6); Val = Math.Max(0, Math.Min(1, (x - pad) / (Width - 2 * pad))) * Max; Invalidate(); if (Changed != null) Changed(); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); At(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) At(e.X); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right) { Val = Math.Max(0, Math.Min(Max, Val + (e.KeyCode == Keys.Left ? -1 : 1) * Max / 20)); Invalidate(); if (Changed != null) Changed(); } base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); } protected override void OnLostFocus(EventArgs e) { Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent.BackColor); int pad = Ui.P(6), y = Height / 2, h = Ui.P(6), x = pad + (int)((Width - 2 * pad) * Val / Max), k = Ui.P(12); using (SolidBrush a = new SolidBrush(Ui.Line)) e.Graphics.FillRectangle(a, pad, y - h / 2, Width - 2 * pad, h); using (SolidBrush a = new SolidBrush(Ui.Red)) e.Graphics.FillRectangle(a, pad, y - h / 2, x - pad, h); using (SolidBrush a = new SolidBrush(Focused ? Ui.Gold : Ui.Text)) e.Graphics.FillRectangle(a, x - k / 2, y - k / 2, k, k);
        }
    }
    class Ledger : ScrollableControl
    {
        readonly App app; readonly Font f = new Font("Microsoft YaHei UI", 9f), fb = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold), fs = new Font("Microsoft YaHei UI", 8f);
        public Ledger(App a) { app = a; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true); AutoScroll = true; }
        protected override void OnMouseEnter(EventArgs e) { if (Form.ActiveForm == FindForm()) Focus(); base.OnMouseEnter(e); }
        protected override void OnScroll(ScrollEventArgs e) { Invalidate(); base.OnScroll(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }
        void Str(Graphics g, string s, Font ft, Color c, int x, int y, int w, bool right = false) { TextRenderer.DrawText(g, s, ft, new Rectangle(x, y, w, Ui.P(20)), c, (right ? TextFormatFlags.Right : TextFormatFlags.Left) | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter); }
        static string PText(double p) { return double.IsNaN(p) ? "样本不足" : "p = " + p.ToString("0.000"); }
        static Color PCol(double p) { return double.IsNaN(p) ? Ui.Dim : p < 0.01 ? Ui.Gold : Ui.Green; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(Ui.Bg); int y0 = AutoScrollPosition.Y, y = y0 + Ui.P(4), W = ClientSize.Width - Ui.P(14), row = Ui.P(21);
            if (app.Views.Count > 0)
            {
                List<Kid> ks = app.Views[0].Sc.Kids; Str(g, "现在在场的小孩（" + ks.Count + " 人）", fb, Ui.Gold, 0, y, W); y += Ui.P(26);
                foreach (Kid k in ks)
                {
                    if (y > -row && y < Height) { double n = Math.Pow(2, k.Look.Bits); int x = 0; int c = Pal.Coat[k.Look.Coat]; using (SolidBrush b = new SolidBrush(Color.FromArgb(255, Color.FromArgb(c)))) g.FillRectangle(b, x, y + Ui.P(4), Ui.P(12), Ui.P(12)); Str(g, k.Look.Describe(), f, Ui.Text, Ui.P(20), y, W - Ui.P(230)); Str(g, k.Doing, f, Ui.Dim, W - Ui.P(205), y, Ui.P(70)); Str(g, "长相概率 1/" + (n >= 1e4 ? (n / 1e4).ToString("0.#") + "万" : n.ToString("0")), f, n > 60000 ? Ui.Gold : Ui.Dim, W - Ui.P(135), y, Ui.P(135), true); }
                    y += row;
                }
                y += Ui.P(12);
            }
            string grp = null; int nameW = Ui.P(84), valW = Ui.P(118);
            foreach (Table t in D.Tables)
            {
                if (t.Group != grp) { grp = t.Group; Str(g, grp, fb, Ui.Gold, 0, y, W); y += Ui.P(28); }
                int rows = t.Bool ? 1 : t.W.Length, h = Ui.P(30) + rows * row + Ui.P(8);
                if (y + h > 0 && y < Height)
                {
                    using (SolidBrush b = new SolidBrush(Ui.Card)) g.FillRectangle(b, 0, y, W, h - Ui.P(4)); int px = Ui.P(10), iw = W - 2 * px; Str(g, t.Title, f, Ui.Text, px, y + Ui.P(5), iw - Ui.P(190)); double p = t.PValue();
                    Str(g, "已掷 " + t.N + " 次", fs, Ui.Dim, W - px - Ui.P(190), y + Ui.P(5), Ui.P(110), true); Str(g, PText(p), fs, PCol(p), W - px - Ui.P(76), y + Ui.P(5), Ui.P(76), true);
                    double max = 0; for (int i = 0; i < rows; i++) max = Math.Max(max, Math.Max(t.P(i), t.N > 0 ? t.Obs[i] / (double)t.N : 0)); if (max < 0.05) max = 0.05;
                    for (int i = 0; i < rows; i++)
                    {
                        int yy = y + Ui.P(28) + i * row, bx = px + nameW, bw = iw - nameW - valW; double th = t.P(i), ob = t.N > 0 ? t.Obs[i] / (double)t.N : 0; Str(g, t.Bool ? "发生" : t.Opts[i], fs, Ui.Dim, px, yy, nameW);
                        using (SolidBrush b = new SolidBrush(Ui.Bg)) g.FillRectangle(b, bx, yy + Ui.P(6), bw, Ui.P(9)); using (SolidBrush b = new SolidBrush(Ui.Red)) g.FillRectangle(b, bx, yy + Ui.P(6), (int)(bw * ob / max), Ui.P(9)); using (SolidBrush b = new SolidBrush(Ui.Gold)) g.FillRectangle(b, bx + (int)((bw - Ui.P(2)) * th / max), yy + Ui.P(3), Ui.P(2), Ui.P(15));
                        Str(g, (th * 100).ToString("0.0") + "%", fs, Ui.Gold, W - px - valW, yy, Ui.P(56), true); Str(g, t.N > 0 ? (ob * 100).ToString("0.0") + "%" : "—", fs, Ui.Text, W - px - Ui.P(56), yy, Ui.P(56), true);
                    }
                }
                y += h;
            }
            y += Ui.P(6); Str(g, "连续分布与计数分布", fb, Ui.Gold, 0, y, W); y += Ui.P(28);
            foreach (Cont c in D.Conts)
            {
                if (y > -row * 2 && y < Height)
                {
                    using (SolidBrush b = new SolidBrush(Ui.Card)) g.FillRectangle(b, 0, y, W, Ui.P(44)); double p = c.PValue(); int px = Ui.P(10); string par = c.Kind == "指数" ? "指数分布" : c.Kind == "正态" ? "正态分布 μ=" + c.A.ToString("0.##") + " σ=" + c.B.ToString("0.##") : "泊松分布";
                    if (c.Kind == "指数") par += c.Key == "kid.arrive" && app.Cfg.Kids >= 0.5 ? " 均值=" + (D.GetC("kid.stay").A / app.Cfg.Kids).ToString("0.#") : " 均值=" + c.A.ToString("0.##"); if (c.Key == "kid.count") par += " λ=" + app.Cfg.Kids.ToString("0"); if (c.Key == "animal.count") par += " λ=2";
                    Str(g, c.Title, f, Ui.Text, px, y + Ui.P(2), W / 2); Str(g, par, fs, Ui.Dim, px, y + Ui.P(21), W / 2); Str(g, "n=" + c.N + "   " + PText(p), fs, PCol(p), W / 2, y + Ui.P(2), W / 2 - px, true); Str(g, c.N > 1 ? "标准化均值 " + c.Mean.ToString("0.00") + "（应为 " + c.Mu0 + "）  标准差 " + c.Sd.ToString("0.00") + "（应为 1）" : "还没有足够样本", fs, Ui.Dim, W / 2 - Ui.P(40), y + Ui.P(21), W / 2 - px + Ui.P(40), true);
                }
                y += Ui.P(48);
            }
            Size want = new Size(0, y - y0 + Ui.P(10)); if (AutoScrollMinSize.Height != want.Height) { BeginInvoke((Action)delegate { AutoScrollMinSize = want; }); }
        }
    }
    public class ControlPanel : Form
    {
        readonly App app; readonly Ledger led; readonly Label info, snowL, kidL, rollL, warn; readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer(); readonly Panel left; readonly CheckBox sky; readonly Bitmap banner; int y; const int LW = 312;
        public ControlPanel(App a)
        {
            app = a; using (Graphics g = CreateGraphics()) Ui.S = g.DpiX / 96f; Font = new Font("Microsoft YaHei UI", 9f); Text = "像素圣诞 · 控制台"; Icon = App.MakeIcon(); BackColor = Ui.Bg; ForeColor = Ui.Text; ClientSize = new Size(Ui.P(960), Math.Min(Ui.P(846), Screen.PrimaryScreen.WorkingArea.Height - Ui.P(48))); MinimumSize = new Size(Ui.P(860), Ui.P(520)); StartPosition = FormStartPosition.CenterScreen; DoubleBuffered = true;
            left = new Panel(); left.Dock = DockStyle.Left; left.Width = Ui.P(LW + 40) + SystemInformation.VerticalScrollBarWidth; left.AutoScroll = true; left.BackColor = Ui.Card; banner = Banner(); PictureBox pb = new PictureBox(); pb.SetBounds(0, 0, Ui.P(LW + 40), Ui.P(112)); pb.SizeMode = PictureBoxSizeMode.Normal; pb.Paint += delegate(object s, PaintEventArgs e) { e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half; e.Graphics.DrawImage(banner, 0, 0, Ui.P(LW + 40), Ui.P(112)); }; left.Controls.Add(pb); y = 118;
            info = Lab("", 130); info.ForeColor = Ui.Text; y += 4;
            Two("换一个随机世界", delegate { app.NewWorld(App.RandomSeed()); }, "输入种子…", delegate { AskSeed(); });
            Two("召唤圣诞老人", delegate { app.Summon("santa"); }, "召唤极光", delegate { app.Summon("aurora"); }); Two("召唤流星", delegate { app.Summon("star"); }, "全员雪仗", delegate { app.Summon("fight"); }); y += 6;
            snowL = Lab("", 20); Slide(2, app.Cfg.Snow, delegate(double v) { app.Cfg.Snow = Math.Round(v * 20) / 20; Labels(); app.SaveSoon(); }); kidL = Lab("", 20); Slide(20, app.Cfg.Kids, delegate(double v) { app.Cfg.Kids = Math.Round(v); Labels(); app.SaveSoon(); }); rollL = Lab("", 20); Slide(12, app.Cfg.Scroll, delegate(double v) { app.Cfg.Scroll = Math.Round(v * 2) / 2; Labels(); app.SaveSoon(); });
            Combo("显示方式", new string[] { "桌面图标后面", "始终在最前面" }, app.Cfg.Layer, delegate(int i) { app.Cfg.Layer = i; app.Relay(); });
            Combo("背景", Paper.Names, app.Cfg.Paper, delegate(int i) { app.Cfg.Paper = i; if (app.Cfg.Layer == 0) app.Relay(); });
            int[] sc = { 0, 2, 3, 4, 5, 6 }; Combo("像素大小", new string[] { "自动", "2 倍（细）", "3 倍", "4 倍", "5 倍", "6 倍（粗）" }, Math.Max(0, Array.IndexOf(sc, app.Cfg.Scale)), delegate(int i) { app.Cfg.Scale = sc[i]; app.Relay(); });
            Check("彩灯", app.Cfg.Lights, 0, delegate(bool v) { app.Cfg.Lights = v; }); Check("极光", app.Cfg.Aurora, 1, delegate(bool v) { app.Cfg.Aurora = v; }); sky = Check("天上飞的东西（飞机等）", app.Cfg.Sky, 0, delegate(bool v) { if (v != app.Cfg.Sky) app.SetSky(v); }); y += 27; Action sync = delegate { sky.Checked = app.Cfg.Sky; }; app.SkyChanged += sync; FormClosed += delegate { app.SkyChanged -= sync; }; Check("所有显示器", app.Cfg.AllScreens, 0, delegate(bool v) { app.Cfg.AllScreens = v; app.Relay(); }); Check("开机自动启动", App.AutoStart, 1, delegate(bool v) { App.AutoStart = v; }); y += 4;
            Two("编辑配置文件", delegate { app.SaveSettings(); if (File.Exists(App.ConfigFile)) Process.Start("notepad.exe", "\"" + App.ConfigFile + "\""); }, "重新载入配置", delegate { app.Reload(true); app.NewWorld(app.Here); BeginInvoke((Action)delegate { Close(); app.ShowPanel(); }); }); Two("导出检验报告", Export, "清零统计", delegate { D.ResetStats(); }); warn = Lab("", 40); warn.ForeColor = Ui.Gold;
            Panel right = new Panel(); right.Dock = DockStyle.Fill; right.Padding = new Padding(Ui.P(18), Ui.P(12), Ui.P(4), Ui.P(8)); Label head = new Label(); head.Dock = DockStyle.Top; head.Height = Ui.P(52); head.ForeColor = Ui.Dim; head.Text = "概率账本：红条 = 实际掷出的频率，金线 = 设定的理论概率。\n掷得越多两者越贴近；p 小于 0.01 才说明偏差可疑。"; led = new Ledger(app); led.Dock = DockStyle.Fill; led.BackColor = Ui.Bg; right.Controls.Add(led); right.Controls.Add(head); Controls.Add(right); Controls.Add(left);
            Labels(); Info(); tm.Interval = 500; tm.Tick += delegate { Info(); led.Invalidate(); }; tm.Start(); FormClosed += delegate { tm.Stop(); app.SaveSettings(); };
        }
        public static bool Quiet; protected override bool ShowWithoutActivation { get { return Quiet; } }
        void Labels() { snowL.Text = "雪量  " + (app.Cfg.Snow * 100).ToString("0") + "%"; kidL.Text = "小孩平均人数  " + app.Cfg.Kids.ToString("0"); double sp = app.Cfg.Scroll; rollL.Text = sp < 0.01 ? "移动速度  停住" : "移动速度  " + sp.ToString("0.#") + (app.Views.Count > 0 ? "，约 " + (app.Views[0].Sc.VW / sp / 60).ToString("0.0") + " 分钟换一个种子" : ""); }
        void Info()
        {
            if (app.Views.Count == 0) return; Scene s = app.Views[0].Sc; string dir = Math.Abs(s.Wind) < 2 ? "无风" : (s.Wind > 0 ? "西风 " : "东风 ") + Math.Abs(s.Wind).ToString("0"); info.Text = "当前种子  " + s.Seed + "\n世界离散概率  1 / 2^" + s.WorldBits.ToString("0") + "\n天气  " + s.WeatherName + "，" + dir + "\n彩灯  " + D.Get("light.scheme").Opts[s.Scheme] + " · " + D.Get("light.mode").Opts[s.Mode] + "\n最近  " + s.LastEvent; warn.Text = (app.Views[0].Covered ? "桌面正被最大化或全屏窗口挡住，动画暂停中；窗口收起后会看到另一段世界。\n" : "") + (app.Cfg.Layer == 1 && app.Cfg.Paper > 0 ? "“始终在最前面”时不换背景，否则会挡住窗口。\n" : "") + app.Warn;
        }
        Label Lab(string t, int h) { Label l = new Label(); l.Text = t; l.SetBounds(Ui.P(20), Ui.P(y), Ui.P(LW), Ui.P(h)); l.ForeColor = Ui.Dim; l.UseMnemonic = false; left.Controls.Add(l); y += h + 2; return l; }
        Button Btn(string t, int x, int w, EventHandler h) { Button b = new Button(); b.Text = t; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Ui.Line; b.FlatAppearance.MouseOverBackColor = Ui.Line; b.BackColor = Ui.Bg; b.ForeColor = Ui.Text; b.SetBounds(Ui.P(x), Ui.P(y), Ui.P(w), Ui.P(30)); b.Click += h; left.Controls.Add(b); return b; }
        void Two(string a, EventHandler ha, string b, EventHandler hb) { Btn(a, 20, 152, ha); Btn(b, 180, 152, hb); y += 36; }
        void Slide(double max, double v, Action<double> set) { Slider s = new Slider(); s.Max = max; s.Val = v; s.SetBounds(Ui.P(14), Ui.P(y), Ui.P(LW + 12), Ui.P(22)); s.Changed = delegate { set(s.Val); }; left.Controls.Add(s); y += 28; }
        void Combo(string t, string[] o, int sel, Action<int> set) { Label l = Lab(t, 24); l.Width = Ui.P(72); l.TextAlign = ContentAlignment.MiddleLeft; y -= 26; ComboBox c = new ComboBox(); c.DropDownStyle = ComboBoxStyle.DropDownList; c.FlatStyle = FlatStyle.Flat; c.BackColor = Ui.Bg; c.ForeColor = Ui.Text; c.Items.AddRange(o); c.SelectedIndex = sel; c.SetBounds(Ui.P(96), Ui.P(y), Ui.P(236), Ui.P(26)); c.SelectedIndexChanged += delegate { set(c.SelectedIndex); app.SaveSettings(); }; left.Controls.Add(c); y += 34; }
        CheckBox Check(string t, bool v, int col, Action<bool> set) { CheckBox c = new CheckBox(); c.Text = t; c.Checked = v; c.ForeColor = Ui.Text; c.SetBounds(Ui.P(20 + col * 160), Ui.P(y), Ui.P(t.Length > 8 ? 300 : 150), Ui.P(24)); c.CheckedChanged += delegate { set(c.Checked); app.SaveSettings(); }; left.Controls.Add(c); if (col == 1) y += 27; return c; }
        void Export(object s, EventArgs e) { string f = Path.Combine(App.Dir, "概率检验报告.txt"); try { File.WriteAllText(f, D.Report(), new UTF8Encoding(true)); Process.Start("notepad.exe", "\"" + f + "\""); } catch (Exception x) { app.Warn = "导出失败：" + x.Message; } }
        void AskSeed()
        {
            using (Form d = new Form()) { d.Text = "输入世界种子"; d.Font = Font; d.BackColor = Ui.Card; d.ForeColor = Ui.Text; d.FormBorderStyle = FormBorderStyle.FixedDialog; d.MaximizeBox = d.MinimizeBox = false; d.StartPosition = FormStartPosition.CenterParent; d.ClientSize = new Size(Ui.P(300), Ui.P(96)); TextBox t = new TextBox(); t.Text = app.Here.ToString(); t.SetBounds(Ui.P(16), Ui.P(16), Ui.P(268), Ui.P(26)); Button ok = new Button(); ok.Text = "生成"; ok.FlatStyle = FlatStyle.Flat; ok.SetBounds(Ui.P(200), Ui.P(52), Ui.P(84), Ui.P(30)); ok.DialogResult = DialogResult.OK; d.Controls.Add(t); d.Controls.Add(ok); d.AcceptButton = ok; uint v; if (d.ShowDialog(this) == DialogResult.OK) { if (uint.TryParse(t.Text.Trim(), out v)) app.NewWorld(v); else MessageBox.Show(this, "种子是 0 到 4294967295 之间的整数。", "像素圣诞"); } }
        }
        static Bitmap Banner()
        {
            Pix p = new Pix(176, 56); for (int y = 0; y < 56; y++) p.Rect(0, y, 176, 1, Pix.Mix(0x1C2550, 0x5277B4, y / 4 * 4 / 60.0)); for (int i = 0; i < 46; i++) p.Set((int)(Pix.Hash(i, 1, 1) * 176), (int)(Pix.Hash(i, 2, 1) * 46), 0xEAF3FF);
            Rng old = D.R; List<Lamp> l = new List<Lamp>(); int[] tx = { 4, 30, 146, 160 }, th = { 34, 46, 50, 32 }, tn = { 1, 0, 0, 1 }; for (int i = 0; i < 4; i++) { Pix t = Art.Pine(th[i], tn[i], i + 3, false, null); p.Draw(t, tx[i] - 6, 51 - t.H); } Pix x = Art.Pine(44, 0, 9, true, l); p.Draw(x, 74, 51 - x.H); int n = 0; int[] c = { 0xFF5B5E, 0xFFC94F, 0x58B4F5, 0xC58AF2 }; foreach (Lamp q in l) p.Set(74 + q.X, 51 - x.H + q.Y, c[n++ % 4]); Art.TreeTop(p, 74 + x.W / 2, 51 - x.H + 11, 0, 0);
            KidLook a = new KidLook(); a.Skin = 1; a.Hair = 1; a.Hat = 0; a.Coat = 0; a.Scarf = 1; KidLook b = new KidLook(); b.Skin = 2; b.Hair = 0; b.Cut = 2; b.Hat = 1; b.Coat = 2; b.Scarf = 0; b.Pants = 1; p.Draw(Art.Kid(a, Pose.Cheer, 1, false, true), 48, 20); p.Draw(Art.Kid(b, Pose.Wave, 1, false, true), 104, 20, true); Pix fox = Art.Animal(0, 0); p.Draw(fox, 126, 51 - fox.H);
            p.Rect(0, 50, 176, 6, Pal.Snow1); p.Rect(0, 53, 176, 3, Pal.Snow2); D.R = old; return App.ToBitmap(p, 1);
        }
    }
}
