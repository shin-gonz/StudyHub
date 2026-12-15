using System;
using System.Drawing;
using System.Windows.Forms;
using StudyHub.Desktop.Theme;
using StudyHub.Desktop.Views;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop;

public partial class Form1 : Form
{
    private readonly AuthenticationService _authService = new();
    private readonly ResourceService _resourceService = new();
    private readonly CommentService _commentService = new();
    private readonly ModerationService _moderationService;
    private User? _currentUser;
    private string _activeNav = "Browse & Search";
    private string _searchFilter = "";
    private Panel? _contentHost;

    public Form1()
    {
        _moderationService = new ModerationService(_resourceService, _commentService);
        Text = "StudyHub — A Learning Community Platform";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1080, 720);
        Size = new Size(1280, 820);
        Font = new Font("Segoe UI", 10);
        BackColor = StudyHubTheme.CanvasBg;
        DoubleBuffered = true;
        ShowLoginScreen();
    }

    public void ResetSearch()
    {
        _searchFilter = "";
        ShowWorkspace();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Enter && _currentUser != null && ActiveControl is TextBox tb &&
            tb.PlaceholderText.StartsWith("Search resources", StringComparison.OrdinalIgnoreCase))
        {
            _searchFilter = tb.Text.Trim();
            LoadActiveView();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ShowLoginScreen()
    {
        _currentUser = null;
        Controls.Clear();
        var authView = new AuthView(_authService, user =>
        {
            _currentUser = user;
            _searchFilter = "";
            _activeNav = user.CanModerateContent() ? "Review Reported Contents" : "Browse & Search";
            ShowWorkspace();
        });
        authView.Dock = DockStyle.Fill;
        Controls.Add(authView);
    }

    private void ShowWorkspace()
    {
        if (_currentUser == null)
        {
            ShowLoginScreen();
            return;
        }

        bool isAdmin = _currentUser.CanModerateContent();
        Controls.Clear();

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 296f));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        Controls.Add(shell);

        shell.Controls.Add(BuildSidebar(isAdmin), 0, 0);

        var rightCol = new Panel { Dock = DockStyle.Fill, BackColor = StudyHubTheme.CanvasBg };
        shell.Controls.Add(rightCol, 1, 0);

        rightCol.Controls.Add(BuildTopBar(isAdmin));

        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = StudyHubTheme.CanvasBg };
        rightCol.Controls.Add(_contentHost);
        _contentHost.BringToFront();

        LoadActiveView();
    }

    private void LoadActiveView()
    {
        if (_contentHost == null || _currentUser == null) return;
        _contentHost.Controls.Clear();

        UserControl view = (_currentUser, _activeNav) switch
        {
            (_, "My Profile") => new StudentProfileView(_currentUser, _authService),
            (Administrator admin, _) => new AdminModerationView(admin, _activeNav, _searchFilter, _resourceService, _commentService, _moderationService),
            (Student student, _) => new StudentResourcesView(student, _activeNav, _searchFilter, _resourceService, _commentService, _moderationService),
            _ => throw new InvalidOperationException("Unsupported user role.")
        };

        view.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(view);
    }

    private Panel BuildSidebar(bool isAdmin)
    {
        var side = new SidebarGradientPanel { Dock = DockStyle.Fill };

        var logoBox = new TransparentPanel { Location = new Point(26, 22), Size = new Size(48, 48) };
        logoBox.Paint += (_, e) => StudyHubTheme.DrawBrandLogo(e.Graphics, new Rectangle(0, 0, 48, 48));

        var titleLbl = new Label
        {
            Text = "StudyHub",
            Font = new Font("Georgia", 17f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(84, 24)
        };

        var menuHeading = new Label
        {
            Text = isAdmin ? "Moderation Menu" : "DASHBOARD",
            Font = new Font("Georgia", 13.5f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(isAdmin ? 52 : 76, 114)
        };

        side.Controls.AddRange(new Control[] { logoBox, titleLbl, menuHeading });

        string[] navItems = isAdmin
            ? new[] { "Review Reported Contents", "All Shared Resources", "My Profile" }
            : new[] { "Browse & Search", "Bookmarked Resources", "Recently Viewed", "Uploaded Resources", "My Profile" };

        int y = 162;
        foreach (var item in navItems)
        {
            bool isSelected = _activeNav == item;
            string captured = item;
<<<<<<< HEAD
            var navPill = new TransparentPanel { Location = new Point(18, y), Size = new Size(234, 48), Cursor = Cursors.Hand };
=======
            int pillWidth = Math.Max(246, side.Width - 32);

            var navPill = new TransparentPanel
            {
                Location = new Point(16, y),
                Size = new Size(pillWidth, 48),
                Cursor = Cursors.Hand
            };

>>>>>>> 2f32a539d6a1f9054e7c45d6d4837aa78a77a8af
            navPill.Paint += (_, e) =>
            {
                if (isSelected)
                    StudyHubTheme.DrawRoundedCard(
                        e.Graphics,
                        new Rectangle(0, 0, navPill.Width, navPill.Height),
                        14,
                        StudyHubTheme.DeepSpaceSparkle);

<<<<<<< HEAD
                StudyHubTheme.DrawNavIcon(e.Graphics, captured, new Rectangle(16, 14, 20, 20), Color.White);
=======
                StudyHubTheme.DrawNavIcon(e.Graphics, captured, new Rectangle(14, 14, 20, 20), Color.White);

>>>>>>> 2f32a539d6a1f9054e7c45d6d4837aa78a77a8af
                TextRenderer.DrawText(
                    e.Graphics,
                    captured,
                    new Font("Georgia", 9.5f),
                    new Rectangle(40, 0, navPill.Width - 46, navPill.Height),
                    Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            };

            navPill.Click += (_, _) =>
            {
                _activeNav = captured;
                _searchFilter = "";
                ShowWorkspace();
            };
            side.Controls.Add(navPill);
            y += 62;
        }

        var logoutPanel = new TransparentPanel
        {
            Size = new Size(234, 48),
            Location = new Point(18, side.Height - 76),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
            Cursor = Cursors.Hand
        };

        logoutPanel.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(
                e.Graphics,
                new Rectangle(0, 0, logoutPanel.Width, logoutPanel.Height),
                14,
                StudyHubTheme.DeepSpaceSparkle);

            TextRenderer.DrawText(
                e.Graphics,
                "Log out",
                new Font("Georgia", 13f),
                new Rectangle(0, 0, logoutPanel.Width, logoutPanel.Height),
                Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        logoutPanel.Click += (_, _) => ShowLoginScreen();
        side.Controls.Add(logoutPanel);

        return side;
    }

    private Panel BuildTopBar(bool isAdmin)
    {
        var bar = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = StudyHubTheme.TopBarBg };
        bar.Paint += (_, e) =>
        {
            using var pen = new Pen(StudyHubTheme.BorderSubtle, 1f);
            e.Graphics.DrawLine(pen, 0, bar.Height - 1, bar.Width, bar.Height - 1);
        };

        bool showSearch = !isAdmin || _activeNav == "All Shared Resources";
        if (showSearch)
        {
            var searchPill = new TransparentPanel { Location = new Point(36, 18), Size = new Size(340, 40) };
            searchPill.Paint += (_, e) =>
            {
                StudyHubTheme.DrawRoundedCard(
                    e.Graphics,
                    new Rectangle(0, 0, searchPill.Width, searchPill.Height),
                    12,
                    StudyHubTheme.SearchPillBg);
            };

            var searchBtn = new TransparentPanel
            {
                Location = new Point(6, 4),
                Size = new Size(30, 32),
                Cursor = Cursors.Hand
            };
            searchBtn.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var pen = new Pen(StudyHubTheme.TextDark, 1.8f);
                e.Graphics.DrawEllipse(pen, 7, 8, 11, 11);
                e.Graphics.DrawLine(pen, 16, 17, 21, 22);
            };

            var searchBox = new TextBox
            {
                Location = new Point(40, 11),
                Size = new Size(286, 22),
                BackColor = StudyHubTheme.SearchPillBg,
                ForeColor = StudyHubTheme.TextDark,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f),
                PlaceholderText = "Search resources by title or subject...",
                Text = _searchFilter
            };

            void RunSearch()
            {
                _searchFilter = searchBox.Text.Trim();
                LoadActiveView();
            }

            searchBox.TextChanged += (_, _) => _searchFilter = searchBox.Text.Trim();
            searchBtn.Click += (_, _) => RunSearch();

            searchBox.PreviewKeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                    e.IsInputKey = true;
            };

            searchBox.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    RunSearch();
                }
            };

            searchPill.Controls.AddRange(new Control[] { searchBtn, searchBox });
            bar.Controls.Add(searchPill);
        }

        return bar;
    }
}