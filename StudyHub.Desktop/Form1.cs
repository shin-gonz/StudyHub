using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop;

public partial class Form1 : Form
{
    private readonly AuthenticationService authService = new();
    private readonly ResourceService resourceService = new();
    private readonly CommentService commentService = new();
    private User? currentUser;
    private string activeNav = "Browse & Search";
    private string searchFilter = "";
    private Panel? bodyScrollPanel;

    public Form1()
    {
        Text = "StudyHub - Student Portal";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1080, 720);
        Size = new Size(1280, 820);
        Font = new Font("Segoe UI", 10);
        BackColor = StudyHubTheme.CanvasBg;
        DoubleBuffered = true;
        ShowAuthScreen(registerMode: false);
    }

    // =========================================================
    // 1. LOGIN & REGISTRATION
    // =========================================================
    private void ShowAuthScreen(bool registerMode)
    {
        currentUser = null;
        Controls.Clear();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        Controls.Add(root);

        var leftPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(36)
        };
        leftPanel.Paint += (_, e) =>
        {
            using var brush = new LinearGradientBrush(
                leftPanel.ClientRectangle,
                StudyHubTheme.PhthaloGreen,
                StudyHubTheme.SidebarBottomTeal,
                LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(brush, leftPanel.ClientRectangle);
        };
        root.Controls.Add(leftPanel, 0, 0);

        var brandName = new Label
        {
            Text = "StudyHub",
            Font = new Font("Georgia", 22, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(36, 36)
        };
        var portalLabel = new Label
        {
            Text = "Student Portal",
            Font = new Font("Georgia", 11),
            ForeColor = StudyHubTheme.MoonstoneBlue,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(38, 74)
        };
        var heroTitle = new Label
        {
            Text = "A Learning\nCommunity Platform",
            Font = new Font("Georgia", 24, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(36, 134)
        };
        var heroDesc = new Label
        {
            Text = "Discover, share, organize, and discuss free\neducational resources in one centralized student\nlibrary.",
            Font = new Font("Segoe UI", 10.5f),
            ForeColor = StudyHubTheme.LightGray,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(36, 224)
        };
        leftPanel.Controls.AddRange(new Control[] { brandName, portalLabel, heroTitle, heroDesc });

        var rightPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            AutoScroll = true
        };
        root.Controls.Add(rightPanel, 1, 0);

        var formWrap = new Panel
        {
            Size = new Size(460, registerMode ? 650 : 470),
            Location = new Point(64, 48),
            BackColor = Color.White
        };
        rightPanel.Controls.Add(formWrap);

        var switcherBg = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(440, 44),
            BackColor = StudyHubTheme.SoftFieldBg
        };
        var loginTab = new Button
        {
            Text = "Log In",
            Location = new Point(4, 4),
            Size = new Size(214, 36)
        };
        var regTab = new Button
        {
            Text = "Student Registration",
            Location = new Point(220, 4),
            Size = new Size(214, 36)
        };

        if (!registerMode)
        {
            StudyHubTheme.StyleDarkButton(loginTab);
            regTab.BackColor = Color.Transparent;
            regTab.ForeColor = StudyHubTheme.TextMuted;
            regTab.FlatStyle = FlatStyle.Flat;
            regTab.FlatAppearance.BorderSize = 0;
            regTab.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            regTab.Cursor = Cursors.Hand;
        }
        else
        {
            StudyHubTheme.StyleDarkButton(regTab);
            loginTab.BackColor = Color.Transparent;
            loginTab.ForeColor = StudyHubTheme.TextMuted;
            loginTab.FlatStyle = FlatStyle.Flat;
            loginTab.FlatAppearance.BorderSize = 0;
            loginTab.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            loginTab.Cursor = Cursors.Hand;
        }
        loginTab.Click += (_, _) => ShowAuthScreen(registerMode: false);
        regTab.Click += (_, _) => ShowAuthScreen(registerMode: true);
        switcherBg.Controls.AddRange(new Control[] { loginTab, regTab });
        formWrap.Controls.Add(switcherBg);

        if (!registerMode)
        {
            var heading = new Label
            {
                Text = "Sign in to your account",
                Font = new Font("Georgia", 17, FontStyle.Bold),
                ForeColor = StudyHubTheme.TextDark,
                AutoSize = true,
                Location = new Point(0, 68)
            };
            var sub = new Label
            {
                Text = "Default Student: juan@student.edu / pass123",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = StudyHubTheme.TextMuted,
                AutoSize = true,
                Location = new Point(0, 102)
            };
            var emailBox = MakeLabeledInput(formWrap, "EMAIL ADDRESS", "juan@student.edu", 138, 440, false);
            var passBox = MakeLabeledInput(formWrap, "PASSWORD", "••••••••", 224, 440, true);
            var submitBtn = new Button
            {
                Text = "Log In",
                Location = new Point(0, 322),
                Size = new Size(440, 44)
            };
            StudyHubTheme.StyleDarkButton(submitBtn);
            submitBtn.Click += (_, _) => AttemptLogin(emailBox.Text.Trim(), passBox.Text);
            formWrap.Controls.AddRange(new Control[] { heading, sub, submitBtn });
        }
        else
        {
            var heading = new Label
            {
                Text = "Create a student account",
                Font = new Font("Georgia", 17, FontStyle.Bold),
                ForeColor = StudyHubTheme.TextDark,
                AutoSize = true,
                Location = new Point(0, 64)
            };
            var sub = new Label
            {
                Text = "Register with your academic details to access the portal.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = StudyHubTheme.TextMuted,
                AutoSize = true,
                Location = new Point(0, 96)
            };
            var nameBox = MakeLabeledInput(formWrap, "FULL NAME", "Juan Dela Cruz", 128, 440, false);
            var emailBox = MakeLabeledInput(formWrap, "EMAIL ADDRESS", "juan@student.edu", 198, 440, false);
            var passBox = MakeLabeledInput(formWrap, "PASSWORD", "Create a password", 268, 440, true);
            var courseBox = MakeLabeledInput(formWrap, "COURSE", "BSCS", 338, 212, false);
            var yearBox = MakeLabeledInput(formWrap, "YEAR LEVEL", "2nd Year", 338, 212, false, 228);
            var regBtn = new Button
            {
                Text = "Create Student Account",
                Location = new Point(0, 424),
                Size = new Size(440, 44)
            };
            StudyHubTheme.StyleDarkButton(regBtn);
            regBtn.Click += (_, _) =>
            {
                if (new[] { nameBox.Text, emailBox.Text, passBox.Text, courseBox.Text, yearBox.Text }
                    .Any(string.IsNullOrWhiteSpace))
                {
                    MessageBox.Show("Please complete all registration fields.");
                    return;
                }
                var created = authService.RegisterStudent(
                    nameBox.Text.Trim(), emailBox.Text.Trim(), passBox.Text,
                    courseBox.Text.Trim(), yearBox.Text.Trim());
                if (created == null)
                {
                    MessageBox.Show("That email is already registered.");
                    return;
                }
                MessageBox.Show("Registration successful! You can now log in.");
                ShowAuthScreen(registerMode: false);
            };
            formWrap.Controls.AddRange(new Control[] { heading, sub, regBtn });
        }
    }

    private TextBox MakeLabeledInput(Control parent, string captionText, string placeholder,
        int top, int width, bool isPassword, int left = 0)
    {
        var lbl = new Label
        {
            Text = captionText,
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextMuted,
            AutoSize = true,
            Location = new Point(left, top)
        };
        var box = new TextBox
        {
            Location = new Point(left, top + 20),
            Size = new Size(width, 36),
            BackColor = StudyHubTheme.SoftFieldBg,
            ForeColor = StudyHubTheme.TextDark,
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = isPassword,
            PlaceholderText = placeholder
        };
        parent.Controls.AddRange(new Control[] { lbl, box });
        return box;
    }

    private void AttemptLogin(string email, string password)
    {
        var user = authService.ValidateLogin(email, password);
        if (user == null)
        {
            MessageBox.Show("Invalid email or password.", "Login Failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        currentUser = user;
        searchFilter = "";
        activeNav = "Browse & Search";
        ShowWorkspace();
    }

    // =========================================================
    // 2. WORKSPACE SHELL
    // =========================================================
    private void ShowWorkspace()
    {
        if (currentUser is not Student student)
        {
            ShowAuthScreen(false);
            return;
        }

        Controls.Clear();

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270f));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        Controls.Add(shell);

        var sidebar = BuildSidebar();
        shell.Controls.Add(sidebar, 0, 0);

        var rightCol = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = StudyHubTheme.CanvasBg
        };
        shell.Controls.Add(rightCol, 1, 0);

        var topBar = BuildTopBar();
        rightCol.Controls.Add(topBar);

        bodyScrollPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(36, 24, 36, 24),
            BackColor = StudyHubTheme.CanvasBg
        };
        rightCol.Controls.Add(bodyScrollPanel);
        bodyScrollPanel.BringToFront();

        bodyScrollPanel.Resize += (_, _) => RenderActiveView(bodyScrollPanel, student);

        RenderActiveView(bodyScrollPanel, student);
    }

    private Panel BuildSidebar()
    {
        var side = new SidebarGradientPanel
        {
            Dock = DockStyle.Fill
        };
        side.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new LinearGradientBrush(
                side.ClientRectangle,
                StudyHubTheme.PhthaloGreen,
                StudyHubTheme.SidebarBottomTeal,
                LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(brush, side.ClientRectangle);

            using var linePen = new Pen(Color.FromArgb(65, 255, 255, 255), 1f);
            e.Graphics.DrawLine(linePen, 0, 96, side.Width, 96);
        };

        // Logo Badge
        var logoBox = new TransparentPanel
        {
            Location = new Point(26, 22),
            Size = new Size(48, 48)
        };
        logoBox.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, 48, 48), 10, Color.FromArgb(45, 255, 255, 255));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var whiteBrush = new SolidBrush(Color.White);
            using var darkPen = new Pen(StudyHubTheme.PhthaloGreen, 1.5f);
            e.Graphics.FillPolygon(whiteBrush, new[] { new Point(10, 22), new Point(24, 26), new Point(24, 38), new Point(10, 34) });
            e.Graphics.FillPolygon(whiteBrush, new[] { new Point(38, 22), new Point(24, 26), new Point(24, 38), new Point(38, 34) });
            e.Graphics.DrawLine(darkPen, 24, 25, 24, 39);
            e.Graphics.FillEllipse(whiteBrush, 20, 10, 8, 12);
        };

        var titleLbl = new Label
        {
            Text = "StudyHub",
            Font = new Font("Georgia", 17, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(84, 22)
        };
        var portalLbl = new Label
        {
            Text = "Student Portal",
            Font = new Font("Georgia", 11, FontStyle.Regular),
            ForeColor = StudyHubTheme.MoonstoneBlue,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(86, 51)
        };
        side.Controls.AddRange(new Control[] { logoBox, titleLbl, portalLbl });

        // Navigation Items
        string[] navItems =
        {
            "Browse & Search",
            "Bookmarked Resources",
            "Recently Viewed",
            "Uploaded Resources",
            "My Profile"
        };

        int y = 132;
        foreach (var item in navItems)
        {
            bool isSelected = activeNav == item;
            string captured = item;

            var navPill = new TransparentPanel
            {
                Location = new Point(18, y),
                Size = new Size(234, 48),
                Cursor = Cursors.Hand
            };
            navPill.Paint += (_, e) =>
            {
                if (isSelected)
                {
                    StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, navPill.Width, navPill.Height), 14, StudyHubTheme.DeepSpaceSparkle);
                }
                StudyHubTheme.DrawNavIcon(e.Graphics, captured, new Rectangle(16, 14, 20, 20), Color.White);
                TextRenderer.DrawText(
                    e.Graphics,
                    captured,
                    new Font("Georgia", 11.5f, FontStyle.Regular),
                    new Rectangle(46, 0, navPill.Width - 52, navPill.Height),
                    Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                );
            };
            navPill.Click += (_, _) =>
            {
                activeNav = captured;
                ShowWorkspace();
            };
            side.Controls.Add(navPill);
            y += 66;
        }

        // Custom-painted rounded "Log out" panel (no white corners)
        var logoutPanel = new TransparentPanel
        {
            Size = new Size(234, 48),
            Location = new Point(18, side.Height - 76),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
            Cursor = Cursors.Hand
        };
        logoutPanel.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, logoutPanel.Width, logoutPanel.Height), 14, StudyHubTheme.DeepSpaceSparkle);
            TextRenderer.DrawText(
                e.Graphics,
                "Log out",
                new Font("Georgia", 13, FontStyle.Regular),
                new Rectangle(0, 0, logoutPanel.Width, logoutPanel.Height),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        };
        logoutPanel.Click += (_, _) => ShowAuthScreen(registerMode: false);
        side.Controls.Add(logoutPanel);

        return side;
    }

    private Panel BuildTopBar()
    {
        var bar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = StudyHubTheme.TopBarBg
        };
        bar.Paint += (_, e) =>
        {
            using var pen = new Pen(StudyHubTheme.BorderSubtle, 1f);
            e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
        };

        var searchPill = new TransparentPanel
        {
            Location = new Point(36, 18),
            Size = new Size(340, 40)
        };
        searchPill.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, searchPill.Width, searchPill.Height), 12, StudyHubTheme.SearchPillBg);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(StudyHubTheme.TextDark, 1.8f);
            e.Graphics.DrawEllipse(pen, 13, 12, 11, 11);
            e.Graphics.DrawLine(pen, 22, 21, 27, 26);
        };

        var searchBox = new TextBox
        {
            Location = new Point(36, 11),
            Size = new Size(286, 22),
            BackColor = StudyHubTheme.SearchPillBg,
            ForeColor = StudyHubTheme.TextDark,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            PlaceholderText = "Search resources by title or subject...",
            Text = searchFilter
        };
        searchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                searchFilter = searchBox.Text.Trim();
                activeNav = "Browse & Search";
                if (bodyScrollPanel != null && currentUser is Student s)
                    RenderActiveView(bodyScrollPanel, s);
            }
        };
        searchPill.Controls.Add(searchBox);
        bar.Controls.Add(searchPill);

        return bar;
    }

    // =========================================================
    // 3. CONTENT ROUTING (BROWSE & SEARCH + PLACEHOLDER VIEWS)
    // =========================================================
    private void RenderActiveView(Panel container, Student student)
    {
        if (activeNav != "Browse and Search")
        {
            RenderPlaceholderView(container, activeNav);
            return;
        }

        RenderBrowseSearchBody(container, student);
    }

    private void RenderPlaceholderView(Panel container, string sectionName)
    {
        container.SuspendLayout();
        container.Controls.Clear();

        int scrollbarBuffer = SystemInformation.VerticalScrollBarWidth + 4;
        int contentWidth = Math.Max(680, container.ClientSize.Width - 72 - scrollbarBuffer);

        var card = new TransparentPanel
        {
            Location = new Point(36, 24),
            Size = new Size(contentWidth, 160)
        };
        card.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 16, StudyHubTheme.CardWhite);
        };

        card.Controls.Add(new Label
        {
            Text = sectionName,
            Font = new Font("Georgia", 16, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(24, 24)
        });

        card.Controls.Add(new Label
        {
            Text = $"{sectionName} content goes here.",
            Font = new Font("Segoe UI", 10.5f),
            ForeColor = StudyHubTheme.TextMuted,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(24, 68)
        });

        container.Controls.Add(card);
        container.ResumeLayout();
    }

    private void RenderBrowseSearchBody(Panel container, Student student)
    {
        container.SuspendLayout();
        container.Controls.Clear();

        int scrollbarBuffer = SystemInformation.VerticalScrollBarWidth + 4;
        int contentWidth = Math.Max(680, container.ClientSize.Width - 72 - scrollbarBuffer);

        var stack = new FlowLayoutPanel
        {
            Location = new Point(36, 24),
            Width = contentWidth,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = StudyHubTheme.CanvasBg,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        container.Controls.Add(stack);

        // 1. Hero Welcome Banner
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
            using var brush = new LinearGradientBrush(
                rect,
                StudyHubTheme.PhthaloGreen,
                StudyHubTheme.HeroTealEnd,
                25f);
            e.Graphics.FillPath(brush, path);
        };

        var tag = new Label
        {
            Text = "Centralized Learning Resource Library",
            Font = new Font("Georgia", 8.5f, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = StudyHubTheme.HeroBadgeSage,
            AutoSize = true,
            Padding = new Padding(12, 3, 12, 4),
            Location = new Point(28, 22)
        };
        StudyHubTheme.ApplyRoundedRegion(tag, 10);

        var welcome = new Label
        {
            Text = $"Welcome, {student.GetFullName()}!",
            Font = new Font("Georgia", 20, FontStyle.Regular),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(28, 56)
        };
        var desc = new Label
        {
            Text = "Browse and search shared learning materials you need.",
            Font = new Font("Georgia", 10.5f, FontStyle.Regular),
            ForeColor = Color.FromArgb(230, 235, 230),
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(28, 98)
        };

        // Visual-only "+ Upload Resource" button (no click handler yet)
        var uploadBtnVisual = new TransparentPanel
        {
            Size = new Size(184, 44),
            Location = new Point(contentWidth - 212, 54)
        };
        uploadBtnVisual.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, uploadBtnVisual.Width, uploadBtnVisual.Height), 14, StudyHubTheme.BrightLimeBtn);
            TextRenderer.DrawText(
                e.Graphics,
                "+ Upload Resource",
                new Font("Georgia", 11, FontStyle.Regular),
                new Rectangle(0, 0, uploadBtnVisual.Width, uploadBtnVisual.Height),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
            );
        };

        hero.Controls.AddRange(new Control[] { tag, welcome, desc, uploadBtnVisual });
        stack.Controls.Add(hero);

        // 2. Three Equal-Width Stat Cards
        var allResources = resourceService.BrowseResources();
        var bookmarked = resourceService.GetBookmarkedResources(student.GetUserId());
        var mine = allResources.Where(r => r.IsOwnedBy(student.GetUserId())).ToList();

        int statGap = 18;
        int statCardWidth = (contentWidth - (statGap * 2)) / 3;
        int lastStatCardWidth = contentWidth - (statCardWidth * 2) - (statGap * 2);

        var statsRow = new FlowLayoutPanel
        {
            Size = new Size(contentWidth, 106),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 16),
            Padding = new Padding(0)
        };

        statsRow.Controls.Add(MakeStatCard(
            "AVAILABLE RESOURCES",
            allResources.Count.ToString(),
            "PDF files & external links",
            StudyHubTheme.MustardGreen,
            "doc",
            statCardWidth,
            new Padding(0, 0, statGap, 0)));

        statsRow.Controls.Add(MakeStatCard(
            "BOOKMARKED RESOURCES",
            bookmarked.Count.ToString(),
            "Saved for later review",
            StudyHubTheme.DeepSpaceSparkle,
            "bookmark",
            statCardWidth,
            new Padding(0, 0, statGap, 0)));

        statsRow.Controls.Add(MakeStatCard(
            "MY UPLOAD RESOURCES",
            mine.Count.ToString(),
            "Shared with community",
            StudyHubTheme.MustardGreen,
            "upload",
            lastStatCardWidth,
            new Padding(0)));

        stack.Controls.Add(statsRow);

        // 3. Shared Learning Resources Header Bar
        List<Resource> shown = string.IsNullOrWhiteSpace(searchFilter)
            ? allResources
            : resourceService.SearchResources(searchFilter);

        string headerTitle = string.IsNullOrWhiteSpace(searchFilter)
            ? "Shared Learning Resources"
            : $"Search Results for \"{searchFilter}\"";

        stack.Controls.Add(BuildSectionHeaderBar(
            headerTitle,
            "Browse all uploaded PDF materials and external educational links",
            shown.Count,
            contentWidth));

        // 4. 2-Column Resource Cards Grid (with visual-only View Details, Bookmark, and Edit buttons)
        stack.Controls.Add(BuildResourceCardsGrid(shown, student, bookmarked, contentWidth));

        container.ResumeLayout();
    }

    private Panel MakeStatCard(string title, string value, string caption, Color captionColor, string iconType, int width, Padding margin)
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
            Color badgeFill = iconType == "bookmark"
                ? Color.FromArgb(212, 224, 232)
                : Color.FromArgb(222, 230, 212);
            StudyHubTheme.DrawRoundedCard(e.Graphics, badgeRect, 8, badgeFill);

            using var iconPen = new Pen(iconType == "bookmark" ? StudyHubTheme.DeepSpaceSparkle : StudyHubTheme.MustardGreen, 1.5f);
            int cx = badgeRect.X + 18;
            int cy = badgeRect.Y + 18;
            if (iconType == "doc")
            {
                e.Graphics.DrawRectangle(iconPen, cx - 6, cy - 8, 12, 16);
                e.Graphics.DrawLine(iconPen, cx - 3, cy - 3, cx + 3, cy - 3);
                e.Graphics.DrawLine(iconPen, cx - 3, cy + 1, cx + 3, cy + 1);
            }
            else if (iconType == "bookmark")
            {
                e.Graphics.DrawPolygon(iconPen, new[]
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
                e.Graphics.DrawLine(iconPen, cx, cy - 6, cx, cy + 3);
                e.Graphics.DrawLine(iconPen, cx - 3, cy - 3, cx, cy - 6);
                e.Graphics.DrawLine(iconPen, cx + 3, cy - 3, cx, cy - 6);
                e.Graphics.DrawLines(iconPen, new[]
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
            Font = new Font("Segoe UI", 8.2f, FontStyle.Regular),
            ForeColor = captionColor,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(18, 70)
        });
        return card;
    }

    private Panel BuildSectionHeaderBar(string title, string subtitle, int count, int width)
    {
        var bar = new TransparentPanel
        {
            Size = new Size(width, 66),
            Margin = new Padding(0, 0, 0, 18)
        };
        bar.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, bar.Width, bar.Height), 16, StudyHubTheme.CardWhite);
        };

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

        var countBadge = new Label
        {
            Text = $"{count} {(count == 1 ? "resource" : "resources")}",
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = StudyHubTheme.SoftFieldBg,
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            Location = new Point(width - 108, 21)
        };
        StudyHubTheme.ApplyRoundedRegion(countBadge, 10);
        bar.Controls.Add(countBadge);

        return bar;
    }

    private Control BuildResourceCardsGrid(List<Resource> resources, Student student, List<Resource> bookmarked, int contentWidth)
    {
        if (resources.Count == 0)
        {
            var emptyCard = new TransparentPanel
            {
                Size = new Size(contentWidth, 84)
            };
            emptyCard.Paint += (_, e) =>
                StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, emptyCard.Width, emptyCard.Height), 16, StudyHubTheme.CardWhite);
            emptyCard.Controls.Add(new Label
            {
                Text = "No study resources match your search.",
                Font = new Font("Segoe UI", 10),
                ForeColor = StudyHubTheme.TextMuted,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(20, 30)
            });
            return emptyCard;
        }

        int cardGap = 18;
        int colWidth = (contentWidth - cardGap) / 2;
        int rowHeight = 204;
        int totalRows = (resources.Count + 1) / 2;

        var grid = new Panel
        {
            Size = new Size(contentWidth, totalRows * (rowHeight + 16)),
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };

        var bookmarkedIds = bookmarked.Select(b => b.ResourceId).ToHashSet();

        for (int i = 0; i < resources.Count; i++)
        {
            var res = resources[i];
            int commentCount = commentService.GetCommentsByResource(res.ResourceId).Count;
            bool isBookmarked = bookmarkedIds.Contains(res.ResourceId);
            bool isOwner = res.IsOwnedBy(student.GetUserId());

            int row = i / 2;
            int col = i % 2;
            int cardWidth = (col == 0) ? colWidth : (contentWidth - colWidth - cardGap);
            int xPos = (col == 0) ? 0 : (colWidth + cardGap);
            int yPos = row * (rowHeight + 16);

            var card = new TransparentPanel
            {
                Size = new Size(cardWidth, rowHeight),
                Location = new Point(xPos, yPos)
            };
            card.Paint += (_, e) =>
            {
                StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 16, StudyHubTheme.CardWhite);
            };

            bool isPdf = res.ResourceType.Equals("PDF", StringComparison.OrdinalIgnoreCase);
            var typePill = new Label
            {
                Text = isPdf ? "PDF" : "Link",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = isPdf ? Color.White : StudyHubTheme.TextDark,
                BackColor = isPdf ? StudyHubTheme.PhthaloGreen : StudyHubTheme.LinkPillBg,
                AutoSize = true,
                Padding = new Padding(9, 3, 9, 3),
                Location = new Point(18, 16)
            };
            StudyHubTheme.ApplyRoundedRegion(typePill, 8);

            var subjLbl = new Label
            {
                Text = res.Subject,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = StudyHubTheme.DeepSpaceSparkle,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(cardWidth - 110, 20),
                Location = new Point(92, 17)
            };

            var titleLbl = new Label
            {
                Text = res.Title,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = StudyHubTheme.TextDark,
                BackColor = Color.Transparent,
                Size = new Size(cardWidth - 36, 46),
                Location = new Point(18, 46)
            };

            var descLbl = new Label
            {
                Text = res.Description,
                Font = new Font("Segoe UI", 8.8f),
                ForeColor = StudyHubTheme.TextMuted,
                BackColor = Color.Transparent,
                Size = new Size(cardWidth - 36, 36),
                Location = new Point(18, 94)
            };

            var authorLbl = new Label
            {
                Text = $"By {res.AuthorName}",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = StudyHubTheme.TextMuted,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 138)
            };
            var commentLbl = new Label
            {
                Text = $"{commentCount} {(commentCount == 1 ? "comment" : "comments")}",
                Font = new Font("Segoe UI", 8f),
                ForeColor = StudyHubTheme.TextMuted,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(120, 18),
                Location = new Point(cardWidth - 138, 138)
            };

            // Bottom Action Row: [ View Details ] [ Bookmark ] [ Optional Edit ] (Visual only - not clickable yet)
            int actionY = 160;
            int rightControlsWidth = isOwner ? (34 + 6 + 48) : 34;
            int viewBtnWidth = cardWidth - 36 - 8 - rightControlsWidth;

            var viewBtnVisual = new TransparentPanel
            {
                Size = new Size(viewBtnWidth, 32),
                Location = new Point(18, actionY)
            };
            viewBtnVisual.Paint += (_, e) =>
            {
                StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, viewBtnVisual.Width, viewBtnVisual.Height), 10, StudyHubTheme.SidebarBottomTeal);
                TextRenderer.DrawText(
                    e.Graphics,
                    "View Details",
                    new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    new Rectangle(0, 0, viewBtnVisual.Width, viewBtnVisual.Height),
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                );
            };

            var bmBtnVisual = new TransparentPanel
            {
                Size = new Size(34, 32),
                Location = new Point(18 + viewBtnWidth + 8, actionY)
            };
            bmBtnVisual.Paint += (_, e) =>
            {
                Color bg = isBookmarked ? StudyHubTheme.MustardGreen : StudyHubTheme.SoftFieldBg;
                Color fg = isBookmarked ? Color.White : StudyHubTheme.TextDark;
                StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, 34, 32), 8, bg, isBookmarked ? null : StudyHubTheme.BorderSubtle);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(fg, 1.5f);
                var pts = new[]
                {
                    new Point(12, 9),
                    new Point(22, 9),
                    new Point(22, 23),
                    new Point(17, 19),
                    new Point(12, 23)
                };
                if (isBookmarked)
                {
                    using var b = new SolidBrush(fg);
                    e.Graphics.FillPolygon(b, pts);
                }
                else
                {
                    e.Graphics.DrawPolygon(pen, pts);
                }
            };

            card.Controls.AddRange(new Control[] { typePill, subjLbl, titleLbl, descLbl, authorLbl, commentLbl, viewBtnVisual, bmBtnVisual });

            if (isOwner)
            {
                var editBtnVisual = new TransparentPanel
                {
                    Size = new Size(48, 32),
                    Location = new Point(bmBtnVisual.Right + 6, actionY)
                };
                editBtnVisual.Paint += (_, e) =>
                {
                    StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, editBtnVisual.Width, editBtnVisual.Height), 8, StudyHubTheme.SoftFieldBg, StudyHubTheme.BorderSubtle);
                    TextRenderer.DrawText(
                        e.Graphics,
                        "Edit",
                        new Font("Segoe UI", 8.5f, FontStyle.Bold),
                        new Rectangle(0, 0, editBtnVisual.Width, editBtnVisual.Height),
                        StudyHubTheme.TextDark,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    );
                };
                card.Controls.Add(editBtnVisual);
            }

            grid.Controls.Add(card);
        }

        return grid;
    }

    // =========================================================
    // DOUBLE-BUFFERED TRANSPARENT PANELS (PREVENTS WHITE ARTIFACTS)
    // =========================================================
    private sealed class TransparentPanel : Panel
    {
        public TransparentPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
        }
    }

    private sealed class SidebarGradientPanel : Panel
    {
        public SidebarGradientPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }
    }
}