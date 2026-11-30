using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace MacroKit.Ui
{
    sealed class RouteMap : Panel
    {
        public List<RoutePosition> Pins = new List<RoutePosition>();
        public List<RoutePosition> Stops = new List<RoutePosition>();
        public RoutePosition SelectedPin;
        public int ActiveStop = -1;
        public bool Moving;
        public double Progress;
        public event Action<RoutePosition> PinClicked;
        readonly List<KeyValuePair<PointF, RoutePosition>> _hit = new List<KeyValuePair<PointF, RoutePosition>>();

        public RouteMap()
        {
            DoubleBuffered = true;
            BackColor = Theme.Base;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            _hit.Clear();
            var coordinates = Pins.Concat(Stops.Where(p => p != null)).ToList();
            if (coordinates.Count == 0)
            {
                TextRenderer.DrawText(e.Graphics, "Вставь метки [pos:…], чтобы показать точки на карте",
                    Theme.Body, ClientRectangle, Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            double minX = coordinates.Min(p => p.X), maxX = coordinates.Max(p => p.X);
            double minY = coordinates.Min(p => p.Y), maxY = coordinates.Max(p => p.Y);
            // В ориентации карты Aion ось мира Y идёт вправо, а X — вниз.
            double scale = Math.Min(Math.Max(1, Width - 64) / Math.Max(1, maxY - minY),
                Math.Max(1, Height - 64) / Math.Max(1, maxX - minX));
            Func<RoutePosition, PointF> project = p => new PointF(
                (float)(Width / 2d + (p.Y - (minY + maxY) / 2) * scale),
                (float)(Height / 2d + (p.X - (minX + maxX) / 2) * scale));

            TextRenderer.DrawText(g, "Локация " + coordinates[0].Map + " · Y → · X ↓", Theme.Small, new Point(12, 10), Theme.TextMuted);
            using (var edge = new Pen(Theme.TextFaint, 2) { DashStyle = DashStyle.Dash })
            using (var active = new Pen(Theme.Green, 3))
            using (var pin = new SolidBrush(Theme.TextMuted))
            using (var selected = new SolidBrush(Theme.Accent))
            {
                for (int i = 0; Stops.Count > 1 && i < Stops.Count; i++)
                {
                    var a = Stops[i];
                    var b = Stops[(i + 1) % Stops.Count];
                    if (a == null || b == null) continue;
                    var from = project(a);
                    var to = project(b);
                    if (Moving && ActiveStop == i)
                    {
                        g.DrawLine(active, from, to);
                        float x = (float)(from.X + (to.X - from.X) * Progress);
                        float y = (float)(from.Y + (to.Y - from.Y) * Progress);
                        g.FillEllipse(selected, x - 4, y - 4, 8, 8);
                    }
                    else g.DrawLine(edge, from, to);
                }
                foreach (var p in Pins)
                {
                    var point = project(p);
                    _hit.Add(new KeyValuePair<PointF, RoutePosition>(point, p));
                    bool chosen = SelectedPin != null && p.Code == SelectedPin.Code;
                    float r = chosen ? 6f : 4f;
                    g.FillEllipse(chosen ? selected : pin, point.X - r, point.Y - r, 2 * r, 2 * r);
                }
                for (int i = 0; i < Stops.Count; i++)
                {
                    if (Stops[i] == null) continue;
                    var p = project(Stops[i]);
                    if (ActiveStop == i) g.DrawEllipse(active, p.X - 10, p.Y - 10, 20, 20);
                    TextRenderer.DrawText(g, (i + 1).ToString(), Theme.Small,
                        new Point((int)p.X + 9, (int)p.Y - 16), ActiveStop == i ? Theme.Green : Theme.TextStrong);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var hit = _hit.OrderBy(p => Math.Abs(p.Key.X - e.X) + Math.Abs(p.Key.Y - e.Y)).FirstOrDefault();
            if (hit.Value != null && Math.Abs(hit.Key.X - e.X) + Math.Abs(hit.Key.Y - e.Y) < 17 && PinClicked != null)
                PinClicked(hit.Value);
        }
    }
}
