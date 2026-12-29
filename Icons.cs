using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace RepairToolkit
{
    // Small line icons drawn in code on a 16 x 16 grid, so no image files are needed and they follow the theme colors.
    public static class Icons
    {
        static GraphicsPath Rounded(float x, float y, float w, float h, float r)
        {
            float d = r * 2;
            var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        static void Line(Graphics g, Pen p, float x1, float y1, float x2, float y2) { g.DrawLine(p, x1, y1, x2, y2); }
        static void Lines(Graphics g, Pen p, params float[] xy)
        {
            var pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            g.DrawLines(p, pts);
        }
        static void Poly(Graphics g, Pen p, params float[] xy)
        {
            var pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            g.DrawPolygon(p, pts);
        }

        // Embedded vector icons rendered to a small transparent bitmap for native WinForms buttons.
        public static Bitmap ButtonBitmap(string key, Color color)
        {
            var bitmap = new Bitmap(18, 18, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Transparent);
                Draw(g, key, 1, 1, color);
            }
            return bitmap;
        }
        public static void Draw(Graphics g, string key, int x, int y, Color color)
        {
            var oldMode = g.SmoothingMode;
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, y);
            using (var pen = new Pen(color, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var fill = new SolidBrush(color))
            {
                switch (key)
                {
                    case "dashboard":
                        g.DrawRectangle(pen, 1.5f, 1.5f, 5f, 7f); g.DrawRectangle(pen, 9.5f, 1.5f, 5f, 4f);
                        g.DrawRectangle(pen, 9.5f, 8.5f, 5f, 6f); g.DrawRectangle(pen, 1.5f, 11.5f, 5f, 3f);
                        break;
                    case "start":
                        Lines(g, pen, 1.5f, 8f, 8f, 2.5f, 14.5f, 8f);
                        Lines(g, pen, 3.5f, 7f, 3.5f, 13.5f, 12.5f, 13.5f, 12.5f, 7f);
                        Lines(g, pen, 6.5f, 13.5f, 6.5f, 10f, 9.5f, 10f, 9.5f, 13.5f);
                        break;
                    case "sysinfo":
                        using (var path = Rounded(1.5f, 2.5f, 13f, 8.5f, 1.5f)) g.DrawPath(pen, path);
                        Line(g, pen, 8f, 11f, 8f, 13.5f); Line(g, pen, 5f, 13.5f, 11f, 13.5f);
                        break;
                    case "cpu":
                        g.DrawRectangle(pen, 4.5f, 4.5f, 7f, 7f); g.DrawRectangle(pen, 6.5f, 6.5f, 3f, 3f);
                        foreach (float p in new float[] { 6.5f, 9.5f })
                        {
                            Line(g, pen, p, 1.5f, p, 4.5f); Line(g, pen, p, 11.5f, p, 14.5f);
                            Line(g, pen, 1.5f, p, 4.5f, p); Line(g, pen, 11.5f, p, 14.5f, p);
                        }
                        break;
                    case "bios":
                        g.DrawRectangle(pen, 1.5f, 1.5f, 13f, 13f); g.DrawRectangle(pen, 3.5f, 3.5f, 4f, 4f);
                        g.FillRectangle(fill, 9.5f, 3.5f, 3f, 1.6f);
                        Line(g, pen, 3.5f, 10f, 12.5f, 10f); Line(g, pen, 3.5f, 12.3f, 8.5f, 12.3f);
                        break;
                    case "disk":
                        using (var path = Rounded(1.5f, 4.5f, 13f, 7f, 1.5f)) g.DrawPath(pen, path);
                        Line(g, pen, 3.5f, 8f, 7f, 8f); g.FillEllipse(fill, 11.1f, 7.1f, 1.8f, 1.8f);
                        break;
                    case "memory":
                        g.DrawRectangle(pen, 1.5f, 4.5f, 13f, 6f);
                        foreach (float p in new float[] { 5f, 8f, 11f }) Line(g, pen, p, 6.5f, p, 8.5f);
                        foreach (float p in new float[] { 4f, 6.5f, 9.5f, 12f }) Line(g, pen, p, 10.5f, p, 12.8f);
                        break;
                    case "gpu":
                        using (var path = Rounded(1.5f, 3.5f, 13f, 8f, 1.2f)) g.DrawPath(pen, path);
                        g.DrawEllipse(pen, 5.6f, 5.1f, 4.8f, 4.8f); Line(g, pen, 3f, 13.8f, 13f, 13.8f);
                        break;
                    case "battery":
                        using (var path = Rounded(1.5f, 4.5f, 11f, 7f, 1.2f)) g.DrawPath(pen, path);
                        g.FillRectangle(fill, 12.6f, 6.7f, 2f, 2.6f); g.FillRectangle(fill, 3.5f, 6.5f, 5f, 3f);
                        break;
                    case "events":
                        g.DrawRectangle(pen, 2.5f, 1.5f, 11f, 13f);
                        Line(g, pen, 5f, 5f, 11f, 5f); Line(g, pen, 5f, 8f, 11f, 8f); Line(g, pen, 5f, 11f, 9f, 11f);
                        break;
                    case "quickfix":
                        Lines(g, pen, 9.5f, 1.5f, 4f, 9f, 8f, 9f, 6.5f, 14.5f, 12f, 7f, 8f, 7f, 9.5f, 1.5f);
                        break;
                    case "network":
                        g.DrawEllipse(pen, 6.2f, 1.4f, 3.6f, 3.6f); g.DrawEllipse(pen, 1.4f, 10.2f, 3.6f, 3.6f); g.DrawEllipse(pen, 11f, 10.2f, 3.6f, 3.6f);
                        Line(g, pen, 8f, 5f, 8f, 8.3f); Line(g, pen, 8f, 8.3f, 3.2f, 10.3f); Line(g, pen, 8f, 8.3f, 12.8f, 10.3f);
                        break;
                    case "domain":
                        g.DrawEllipse(pen, 1.8f, 1.8f, 12.4f, 12.4f); g.DrawEllipse(pen, 5f, 1.8f, 6f, 12.4f); Line(g, pen, 1.8f, 8f, 14.2f, 8f);
                        break;
                    case "updates":
                    case "windows":
                        g.DrawRectangle(pen, 2f, 2f, 5f, 5f); g.DrawRectangle(pen, 9f, 2f, 5f, 5f);
                        g.DrawRectangle(pen, 2f, 9f, 5f, 5f); g.DrawRectangle(pen, 9f, 9f, 5f, 5f);
                        break;
                    case "boot":
                        g.DrawArc(pen, 3f, 4f, 10f, 10f, -60f, 300f); Line(g, pen, 8f, 1.8f, 8f, 8f);
                        break;
                    case "drivers":
                        g.DrawRectangle(pen, 4.5f, 6f, 7f, 5.5f); Line(g, pen, 6.5f, 2f, 6.5f, 6f); Line(g, pen, 9.5f, 2f, 9.5f, 6f); Line(g, pen, 8f, 11.5f, 8f, 14.5f);
                        break;
                    case "printers":
                        using (var path = Rounded(2f, 6f, 12f, 5.5f, 1.2f)) g.DrawPath(pen, path);
                        g.DrawRectangle(pen, 4.5f, 2f, 7f, 4f); g.DrawRectangle(pen, 4.5f, 9.5f, 7f, 4.5f);
                        break;
                    case "security":
                        Poly(g, pen, 8f, 1.5f, 13.5f, 3.5f, 13.5f, 8f, 8f, 14.5f, 2.5f, 8f, 2.5f, 3.5f);
                        Lines(g, pen, 5.5f, 8f, 7.3f, 9.8f, 10.5f, 6f);
                        break;
                    case "cleanup":
                        Line(g, pen, 2.5f, 4f, 13.5f, 4f); Lines(g, pen, 6f, 4f, 6f, 2.2f, 10f, 2.2f, 10f, 4f);
                        Poly(g, pen, 4f, 4f, 4.8f, 14f, 11.2f, 14f, 12f, 4f);
                        Line(g, pen, 6.8f, 6.5f, 6.8f, 11.5f); Line(g, pen, 9.2f, 6.5f, 9.2f, 11.5f);
                        break;
                    case "workstation11":
                    case "workstation10":
                    case "workstation":
                        g.DrawEllipse(pen, 3.4f, 3.4f, 9.2f, 9.2f); g.DrawEllipse(pen, 6f, 6f, 4f, 4f);
                        for (int i = 0; i < 8; i++)
                        {
                            double a = i * Math.PI / 4;
                            Line(g, pen, 8f + (float)Math.Cos(a) * 4.6f, 8f + (float)Math.Sin(a) * 4.6f, 8f + (float)Math.Cos(a) * 6.6f, 8f + (float)Math.Sin(a) * 6.6f);
                        }
                        break;
                    case "speed":
                        g.DrawArc(pen, 1.5f, 3f, 13f, 13f, 180f, 180f);
                        Line(g, pen, 8f, 9.5f, 11.6f, 5.7f);
                        g.FillEllipse(fill, 6.8f, 8.3f, 2.4f, 2.4f);
                        Line(g, pen, 2f, 11.5f, 14f, 11.5f);
                        break;
                    case "update":
                        g.DrawArc(pen, 2f, 2f, 12f, 12f, 20f, 145f);
                        g.DrawArc(pen, 2f, 2f, 12f, 12f, 200f, 145f);
                        Lines(g, pen, 1.5f, 6f, 1.9f, 9.4f, 5.1f, 8.9f);
                        Lines(g, pen, 14.5f, 10f, 14.1f, 6.6f, 10.9f, 7.1f);
                        break;
                    case "crash":
                        Poly(g, pen, 8f, 1.6f, 14.5f, 13.8f, 1.5f, 13.8f);
                        Line(g, pen, 8f, 5.5f, 8f, 9.5f);
                        g.FillEllipse(fill, 7.1f, 11f, 1.8f, 1.8f);
                        break;
                    case "search":
                        g.DrawEllipse(pen, 2.2f, 2.2f, 8f, 8f); Line(g, pen, 9.5f, 9.5f, 14f, 14f);
                        break;
                    default:   // a page: guides and reference pages
                        Poly(g, pen, 3.5f, 1.5f, 9.5f, 1.5f, 12.5f, 4.5f, 12.5f, 14.5f, 3.5f, 14.5f);
                        Lines(g, pen, 9.5f, 1.5f, 9.5f, 4.5f, 12.5f, 4.5f);
                        Line(g, pen, 5.5f, 8f, 10.5f, 8f); Line(g, pen, 5.5f, 10.7f, 10.5f, 10.7f);
                        break;
                }
            }
            g.Restore(state);
            g.SmoothingMode = oldMode;
        }
    }
}
