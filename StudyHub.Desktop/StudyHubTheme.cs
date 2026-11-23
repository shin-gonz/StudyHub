using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StudyHub.Desktop;

public static class StudyHubTheme
{
    // Exact palette from colors.jpg
    public static readonly Color PhthaloGreen = Color.FromArgb(25, 53, 12);      // #19350C
    public static readonly Color MustardGreen = Color.FromArgb(104, 125, 49);    // #687D31
    public static readonly Color LightGray = Color.FromArgb(213, 211, 204);     // #D5D3CC
    public static readonly Color DeepSpaceSparkle = Color.FromArgb(64, 103, 104); // #406768
    public static readonly Color MoonstoneBlue = Color.FromArgb(111, 169, 187);  // #6FA9BB

    // Additional Figma dashboard tones
    public static readonly Color SidebarBottomTeal = Color.FromArgb(30, 77, 59); // #1E4D3B
    public static readonly Color HeroTealEnd = Color.FromArgb(85, 146, 148);     // #559294
    public static readonly Color HeroBadgeSage = Color.FromArgb(131, 155, 115);  // #839B73
    public static readonly Color BrightLimeBtn = Color.FromArgb(102, 200, 70);   // #66C846
    public static readonly Color LinkPillBg = Color.FromArgb(200, 212, 230);     // #C8D4E6
    public static readonly Color TopBarBg = Color.FromArgb(221, 221, 216);       // #DDDDD8
    public static readonly Color SearchPillBg = Color.FromArgb(191, 194, 192);   // #BFC2C0

    // Clean surfaces & text
    public static readonly Color CanvasBg = Color.FromArgb(213, 213, 208);       // #D5D5D0
    public static readonly Color CardWhite = Color.FromArgb(242, 242, 240);      // #F2F2F0
    public static readonly Color SoftFieldBg = Color.FromArgb(228, 228, 224);    // #E4E4E0
    public static readonly Color TextDark = Color.FromArgb(22, 28, 22);
    public static readonly Color TextMuted = Color.FromArgb(92, 102, 94);
    public static readonly Color BorderSubtle = Color.FromArgb(200, 200, 194);
    public static readonly Color DangerBrick = Color.FromArgb(153, 48, 42);

    // =========================================================
    // ORIGINAL BUTTON & CARD HELPERS (Preserved for compatibility)
    // =========================================================
    public static void StyleDarkButton(Button btn, Color? bg = null)
    {
        btn.BackColor = bg ?? PhthaloGreen;
        btn.ForeColor = Color.White;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleAccentButton(Button btn)
    {
        btn.BackColor = MustardGreen;
        btn.ForeColor = Color.White;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleOutlineButton(Button btn)
    {
        btn.BackColor = CardWhite;
        btn.ForeColor = TextDark;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderColor = BorderSubtle;
        btn.FlatAppearance.BorderSize = 1;
        btn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
    }

    public static void StyleCard(Panel panel)
    {
        panel.BackColor = CardWhite;
        panel.BorderStyle = BorderStyle.FixedSingle;
    }

    // =========================================================
    // FIGMA ROUNDED UI & VECTOR ICON HELPERS
    // =========================================================
    public static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }
        int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        var arc = new Rectangle(rect.Location, new Size(d, d));

        path.AddArc(arc, 180, 90);
        arc.X = rect.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = rect.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = rect.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void ApplyRoundedRegion(Control control, int radius)
    {
        void UpdateRegion()
        {
            if (control.Width <= 0 || control.Height <= 0) return;
            using var path = CreateRoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius);
            control.Region = new Region(path);
        }
        UpdateRegion();
        control.Resize += (_, _) => UpdateRegion();
    }

    public static void DrawRoundedCard(Graphics g, Rectangle rect, int radius, Color fillColor, Color? borderColor = null)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var drawRect = new Rectangle(rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
        using var path = CreateRoundedPath(drawRect, radius);
        using var brush = new SolidBrush(fillColor);
        g.FillPath(brush, path);

        if (borderColor.HasValue)
        {
            using var pen = new Pen(borderColor.Value, 1f);
            g.DrawPath(pen, path);
        }
    }

    public static Button CreateRoundedButton(string text, Color bg, Color fg, int radius, Font font)
    {
        var btn = new Button
        {
            Text = text,
            BackColor = Color.Transparent,
            ForeColor = fg,
            FlatStyle = FlatStyle.Flat,
            Font = font,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
        btn.FlatAppearance.MouseDownBackColor = Color.Transparent;

        btn.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, btn.Width - 1, btn.Height - 1);
            using var path = CreateRoundedPath(rect, radius);
            using var brush = new SolidBrush(bg);
            e.Graphics.FillPath(brush, path);

            TextRenderer.DrawText(
                e.Graphics,
                btn.Text,
                btn.Font,
                rect,
                btn.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        };
        return btn;
    }

    public static void DrawNavIcon(Graphics g, string navName, Rectangle r, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, 1.6f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        int cx = r.X + r.Width / 2;
        int cy = r.Y + r.Height / 2;

        switch (navName)
        {
            case "Browse & Search":
                g.DrawPolygon(pen, new[]
                {
                    new Point(cx, r.Top + 2),
                    new Point(r.Right - 2, cy - 1),
                    new Point(r.Right - 4, cy - 1),
                    new Point(r.Right - 4, r.Bottom - 2),
                    new Point(cx + 3, r.Bottom - 2),
                    new Point(cx + 3, cy + 3),
                    new Point(cx - 3, cy + 3),
                    new Point(cx - 3, r.Bottom - 2),
                    new Point(r.Left + 4, r.Bottom - 2),
                    new Point(r.Left + 4, cy - 1),
                    new Point(r.Left + 2, cy - 1)
                });
                break;

            case "Bookmarked Resources":
                g.DrawPolygon(pen, new[]
                {
                    new Point(r.Left + 4, r.Top + 2),
                    new Point(r.Right - 4, r.Top + 2),
                    new Point(r.Right - 4, r.Bottom - 2),
                    new Point(cx, r.Bottom - 6),
                    new Point(r.Left + 4, r.Bottom - 2)
                });
                break;

            case "Recently Viewed":
                g.DrawEllipse(pen, r.Left + 2, r.Top + 2, r.Width - 4, r.Height - 4);
                g.DrawLine(pen, cx, cy, cx, r.Top + 6);
                g.DrawLine(pen, cx, cy, cx + 4, cy + 2);
                break;

            case "Uploaded Resources":
                g.DrawLine(pen, cx, r.Top + 2, cx, cy + 3);
                g.DrawLine(pen, cx - 4, r.Top + 6, cx, r.Top + 2);
                g.DrawLine(pen, cx + 4, r.Top + 6, cx, r.Top + 2);
                g.DrawLines(pen, new[]
                {
                    new Point(r.Left + 3, cy + 2),
                    new Point(r.Left + 3, r.Bottom - 2),
                    new Point(r.Right - 3, r.Bottom - 2),
                    new Point(r.Right - 3, cy + 2)
                });
                break;

            case "My Profile":
                g.DrawEllipse(pen, cx - 4, r.Top + 2, 8, 8);
                g.DrawArc(pen, r.Left + 3, cy + 2, r.Width - 6, 10, 180, 180);
                break;
        }
    }
}