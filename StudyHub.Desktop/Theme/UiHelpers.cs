using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StudyHub.Desktop.Theme;

public static class UiHelpers
{
    public static Panel BuildHeroBanner(
        string badgeText,
        string welcomeText,
        string subtitleText,
        int contentWidth,
        bool showUploadButton = false,
        Action? onUploadClick = null)
    {
        var hero = new TransparentPanel
        {
            Size = new Size(contentWidth, 150),
            Margin = new Padding(0, 0, 0, 20)
        };
        hero.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, hero.Width - 1, hero.Height - 1);
            using var path = StudyHubTheme.CreateRoundedPath(rect, 18);
            using var brush = new LinearGradientBrush(rect, StudyHubTheme.PhthaloGreen, StudyHubTheme.HeroTealEnd, 25f);
            e.Graphics.FillPath(brush, path);
        };

        var tag = new Label
        {
            Text = badgeText,
            Font = new Font("Georgia", 8.5f),
            ForeColor = Color.White,
            BackColor = StudyHubTheme.HeroBadgeSage,
            AutoSize = true,
            Padding = new Padding(12, 3, 12, 4),
            Location = new Point(28, 22)
        };
        StudyHubTheme.ApplyRoundedRegion(tag, 10);

        var welcome = new Label
        {
            Text = welcomeText,
            Font = new Font("Georgia", 20f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(28, 56)
        };

        var desc = new Label
        {
            Text = subtitleText,
            Font = new Font("Georgia", 10.5f),
            ForeColor = Color.FromArgb(230, 235, 230),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(28, 98)
        };

        hero.Controls.AddRange(new Control[] { tag, welcome, desc });

        if (showUploadButton && onUploadClick != null)
        {
            var uploadBtn = StudyHubTheme.CreateRoundedButton("+ Upload Resource", StudyHubTheme.BrightLimeBtn, Color.White, 14, new Font("Georgia", 11f));
            uploadBtn.Size = new Size(184, 44);
            uploadBtn.Location = new Point(contentWidth - 212, 54);
            uploadBtn.Click += (_, _) => onUploadClick();
            hero.Controls.Add(uploadBtn);
        }

        return hero;
    }

    public static FlowLayoutPanel BuildThreeStatCards(
        (string Title, string Value, string Caption, Color CapColor, string Icon) c1,
        (string Title, string Value, string Caption, Color CapColor, string Icon) c2,
        (string Title, string Value, string Caption, Color CapColor, string Icon) c3,
        int contentWidth)
    {
        int gap = 18;
        int cardW = (contentWidth - (gap * 2)) / 3;
        int lastW = contentWidth - (cardW * 2) - (gap * 2);

        var row = new FlowLayoutPanel
        {
            Size = new Size(contentWidth, 106),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 16),
            Padding = new Padding(0)
        };

        row.Controls.Add(MakeStatCard(c1.Title, c1.Value, c1.Caption, c1.CapColor, c1.Icon, cardW, new Padding(0, 0, gap, 0)));
        row.Controls.Add(MakeStatCard(c2.Title, c2.Value, c2.Caption, c2.CapColor, c2.Icon, cardW, new Padding(0, 0, gap, 0)));
        row.Controls.Add(MakeStatCard(c3.Title, c3.Value, c3.Caption, c3.CapColor, c3.Icon, lastW, new Padding(0)));
        return row;
    }

    private static Panel MakeStatCard(string title, string value, string caption, Color captionColor, string iconType, int width, Padding margin)
    {
        var card = new TransparentPanel
        {
            Size = new Size(width, 100),
            Margin = margin
        };
        card.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 16, StudyHubTheme.CardWhite, StudyHubTheme.BorderSubtle);
            var badgeRect = new Rectangle(width - 54, 34, 36, 36);
            Color badgeFill = iconType == "bookmark" ? Color.FromArgb(212, 224, 232) : Color.FromArgb(222, 230, 212);
            StudyHubTheme.DrawRoundedCard(e.Graphics, badgeRect, 8, badgeFill);

            using var pen = new Pen(iconType == "bookmark" ? StudyHubTheme.DeepSpaceSparkle : StudyHubTheme.MustardGreen, 1.5f);
            int cx = badgeRect.X + 18;
            int cy = badgeRect.Y + 18;

            if (iconType == "doc")
            {
                e.Graphics.DrawRectangle(pen, cx - 6, cy - 8, 12, 16);
                e.Graphics.DrawLine(pen, cx - 3, cy - 3, cx + 3, cy - 3);
                e.Graphics.DrawLine(pen, cx - 3, cy + 1, cx + 3, cy + 1);
            }
            else if (iconType == "bookmark")
            {
                e.Graphics.DrawPolygon(pen, new[]
                {
                    new Point(cx - 5, cy - 7),
                    new Point(cx + 5, cy - 7),
                    new Point(cx + 5, cy + 7),
                    new Point(cx, cy + 3),
                    new Point(cx - 5, cy + 7)
                });
            }
            else
            {
                e.Graphics.DrawLine(pen, cx, cy - 6, cx, cy + 3);
                e.Graphics.DrawLine(pen, cx - 3, cy - 3, cx, cy - 6);
                e.Graphics.DrawLine(pen, cx + 3, cy - 3, cx, cy - 6);
                e.Graphics.DrawLines(pen, new[]
                {
                    new Point(cx - 6, cy + 2),
                    new Point(cx - 6, cy + 6),
                    new Point(cx + 6, cy + 6),
                    new Point(cx + 6, cy + 2)
                });
            }
        };

        card.Controls.Add(new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextMuted,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(18, 14)
        });
        card.Controls.Add(new Label
        {
            Text = value,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(18, 34)
        });
        card.Controls.Add(new Label
        {
            Text = caption,
            Font = new Font("Segoe UI", 8.2f),
            ForeColor = captionColor,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(18, 70)
        });

        return card;
    }

    public static Panel BuildSectionHeaderBar(string title, string subtitle, int count, int width, string? badgeOverride = null)
    {
        var bar = new TransparentPanel
        {
            Size = new Size(width, 66),
            Margin = new Padding(0, 0, 0, 18)
        };
        bar.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, bar.Width, bar.Height), 16, StudyHubTheme.CardWhite);

        bar.Controls.Add(new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(20, 12)
        });
        bar.Controls.Add(new Label
        {
            Text = subtitle,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = StudyHubTheme.TextMuted,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(20, 38)
        });

        string badgeText = badgeOverride ?? $"{count} {(count == 1 ? "resource" : "resources")}";
        var countBadge = new Label
        {
            Text = badgeText,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = badgeOverride != null ? Color.FromArgb(222, 230, 212) : StudyHubTheme.SoftFieldBg,
            AutoSize = true,
            Padding = new Padding(12, 5, 12, 5)
        };
        countBadge.Location = new Point(Math.Max(20, width - countBadge.PreferredWidth - 20), 20);
        StudyHubTheme.ApplyRoundedRegion(countBadge, 10);
        bar.Controls.Add(countBadge);

        return bar;
    }

    public static TextBox CreateLabeledInput(Control parent, string caption, string value, int x, int y, int width, int height, string placeholder = "", bool multiline = false)
    {
        parent.Controls.Add(new Label
        {
            Text = caption,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(x, y)
        });

        var pill = new TransparentPanel
        {
            Location = new Point(x, y + 20),
            Size = new Size(width, height)
        };
        pill.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, width, height), 8, StudyHubTheme.SoftFieldBg);

        var tb = new TextBox
        {
            Location = new Point(12, multiline ? 8 : 10),
            Size = new Size(width - 24, height - 16),
            BackColor = StudyHubTheme.SoftFieldBg,
            ForeColor = StudyHubTheme.TextDark,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            Multiline = multiline,
            PlaceholderText = placeholder,
            Text = value
        };
        pill.Controls.Add(tb);
        parent.Controls.Add(pill);
        return tb;
    }

    public static string? PromptSingleInput(string title, string label, string defaultValue)
    {
        using var dlg = new Form
        {
            Text = title,
            Size = new Size(440, 195),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = StudyHubTheme.CardWhite
        };

        var lbl = new Label { Text = label, AutoSize = true, Location = new Point(18, 16), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = StudyHubTheme.TextDark };
        var tb = new TextBox { Text = defaultValue, Location = new Point(18, 44), Size = new Size(388, 28), Font = new Font("Segoe UI", 10f) };
        var ok = StudyHubTheme.CreateRoundedButton("Submit", StudyHubTheme.PhthaloGreen, Color.White, 8, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        ok.Size = new Size(92, 34);
        ok.Location = new Point(314, 96);
        ok.DialogResult = DialogResult.OK;

        dlg.Controls.AddRange(new Control[] { lbl, tb, ok });
        dlg.AcceptButton = ok;

        return dlg.ShowDialog() == DialogResult.OK ? tb.Text : null;
    }
}