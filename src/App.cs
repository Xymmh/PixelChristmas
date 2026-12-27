// 程序入口：透明覆盖窗、托盘、设置、命令行自检
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly: System.Reflection.AssemblyTitle("像素圣诞")]
[assembly: System.Reflection.AssemblyVersion("2.2.2.0")]

namespace PixelXmas
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Fmt; }
        [StructLayout(LayoutKind.Sequential)] public struct BMI { public int Size, W, H; public short Planes, Bits; public int Comp, Img, Xp, Yp, Used, Imp; }
        [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT p, ref PT s, IntPtr src, ref PT sp, int key, ref BLEND b, int f);
        [DllImport("user32.dll", EntryPoint = "UpdateLayeredWindow", SetLastError = true)] public static extern bool UpdateLayeredChild(IntPtr h, IntPtr dst, IntPtr keepPos, ref PT s, IntPtr src, ref PT sp, int key, ref BLEND b, int f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string c, string t);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetParent(IntPtr h, IntPtr p);
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, int key, byte alpha, int f);
        [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, int f);
        [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int rop);
        [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h, ref PT p);
        /// 找到“壁纸之上、图标之下”的位置。parent：要挂进去的窗口；icons：图标层（为零表示 parent 本来就在图标下面）
        public static bool FindDesktop(out IntPtr parent, out IntPtr icons)
        {
            parent = icons = IntPtr.Zero; IntPtr pm = FindWindow("Progman", null), r; if (pm == IntPtr.Zero) return false;
            SendMessageTimeout(pm, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out r); // 让资源管理器把图标层和壁纸层分开
            IntPtr v = FindWindowEx(pm, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (v != IntPtr.Zero && FindWindowEx(pm, IntPtr.Zero, "WorkerW", null) != IntPtr.Zero) { parent = pm; icons = v; return true; } // Windows 11 24H2 起
            IntPtr found = IntPtr.Zero; EnumWindows(delegate(IntPtr h, IntPtr l) { if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) { IntPtr w = FindWindowEx(IntPtr.Zero, h, "WorkerW", null); if (w != IntPtr.Zero) found = w; } return true; }, IntPtr.Zero);
            parent = found; return found != IntPtr.Zero; // 更早的 Windows 10 / 11
        }
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BMI b, int u, out IntPtr bits, IntPtr s, int o);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr o);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        public delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
        [DllImport("winmm.dll")] public static extern int timeBeginPeriod(int p);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        public static string Class(IntPtr h) { StringBuilder b = new StringBuilder(64); GetClassName(h, b, 64); return b.ToString(); }
        public static bool IsDesktop(string c) { return c == "Progman" || c == "WorkerW"; }
    }

    /// 每个显示器一层：鼠标完全穿透的逐像素透明窗
    public class Overlay : Form
    {
        public Scene Sc; public readonly Screen Scr; Rectangle area, full; int scale, ix, iy, aw, ah, cover, phase = -9; IntPtr dc, bmp, old, bits; int bw, bh; IntPtr hwnd, parent, wall; public bool Embedded, Covered; volatile int[] paper; int[] line; double paperT; long paperStamp; public bool PaperDirty; double lmx = -9999, lmy, cx, cy; // wall：壁纸窗口；paper：壁纸在本显示器工作区内的像素，full：整个窗口的范围，盖住壁纸时连任务栏下面一起盖
        public Overlay(Screen s, uint seed, Settings cfg, Func<int, int, Scene> had = null)
        {
            Scr = s; area = s.WorkingArea; scale = cfg.Scale > 0 ? cfg.Scale : Math.Max(2, (int)Math.Round(s.Bounds.Height / 360.0));
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "PixelChristmasOverlay";
            cover = cfg.Layer == 1 ? 0 : cfg.Paper; full = cover > 0 ? s.Bounds : area; ix = area.Left - full.Left; iy = area.Top - full.Top; aw = area.Width; ah = area.Height;
            bw = full.Width; bh = full.Height; int sw = (aw + scale - 1) / scale, sh = ah / scale; Sc = (had == null ? null : had(sw, sh)) ?? new Scene(sw, sh, seed, cfg);
            Native.BMI b = new Native.BMI(); b.Size = 40; b.W = bw; b.H = -bh; b.Planes = 1; b.Bits = 32; dc = Native.CreateCompatibleDC(IntPtr.Zero); bmp = Native.CreateDIBSection(dc, ref b, 0, out bits, IntPtr.Zero, 0);
            if (bmp == IntPtr.Zero) throw new Exception("无法创建画布"); old = Native.SelectObject(dc, bmp);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { if (Embedded && wall != IntPtr.Zero && paper != null) { IntPtr t = e.Graphics.GetHdc(); Native.BitBlt(t, 0, 0, bw, bh, dc, 0, 0, 0xCC0020); e.Graphics.ReleaseHdc(t); } }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000; return p; } } // LAYERED TRANSPARENT TOOLWINDOW NOACTIVATE
        protected override void Dispose(bool d) { if (dc != IntPtr.Zero) { Native.SelectObject(dc, old); Native.DeleteObject(bmp); Native.DeleteDC(dc); dc = IntPtr.Zero; } base.Dispose(d); }

        /// 放到桌面图标后面，或置顶。返回 false 表示桌面还没准备好（例如资源管理器正在重启）
        public bool Place(int mode)
        {
            hwnd = Handle; Embedded = false; wall = IntPtr.Zero; if (mode == 1) { Native.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); return true; }
            IntPtr icons; if (!Native.FindDesktop(out parent, out icons)) return false;
            Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x97); // 先隐藏再换父窗口
            Native.SetWindowLong(hwnd, -16, (Native.GetWindowLong(hwnd, -16) & ~unchecked((int)0x80000000)) | 0x40000000); // POPUP -> CHILD
            if (Native.SetParent(hwnd, parent) == IntPtr.Zero && Native.GetParent(hwnd) != parent) return false; Embedded = true;
            int ex = Native.GetWindowLong(hwnd, -20); Native.SetWindowLong(hwnd, -20, ex & ~0x80000); Native.SetWindowLong(hwnd, -20, ex | 0x80000); // 换父窗口后重建分层状态
            Native.PT p = new Native.PT(full.Left, full.Top); Native.ScreenToClient(parent, ref p); Native.SetWindowPos(hwnd, icons, p.X, p.Y, bw, bh, icons == IntPtr.Zero ? 0x50u : 0x10u); // 紧贴在图标层下面
            if (cover > 0) DrawPaper(); if (icons == IntPtr.Zero) return true; // 旧版桌面结构：逐像素透明可用
            // 新版桌面（24H2 起）里，逐像素透明的子窗口不会显示，只能用整体不透明的分层窗口，因此把壁纸取来自己合成
            wall = Native.FindWindowEx(parent, IntPtr.Zero, "WorkerW", null); Native.SetWindowPos(wall, hwnd, 0, 0, 0, 0, 0x13); Native.SetLayeredWindowAttributes(hwnd, 0, 255, 2);
            if (cover == 0) { paperStamp = Stamp(); GrabPaper(); } if (paper == null) return false; Native.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x57); return true; // 取壁纸时自己必须不可见，否则会把自己拍进去
        }
        /// 不用原壁纸：垫一张自己画的像素天空，像素网格和场景对齐
        void DrawPaper()
        {
            double hour = Sc.Hour; int ph = Paper.Phase(cover, hour); if (ph == phase && paper != null) return; phase = ph; int off = iy + ah - Sc.H * scale, py = (scale - off % scale) % scale, px = (scale - ix % scale) % scale;
            int w = (bw + px + scale - 1) / scale, h = (bh + py + scale - 1) / scale; Pix k = Paper.Make(cover, hour, w, h, (off + py) / scale + Sc.H); int[] p = new int[bw * bh];
            for (int y = 0; y < bh; y++) { int r = (y + py) / scale * w; if (y > 0 && (y + py) % scale != 0) { Array.Copy(p, (y - 1) * bw, p, y * bw, bw); continue; } for (int x = 0; x < bw; x++) p[y * bw + x] = k.P[r + (x + px) / scale]; } paper = p;
        }
        void GrabPaper()
        {
            Native.DwmFlush(); Native.DwmFlush(); Native.RECT r; if (!Native.GetWindowRect(wall, out r) || r.R <= r.L || r.B <= r.T) return; int w = r.R - r.L, h = r.B - r.T, ox = full.Left - r.L, oy = full.Top - r.T; if (ox < 0 || oy < 0 || ox + bw > w || oy + bh > h) return;
            using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppRgb))
            {
                bool ok; using (Graphics g = Graphics.FromImage(b)) { IntPtr t = g.GetHdc(); ok = Native.PrintWindow(wall, t, 2); g.ReleaseHdc(t); } if (!ok) return;
                BitmapData d = b.LockBits(new Rectangle(ox, oy, bw, bh), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); int[] p = new int[bw * bh];
                for (int y = 0; y < bh; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), p, y * bw, bw); b.UnlockBits(d); for (int i = 0; i < p.Length; i++) p[i] |= unchecked((int)0xFF000000); paper = Wallpaper.Clean(Scr.Bounds, full, p);
            }
        }
        /// 系统每次换壁纸（含幻灯片、聚焦）都会改写 Transcoded* 文件，看它的修改时间就知道要不要重取
        static long Stamp()
        {
            long m = 0; try { foreach (string s in Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes"), "Transcoded*")) m = Math.Max(m, File.GetLastWriteTimeUtc(s).Ticks); } catch (IOException) { } catch (UnauthorizedAccessException) { } return m;
        }
        public void RefreshPaper(double now)
        {
            if (cover > 0) { if (Embedded && now - paperT > 4) { paperT = now; DrawPaper(); } return; }
            if (wall == IntPtr.Zero || now - paperT < 4) return; paperT = now; if (!PaperDirty) { long s = Stamp(); if (s != paperStamp) { paperStamp = s; PaperDirty = true; } return; } // 发现变化后等一轮，避开换壁纸的淡入淡出
            PaperDirty = false; Native.SetLayeredWindowAttributes(hwnd, 0, 0, 2); try { GrabPaper(); } finally { Native.SetLayeredWindowAttributes(hwnd, 0, 255, 2); }
        }
        /// 资源管理器重启会连带销毁嵌入的窗口
        public bool Lost { get { return Embedded && (!Native.IsWindow(hwnd) || !Native.IsWindow(parent)); } }
        /// 桌面被最大化 / 全屏窗口完全挡住时不必绘制
        public void CheckCovered(int mode)
        {
            bool cov = false; Rectangle sb = Scr.Bounds;
            if (mode != 1 && !Native.IsDesktop(Native.Class(Native.GetForegroundWindow()))) Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Native.IsWindowVisible(h) || Native.IsIconic(h) || (Native.GetWindowLong(h, -20) & (0x20 | 0x80 | 0x8000000)) != 0) return true;
                Native.RECT r; Native.GetWindowRect(h, out r); if (r.R - r.L < sb.Width / 2) return true; int cl; if (Native.DwmGetWindowAttribute(h, 14, out cl, 4) == 0 && cl != 0) return true;
                if (Native.IsDesktop(Native.Class(h))) return true; bool full = r.L <= sb.Left && r.T <= sb.Top && r.R >= sb.Right && r.B >= sb.Bottom; int mx = (r.L + r.R) / 2, my = (r.T + r.B) / 2;
                if (full || (Native.IsZoomed(h) && sb.Contains(mx, my))) { cov = true; return false; } return true;
            }, IntPtr.Zero);
            Covered = cov; if (!cov) hidden = -1;
        }
        double hidden = -1;
        /// 按现在的移动速度走完一屏要几秒；停住不动时永远走不完
        public static double Lap(Scene s, Settings cfg) { return cfg.Scroll < 0.01 ? double.PositiveInfinity : s.VW / cfg.Scroll; }
        /// 桌面被挡住时画面停在原地，很快回来看到的还是刚才那里。挡住的时间够走完一屏了，才沿着这条路走到下一段并先画好；
        /// 一直挡着就每过一屏的时间再往前走一段，像是小镇一直在自己往前走。返回是否换了路段
        public bool Renew(double now, Settings cfg)
        {
            if (hidden < 0) hidden = now; double gone = now - hidden; if (gone < Lap(Sc, cfg)) return false; hidden = now; Walk(cfg, gone); Present(); return true;
        }
        void Walk(Settings cfg, double gone)
        {
            Scene was = Sc; Sc = new Scene(was.VW, was.H, was.Ahead, cfg); Sc.Inherit(was, gone); for (int i = 0; i < 300; i++) Sc.Step(1 / 30.0); lmx = -9999;
        }
        public void Mouse(double dt)
        {
            Native.PT p; Native.GetCursorPos(out p); cx = (p.X - area.Left) / (double)scale; cy = (p.Y - area.Top) / (double)scale;
            if (lmx > -9000) { Sc.MVX = Sc.MVX * 0.7 + (cx - lmx) / dt * 0.3; Sc.MVY = Sc.MVY * 0.7 + (cy - lmy) / dt * 0.3; } lmx = cx; lmy = cy; Sc.MX = cx + Sc.VL; Sc.MY = cy;
        }
        public unsafe void Present()
        {
            // 世界层按物理像素平移（卷动才顺滑），灯串层固定在屏幕上
            Sc.Render(); int w = Sc.VW, cw = Sc.Cv.W, off = iy + ah - Sc.H * scale, sub = (int)((Sc.Cam - Math.Floor(Sc.Cam)) * scale); int* d = (int*)bits;
            int[] pp = paper; bool mix = Embedded && (wall != IntPtr.Zero || cover > 0); if (mix && pp == null) return; if (line == null) line = new int[aw];
            fixed (int* s0 = Sc.Cv.P) fixed (int* t0 = Sc.Top.P) fixed (int* l0 = line)
            {
                if (mix) Marshal.Copy(pp, 0, bits, pp.Length); // 先铺壁纸，再只混合有内容的像素
                for (int y = 0; y < Sc.H; y++)
                {
                    int* s = s0 + y * cw; int* row = mix ? l0 : d + (off + y * scale) * bw; int* o = row; int left = aw;
                    for (int x = 0; x < cw && left > 0; x++) { int c = s[x]; int n = x == 0 ? scale - sub : scale; if (n > left) n = left; for (int k = 0; k < n; k++) *o++ = c; left -= n; }
                    while (left-- > 0) *o++ = 0;
                    if (y < Sc.Top.H) for (int x = 0; x < w; x++)
                        {
                            uint c = (uint)t0[y * w + x], a = c >> 24; if (a == 0) continue; int e = Math.Min(aw, (x + 1) * scale);
                            for (int k = x * scale; k < e; k++) { uint q = (uint)row[k], ia = 255 - a; row[k] = (int)(((a + (q >> 24) * ia / 255) << 24) | ((((c >> 16) & 255) + ((q >> 16) & 255) * ia / 255) << 16) | ((((c >> 8) & 255) + ((q >> 8) & 255) * ia / 255) << 8) | ((c & 255) + (q & 255) * ia / 255)); }
                        }
                    if (mix)
                    {
                        for (int x = 0; x < aw; x++)
                        {
                            uint c = (uint)l0[x], a = c >> 24; if (a == 0) continue; int* q = d + (off + y * scale) * bw + ix + x;
                            if (a == 255) for (int k = 0; k < scale; k++, q += bw) *q = (int)c;
                            else { uint ia = 255 - a; for (int k = 0; k < scale; k++, q += bw) { uint u = (uint)*q; *q = (int)(0xFF000000 | ((((c >> 16) & 255) + ((u >> 16) & 255) * ia / 255) << 16) | ((((c >> 8) & 255) + ((u >> 8) & 255) * ia / 255) << 8) | ((c & 255) + (u & 255) * ia / 255)); } }
                        }
                        continue;
                    }
                    for (int k = 1; k < scale; k++) Buffer_Copy(row, row + k * bw, bw);
                }
            }
            if (wall != IntPtr.Zero) { IntPtr t = Native.GetDC(hwnd); Native.BitBlt(t, 0, 0, bw, bh, dc, 0, 0, 0xCC0020); Native.ReleaseDC(hwnd, t); return; }
            Native.PT pos = new Native.PT(full.Left, full.Top), size = new Native.PT(bw, bh), z = new Native.PT(0, 0); Native.BLEND b = new Native.BLEND(); b.Alpha = 255; b.Fmt = 1; IntPtr hw = hwnd == IntPtr.Zero ? Handle : hwnd;
            if (Embedded) Native.UpdateLayeredChild(hw, IntPtr.Zero, IntPtr.Zero, ref size, dc, ref z, 0, ref b, 2); else Native.UpdateLayeredWindow(hw, IntPtr.Zero, ref pos, ref size, dc, ref z, 0, ref b, 2);
        }
        static unsafe void Buffer_Copy(int* a, int* b, int n) { long* x = (long*)a, y = (long*)b; int k = n >> 1; for (int i = 0; i < k; i++) y[i] = x[i]; if ((n & 1) != 0) b[n - 1] = a[n - 1]; }
    }

    public class App : ApplicationContext
    {
        public static string Dir = AppDomain.CurrentDomain.BaseDirectory;
        /// 所有设置都在这一个文件里：前半是界面设置（set. 开头），后半是概率
        public static string ConfigFile { get { return Path.Combine(Dir, "配置.ini"); } }
        public Settings Cfg = new Settings(); public List<Overlay> Views = new List<Overlay>(); public uint Seed; public bool Paused; public string Warn = "";
        NotifyIcon tray; ControlPanel panel; Control ui = new Control(); volatile bool quit; int pending; Stopwatch clock = Stopwatch.StartNew(); double last, layerT, acc; System.Windows.Forms.Timer rebuild = new System.Windows.Forms.Timer(), saver = new System.Windows.Forms.Timer();

        public App(uint? seed, bool openPanel)
        {
            ui.CreateControl(); IntPtr force = ui.Handle; LoadConfig(); saver.Interval = 600; saver.Tick += delegate { SaveSettings(); };
            tray = new NotifyIcon(); tray.Icon = MakeIcon(); tray.Text = "像素圣诞"; tray.ContextMenuStrip = Menu(); tray.Visible = true; tray.DoubleClick += delegate { ShowPanel(); };
            NewWorld(seed ?? RandomSeed()); rebuild.Interval = 800; rebuild.Tick += delegate { rebuild.Stop(); Relay(); };
            SystemEvents.DisplaySettingsChanged += OnDisplay; SystemEvents.UserPreferenceChanged += OnPref;
            Native.timeBeginPeriod(1); Thread th = new Thread(Loop); th.IsBackground = true; th.Start(); if (openPanel) ShowPanel();
        }
        void OnDisplay(object s, EventArgs e) { Later(); }
        void OnPref(object s, UserPreferenceChangedEventArgs e) { if (e.Category == UserPreferenceCategory.Desktop) { Later(); ui.BeginInvoke((Action)delegate { foreach (Overlay o in Views) o.PaperDirty = true; }); } } // 任务栏移动等
        void Later() { ui.BeginInvoke((Action)delegate { bool same = Views.Count > 0; foreach (Overlay o in Views) { bool f = false; foreach (Screen s in Screen.AllScreens) f |= s.WorkingArea == o.Scr.WorkingArea && s.Bounds == o.Scr.Bounds; same &= f; } int want = Cfg.AllScreens ? Screen.AllScreens.Length : 1; if (!same || Views.Count != want) { rebuild.Stop(); rebuild.Start(); } }); }
        public static uint RandomSeed() { return BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0); }
        void Loop()
        {
            while (!quit)
            {
                double t0 = clock.Elapsed.TotalSeconds;
                if (Interlocked.CompareExchange(ref pending, 1, 0) == 0) { try { ui.BeginInvoke((Action)delegate { try { Tick(); } finally { Interlocked.Exchange(ref pending, 0); } }); } catch (InvalidOperationException) { return; } }
                double wait = 1.0 / Cfg.Fps - (clock.Elapsed.TotalSeconds - t0); if (wait > 0.001) Thread.Sleep((int)(wait * 1000));
            }
        }
        void Tick()
        {
            double now = clock.Elapsed.TotalSeconds, dt = Math.Min(0.1, now - last); last = now; if (now - layerT > 0.3) { layerT = now; bool lost = !ready; foreach (Overlay v in Views) { lost |= v.Lost; v.CheckCovered(Cfg.Layer); if (!v.Covered) v.RefreshPaper(now); else if (ready && !Paused) v.Renew(now, Cfg); } if (lost && !rebuild.Enabled) { ready = false; rebuild.Interval = 2000; rebuild.Start(); } }
            if (!ready) return;
            if (Paused) return; acc += dt; const double st = 1 / 30.0; int n = 0; while (acc >= st * 0.98 && n < 3) { acc = Math.Max(0, acc - st); n++; } if (n == 0) return;
            foreach (Overlay v in Views) { if (v.Covered) continue; v.Mouse(n * st); for (int i = 0; i < n; i++) v.Sc.Step(st); v.Present(); }
        }
        bool ready = true; public uint Here { get { return Views.Count > 0 ? Views[0].Sc.Seed : Seed; } }
        public void NewWorld(uint seed) { kept.Clear(); at.Clear(); Open(seed); }
        // 每块屏幕走到了哪里。重建窗口（换背景、改分辨率、资源管理器重启）时接着用，画面不会跳到别处
        readonly Dictionary<string, Scene> kept = new Dictionary<string, Scene>(); readonly Dictionary<string, uint> at = new Dictionary<string, uint>();
        static string Size(string dev, int w, int h) { return dev + "|" + w + "x" + h; }
        /// 重建窗口但留在原地
        public void Relay()
        {
            foreach (Overlay v in Views) { kept[Size(v.Scr.DeviceName, v.Sc.VW, v.Sc.H)] = v.Sc; at[v.Scr.DeviceName] = v.Sc.Seed; } Open(Here);
        }
        void Open(uint seed)
        {
            Seed = seed; ready = true; rebuild.Interval = 800; foreach (Overlay v in Views) { v.Close(); v.Dispose(); } Views.Clear(); int i = 0;
            Screen[] all = Cfg.AllScreens ? Screen.AllScreens : new Screen[] { Screen.PrimaryScreen };
            Array.Sort(all, delegate(Screen a, Screen b) { return b.Primary.CompareTo(a.Primary); });
            foreach (Screen s in all) { string dev = s.DeviceName; uint sd; if (!at.TryGetValue(dev, out sd)) sd = unchecked(seed + (uint)(i * 7919)); i++; Overlay o = new Overlay(s, sd, Cfg, delegate(int w, int h) { Scene c; return kept.TryGetValue(Size(dev, w, h), out c) && c.Seed == sd ? c : null; }); o.Show(); ready &= o.Place(Cfg.Layer); o.CheckCovered(Cfg.Layer); if (ready) o.Present(); Views.Add(o); }
        }
        // ---- 配置文件 ----
        /// 第一次运行：默认开机自动启动。已经登记过的不动；还在临时文件夹里（压缩包里直接双击）就不登记，免得指向一个会被清掉的位置
        static void FirstRun()
        {
            try { if (!AutoStart && !Application.ExecutablePath.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)) AutoStart = true; } catch (System.Security.SecurityException) { } catch (UnauthorizedAccessException) { } catch (IOException) { }
        }
        void LoadConfig()
        {
            string set = Path.Combine(Dir, "设置.ini"), prob = Path.Combine(Dir, "概率配置.ini"); bool old = !File.Exists(ConfigFile) && (File.Exists(set) || File.Exists(prob));
            if (!old) { if (!File.Exists(ConfigFile)) FirstRun(); Reload(true); return; }
            // 旧版分成两个文件：读进来合并成一个，旧文件挪进备份文件夹
            ReadSettings(set, ""); Try(delegate
            {
                D.LoadIni(prob, true); WriteNew(); string bak = Path.Combine(Dir, "旧配置备份"); Directory.CreateDirectory(bak); foreach (string f in new string[] { set, prob }) { if (!File.Exists(f)) continue; string to = Path.Combine(bak, Path.GetFileName(f)); for (int i = 2; File.Exists(to); i++) to = Path.Combine(bak, Path.GetFileNameWithoutExtension(f) + i + ".ini"); File.Move(f, to); }
            });
        }
        /// 重新读配置。settings=false 时只读概率，不碰正在用的界面设置
        public void Reload(bool settings)
        {
            Warn = ""; Try(delegate
            {
                if (!File.Exists(ConfigFile)) { D.LoadIni(ConfigFile); WriteNew(); return; }
                if (settings) { ReadSettings(ConfigFile, "set."); } List<string> bad = D.LoadIni(ConfigFile); if (bad.Count > 0) Warn = "配置里有 " + bad.Count + " 行没看懂，已忽略：" + bad[0];
                Encoding enc; string t = ReadText(out enc), lean = D.Prune(t), more = D.MissingText(lean); if (lean != t) { string bak = Path.Combine(Dir, "旧配置备份"); Directory.CreateDirectory(bak); File.Copy(ConfigFile, Path.Combine(bak, "配置_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".ini"), true); t = lean; if (more == "") WriteText(t, enc); } if (more != "") WriteText(t.TrimEnd() + "\r\n\r\n# ======== 新增项目 ========\r\n" + more, enc); SaveSettings();
            });
        }
        void Try(Action a) { try { a(); } catch (IOException e) { Warn = "配置文件读写失败：" + e.Message; } catch (UnauthorizedAccessException) { Warn = "程序所在文件夹不可写，设置不会保存"; } }
        static string ReadText(out Encoding enc) { using (StreamReader sr = new StreamReader(ConfigFile, new UTF8Encoding(false), true)) { string t = sr.ReadToEnd(); enc = sr.CurrentEncoding; return t; } }
        /// 先写临时文件再替换，中途断电也不会留下半个配置
        static void WriteText(string t, Encoding enc) { string tmp = ConfigFile + ".tmp"; File.WriteAllText(tmp, t, enc); if (File.Exists(ConfigFile)) File.Replace(tmp, ConfigFile, null); else File.Move(tmp, ConfigFile); }
        static string N(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }
        /// 界面设置：键、说明、现在的值
        string[][] Items()
        {
            Func<bool, string> b = delegate(bool v) { return v ? "1" : "0"; };
            return new string[][] { new string[] { "snow", "雪量，1 是正常，0 到 2", N(Cfg.Snow) }, new string[] { "kids", "小孩密度：最热闹的地方，画面里平均有几个小孩，0 到 20；其他地方再乘以各自的系数", N(Cfg.Kids) }, new string[] { "scroll", "画面移动速度，0 是停住，最大 12", N(Cfg.Scroll) }, new string[] { "layer", "显示方式：0 桌面图标后面，1 始终在最前面", N(Cfg.Layer) }, new string[] { "paper", "背景：" + Join(Paper.Names), N(Cfg.Paper) }, new string[] { "scale", "像素大小：0 自动，2 到 8 倍", N(Cfg.Scale) }, new string[] { "lights", "彩灯：1 开，0 关", b(Cfg.Lights) }, new string[] { "aurora", "极光：1 开，0 关", b(Cfg.Aurora) }, new string[] { "sky", "天上飞的东西：1 开，0 关", b(Cfg.Sky) }, new string[] { "clock", "居民作息跟随真实时间：1 是，0 一直是傍晚", b(Cfg.Clock) }, new string[] { "all", "所有显示器都显示：1 是，0 只在主屏", b(Cfg.AllScreens) }, new string[] { "autostart", "开机自动启动：1 是，0 否", b(AutoStart) } };
        }
        static string Join(string[] a) { string s = ""; for (int i = 0; i < a.Length; i++) s += (i > 0 ? "，" : "") + i + " " + a[i]; return s; }
        void WriteNew()
        {
            StringBuilder b = new StringBuilder("# 像素圣诞 · 配置\r\n# 所有设置都在这个文件里。前半是界面设置，在控制台里改动会自动写回来；后半是概率，改完保存，在控制台点“重新载入配置”生效。\r\n# 删掉本文件会恢复默认。\r\n\r\n# ======== 界面设置 ========\r\n");
            foreach (string[] s in Items()) b.Append("# " + s[1] + "\r\nset." + s[0] + " = " + s[2] + "\r\n"); b.Append("\r\n# 以下是概率。权重不必加起来等于 100，程序会自动归一化。\r\n" + D.IniText()); WriteText(b.ToString(), new UTF8Encoding(true));
        }
        /// 只改写界面设置那几行，用户手写的其他内容原样保留
        public void SaveSettings()
        {
            saver.Stop(); Try(delegate
            {
                if (!File.Exists(ConfigFile)) { WriteNew(); return; } Encoding enc; string t = ReadText(out enc), was = t;
                foreach (string[] s in Items()) { System.Text.RegularExpressions.Regex r = new System.Text.RegularExpressions.Regex(@"(?m)^[ \t]*set\." + s[0] + @"[ \t]*=[^\r\n]*"); string line = "set." + s[0] + " = " + s[2]; if (r.IsMatch(t)) t = r.Replace(t, line, 1); else t = t.TrimEnd() + "\r\n# " + s[1] + "\r\n" + line + "\r\n"; }
                if (t != was) WriteText(t, enc);
            });
        }
        /// 拖动滑块时不必每一格都写盘，停手 0.6 秒后再存
        public void SaveSoon() { saver.Stop(); saver.Start(); }
        void ReadSettings(string file, string pre)
        {
            try { if (!File.Exists(file)) return; foreach (string l in File.ReadAllLines(file)) { string[] p = l.Split('='); double v; if (p.Length != 2 || !p[0].Trim().StartsWith(pre) || !double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || double.IsNaN(v)) continue; switch (p[0].Trim().Substring(pre.Length)) { case "snow": Cfg.Snow = Math.Max(0, Math.Min(2, v)); break; case "kids": Cfg.Kids = Math.Max(0, Math.Min(20, v)); break; case "lights": Cfg.Lights = v != 0; break; case "aurora": Cfg.Aurora = v != 0; break; case "all": Cfg.AllScreens = v != 0; break; case "layer": Cfg.Layer = v == 1 ? 1 : 0; break; case "sky": Cfg.Sky = v != 0; break; case "paper": Cfg.Paper = v >= 0 && v < Paper.Names.Length ? (int)v : 0; break; case "clock": Cfg.Clock = v != 0; break; case "scroll": Cfg.Scroll = Math.Max(0, Math.Min(12, v)); break; case "scale": Cfg.Scale = v < 2 ? 0 : Math.Min(8, (int)v); break; case "autostart": if (AutoStart != (v != 0)) AutoStart = v != 0; break; } } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool AutoStart
        {
            get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("PixelChristmas") != null; }
            set { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue("PixelChristmas", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("PixelChristmas", false); }
        }
        public void SetSky(bool on) { Cfg.Sky = on; if (!on) foreach (Overlay v in Views) v.Sc.ClearSky(); SaveSettings(); if (SkyChanged != null) SkyChanged(); }
        public event Action SkyChanged;
        public void Summon(string w) { foreach (Overlay v in Views) if (!v.Covered) v.Sc.Summon(w); }
        public void ShowPanel() { if (panel == null || panel.IsDisposed) panel = new ControlPanel(this); panel.Show(); if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal; panel.Activate(); }
        void Visit(uint sd, int z, Area a) { if (Flow.Decode(sd) / 2 == z && Zone.Of(sd, z) == a) NewWorld(sd); else tray.ShowBalloonTip(4000, "像素圣诞", "按现在的概率配置，几乎走不到“" + (a == null ? Flow.Names[z] : a.Name) + "”。", ToolTipIcon.Info); }
        ContextMenuStrip Menu()
        {
            ContextMenuStrip m = new ContextMenuStrip(); m.Items.Add("打开控制台", null, delegate { ShowPanel(); }); m.Items.Add("换一个随机世界", null, delegate { NewWorld(RandomSeed()); });
            ToolStripMenuItem s = new ToolStripMenuItem("召唤"); s.DropDownItems.Add("圣诞老人", null, delegate { Summon("santa"); }); s.DropDownItems.Add("飞机、热气球等", null, delegate { Summon("plane"); }); s.DropDownItems.Add("流星", null, delegate { Summon("star"); }); s.DropDownItems.Add("极光", null, delegate { Summon("aurora"); }); s.DropDownItems.Add("全员雪仗", null, delegate { Summon("fight"); }); s.DropDownItems.Add("一个小孩", null, delegate { Summon("kid"); }); s.DropDownItems.Add(new ToolStripSeparator()); { string[] ev = D.Get("event").Opts; for (int i = 0; i < ev.Length; i++) { string w = "e" + i; s.DropDownItems.Add("城市事件：" + ev[i], null, delegate { Summon(w); }); } } s.DropDownItems.Add(new ToolStripSeparator()); s.DropDownItems.Add("一件难过的事", null, delegate { Summon("woe"); }); m.Items.Add(s);
            ToolStripMenuItem go = new ToolStripMenuItem("去看看"); for (int i = 0; i < Flow.N; i++) { int z = i; if (i == Flow.City || i == Flow.Giant) go.DropDownItems.Add(new ToolStripSeparator()); if (i < Flow.City) { ToolStripMenuItem sub = new ToolStripMenuItem(Flow.Names[i]); foreach (Area a in Zone.In[i]) { Area q = a; sub.DropDownItems.Add(a.Name, null, delegate { Visit(SeedOf(q, RandomSeed()), z, q); }); } go.DropDownItems.Add(sub); } else go.DropDownItems.Add(Flow.Names[i], null, delegate { Visit(SeedOf(z, RandomSeed()), z, null); }); } m.Items.Add(go);
            ToolStripMenuItem ck = new ToolStripMenuItem("居民作息跟随真实时间"); ck.Checked = Cfg.Clock; ck.Click += delegate { Cfg.Clock = !Cfg.Clock; ck.Checked = Cfg.Clock; SaveSettings(); }; m.Items.Add(ck);
            ToolStripMenuItem sk = new ToolStripMenuItem("天上飞的东西"); sk.Checked = Cfg.Sky; sk.Click += delegate { SetSky(!Cfg.Sky); }; SkyChanged += delegate { sk.Checked = Cfg.Sky; }; m.Items.Add(sk); m.Opening += delegate { ck.Checked = Cfg.Clock; sk.Checked = Cfg.Sky; };
            ToolStripMenuItem p = new ToolStripMenuItem("暂停"); p.Click += delegate { Paused = !Paused; p.Checked = Paused; }; m.Items.Add(p); m.Items.Add(new ToolStripSeparator()); m.Items.Add("退出", null, delegate { Quit(); }); return m;
        }
        public void Quit() { quit = true; SaveSettings(); SystemEvents.DisplaySettingsChanged -= OnDisplay; SystemEvents.UserPreferenceChanged -= OnPref; tray.Visible = false; tray.Dispose(); foreach (Overlay v in Views) v.Close(); ExitThread(); }

        public static Bitmap ToBitmap(Pix p, int k)
        {
            Bitmap b = new Bitmap(p.W * k, p.H * k, PixelFormat.Format32bppPArgb); BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); int[] row = new int[b.Width];
            for (int y = 0; y < b.Height; y++) { for (int x = 0; x < b.Width; x++) row[x] = p.P[y / k * p.W + x / k]; Marshal.Copy(row, 0, new IntPtr(d.Scan0.ToInt64() + y * d.Stride), row.Length); } b.UnlockBits(d); return b;
        }
        static Pix IconPix()
        {
            Pix p = new Pix(32, 32); List<Lamp> l = new List<Lamp>(); p.RectA(0, 0, 32, 32, 0, 0); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) if (!((x < 2 || x > 29) && (y < 2 || y > 29))) p.Set(x, y, Pix.Mix(0x2B3D73, 0x4E77B8, y / 40.0));
            Pix t = Art.Pine(24, 0, 11, true, l); p.Draw(t, 16 - t.W / 2, 27 - t.H); p.Rect(0, 26, 32, 4, Pal.Snow1); p.Rect(2, 29, 28, 3, Pal.Snow3); p.Rect(15, 1, 2, 4, Pal.Gold); p.Rect(14, 2, 4, 2, Pal.Gold); int[] c = { Pal.Red, Pal.Gold, 0x7FC4F2, Pal.Pink }; int i = 0; foreach (Lamp q in l) p.Rect(16 - t.W / 2 + q.X, 27 - t.H + q.Y, 2, 2, c[i++ % 4]); p.Set(5, 8, 0xFFFFFF); p.Rect(25, 6, 2, 2, 0xFFFFFF); p.Set(27, 17, 0xFFFFFF); p.Rect(4, 18, 2, 2, 0xFFFFFF); p.Set(9, 4, 0xFFFFFF); return p;
        }
        public static Icon MakeIcon() { using (Bitmap b = ToBitmap(IconPix(), 1)) { IntPtr h = b.GetHicon(); Icon i = (Icon)Icon.FromHandle(h).Clone(); return i; } }

        // ---------- 命令行 ----------
        static void Shot(string file, uint seed, double secs, int w, int h, int k, string bg, string events)
        {
            Settings cfg = new Settings(); foreach (string e in events.Split(',')) if (e.StartsWith("z")) seed = SeedOf(int.Parse(e.Substring(1)), seed); Scene s = new Scene(w, h, seed, cfg); if (events.StartsWith("w")) { s.Weather = events[1] - '0'; events = events.Substring(2); }
            int n = (int)(secs * 30), lead = Math.Max(0, n - 30 * 7); for (int i = 0; i < n; i++) { if (i == lead && events != "") foreach (string e in events.Split(',')) if (e.StartsWith("h")) Scene.FixedHour = int.Parse(e.Substring(1)); else if (!e.StartsWith("z")) s.Summon(e); s.Step(1 / 30.0); }
            s.Render(); using (Bitmap b = new Bitmap(w * k, h * k)) using (Graphics g = Graphics.FromImage(b)) using (Bitmap f = ToBitmap(s.Flat(), k))
            {
                if (bg.Length == 2 && bg[0] == 'p') using (Bitmap pb = ToBitmap(Paper.Make(bg[1] - '0', s.Hour, w, h, h), k)) g.DrawImage(pb, 0, 0, b.Width, b.Height); else if (File.Exists(bg)) using (Image im = Image.FromFile(bg)) g.DrawImage(im, 0, 0, b.Width, b.Height); else { Color a = bg == "light" ? Color.FromArgb(150, 190, 225) : Color.FromArgb(24, 32, 66), z = bg == "light" ? Color.FromArgb(232, 240, 248) : Color.FromArgb(84, 108, 160); using (System.Drawing.Drawing2D.LinearGradientBrush br = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 10, b.Height), a, z, 90f)) g.FillRectangle(br, 0, 0, b.Width, b.Height); }
                g.DrawImage(f, 0, 0, b.Width, b.Height); b.Save(file, ImageFormat.Png);
            }
        }
        /// 从 from 往后找第一个属于指定场景的种子
        public static uint SeedOf(Area a, uint from) { for (int i = 0; i < 200000; i++, from = unchecked(from + 1)) if (Flow.Decode(from) / 2 == a.District && Zone.Of(from, a.District) == a) return from; return from; }
        public static uint SeedOf(int scene, uint from) { for (int i = 0; i < 100000; i++, from = unchecked(from + 1)) if (Flow.Decode(from) / 2 == scene) return from; return from; }
        /// 检查用：每种随身物品 × 年龄 × 朝向，看手和东西是否相连
        static void HoldSheet(string file)
        {
            Scene s = new Scene(330, 120, 3, new Settings()); s.Weather = 3; int[] hs = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 20, 21 }; Pix o = new Pix(hs.Length * 50, 4 * 52 + 60); o.Rect(0, 0, o.W, o.H, 0x46608F);
            for (int r = 0; r < 4; r++) for (int i = 0; i < hs.Length; i++) { Person p = new Person(s, 100); p.L.Age = r % 3; p.L.Uni = '-'; p.L.Coat = i % 7; p.Hold = hs[i]; p.Dir = r == 3 ? -1 : 1; p.X = i * 50 + 22; p.Y = r * 52 + 48; for (int k = 0; k < r * 3; k++) p.Step(0); p.Draw(o, 0); }
            Flyer f = new Flyer(); f.V = 13; for (int i = 0; i < 4; i++) { f.Dir = i % 2 == 0 ? 1 : -1; f.T = i * 1.1; f.V += 1; s.DrawGlider(o, 40 + i * 50, 262, f); } for (int i = 0; i < 2; i++) o.Draw(Art.Deer(i, false), 260 + i * 30, 240);
            using (Bitmap b = ToBitmap(o, 3)) b.Save(file, ImageFormat.Png);
        }
        /// 美术检查用：把几种行为强制摆出来
        static void Sheet(string file)
        {
            Scene s = new Scene(330, 110, 3, new Settings()); s.Kids.Clear(); s.Props.Clear(); s.Men.Clear(); s.Beasts.Clear(); int i = 0;
            foreach (Act a in new Act[] { Act.Walk, Act.Angel, Act.Fall, Act.Sled, Act.Fire, Act.Wave, Act.Jump, Act.Fight }) { Kid k = new Kid(s, s.VL + 20 + 38 * i); k.Pose(a, i); s.Kids.Add(k); i++; }
            s.Render(); for (int q = 0; q < 5; q++) { Pix b = Art.Animal(q, 0); s.Cv.Draw(b, (int)s.VL + 10 + q * 30, 35); s.Cv.Draw(Art.Emote(q), (int)s.VL + 200 + q * 12, 40); }
            using (Bitmap f = ToBitmap(s.Flat(), 6)) using (Bitmap b = new Bitmap(f.Width, f.Height)) using (Graphics g = Graphics.FromImage(b)) { g.Clear(Color.FromArgb(70, 95, 145)); g.DrawImage(f, 0, 0, b.Width, b.Height); b.Save(file, ImageFormat.Png); }
        }
        /// 检查用：把 12 种互动逐一摆出来，下排是长辈的 8 种活动
        static void PlaySheet(string file)
        {
            int[] kind = { 100, 100, 100, 100, 3, 3, 3, 4, 7, 1, 1, 5 }; Pix o = new Pix(6 * 104, 2 * 104 + 40); o.Rect(0, 0, o.W, o.H, 0x46608F);
            for (int i = 0; i < 12; i++)
            {
                Scene s = null; Prop q = null; for (uint sd = 1; q == null; sd++) { s = new Scene(400, 120, sd, new Settings()); foreach (Prop p in s.Props) if (p.Kind == kind[i] && p.X > s.VL + 40 && p.X + p.S.W < s.VR - 60) { q = p; break; } }
                s.Kids.Clear(); s.Beasts.Clear(); s.Men.Clear(); s.Cfg.Kids = 0; s.Cfg.Lights = false; Kid k = new Kid(s, q.X + 2); s.Kids.Add(k); k.StartPlay(q, i); double wait = i == 4 ? 2.4 : i == 5 || i == 7 ? 2.5 : 1.5; int guard = 0; while (guard++ < 600 && k.Phase == 0) s.Step(1 / 30.0); for (int n = 0; n < wait * 30; n++) s.Step(1 / 30.0);
                s.Cv.OX = 0; s.Render(); Pix c = s.Cv; int x0 = q.CX - 50 - c.OX; for (int y = 0; y < 100; y++) for (int x = 0; x < 100; x++) if (x + x0 >= 0 && x + x0 < c.W) { int v = c.P[(y + 20) * c.W + x + x0]; int al = (int)((uint)v >> 24); if (al > 0) o.Set(i % 6 * 104 + x, i / 6 * 104 + y, al == 255 ? v : Pix.Mix(0x46608F, v, al / 255.0)); }
            }
            for (int i = 0; i < 8; i++) { o.Draw(Art.Room(i % 2, i, 0, 1.3 + i, new List<Kid>()), 6 + i * 24, 216); o.Draw(Art.Room(2, i, (i + 3) % 8, 2.1 + i, new List<Kid>()), 206 + i * 24, 216); }
            using (Bitmap b = ToBitmap(o, 3)) b.Save(file, ImageFormat.Png);
        }
        /// 检查用：统计小动物在台阶前卡住的比例
        static void HopTest(string file)
        {
            int up = 0, stuck = 0; Scene.FixedHour = 19; for (uint sd = 1; sd <= 60; sd++) { Settings g = new Settings(); g.Scroll = 0; Scene s = new Scene(640, 345, sd, g); if (s.Giants.Count > 0) continue; s.Kids.Clear(); s.Beasts.Clear(); Critter r = null; while (r == null || r.Kind != 1) r = new Critter(s, s.VL + 5); s.Beasts.Add(r); r.March(s.VR - 5); double lx = r.X; int still = 0; bool bad = false; for (int i = 0; i < 60 * 30 && r.X < s.VR - 8; i++) { r.Step(1 / 30.0); if (r.X - lx < 0.01) { if (++still > 90) bad = true; } else still = 0; lx = r.X; } if (bad || r.X < s.VR - 8) stuck++; else up++; }
            File.WriteAllText(file, "rabbit crossed=" + up + " stuck=" + stuck);
        }
        /// 图鉴：每种建筑各画一栋，剖面视图
        static void Catalog(string prefix)
        {
            Scene.FixedHour = 19; D.R = new Rng(5); { Pix q = new Pix(1010, 290); q.Rect(0, 0, 1010, 290, 0x46608F); Scene z = new Scene(1010, 345, 3, new Settings()); int bx = 6; for (int i = 0; i < 12; i++) { if (i == 7) bx = 6; Prop p = new Prop(); p.Kind = 302; p.Big = i; p.S = new Pix(CityMore.BW[i], CityMore.BH[i]); p.X = bx; p.Seed = 7; bx += p.S.W + 12; z.BigSheet(q, p, i < 7 ? 130 : 270); } using (Bitmap m = ToBitmap(q, 2)) m.Save(prefix + "_big.png", ImageFormat.Png); }
            int page = 0, x = 6, y0 = 0, row = 0; Pix o = null; int per = 0; Scene s = new Scene(640, 345, 3, new Settings());
            for (int i = 0; i < CityData.Blds.Count; i++)
            {
                if (o == null) { o = new Pix(900, 2 * 330); o.Rect(0, 0, 900, 660, 0x46608F); x = 6; row = 0; } Bld b = new Bld(CityData.Blds[i], 6, 2, D.R); if (x + b.W > 890) { x = 6; row++; if (row > 1) { using (Bitmap m = ToBitmap(o, 2)) m.Save(prefix + (page++) + ".png", ImageFormat.Png); o = null; i--; continue; } }
                Prop p = new Prop(); p.Kind = 300; p.B = b; b.P = p; p.S = b.Upper; y0 = row * 330 + 262; p.X = x; o.Rect(x - 3, y0, b.W + 8, 62, 0x6B5048); List<Person> pp = new List<Person>(); for (int k = 0; k < b.Rooms.Count; k++) pp.Add(new Person(s, b, k == 0));
                o.Draw(b.Upper, x, y0 - b.Upper.H); foreach (Room r in b.Rooms) if (r.F >= 0) foreach (Placed q in r.Items) Gfx.Anim(o, q.P, x + q.X, y0 - r.F * Bld.FH - 1, 2.3, q.X, false); foreach (Person q in pp) if (q.F >= 0) { q.X = x + q.LX; q.Draw(o, y0); } o.Draw(b.Over, x - 3, y0 - b.Upper.H);
                if (b.Lower != null) { o.Draw(b.Lower, x, y0); foreach (Room r in b.Rooms) if (r.F < 0) foreach (Placed q in r.Items) Gfx.Anim(o, q.P, x + q.X, y0 - r.F * Bld.FH - 1, 2.3, q.X, false); foreach (Person q in pp) if (q.F < 0) { q.X = x + q.LX; q.Draw(o, y0); } } x += b.W + 9; per++;
            }
            if (o != null) using (Bitmap m = ToBitmap(o, 2)) m.Save(prefix + page + ".png", ImageFormat.Png);
        }
        /// 覆盖率与行为自检
        static void CityTest(string file, int minutes, uint seed)
        {
            StringBuilder b = new StringBuilder(); Settings g = new Settings(); g.Scroll = 12; Scene s = new Scene(640, 345, seed, g); HashSet<string> bs = new HashSet<string>(), rs = new HashSet<string>(), us = new HashSet<string>(); HashSet<Bld> seen = new HashSet<Bld>(); int bad = 0, multi = 0, under = 0, tall = 0, maxP = 0; long inB = 0, st = 0, upP = 0, dnP = 0, n = 0, bn = 0, climbs = 0, roofP = 0; HashSet<string> bigs = new HashSet<string>(), evs = new HashSet<string>(), holds = new HashSet<string>(), nks = new HashSet<string>(); int slow = 0; Dictionary<Person, int> last = new Dictionary<Person, int>(); Stopwatch sw = Stopwatch.StartNew(); double worst = 0;
            for (int i = 0; i < minutes * 1800; i++)
            {
                double t0 = sw.Elapsed.TotalMilliseconds; Scene.FixedHour = (i / 1800.0 * 1.7 + 6) % 24; s.Step(1 / 30.0); if (i % 15 == 0) s.Render(); if (i > 60 && sw.Elapsed.TotalMilliseconds - t0 > 33) slow++; if (i == 60) worst = 0; if (s.EventName != "") evs.Add(s.EventName); worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds - t0); if (i % 30 != 0) continue; n++; maxP = Math.Max(maxP, s.People.Count);
                foreach (Prop p in s.Props) if (p.Kind == 302) bigs.Add(CityMore.Big[p.Big]); foreach (Prop p in s.Props) if (p.B != null) { bn++; if (seen.Add(p.B)) { bs.Add(p.B.Def.Name); if (p.B.F > 1) multi++; if (p.B.BF > 0) under++; if (p.B.F >= 4) tall++; foreach (Room r in p.B.Rooms) rs.Add(r.Def.Key); if (p.X + p.S.W > s.W + 900) bad++; } }
                foreach (Person p in s.People) { if (p.In == null) { st++; if (p.Hold < 10) holds.Add(D.Get("person.hold").Opts[p.Hold]); if (p.Ride == null && Math.Abs(p.Y - s.Ground(p.X)) > 40) bad++; } else { inB++; if (p.F > 0) upP++; if (p.F == p.In.F) roofP++; if (p.F < 0) dnP++; if (p.LX < 0 || p.LX > p.In.W || p.F < -p.In.BF || p.F > p.In.F) bad++; int o; if (last.TryGetValue(p, out o) && o != p.F) climbs++; last[p] = p.F; } }
            }
            b.AppendFormat("建筑类型 {0}/{1}  房间类型 {2}/{3}  见到建筑 {4} 栋（多层 {5}，四层以上 {6}，有地下室 {7}）\r\n同屏范围平均建筑 {8:0.0}  平均室内 {9:0.0} 人（楼上 {10:0.0} 地下 {11:0.0}）街上 {12:0.0}  峰值 {13}  跨楼层 {14} 次  越界 {15}\r\n单帧最慢 {16:0.0} 毫秒\r\n", bs.Count, CityData.Blds.Count, rs.Count, CityData.Rooms.Count, seen.Count, multi, tall, under, bn / (double)n, inB / (double)n, upP / (double)n, dnP / (double)n, st / (double)n, maxP, climbs, bad, worst);
            b.AppendFormat("大型设施 {0}/12  事件 {1}/7  随身物品 {2}/10  平均天台上 {3:0.00} 人  超过 33 毫秒的帧 {4}\r\n", bigs.Count, evs.Count, holds.Count, roofP / (double)n, slow); { int cov = 0, tot = 0, sn = 0; List<string> gap = new List<string>(); foreach (string l in CityMore.Isic.Split('|')) { tot++; bool ok = false, sg = false; foreach (string k in l.Split(':')[1].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { if (Array.IndexOf(CityMore.Big, k) < 0 && !CityData.Blds.Exists(delegate(BldDef d) { return d.Name == k; })) throw new Exception("对照表写错: " + k); ok = true; if (bs.Contains(k) || bigs.Contains(k)) sg = true; } if (ok) cov++; else gap.Add(l); if (sg) sn++; } b.AppendFormat("ISIC 行业大类：设计覆盖 {0}/{1}，本次实际出现 {2}/{1}，空缺: {3}\r\n", cov, tot, sn, string.Join(" ", gap.ToArray())); }
            List<string> miss = new List<string>(); foreach (BldDef d in CityData.Blds) if (!bs.Contains(d.Name)) miss.Add(d.Name); b.AppendLine("没见到的建筑: " + string.Join(" ", miss.ToArray())); miss.Clear(); HashSet<string> refd = new HashSet<string>(); foreach (BldDef d in CityData.Blds) { foreach (string k in d.G) refd.Add(k); foreach (string k in d.U) refd.Add(k); foreach (string k in d.L) refd.Add(k); } foreach (string k in CityData.Rooms.Keys) if (!refd.Contains(k)) miss.Add(k); b.AppendLine("没有建筑使用的房间: " + string.Join(" ", miss.ToArray())); File.WriteAllText(file, b.ToString(), new UTF8Encoding(true));
        }
        static ulong Fingerprint(uint seed, int steps) { Scene s = new Scene(640, 345, seed, new Settings()); for (int i = 0; i < steps; i++) s.Step(1 / 30.0); s.Render(); ulong h = 1469598103934665603; foreach (int v in s.Flat().P) h = unchecked((h ^ (uint)v) * 1099511628211); return h; }
        static void Test(string file, double hours, uint seed)
        {
            Stopwatch sw = Stopwatch.StartNew(); D.ResetStats(); long kids = 0, samples = 0; int worlds = Math.Max(1, (int)(hours * 6)); int maxS = 0, maxB = 0;
            for (int w = 0; w < worlds; w++) { Scene s = new Scene(640, 345, unchecked(seed + (uint)w), new Settings()); for (int i = 0; i < 600 * 30; i++) { s.Step(1 / 30.0); if (i % 30 == 0) { kids += s.Kids.Count; samples++; maxS = Math.Max(maxS, s.Sparks.Count); maxB = Math.Max(maxB, s.Gifts.Count); } if (i % 900 == 0) s.Render(); } }
            StringBuilder b = new StringBuilder(D.Report()); b.AppendFormat("模拟 {0} 个世界 × 10 分钟，用时 {1:0.0} 秒。\r\n整个世界（画面加上两侧看不见的路段）里小孩平均 {2:0.00} 人。粒子峰值 {3}，礼物峰值 {4}。\r\n", worlds, sw.Elapsed.TotalSeconds, kids / (double)samples, maxS, maxB);
            b.Append(Flow.Report(200000, seed)); b.AppendFormat("同种子复现：{0}\r\n", Fingerprint(12345, 900) == Fingerprint(12345, 900) && Fingerprint(12345, 900) != Fingerprint(12346, 900) ? "通过" : "失败"); File.WriteAllText(file, b.ToString(), new UTF8Encoding(true));
        }
        [STAThread]
        static int Main(string[] a)
        {
            try { if (!Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) Native.SetProcessDPIAware(); } catch (EntryPointNotFoundException) { Native.SetProcessDPIAware(); }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            if (a.Length > 0 && a[0] == "--shot") { Shot(a[1], uint.Parse(a[2]), double.Parse(a[3]), int.Parse(a[4]), int.Parse(a[5]), int.Parse(a[6]), a[7], a.Length > 8 ? a[8] : ""); return 0; }
            if (a.Length > 1 && a[0] == "--sheet") { Sheet(a[1]); return 0; }
            if (a.Length > 0 && a[0] == "--test") { Test(a.Length > 1 ? a[1] : Path.Combine(Dir, "概率检验报告.txt"), a.Length > 2 ? double.Parse(a[2], CultureInfo.InvariantCulture) : 10, a.Length > 3 ? uint.Parse(a[3]) : RandomSeed()); return 0; }
            if (a.Length > 0 && a[0] == "--icon") { using (Bitmap b = ToBitmap(IconPix(), 8)) using (MemoryStream ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); byte[] d = ms.ToArray(); using (BinaryWriter w = new BinaryWriter(File.Create(a[1]))) { w.Write((short)0); w.Write((short)1); w.Write((short)1); w.Write((byte)0); w.Write((byte)0); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(d.Length); w.Write(22); w.Write(d); } } return 0; }
            if (a.Length > 1 && a[0] == "--playsheet") { PlaySheet(a[1]); return 0; }
            if (a.Length > 1 && a[0] == "--holdsheet") { HoldSheet(a[1]); return 0; }
            if (a.Length > 1 && a[0] == "--flow") { File.WriteAllText(a[1], Flow.Report(200000, a.Length > 2 ? uint.Parse(a[2]) : 1), new UTF8Encoding(true)); return 0; }
            if (a.Length > 1 && a[0] == "--hoptest") { HopTest(a[1]); return 0; }
            if (a.Length > 1 && a[0] == "--catalog") { Catalog(a[1]); return 0; }
            if (a.Length > 3 && a[0] == "--citytest") { CityTest(a[1], int.Parse(a[2]), uint.Parse(a[3])); return 0; }
            if (a.Length > 1 && a[0] == "--panelshot") { App t = new App(21, false); using (ControlPanel c = new ControlPanel(t)) using (Bitmap b = new Bitmap(c.Width, c.Height)) { ControlPanel.Quiet = true; c.StartPosition = FormStartPosition.Manual; c.Location = new Point(-6000, 0); c.Show(); for (int i = 0; i < 10; i++) { Application.DoEvents(); Thread.Sleep(60); } c.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height)); b.Save(a[1], ImageFormat.Png); } t.Quit(); return 0; }
            bool first; using (Mutex mx = new Mutex(true, "PixelChristmas.Single", out first))
            {
                if (!first) { MessageBox.Show("像素圣诞已经在运行了，请看任务栏右下角的托盘图标。", "像素圣诞"); return 1; }
                uint? seed = null; bool open = !File.Exists(ConfigFile) && !File.Exists(Path.Combine(Dir, "设置.ini")); for (int i = 0; i < a.Length; i++) { uint v; if (a[i] == "--seed" && i + 1 < a.Length && uint.TryParse(a[i + 1], out v)) seed = v; if (a[i] == "--panel") open = true; }
                App app = new App(seed, open); app.SaveSettings(); Application.Run(app); GC.KeepAlive(mx);
            }
            return 0;
        }
    }
}
