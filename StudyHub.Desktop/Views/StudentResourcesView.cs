using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Modals;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Views;

public sealed class StudentResourcesView : UserControl
{
    private readonly Student _student;
    private readonly string _activeTab;
    private readonly string _searchKeyword;
    private readonly ResourceService _resourceService;
    private readonly CommentService _commentService;
    private readonly ModerationService _moderationService;
    private int _lastRenderWidth = -1;

    public StudentResourcesView(
        Student student,
        string activeTab,
        string searchKeyword,
        ResourceService resourceService,
        CommentService commentService,
        ModerationService moderationService)
    {
        _student = student;
        _activeTab = activeTab;
        _searchKeyword = searchKeyword ?? string.Empty;
        _resourceService = resourceService;
        _commentService = commentService;
        _moderationService = moderationService;

        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = StudyHubTheme.CanvasBg;
        DoubleBuffered = true;

        Resize += (_, _) =>
        {
            if (Math.Abs(ClientSize.Width - _lastRenderWidth) > 8)
                RenderView();
        };

        RenderView();
    }

    public void RenderView()
    {
        _lastRenderWidth = ClientSize.Width;
        SuspendLayout();
        Controls.Clear();

        int scrollbarBuffer = SystemInformation.VerticalScrollBarWidth + 4;
        int contentWidth = Math.Max(680, ClientSize.Width - 72 - scrollbarBuffer);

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
        Controls.Add(stack);

        // 1. Hero Welcome Banner
        stack.Controls.Add(UiHelpers.BuildHeroBanner(
            badgeText: "Centralized Learning Resource Library",
            welcomeText: $"Welcome, {_student.GetFullName()}!",
            subtitleText: "Browse and search shared learning materials you need.",
            contentWidth: contentWidth,
            showUploadButton: true,
            onUploadClick: () =>
            {
                using var modal = new UploadEditResourceModal(_student, _resourceService, existingResource: null);
                if (modal.ShowDialog(FindForm()) == DialogResult.OK)
                    RenderView();
            }));

        // 2. Three Stat Cards
        var allResources = _resourceService.BrowseResources();
        var bookmarked = _resourceService.GetBookmarkedResources(_student.GetUserId());
        var mine = allResources.Where(r => r.IsOwnedBy(_student.GetUserId())).ToList();

        stack.Controls.Add(UiHelpers.BuildThreeStatCards(
            ("AVAILABLE RESOURCES", allResources.Count.ToString(), "PDF files & external links", StudyHubTheme.MustardGreen, "doc"),
            ("BOOKMARKED RESOURCES", bookmarked.Count.ToString(), "Saved for later review", StudyHubTheme.DeepSpaceSparkle, "bookmark"),
            ("MY UPLOAD RESOURCES", mine.Count.ToString(), "Shared with community", StudyHubTheme.MustardGreen, "upload"),
            contentWidth));

        // 3. Filter within the active tab first, then apply keyword search only to that tab's items
        string keyword = _searchKeyword.Trim();
        List<Resource> tabBaseList;
        string headerTitle;
        string headerSubtitle;

        switch (_activeTab)
        {
            case "Bookmarked Resources":
                tabBaseList = bookmarked;
                headerTitle = string.IsNullOrWhiteSpace(keyword)
                    ? "Bookmarked Resources"
                    : $"Bookmarked Matches for \"{keyword}\"";
                headerSubtitle = "Study materials you saved for quick access";
                break;

            case "Recently Viewed":
                tabBaseList = _resourceService.GetRecentlyViewed(_student.GetUserId());
                headerTitle = string.IsNullOrWhiteSpace(keyword)
                    ? "Recently Viewed Resources"
                    : $"Recently Viewed Matches for \"{keyword}\"";
                headerSubtitle = "Resources you recently opened";
                break;

            case "Uploaded Resources":
                tabBaseList = mine;
                headerTitle = string.IsNullOrWhiteSpace(keyword)
                    ? "My Uploaded Resources"
                    : $"My Uploads Matching \"{keyword}\"";
                headerSubtitle = "Manage, edit, or delete educational resources you have uploaded";
                break;

            default:
                tabBaseList = allResources;
                headerTitle = string.IsNullOrWhiteSpace(keyword)
                    ? "Shared Learning Resources"
                    : $"Search Results for \"{keyword}\"";
                headerSubtitle = "Browse all uploaded PDF materials and external educational links";
                break;
        }

        List<Resource> shown = string.IsNullOrWhiteSpace(keyword)
            ? tabBaseList
            : tabBaseList.Where(r =>
                (!string.IsNullOrEmpty(r.Title) && r.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(r.Subject) && r.Subject.Contains(keyword, StringComparison.OrdinalIgnoreCase)))
              .ToList();

        stack.Controls.Add(UiHelpers.BuildSectionHeaderBar(headerTitle, headerSubtitle, shown.Count, contentWidth));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            bool foundAny = shown.Count > 0;
            var statusBanner = new TransparentPanel
            {
                Size = new Size(contentWidth, 48),
                Margin = new Padding(0, 0, 0, 14)
            };
            statusBanner.Paint += (_, e) =>
            {
                Color bg = foundAny ? Color.FromArgb(222, 236, 224) : Color.FromArgb(248, 226, 224);
                Color border = foundAny ? StudyHubTheme.PhthaloGreen : StudyHubTheme.DangerBrick;
                StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, statusBanner.Width, statusBanner.Height), 12, bg, border);
            };

            var statusText = new Label
            {
                Text = foundAny
                    ? $"✓ Target found: {shown.Count} {(shown.Count == 1 ? "resource matches" : "resources match")} \"{keyword}\" in {_activeTab}."
                    : $"✕ Target not found: No resources in {_activeTab} match \"{keyword}\".",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = foundAny ? StudyHubTheme.PhthaloGreen : StudyHubTheme.DangerBrick,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(16, 14)
            };

            var clearBtn = StudyHubTheme.CreateRoundedButton(
                "Clear Search",
                StudyHubTheme.CardWhite,
                StudyHubTheme.TextDark,
                8,
                new Font("Segoe UI", 8.5f, FontStyle.Bold),
                StudyHubTheme.BorderSubtle);
            clearBtn.Size = new Size(104, 28);
            clearBtn.Location = new Point(contentWidth - 120, 10);
            clearBtn.Click += (_, _) =>
            {
                if (FindForm() is Form1 mainForm)
                    mainForm.ResetSearch();
            };

            statusBanner.Controls.AddRange(new Control[] { statusText, clearBtn });
            stack.Controls.Add(statusBanner);
        }

        stack.Controls.Add(BuildCardsGrid(shown, bookmarked, contentWidth));
        ResumeLayout();
    }

    private Control BuildCardsGrid(List<Resource> resources, List<Resource> bookmarked, int contentWidth)
    {
        if (resources.Count == 0)
        {
            var emptyCard = new TransparentPanel { Size = new Size(contentWidth, 84) };
            emptyCard.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, emptyCard.Width, emptyCard.Height), 16, StudyHubTheme.CardWhite);
            emptyCard.Controls.Add(new Label
            {
                Text = "No study resources found in this section.",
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
            BackColor = Color.Transparent
        };

        var bookmarkedIds = bookmarked.Select(b => b.ResourceId).ToHashSet();

        for (int i = 0; i < resources.Count; i++)
        {
            var res = resources[i];
            int commentCount = _commentService.GetCommentsByResource(res.ResourceId).Count;
            bool isBookmarked = bookmarkedIds.Contains(res.ResourceId);
            bool isOwner = res.IsOwnedBy(_student.GetUserId());

            int row = i / 2;
            int col = i % 2;
            int cardWidth = (col == 0) ? colWidth : (contentWidth - colWidth - cardGap);
            int xPos = (col == 0) ? 0 : (colWidth + cardGap);
            int yPos = row * (rowHeight + 16);

            var card = new TransparentPanel { Size = new Size(cardWidth, rowHeight), Location = new Point(xPos, yPos) };
            card.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 16, StudyHubTheme.CardWhite);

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

            int actionY = 160;
            int rightControlsWidth = isOwner ? (34 + 6 + 48) : 34;
            int viewBtnWidth = cardWidth - 36 - 8 - rightControlsWidth;

            var viewBtn = StudyHubTheme.CreateRoundedButton("View Details", StudyHubTheme.SidebarBottomTeal, Color.White, 10, new Font("Segoe UI", 9.5f, FontStyle.Bold));
            viewBtn.Size = new Size(viewBtnWidth, 32);
            viewBtn.Location = new Point(18, actionY);
            viewBtn.Click += (_, _) =>
            {
                using var detailsModal = new ResourceDetailsModal(res, _student, _resourceService, _commentService, _moderationService);
                detailsModal.ShowDialog(FindForm());
                RenderView();
            };

            var bmBtn = new TransparentPanel
            {
                Size = new Size(34, 32),
                Location = new Point(18 + viewBtnWidth + 8, actionY),
                Cursor = Cursors.Hand
            };
            bmBtn.Paint += (_, e) =>
            {
                Color bg = isBookmarked ? StudyHubTheme.MustardGreen : StudyHubTheme.SoftFieldBg;
                Color fg = isBookmarked ? Color.White : StudyHubTheme.TextDark;
                StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, 34, 32), 8, bg, isBookmarked ? null : StudyHubTheme.BorderSubtle);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(fg, 1.5f);
                var pts = new[] { new Point(12, 9), new Point(22, 9), new Point(22, 23), new Point(17, 19), new Point(12, 23) };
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
            bmBtn.Click += (_, _) =>
            {
                _resourceService.ToggleBookmark(_student.GetUserId(), res.ResourceId);
                RenderView();
            };

            card.Controls.AddRange(new Control[] { typePill, subjLbl, titleLbl, descLbl, authorLbl, commentLbl, viewBtn, bmBtn });

            if (isOwner)
            {
                var editBtn = StudyHubTheme.CreateRoundedButton("Edit", StudyHubTheme.SoftFieldBg, StudyHubTheme.TextDark, 8, new Font("Segoe UI", 8.5f, FontStyle.Bold), StudyHubTheme.BorderSubtle);
                editBtn.Size = new Size(48, 32);
                editBtn.Location = new Point(bmBtn.Right + 6, actionY);
                editBtn.Click += (_, _) =>
                {
                    using var editModal = new UploadEditResourceModal(_student, _resourceService, res);
                    if (editModal.ShowDialog(FindForm()) == DialogResult.OK)
                        RenderView();
                };
                card.Controls.Add(editBtn);
            }

            grid.Controls.Add(card);
        }

        return grid;
    }
}