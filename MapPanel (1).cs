using System.Drawing;
using System.Drawing.Drawing2D;

namespace MetroSistemi;

public class MapPanel : Panel
{
    public MetroNetwork Net;
    public List<Station> Route;
    public Station From, To;
    public Image Bg;
    public event Action<Station, MouseButtons> StationClicked;

    const float W = 1150, H = 480;

    public MapPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(24, 28, 40);
    }

    float K => Math.Max(0.3f, Math.Min(Width / (W + 40), Height / (H + 120)));

    PointF P(Station s)
    {
        float k = K;
        float ox = (Width - W * k) / 2, oy = (Height - H * k) / 2 + 20;
        return new PointF(ox + s.X * k, oy + s.Y * k);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Net == null) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        float k = K;

        if (Bg != null)
        {
            g.DrawImage(Bg, ClientRectangle);
            using var ov = new SolidBrush(Color.FromArgb(170, 20, 24, 36));
            g.FillRectangle(ov, ClientRectangle);
        }

        DrawHeader(g);

        // Marşrut işığı
        if (Route != null && Route.Count > 1)
        {
            using var glow = new Pen(Color.Gold, 16 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            for (int i = 0; i < Route.Count - 1; i++) g.DrawLine(glow, P(Route[i]), P(Route[i + 1]));
        }

        // Xətlər
        foreach (var edge in Net.Edges)
        {
            if (edge.Transfer)
            {
                using var dp = new Pen(Color.LightGray, 3 * k) { DashStyle = DashStyle.Dash };
                g.DrawLine(dp, P(edge.A), P(edge.B));
            }
            else
            {
                using var pen = new Pen(Net.Colors[edge.Line], 8 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(pen, P(edge.A), P(edge.B));
            }
        }

        // Stansiyalar
        using var font = new Font("Segoe UI", Math.Max(6.5f, 8f * k));
        using var fontB = new Font("Segoe UI", Math.Max(6.5f, 8f * k), FontStyle.Bold);
        int i2 = 0;
        foreach (var s in Net.Stations.Values)
        {
            var p = P(s);
            bool tr = Net.IsTransfer(s);
            float r = (tr ? 10 : 7) * k;
            bool inRoute = Route != null && Route.Contains(s);

            using (var fill = new SolidBrush(Color.White))
            using (var border = new Pen(tr ? Color.Black : Color.FromArgb(40, 40, 50), 3 * k))
            {
                g.FillEllipse(fill, p.X - r, p.Y - r, 2 * r, 2 * r);
                g.DrawEllipse(border, p.X - r, p.Y - r, 2 * r, 2 * r);
            }

            if (s == From) DrawRing(g, p, r + 6 * k, Color.LimeGreen);
            if (s == To) DrawRing(g, p, r + 6 * k, Color.OrangeRed);

            bool above = i2 % 2 == 0;
            var sz = g.MeasureString(s.Name, inRoute ? fontB : font);
            float ty = above ? p.Y - r - sz.Height - 2 * k : p.Y + r + 2 * k;
            using var tb = new SolidBrush(inRoute ? Color.Gold : Color.White);
            g.DrawString(s.Name, inRoute ? fontB : font, tb, p.X - sz.Width / 2, ty);
            i2++;
        }

        DrawLegend(g);
        DrawTrain(g, 20, Height - 70);
    }

    void DrawRing(Graphics g, PointF p, float r, Color c)
    {
        using var pen = new Pen(c, 4);
        g.DrawEllipse(pen, p.X - r, p.Y - r, 2 * r, 2 * r);
    }

    void DrawHeader(Graphics g)
    {
        // "M" loqosu
        var rect = new Rectangle(15, 10, 44, 44);
        using (var b = new SolidBrush(Color.FromArgb(0, 90, 170))) g.FillEllipse(b, rect);
        using (var f = new Font("Segoe UI", 20, FontStyle.Bold))
        using (var wb = new SolidBrush(Color.White))
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("M", f, wb, rect, sf);
        }
        using var tf = new Font("Segoe UI", 16, FontStyle.Bold);
        g.DrawString("BAKI METROPOLİTENİ", tf, Brushes.White, 68, 18);
    }

    void DrawLegend(Graphics g)
    {
        int x = Width - 210, y = 12;
        using var f = new Font("Segoe UI", 9);
        foreach (var kv in Net.Colors)
        {
            using var b = new SolidBrush(kv.Value);
            g.FillRectangle(b, x, y + 4, 28, 8);
            g.DrawString(kv.Key, f, Brushes.White, x + 36, y);
            y += 20;
        }
        g.DrawString("Sol klik: haradan   |   Sağ klik: hara", f, Brushes.Silver, x - 40, y + 4);
    }

    // Sadə qatar şəkli (GDI+ ilə çəkilir)
    void DrawTrain(Graphics g, int x, int y)
    {
        for (int i = 0; i < 3; i++)
        {
            int cx = x + i * 92;
            using var body = new SolidBrush(Color.FromArgb(0, 110, 200));
            using var path = RoundRect(new Rectangle(cx, y, 86, 36), 10);
            g.FillPath(body, path);
            using (var stripe = new SolidBrush(Color.White)) g.FillRectangle(stripe, cx, y + 24, 86, 4);
            using (var win = new SolidBrush(Color.FromArgb(200, 235, 255)))
                for (int w = 0; w < 4; w++) g.FillRectangle(win, cx + 8 + w * 19, y + 6, 14, 12);
            g.FillEllipse(Brushes.Black, cx + 12, y + 32, 10, 10);
            g.FillEllipse(Brushes.Black, cx + 64, y + 32, 10, 10);
        }
    }

    static GraphicsPath RoundRect(Rectangle r, int d)
    {
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (Net == null) return;
        Station best = null; double bd = 18;
        foreach (var s in Net.Stations.Values)
        {
            var p = P(s);
            double d = Math.Sqrt((p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y));
            if (d < bd) { bd = d; best = s; }
        }
        if (best != null) StationClicked?.Invoke(best, e.Button);
    }
}
