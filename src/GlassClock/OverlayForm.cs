using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace GlassClock
{
    public class OverlayForm : Form
    {
        private AppConfig _config;
        private Timer _timer;
        private long _ntpOffsetTicks;
        private bool _hiddenByAuto;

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
            BackColor = Color.Black;
            TransparencyKey = Color.Magenta;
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
            Graphics g = e.Graphics;
            g.Clear(Color.Magenta);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = new Rectangle(1, 1, Math.Max(1, ClientSize.Width - 2), Math.Max(1, ClientSize.Height - 2));
            int radius = Math.Min(28, Math.Max(8, rect.Height / 3));
            using (GraphicsPath path = RoundedRect(rect, radius))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(210, 8, 12, 18),
                Color.FromArgb(160, 28, 36, 48),
                LinearGradientMode.ForwardDiagonal))
            {
                g.FillPath(brush, path);
                using (Pen pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1))
                    g.DrawPath(pen, path);
            }

            DateTime now = DateTime.Now.AddTicks(_ntpOffsetTicks);
            string text;
            try { text = now.ToString(_config.TimeFormat, CultureInfo.CurrentCulture); }
            catch { text = now.ToString("yyyy-MM-dd HH:mm:ss"); }

            Color fg = ParseColor(_config.FontColor, Color.White);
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
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(130, 0, 0, 0)))
                using (SolidBrush foreground = new SolidBrush(fg))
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

            byte alpha = (byte)Math.Round(_config.Opacity * 2.55);
            try { NativeMethods.SetLayeredWindowAttributes(Handle, 0, alpha, NativeMethods.LWA_ALPHA); }
            catch { }

            // 新系统尝试亚克力；失败时保持普通半透明毛玻璃近似效果。
            NativeMethods.TrySetAcrylic(Handle, _config.Opacity);
            ApplyLayerMode();
            RefreshTime();
            Invalidate();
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
            Invalidate(false);
        }
    }
}
