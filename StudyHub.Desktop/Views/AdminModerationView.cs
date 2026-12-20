using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Modals;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Views;

public sealed class AdminModerationView : UserControl
{
    private readonly Administrator _admin;
    private readonly string _activeTab;
    private readonly string _searchKeyword;
    private readonly ResourceService _resourceService;
    private readonly CommentService _commentService;
    private readonly ModerationService _moderationService;

    public AdminModerationView(
        Administrator admin,
        string activeTab,
        string searchKeyword,
        ResourceService resourceService,
        CommentService commentService,
        ModerationService moderationService)
    {
        _admin = admin;
        _activeTab = activeTab;
        _searchKeyword = searchKeyword;
        _resourceService = resourceService;
        _commentService = commentService;
        _moderationService = moderationService;

        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = StudyHubTheme.CanvasBg;
        DoubleBuffered = true;
        Resize += (_, _) => RenderView();
        RenderView();
    }

    public void RenderView()
    {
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

        stack.Controls.Add(UiHelpers.BuildHeroBanner(
            badgeText: "Restricted Administrative Access",
            welcomeText: "Welcome, Admin!",
            subtitleText: "Review reported study resources and comments, and remove inappropriate\ncontent to maintain community standards.",
            contentWidth: contentWidth));

        var allResources = _resourceService.BrowseResources();
        var allReports = _moderationService.GetAllReports();
        int pendingCount = allReports.Count(r => r.Status == "Pending");

        stack.Controls.Add(UiHelpers.BuildThreeStatCards(
            ("TOTAL PLATFORM RESOURCES", allResources.Count.ToString(), "Active shared items", StudyHubTheme.MustardGreen, "doc"),
            ("PENDING REPORTS", pendingCount.ToString(), "Awaiting admin review", StudyHubTheme.DeepSpaceSparkle, "bookmark"),
            ("TOTAL REPORTS LOGGED", allReports.Count.ToString(), "Resources & Comments", StudyHubTheme.MustardGreen, "upload"),
            contentWidth));

        if (_activeTab == "All Shared Resources")
        {
            var shown = string.IsNullOrWhiteSpace(_searchKeyword)
                ? allResources
                : _resourceService.SearchResources(_searchKeyword);

            stack.Controls.Add(UiHelpers.BuildSectionHeaderBar(
                "All Platform Shared Resources",
                "Inspect shared materials across the platform or remove inappropriate resources",
                shown.Count,
                contentWidth));

            stack.Controls.Add(BuildAdminResourcesGrid(shown, contentWidth));
        }
        else
        {
            stack.Controls.Add(UiHelpers.BuildSectionHeaderBar(
                "Reported Content Moderation Queue",
                "Review submitted reports and remove inappropriate resources or comments",
                pendingCount,
                contentWidth,
                badgeOverride: $"{pendingCount} Pending Report"));

            if (allReports.Count == 0)
            {
                var empty = new TransparentPanel { Size = new Size(contentWidth, 84) };
                empty.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, empty.Width, empty.Height), 16, StudyHubTheme.CardWhite);
                empty.Controls.Add(new Label
                {
                    Text = "No reports have been logged yet.",
                    Font = new Font("Segoe UI", 10f),
                    ForeColor = StudyHubTheme.TextMuted,
                    BackColor = Color.Transparent,
                    AutoSize = true,
                    Location = new Point(22, 30)
                });
                stack.Controls.Add(empty);
            }
            else
            {
                foreach (var report in allReports)
                    stack.Controls.Add(BuildReportQueueCard(report, contentWidth));
            }
        }

        ResumeLayout();
    }

    private Panel BuildReportQueueCard(Report report, int contentWidth)
    {
        var card = new TransparentPanel { Size = new Size(contentWidth, 126), Margin = new Padding(0, 0, 0, 14) };
        card.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 16, StudyHubTheme.CardWhite);

        var typeBadge = new Label
        {
            Text = report.TargetType == "Resource" ? "Reported Resource" : "Reported Comment",
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = StudyHubTheme.LinkPillBg,
            AutoSize = true,
            Padding = new Padding(10, 3, 10, 3),
            Location = new Point(22, 16)
        };
        StudyHubTheme.ApplyRoundedRegion(typeBadge, 8);

        Color statusBg = report.Status switch
        {
            "Pending" => Color.FromArgb(222, 230, 212),
            "Resolved" => StudyHubTheme.DangerBrick,
            _ => Color.FromArgb(196, 198, 196)
        };
        Color statusFg = report.Status == "Resolved" ? Color.White : StudyHubTheme.TextDark;
        string statusText = report.Status switch
        {
            "Pending" => "1 Pending Report",
            "Resolved" => "REMOVED",
            _ => "DISMISSED"
        };

        var statusBadge = new Label
        {
            Text = statusText,
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = statusFg,
            BackColor = statusBg,
            AutoSize = true,
            Padding = new Padding(10, 3, 10, 3),
            Location = new Point(164, 16)
        };
        StudyHubTheme.ApplyRoundedRegion(statusBadge, 8);

        var metaLbl = new Label
        {
            Text = $"Reported by {report.ReporterName} on {report.DateReported:MMM dd, yyyy}",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(304, 18)
        };

        int boxWidth = report.Status == "Pending" ? contentWidth - 310 : contentWidth - 220;
        var reasonBox = new TransparentPanel
        {
            Location = new Point(22, 48),
            Size = new Size(Math.Max(320, boxWidth), 60)
        };
        reasonBox.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, reasonBox.Width, reasonBox.Height), 8, StudyHubTheme.SoftFieldBg, StudyHubTheme.BorderSubtle);

        reasonBox.Controls.Add(new Label
        {
            Text = $"\"{report.TargetSummary}\"",
            Font = new Font("Georgia", 9f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = Color.Transparent,
            AutoEllipsis = true,
            Size = new Size(reasonBox.Width - 24, 20),
            Location = new Point(12, 8)
        });
        reasonBox.Controls.Add(new Label
        {
            Text = $"Reason: {report.Reason}",
            Font = new Font("Georgia", 8.5f),
            ForeColor = StudyHubTheme.TextMuted,
            BackColor = Color.Transparent,
            AutoEllipsis = true,
            Size = new Size(reasonBox.Width - 24, 20),
            Location = new Point(12, 31)
        });

        card.Controls.AddRange(new Control[] { typeBadge, statusBadge, metaLbl, reasonBox });

        if (report.Status == "Pending")
        {
            var dismissBtn = StudyHubTheme.CreateRoundedButton("Dismiss Report", StudyHubTheme.CardWhite, StudyHubTheme.TextDark, 8, new Font("Georgia", 8.5f), StudyHubTheme.BorderSubtle);
            dismissBtn.Size = new Size(118, 34);
            dismissBtn.Location = new Point(contentWidth - 266, 61);
            dismissBtn.Click += (_, _) =>
            {
                bool confirmed = ConfirmModal.ConfirmWithDim(
                    FindForm(),
                    "Dismiss Report",
                    $"Dismiss the report for \"{report.TargetSummary}\" without removing the content?",
                    confirmText: "Dismiss Report",
                    headerColor: StudyHubTheme.DeepSpaceSparkle,
                    confirmButtonColor: StudyHubTheme.MustardGreen);
                if (!confirmed)
                    return;

                _moderationService.DismissReport(report.ReportId);
                RenderView();
            };

            string removeText = report.TargetType == "Resource" ? "Remove Resource" : "Remove Comment";
            var removeBtn = StudyHubTheme.CreateRoundedButton(removeText, StudyHubTheme.DangerBrick, Color.White, 8, new Font("Georgia", 8.5f));
            removeBtn.Size = new Size(124, 34);
            removeBtn.Location = new Point(contentWidth - 142, 61);
            removeBtn.Click += (_, _) =>
            {
                bool isResourceReport = report.TargetType == "Resource";
                string dialogTitle = isResourceReport ? "Remove Reported Resource" : "Remove Reported Comment";
                string question = isResourceReport
                    ? $"Delete \"{report.TargetSummary}\" from StudyHub and close this report?"
                    : $"Delete this flagged comment (\"{report.TargetSummary}\") and close this report?";

                bool confirmed = ConfirmModal.ConfirmWithDim(
                    FindForm(),
                    dialogTitle,
                    question,
                    confirmText: removeText,
                    headerColor: StudyHubTheme.DangerBrick,
                    confirmButtonColor: StudyHubTheme.DangerBrick);
                if (!confirmed)
                    return;

                if (isResourceReport)
                    _moderationService.RemoveReportedResource(report.ReportId);
                else
                    _moderationService.RemoveReportedComment(report.ReportId);
                RenderView();
            };

            card.Controls.AddRange(new Control[] { dismissBtn, removeBtn });
        }
        else
        {
            card.Controls.Add(new Label
            {
                Text = "Action Completed",
                Font = new Font("Georgia", 9.5f, FontStyle.Italic),
                ForeColor = StudyHubTheme.MustardGreen,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(contentWidth - 154, 68)
            });
        }

        return card;
    }

    private Control BuildAdminResourcesGrid(List<Resource> resources, int contentWidth)
    {
        if (resources.Count == 0)
        {
            var emptyCard = new TransparentPanel { Size = new Size(contentWidth, 84) };
            emptyCard.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, emptyCard.Width, emptyCard.Height), 16, StudyHubTheme.CardWhite);
            emptyCard.Controls.Add(new Label
            {
                Text = "No study resources found.",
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
        var grid = new Panel { Size = new Size(contentWidth, totalRows * (rowHeight + 16)), BackColor = Color.Transparent };

        for (int i = 0; i < resources.Count; i++)
        {
            var res = resources[i];
            int commentCount = _commentService.GetCommentsByResource(res.ResourceId).Count;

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
                Text = $"By {res.AuthorName}\nShared on {res.DateUploaded:MMM dd, yyyy}",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = StudyHubTheme.TextMuted,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 148)
            };

            var commentPill = new Label
            {
                Text = $"{commentCount} {(commentCount == 1 ? "Comment" : "Comments")}",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = StudyHubTheme.TextDark,
                BackColor = StudyHubTheme.SoftFieldBg,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(88, 28),
                Location = new Point(cardWidth - 172, 156)
            };
            StudyHubTheme.ApplyRoundedRegion(commentPill, 8);

            var viewBtn = StudyHubTheme.CreateRoundedButton("View", StudyHubTheme.SidebarBottomTeal, Color.White, 8, new Font("Segoe UI", 8.5f, FontStyle.Bold));
            viewBtn.Size = new Size(62, 28);
            viewBtn.Location = new Point(cardWidth - 78, 156);
            viewBtn.Click += (_, _) =>
            {
                using var detailsModal = new ResourceDetailsModal(res, null, _resourceService, _commentService, _moderationService);
                detailsModal.ShowDialog(FindForm());
                RenderView();
            };

            card.Controls.AddRange(new Control[] { typePill, subjLbl, titleLbl, descLbl, authorLbl, commentPill, viewBtn });
            grid.Controls.Add(card);
        }

        return grid;
    }
}