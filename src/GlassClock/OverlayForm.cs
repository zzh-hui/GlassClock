using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlassClock
{
    public class OverlayForm : Form
    {
        private AppConfig _config;
        private Timer _timer;
        private long _ntpOffsetTicks;
        private bool _hiddenByAuto;

        // 分层窗口用的 DIB 与 DC（尺寸不变时复用）
        private IntPtr _screenDC = IntPtr.Zero;
        private IntPtr _memDC = IntPtr.Zero;
        private IntPtr _dib = IntPtr.Zero;
        private IntPtr _oldBmp = IntPtr.Zero;
        private IntPtr _bits = IntPtr.Zero;
        private int _bmpW, _bmpH;

        // 逐像素 alpha 依赖 user32 的 UpdateLayeredWindow。在不支持的环境（如 Linux 验证用 mono）
        // 自动回退到普通 GDI 绘制，保证界面仍可见。
        private bool _layeredFailed;

        public OverlayForm(AppConfig config)
        {
            _config = config.Clone();
            _config.Normalize();

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            ControlBox = false;
            // 兜底底色，正常分层模式下不可见；不再用 TransparencyKey（品红色键会产生紫边）
            BackColor = Color.FromArgb(16, 20, 26);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Text = "GlassClock";

            _timer = new Timer();
            _timer.Interval = 250;
            _timer.Tick += delegate { RefreshTime(); };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED |
                              NativeMethods.WS_EX_TRANSPARENT |
                              NativeMethods.WS_EX_NOACTIVATE |
                              NativeMethods.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            // 让鼠标与触摸事件都穿透时间窗
            if (m.Msg == NativeMethods.WM_NCHITTEST)
            {
                m.Result = new IntPtr(NativeMethods.HTTRANSPARENT);
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ApplyConfig(_config);
            RefreshTime();
            _timer.Start();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // 由 OnPaint 统一绘制
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 分层窗口的内容由 UpdateLayeredWindow 提交，不经过 WM_PAINT。
            // 只有在逐像素 alpha 不可用（兜底模式）时才在这里画一份不透明版本。
            if (!_layeredFailed) return;
            Rectangle rect = new Rectangle(1, 1, Math.Max(1, ClientSize.Width - 2), Math.Max(1, ClientSize.Height - 2));
            e.Graphics.Clear(BackColor);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            DrawGlass(e.Graphics, rect, true);
        }

        // ---------- 逐像素 alpha 分层渲染 ----------
        private void EnsureLayered(int w, int h)
        {
            if (_memDC != IntPtr.Zero && w == _bmpW && h == _bmpH) return;
            ReleaseLayered();
            _screenDC = NativeMethods.GetDC(IntPtr.Zero);
            _memDC = NativeMethods.CreateCompatibleDC(_screenDC);
            NativeMethods.BITMAPINFOHEADER bi = new NativeMethods.BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
            bi.biWidth = w;
            bi.biHeight = -h; // top-down，和 GDI+ Bitmap 行序一致
            bi.biPlanes = 1;
            bi.biBitCount = 32;
            bi.biCompression = NativeMethods.BI_RGB;
            _dib = NativeMethods.CreateDIBSection(_memDC, ref bi, NativeMethods.DIB_RGB_COLORS,
                out _bits, IntPtr.Zero, 0);
            if (_dib == IntPtr.Zero) throw new Exception("CreateDIBSection 失败");
            _oldBmp = NativeMethods.SelectObject(_memDC, _dib);
            _bmpW = w;
            _bmpH = h;
        }

        private void RenderLayered()
        {
            if (!IsHandleCreated) return;
            try
            {
                int w = Math.Max(1, ClientSize.Width);
                int h = Math.Max(1, ClientSize.Height);
                EnsureLayered(w, h);

                using (Bitmap bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppArgb, _bits))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    // 圆角外保持 alpha=0：真透明，不再依赖颜色匹配，杜绝紫边
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    // 32bpp ARGB 上 ClearType 会带黑边，改用抗锯齿网格拟合
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    DrawGlass(g, new Rectangle(1, 1, w - 2, h - 2), false);
                }

                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;      // 透明度已在每个像素的 alpha 里
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;
                NativeMethods.POINT ptDst = new NativeMethods.POINT();
                ptDst.X = Left; ptDst.Y = Top;
                NativeMethods.POINT ptSrc = new NativeMethods.POINT();
                ptSrc.X = 0; ptSrc.Y = 0;
                NativeMethods.SIZE size = new NativeMethods.SIZE(w, h);

                if (!NativeMethods.UpdateLayeredWindow(Handle, _screenDC, ref ptDst, ref size,
                        _memDC, ref ptSrc, 0, ref blend, NativeMethods.ULW_ALPHA))
                    throw new Exception("UpdateLayeredWindow 返回失败");
            }
            catch
            {
                // 环境不支持逐像素 alpha：切到兜底绘制
                if (!_layeredFailed)
                {
                    _layeredFailed = true;
                    ReleaseLayered();
                    Invalidate();
                }
            }
        }

        private void ReleaseLayered()
        {
            if (_memDC != IntPtr.Zero && _oldBmp != IntPtr.Zero)
                NativeMethods.SelectObject(_memDC, _oldBmp);
            if (_dib != IntPtr.Zero) NativeMethods.DeleteObject(_dib);
            if (_memDC != IntPtr.Zero) NativeMethods.DeleteDC(_memDC);
            if (_screenDC != IntPtr.Zero) NativeMethods.ReleaseDC(IntPtr.Zero, _screenDC);
            _screenDC = IntPtr.Zero; _memDC = IntPtr.Zero; _dib = IntPtr.Zero;
            _oldBmp = IntPtr.Zero; _bits = IntPtr.Zero; _bmpW = 0; _bmpH = 0;
        }

        // 玻璃面板 + 时间文字。opaque=true 时用于兜底绘制（全不透明）。
        private void DrawGlass(Graphics g, Rectangle rect, bool opaque)
        {
            int radius = Math.Min(28, Math.Max(8, rect.Height / 3));
            float k = _config.Opacity / 100f;
            int a1 = opaque ? 255 : Clamp((int)Math.Round(238 * k));
            int a2 = opaque ? 255 : Clamp((int)Math.Round(198 * k));

            using (GraphicsPath path = RoundedRect(rect, radius))
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(a1, 10, 14, 20),
                    Color.FromArgb(a2, 26, 34, 46),
                    LinearGradientMode.ForwardDiagonal))
                {
                    g.FillPath(brush, path);
                }

                // 顶部一抹高光，模拟玻璃反光，提升毛玻璃质感
                if (!opaque)
                {
                    Region old = g.Clip;
                    g.SetClip(path);
                    using (LinearGradientBrush hi = new LinearGradientBrush(
                        rect,
                        Color.FromArgb(Clamp((int)(70 * k)), 255, 255, 255),
                        Color.FromArgb(0, 255, 255, 255),
                        LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(hi, rect.X, rect.Y, rect.Width, Math.Max(8, rect.Height / 2));
                    }
                    g.Clip = old;
                }

                // 细高光描边：alpha 随透明度缩放，边缘抗锯齿自然过渡，不会再出现品红边
                int edgeA = opaque ? 130 : Clamp((int)Math.Round(100 * k));
                using (Pen pen = new Pen(Color.FromArgb(edgeA, 235, 242, 250), 1))
                    g.DrawPath(pen, path);
            }

            DateTime now = DateTime.Now.AddTicks(_ntpOffsetTicks);
            string text;
            try { text = now.ToString(_config.TimeFormat, CultureInfo.CurrentCulture); }
            catch { text = now.ToString("yyyy-MM-dd HH:mm:ss"); }

            Color fg = ParseColor(_config.FontColor, Color.White);
            int textAlpha = opaque ? 255 : Clamp((int)Math.Round(255 * k), 110, 255);
            Color textColor = Color.FromArgb(textAlpha, fg.R, fg.G, fg.B);
            int fontSize = _config.FontSize;
            Font font = new Font("Microsoft YaHei", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            try
            {
                SizeF measured = g.MeasureString(text, font);
                while (measured.Width > rect.Width - 24 && fontSize > 8)
                {
                    fontSize -= 2;
                    font.Dispose();
                    font = new Font("Microsoft YaHei", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
                    measured = g.MeasureString(text, font);
                }
                using (StringFormat sf = new StringFormat())
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(opaque ? 150 : Clamp((int)(140 * k)), 0, 0, 0)))
                using (SolidBrush foreground = new SolidBrush(textColor))
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    RectangleF textRect = new RectangleF(rect.X + 8, rect.Y + 4, rect.Width - 16, rect.Height - 8);
                    g.DrawString(text, font, shadow, new RectangleF(textRect.X + 1, textRect.Y + 2, textRect.Width, textRect.Height), sf);
                    g.DrawString(text, font, foreground, textRect, sf);
                }
            }
            finally
            {
                if (font != null) font.Dispose();
            }
        }

        private static int Clamp(int v) { return Clamp(v, 0, 255); }
        private static int Clamp(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }

        private static GraphicsPath RoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int r = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
            path.AddArc(rect.X, rect.Y, r * 2, r * 2, 180, 90);
            path.AddArc(rect.Right - r * 2, rect.Y, r * 2, r * 2, 270, 90);
            path.AddArc(rect.Right - r * 2, rect.Bottom - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(rect.X, rect.Bottom - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Color ParseColor(string html, Color fallback)
        {
            try
            {
                string value = html;
                if (!string.IsNullOrEmpty(value) && value[0] != '#') value = "#" + value;
                return ColorTranslator.FromHtml(value);
            }
            catch
            {
                return fallback;
            }
        }

        public void ApplyConfig(AppConfig config)
        {
            if (config == null) return;
            _config = config.Clone();
            _config.Normalize();

            if (Bounds != new Rectangle(_config.X, _config.Y, _config.Width, _config.Height))
                SetBounds(_config.X, _config.Y, _config.Width, _config.Height);

            // 透明度/毛玻璃改由逐像素 alpha 在 RenderLayered 里统一处理，
            // 不再混用 SetLayeredWindowAttributes(LWA_ALPHA) 与 DWM 亚克力（二者互相冲突）。
            ApplyLayerMode();
            RefreshTime();
        }

        public void SetNtpOffset(long ticks)
        {
            _ntpOffsetTicks = ticks;
            RefreshTime();
        }

        public void ApplyLayerMode()
        {
            if (!IsHandleCreated) return;
            if (_hiddenByAuto) return;

            IntPtr after;
            if (_config.LayerMode == 1) after = new IntPtr(NativeMethods.HWND_BOTTOM);
            else if (_config.LayerMode == 0) after = new IntPtr(NativeMethods.HWND_TOPMOST);
            else after = new IntPtr(NativeMethods.HWND_TOPMOST);

            NativeMethods.SetWindowPos(Handle, after, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE |
                NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_NOOWNERZORDER);
        }

        public void SetAutoHidden(bool hidden)
        {
            if (_hiddenByAuto == hidden) return;
            _hiddenByAuto = hidden;
            if (hidden)
            {
                NativeMethods.SetWindowPos(Handle, new IntPtr(NativeMethods.HWND_BOTTOM), 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE |
                    NativeMethods.SWP_HIDEWINDOW);
            }
            else
            {
                ApplyLayerMode();
                Show();
            }
        }

        private void RefreshTime()
        {
            if (!IsHandleCreated) return;
            if (_layeredFailed) Invalidate(false);
            else RenderLayered();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ReleaseLayered();
            base.Dispose(disposing);
        }
    }
}
