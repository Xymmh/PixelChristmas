// 从壁纸原图还原桌面背景。直接拍壁纸窗口会把桌面图标也拍进去，图标一移动就留下残影
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace PixelXmas
{
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string mon, [MarshalAs(UnmanagedType.LPWStr)] string file);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string mon);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint i);
        uint GetMonitorDevicePathCount();
        Native.RECT GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string mon);
        void SetBackgroundColor(uint c); uint GetBackgroundColor(); void SetPosition(int p); int GetPosition();
    }
    static class Wallpaper
    {
        /// 画出一个显示器的壁纸，图片超出屏幕的部分也保留；遇到平铺、跨屏或打不开的图片时返回 null
        static Bitmap Draw(Rectangle mon)
        {
            object o = null; try
            {
                o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD"))); IDesktopWallpaper d = (IDesktopWallpaper)o; string id = null; uint n = d.GetMonitorDevicePathCount();
                for (uint i = 0; i < n; i++) { string s = d.GetMonitorDevicePathAt(i); if (string.IsNullOrEmpty(s)) continue; Native.RECT r; try { r = d.GetMonitorRECT(s); } catch (COMException) { continue; } if (r.L == mon.Left && r.T == mon.Top) id = s; }
                if (id == null) return null; string file = d.GetWallpaper(id); int pos = d.GetPosition(); uint c = d.GetBackgroundColor(); if (pos == 1 || pos == 5) return null;
                Color back = Color.FromArgb((int)(c & 255), (int)(c >> 8 & 255), (int)(c >> 16 & 255)); if (string.IsNullOrEmpty(file)) { Bitmap e = new Bitmap(mon.Width, mon.Height, PixelFormat.Format32bppRgb); using (Graphics g = Graphics.FromImage(e)) g.Clear(back); return e; }
                Bitmap b = null; bool ok = false; try
                {
                        using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(file))) using (Image im = Image.FromStream(ms))
                        {
                            double kx = mon.Width / (double)im.Width, ky = mon.Height / (double)im.Height; if (pos == 0) kx = ky = 1; else if (pos == 3) kx = ky = Math.Min(kx, ky); else if (pos == 4) kx = ky = Math.Max(kx, ky);
                            int w = (int)Math.Round(im.Width * kx), h = (int)Math.Round(im.Height * ky), bw = Math.Max(w, mon.Width), bh = Math.Max(h, mon.Height); if ((long)bw * bh > 60000000) return null; b = new Bitmap(bw, bh, PixelFormat.Format32bppRgb);
                            using (Graphics g = Graphics.FromImage(b)) { g.Clear(back); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            using (ImageAttributes a = new ImageAttributes()) { a.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(im, new Rectangle((bw - w) / 2, (bh - h) / 2, w, h), 0, 0, im.Width, im.Height, GraphicsUnit.Pixel, a); } }
                        }
                    ok = true; return b;
                }
                finally { if (!ok && b != null) b.Dispose(); }
            }
            catch (COMException) { } catch (InvalidCastException) { } catch (IOException) { } catch (UnauthorizedAccessException) { } catch (ArgumentException) { } catch (ExternalException) { } catch (OutOfMemoryException) { }
            finally { if (o != null) Marshal.ReleaseComObject(o); }
            return null;
        }
        static int Diff(int q, int s) { return Math.Abs((q >> 16 & 255) - (s >> 16 & 255)) + Math.Abs((q >> 8 & 255) - (s >> 8 & 255)) + Math.Abs((q & 255) - (s & 255)); }
        /// shot 是拍到的画面（带图标）。原图画出来的和它大部分一致才采用，否则说明桌面上是动态壁纸之类，仍用拍到的
        public static int[] Clean(Rectangle mon, Rectangle part, int[] shot)
        {
            using (Bitmap b = Draw(mon))
            {
                if (b == null) return shot; int w = part.Width, h = part.Height, W = b.Width, px = part.Left - mon.Left, py = part.Top - mon.Top, ex = W - mon.Width, ey = b.Height - mon.Height; int[] all = new int[W * b.Height], p = new int[w * h];
                BitmapData d = b.LockBits(new Rectangle(0, 0, W, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); for (int y = 0; y < b.Height; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), all, y * W, W); b.UnlockBits(d);
                int bx = ex / 2, by = ey / 2; if (ex == 0 || ey == 0) // 系统裁掉多余部分时不一定居中，用拍到的画面对出真正的位置
                {
                    long best = long.MaxValue; for (int k = 0; k <= Math.Max(ex, ey); k++) { int ox = ex > 0 ? k : 0, oy = ey > 0 ? k : 0; long sum = 0; for (int y = 9; y < h && sum < best; y += 41) for (int x = 11; x < w; x += 37) sum += Math.Min(90, Diff(all[(y + py + oy) * W + x + px + ox], shot[y * w + x])); if (sum < best) { best = sum; bx = ox; by = oy; } }
                }
                for (int y = 0; y < h; y++) Array.Copy(all, (y + py + by) * W + px + bx, p, y * w, w); int same = 0, n = 0; for (int i = 0; i < p.Length; i++) p[i] |= unchecked((int)0xFF000000);
                for (int y = 7; y < h; y += 13) for (int x = 5; x < w; x += 13) { n++; if (Diff(p[y * w + x], shot[y * w + x]) < 48) same++; }
                return n > 0 && same >= n * 0.7 ? p : shot;
            }
        }
    }
}
