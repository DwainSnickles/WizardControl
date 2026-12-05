using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WizardControl.Controls
{
    /// <summary>
    /// A dark, glowing horizontal slider styled for the ImageBoxSurface editor.
    /// Drag anywhere on the control to change <see cref="Value"/>.
    /// </summary>
    [DefaultEvent(nameof(ValueChanged))]

    // A building block of the editor panels, not something to drop on a form.
    [ToolboxItem(false)]
    public class TechTrackBar : Control
    {
        private const int TrackHeight = 8;
        private const int ThumbRadius = 6;

        private static readonly Color TrackBack = Color.FromArgb(30, 41, 59);
        private static readonly Color TrackEdge = Color.FromArgb(71, 85, 105);
        private static readonly Color FillStart = Color.FromArgb(34, 211, 238);
        private static readonly Color FillEnd = Color.FromArgb(99, 102, 241);
        private static readonly Color ThumbCore = Color.FromArgb(224, 242, 254);

        private int _value = 50;
        private int _min;
        private int _max = 100;
        private bool _dragging;

        public TechTrackBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = Color.Transparent;
            ForeColor = Color.FromArgb(226, 232, 240);
            Height = 26;
            Cursor = Cursors.Hand;
        }

        /// <summary>Raised when <see cref="Value"/> changes.</summary>
        public event EventHandler? ValueChanged;

        [Category("Appearance")]
        [DefaultValue(50)]
        public int Value
        {
            get => _value;
            set
            {
                int v = Math.Clamp(value, _min, _max);
                if (v == _value)
                    return;

                _value = v;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Appearance")]
        [DefaultValue(0)]
        public int MinValue
        {
            get => _min;
            set
            {
                _min = value;
                Value = _value; // re-clamp
            }
        }

        [Category("Appearance")]
        [DefaultValue(100)]
        public int MaxValue
        {
            get => _max;
            set
            {
                _max = value;
                Value = _value; // re-clamp
            }
        }

        private Rectangle TrackBounds =>
            new Rectangle(
                ThumbRadius + 2, Height / 2 - TrackHeight / 2,
                Width - (ThumbRadius + 2) * 2, TrackHeight);

        private float Fraction =>
            _max == _min
                ? 0f
                : (_value - _min) / (float)(_max - _min);

        private int ThumbX =>
            TrackBounds.Left +
            (int)Math.Round(Fraction * (TrackBounds.Width - 1));

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle track = TrackBounds;
            if (track.Width < 4 || track.Height < 4)
                return;

            using GraphicsPath trackPath = RoundRect(track, track.Height / 2f);

            // Groove.
            using (var groove = new SolidBrush(TrackBack))
                g.FillPath(groove, trackPath);
            using (var edge = new Pen(TrackEdge))
                g.DrawPath(edge, trackPath);

            // Filled portion with a cyan->indigo gradient.
            if (Fraction > 0f)
            {
                var fill = new Rectangle(
                    track.X, track.Y,
                    Math.Max(TrackHeight, (int)Math.Round(track.Width * Fraction)),
                    track.Height);

                using GraphicsPath fillPath = RoundRect(fill, track.Height / 2f);
                using var brush = new LinearGradientBrush(
                    fill, FillStart, FillEnd,
                    LinearGradientMode.Horizontal);
                g.FillPath(brush, fillPath);
            }

            // Thumb: soft glow ring + bright core.
            int tx = ThumbX;
            int ty = Height / 2;

            using (var glow = new SolidBrush(
                       Color.FromArgb(90, FillStart)))
            {
                g.FillEllipse(glow, tx - ThumbRadius - 3, ty - ThumbRadius - 3,
                              (ThumbRadius + 3) * 2, (ThumbRadius + 3) * 2);
            }

            using (var core = new SolidBrush(ThumbCore))
            {
                g.FillEllipse(core, tx - ThumbRadius, ty - ThumbRadius,
                              ThumbRadius * 2, ThumbRadius * 2);
            }

            using (var rim = new Pen(FillStart, 1.5f))
            {
                g.DrawEllipse(rim, tx - ThumbRadius, ty - ThumbRadius,
                              ThumbRadius * 2, ThumbRadius * 2);
            }
        }

        private static GraphicsPath RoundRect(Rectangle r, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void UpdateFromX(int x)
        {
            Rectangle track = TrackBounds;
            float t = track.Width <= 1
                ? 0f
                : (x - track.Left) / (float)(track.Width - 1);

            Value = _min + (int)Math.Round(
                Math.Clamp(t, 0f, 1f) * (_max - _min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
                return;

            _dragging = true;
            Capture = true;
            UpdateFromX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
                UpdateFromX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int step = Math.Max(1, (_max - _min) / 100);
            switch (e.KeyCode)
            {
                case Keys.Left: Value -= step; break;
                case Keys.Right: Value += step; break;
                case Keys.Home: Value = _min; break;
                case Keys.End: Value = _max; break;
                default: return;
            }
            e.Handled = true;
        }
    }
}
