using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace DreamPad {
    public static class Theme {
        public static readonly Color Background = Color.FromArgb(255, 229, 217);
        public static readonly Color AccentLight = Color.FromArgb(255, 202, 212);
        public static readonly Color Accent = Color.FromArgb(244, 172, 183);
        public static readonly Color AccentDark = Color.FromArgb(157, 129, 137);
        public static readonly Color Text = Color.FromArgb(93, 70, 78);
        public static readonly Color MutedText = Color.FromArgb(126, 101, 110);
        public static readonly Color Highlight = Color.FromArgb(255, 250, 247);
        public static readonly Color SunkenSurface = Color.FromArgb(245, 220, 208);

        public static Color Lighten(Color c, float amount) {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(c.A, (int)Math.Round(c.R + (255 - c.R) * amount), (int)Math.Round(c.G + (255 - c.G) * amount), (int)Math.Round(c.B + (255 - c.B) * amount));
        }
        public static Color Darken(Color c, float amount) {
            amount = Math.Max(0f, Math.Min(1f, amount));
            return Color.FromArgb(c.A, (int)Math.Round(c.R * (1 - amount)), (int)Math.Round(c.G * (1 - amount)), (int)Math.Round(c.B * (1 - amount)));
        }
        public static GraphicsPath RoundRect(RectangleF r, float radius) {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
        public static GraphicsPath Circle(RectangleF r) {
            var path = new GraphicsPath();
            path.AddEllipse(r);
            return path;
        }
        private static void DrawBlur(Graphics g, RectangleF visual, float radius, Color color, float offsetX, float offsetY, float blur, int alpha, int layers) {
            for (int i = layers; i >= 1; i--) {
                float spread = blur * i / layers;
                var r = new RectangleF(visual.X - spread + offsetX, visual.Y - spread + offsetY, visual.Width + spread * 2, visual.Height + spread * 2);
                using (var path = RoundRect(r, radius + spread))
                using (var brush = new SolidBrush(Color.FromArgb(alpha / layers, color))) g.FillPath(brush, path);
            }
        }
        public static void DrawRaised(Graphics g, RectangleF visual, float radius, Color surface, bool pressed, bool hover, float offset, float blur, int darkAlpha, int lightAlpha) {
            if (pressed) { DrawSunken(g, visual, radius, Darken(surface, 0.015f)); return; }
            float useOffset = hover ? offset * 1.08f : offset;
            DrawBlur(g, visual, radius, AccentDark, useOffset, useOffset, blur, darkAlpha, 4);
            DrawBlur(g, visual, radius, Highlight, -useOffset, -useOffset, blur, lightAlpha, 4);
            using (var path = RoundRect(visual, radius)) {
                Color top = Lighten(surface, hover ? 0.34f : 0.25f);
                Color bottom = Darken(surface, hover ? 0.025f : 0.015f);
                using (var brush = new LinearGradientBrush(new RectangleF(visual.X, visual.Y, visual.Width, visual.Height), top, bottom, 45f)) g.FillPath(brush, path);
            }
        }
        public static void DrawSunken(Graphics g, RectangleF visual, float radius, Color surface) {
            using (var path = RoundRect(visual, radius)) {
                Color top = Darken(surface, 0.065f);
                Color bottom = Lighten(surface, 0.045f);
                using (var brush = new LinearGradientBrush(new RectangleF(visual.X, visual.Y, Math.Max(1, visual.Width), Math.Max(1, visual.Height)), top, bottom, 45f)) g.FillPath(brush, path);
                using (var pen = new Pen(Color.FromArgb(92, AccentDark), Math.Max(1f, Math.Min(1.6f, radius * 0.11f)))) g.DrawPath(pen, path);
            }
            var inner = new RectangleF(visual.X + 1.4f, visual.Y + 1.4f, Math.Max(1, visual.Width - 2.8f), Math.Max(1, visual.Height - 2.8f));
            using (var innerPath = RoundRect(inner, Math.Max(1f, radius - 1.2f)))
            using (var highlight = new Pen(Color.FromArgb(135, Highlight), 1f)) g.DrawPath(highlight, innerPath);
        }
        public static TextFormatFlags TextFlags(ContentAlignment align) {
            var flags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            switch (align) {
                case ContentAlignment.TopLeft: case ContentAlignment.MiddleLeft: case ContentAlignment.BottomLeft: flags |= TextFormatFlags.Left; break;
                case ContentAlignment.TopRight: case ContentAlignment.MiddleRight: case ContentAlignment.BottomRight: flags |= TextFormatFlags.Right; break;
                default: flags |= TextFormatFlags.HorizontalCenter; break;
            }
            switch (align) {
                case ContentAlignment.TopLeft: case ContentAlignment.TopCenter: case ContentAlignment.TopRight: flags |= TextFormatFlags.Top; break;
                case ContentAlignment.BottomLeft: case ContentAlignment.BottomCenter: case ContentAlignment.BottomRight: flags |= TextFormatFlags.Bottom; break;
                default: flags |= TextFormatFlags.VerticalCenter; break;
            }
            return flags;
        }
    }
    public class NeuPanel : Panel {
        private int radius = 20;
        private int inset = 6;
        private bool sunken;
        public int Radius { get { return radius; } set { radius = Math.Max(1, value); Invalidate(); } }
        public int Inset { get { return inset; } set { inset = Math.Max(0, value); Invalidate(); } }
        public bool Sunken { get { return sunken; } set { sunken = value; Invalidate(); } }
        public NeuPanel() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background; DoubleBuffered = true;
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Background); }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Theme.Background);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var visual = new RectangleF(inset, inset, Width - inset * 2, Height - inset * 2);
            if (visual.Width <= 1 || visual.Height <= 1) return;
            if (sunken) Theme.DrawSunken(e.Graphics, visual, Math.Min(radius, Math.Min(visual.Width, visual.Height) / 2f), Theme.Background);
            else Theme.DrawRaised(e.Graphics, visual, Math.Min(radius, Math.Min(visual.Width, visual.Height) / 2f), Theme.Background, false, false, 3f, 2.4f, 62, 104);
        }
    }
    public class NeuButton : Button {
        private bool hover, down;
        private Color fillColor = Theme.Background;
        private int radius = 15;
        public Color FillColor { get { return fillColor; } set { if (fillColor != value) { fillColor = value; Invalidate(); } } }
        public int Radius { get { return radius; } set { radius = Math.Max(1, value); Invalidate(); } }
        public NeuButton() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; UseVisualStyleBackColor = false;
            BackColor = Theme.Background; ForeColor = Theme.Text; DoubleBuffered = true; TabStop = false;
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Background); }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Theme.Background);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float metric = Math.Min(5f, Math.Min(Width, Height) * 0.15f);
            var visual = new RectangleF(metric, metric, Width - metric * 2, Height - metric * 2);
            if (visual.Width <= 1 || visual.Height <= 1) return;
            Theme.DrawRaised(e.Graphics, visual, Math.Min(radius, visual.Height / 2f), fillColor, down, hover, metric * 0.45f, metric * 0.42f, 82, 118);
            var textRect = Rectangle.Round(new RectangleF(visual.X + 10, visual.Y + (down ? 1 : 0), Math.Max(1, visual.Width - 20), visual.Height));
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, Enabled ? ForeColor : Theme.MutedText, Theme.TextFlags(TextAlign));
            if (Focused) {
                var focusRect = new RectangleF(visual.X + 3, visual.Y + 3, Math.Max(1, visual.Width - 6), Math.Max(1, visual.Height - 6));
                using (var path = Theme.RoundRect(focusRect, Math.Max(1, Math.Min(radius, visual.Height / 2f) - 3)))
                using (var pen = new Pen(Color.FromArgb(120, Theme.AccentDark), 1f)) e.Graphics.DrawPath(pen, path);
            }
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { down = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { down = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    }
    public class NeuCheckBox : CheckBox {
        private bool hover, down;
        public NeuCheckBox() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background; ForeColor = Theme.Text; AutoSize = false; DoubleBuffered = true;
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Background); }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Theme.Background);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float boxSize = Math.Min(20f, Height - 6f);
            if (boxSize < 10f) boxSize = 10f;
            var box = new RectangleF(4, (Height - boxSize) / 2f, boxSize, boxSize);
            if (Checked) Theme.DrawRaised(e.Graphics, box, 6f, Theme.Accent, down, hover, 1.5f, 1.2f, 60, 90);
            else Theme.DrawSunken(e.Graphics, box, 6f, Theme.Background);
            if (Checked) {
                using (var pen = new Pen(Theme.Text, Math.Max(1.8f, boxSize * 0.11f))) {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    float x = box.X + box.Width * 0.25f, y = box.Y + box.Height * 0.52f;
                    e.Graphics.DrawLines(pen, new[] {
                        new PointF(x, y),
                        new PointF(box.X + box.Width * 0.44f, box.Y + box.Height * 0.70f),
                        new PointF(box.X + box.Width * 0.77f, box.Y + box.Height * 0.32f)
                    });
                }
            }
            var textRect = Rectangle.Round(new RectangleF(box.Right + 9, 0, Math.Max(1, Width - box.Right - 9), Height));
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs mevent) { down = true; Invalidate(); base.OnMouseDown(mevent); }
        protected override void OnMouseUp(MouseEventArgs mevent) { down = false; Invalidate(); base.OnMouseUp(mevent); }
        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
    }
    public class NeuStatusLabel : Label {
        public NeuStatusLabel() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background; ForeColor = Theme.Text; AutoSize = false; DoubleBuffered = true;
            Font = new Font("Segoe UI", 9F);
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Background); }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Theme.Background);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var visual = new RectangleF(2, 2, Width - 4, Height - 4);
            if (visual.Width <= 1 || visual.Height <= 1) return;
            Theme.DrawSunken(e.Graphics, visual, Math.Min(14f, visual.Height / 2f), Theme.Background);
            var textRect = Rectangle.Round(new RectangleF(visual.X + 10, visual.Y + 4, Math.Max(1, visual.Width - 20), Math.Max(1, visual.Height - 8)));
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, Enabled ? ForeColor : Theme.MutedText, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    }
    public class NeuTrackBar : Control {
        private int minimum = 0, maximum = 100, value = 0, tickFrequency = 10;
        private bool dragging;
        public event EventHandler ValueChanged;
        public int Minimum { get { return minimum; } set { minimum = value; if (maximum <= minimum) maximum = minimum + 1; if (value < minimum) this.value = minimum; Invalidate(); } }
        public int Maximum { get { return maximum; } set { maximum = Math.Max(minimum + 1, value); if (this.value > maximum) this.value = maximum; Invalidate(); } }
        public int Value { get { return value; } set { int v = Math.Max(minimum, Math.Min(maximum, value)); if (v == this.value) return; this.value = v; Invalidate(); EventHandler h = ValueChanged; if (h != null) h(this, EventArgs.Empty); } }
        public int TickFrequency { get { return tickFrequency; } set { tickFrequency = Math.Max(1, value); Invalidate(); } }
        public NeuTrackBar() {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background; DoubleBuffered = true; Cursor = Cursors.Hand;
        }
        private float TrackLeft { get { return 15f; } }
        private float TrackRight { get { return Math.Max(TrackLeft + 1, Width - 15f); } }
        private float ThumbCenter { get { return TrackLeft + (TrackRight - TrackLeft) * ((float)(value - minimum) / (maximum - minimum)); } }
        private void SetFromX(int x) {
            float ratio = (x - TrackLeft) / (TrackRight - TrackLeft);
            ratio = Math.Max(0f, Math.Min(1f, ratio));
            Value = minimum + (int)Math.Round(ratio * (maximum - minimum));
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Background); }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(Theme.Background);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float cy = Height / 2f;
            var groove = new RectangleF(TrackLeft, cy - 5f, TrackRight - TrackLeft, 10f);
            Theme.DrawSunken(e.Graphics, groove, 5f, Theme.Background);
            float tx = ThumbCenter;
            float activeWidth = tx - TrackLeft;
            if (activeWidth > 3f) {
                var active = new RectangleF(TrackLeft + 2f, cy - 3f, Math.Max(2f, activeWidth - 2f), 6f);
                using (var path = Theme.RoundRect(active, 3f))
                using (var brush = new SolidBrush(Theme.Accent)) e.Graphics.FillPath(brush, path);
            }
            var thumb = new RectangleF(tx - 10f, cy - 10f, 20f, 20f);
            Theme.DrawRaised(e.Graphics, thumb, 10f, dragging ? Theme.Accent : Theme.AccentLight, dragging, false, 2.2f, 1.8f, 78, 105);
        }
        protected override void OnMouseDown(MouseEventArgs e) { dragging = true; Capture = true; SetFromX(e.X); Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (dragging) SetFromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { if (dragging) { SetFromX(e.X); dragging = false; Capture = false; Invalidate(); } base.OnMouseUp(e); }
    }
}
