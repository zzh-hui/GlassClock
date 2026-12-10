using System;
using System.Drawing;
using System.Windows.Forms;

namespace GlassClock
{
    public class VirtualScreenEditor : Control
    {
        private AppConfig _config;
        private Rectangle _virtual;
        private float _scale = 1f;
        private int _padding = 24;
        private bool _dragging;
        private int _dragMode; // 0 none, 1 move, 2..9 resize handles
        private Point _dragStart;
        private Rectangle _dragStartRect;

        public VirtualScreenEditor(AppConfig config)
        {
            _config = config;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(18, 20, 24);
            _virtual = SystemInformation.VirtualScreen;
        }

        public void RefreshFromConfig()
        {
            Invalidate();
        }

        private RectangleF MapRect(Rectangle r)
        {
            return new RectangleF(
                _padding + (r.X - _virtual.X) * _scale,
                _padding + (r.Y - _virtual.Y) * _scale,
                r.Width * _scale,
                r.Height * _scale);
        }

        private Rectangle UnmapRect(RectangleF r)
        {
            return new Rectangle(
                (int)Math.Round((r.X - _padding) / _scale) + _virtual.X,
                (int)Math.Round((r.Y - _padding) / _scale) + _virtual.Y,
                (int)Math.Round(r.Width / _scale),
                (int)Math.Round(r.Height / _scale));
        }

        private Rectangle GetWindowRect()
        {
            return new Rectangle(_config.X, _config.Y, _config.Width, _config.Height);
        }

        private void SetWindowRect(Rectangle r)
        {
            if (r.Width < 120) r.Width = 120;
            if (r.Height < 50) r.Height = 50;
            if (r.X < _virtual.X) r.X = _virtual.X;
            if (r.Y < _virtual.Y) r.Y = _virtual.Y;
            if (r.Right > _virtual.Right) r.X = _virtual.Right - r.Width;
            if (r.Bottom > _virtual.Bottom) r.Y = _virtual.Bottom - r.Height;
            _config.X = r.X;
            _config.Y = r.Y;
            _config.Width = r.Width;
            _config.Height = r.Height;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _virtual = SystemInformation.VirtualScreen;
            float sx = (ClientSize.Width - _padding * 2) / (float)_virtual.Width;
            float sy = (ClientSize.Height - _padding * 2) / (float)_virtual.Height;
            _scale = Math.Max(0.01f, Math.Min(sx, sy));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            foreach (Screen s in Screen.AllScreens)
            {
                RectangleF mr = MapRect(s.Bounds);
                using (SolidBrush b = new SolidBrush(s.Primary ? Color.FromArgb(45, 58, 70) : Color.FromArgb(34, 38, 44)))
                using (Pen p = new Pen(s.Primary ? Color.FromArgb(90, 160, 220) : Color.FromArgb(90, 90, 96)))
                {
                    g.FillRectangle(b, mr);
                    g.DrawRectangle(p, mr.X, mr.Y, mr.Width, mr.Height);
                }
                using (Font f = new Font("Microsoft YaHei", 10))
                using (Brush tb = new SolidBrush(Color.FromArgb(170, 200, 210, 220)))
                {
                    g.DrawString(s.DeviceName + (s.Primary ? "（主屏）" : ""), f, tb, mr.X + 6, mr.Y + 6);
                }
            }

            RectangleF wr = MapRect(GetWindowRect());
            using (SolidBrush b = new SolidBrush(Color.FromArgb(120, 31, 170, 89)))
            using (Pen p = new Pen(Color.FromArgb(255, 31, 200, 110), 2))
            {
                g.FillRectangle(b, wr);
                g.DrawRectangle(p, wr.X, wr.Y, wr.Width, wr.Height);
            }

            foreach (PointF hp in Handles(wr))
            {
                g.FillRectangle(Brushes.White, hp.X - 4, hp.Y - 4, 8, 8);
                g.DrawRectangle(Pens.Black, hp.X - 4, hp.Y - 4, 8, 8);
            }

            using (Font f = new Font("Microsoft YaHei", 11))
            using (Brush tb = new SolidBrush(Color.FromArgb(210, 230, 235, 240)))
            {
                string info = string.Format("拖动绿色矩形移动位置；拖动白点缩放。坐标：{0},{1}  尺寸：{2}×{3}",
                    _config.X, _config.Y, _config.Width, _config.Height);
                g.DrawString(info, f, tb, 10, ClientSize.Height - 24);
            }
        }

        private PointF[] Handles(RectangleF r)
        {
            return new PointF[]
            {
                new PointF(r.Left, r.Top),
                new PointF(r.Left + r.Width / 2, r.Top),
                new PointF(r.Right, r.Top),
                new PointF(r.Left, r.Top + r.Height / 2),
                new PointF(r.Right, r.Top + r.Height / 2),
                new PointF(r.Left, r.Bottom),
                new PointF(r.Left + r.Width / 2, r.Bottom),
                new PointF(r.Right, r.Bottom)
            };
        }

        private int HitTest(Point pt)
        {
            RectangleF wr = MapRect(GetWindowRect());
            PointF[] hs = Handles(wr);
            for (int i = 0; i < hs.Length; i++)
            {
                if (Math.Abs(pt.X - hs[i].X) <= 7 && Math.Abs(pt.Y - hs[i].Y) <= 7)
                    return i + 2;
            }
            if (wr.Contains(pt)) return 1;
            return 0;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _dragMode = HitTest(e.Location);
            if (_dragMode == 0) return;
            _dragging = true;
            _dragStart = e.Location;
            _dragStartRect = GetWindowRect();
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging) return;
            int dx = (int)Math.Round((e.X - _dragStart.X) / _scale);
            int dy = (int)Math.Round((e.Y - _dragStart.Y) / _scale);
            Rectangle r = _dragStartRect;

            if (_dragMode == 1)
            {
                r.X += dx; r.Y += dy;
            }
            else
            {
                int mode = _dragMode - 2;
                if (mode == 0 || mode == 3 || mode == 5) { r.X += dx; r.Width -= dx; }
                if (mode == 2 || mode == 4 || mode == 7) { r.Width += dx; }
                if (mode == 0 || mode == 1 || mode == 2) { r.Y += dy; r.Height -= dy; }
                if (mode == 5 || mode == 6 || mode == 7) { r.Height += dy; }
            }
            SetWindowRect(r);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            _dragMode = 0;
            Capture = false;
        }
    }
}
