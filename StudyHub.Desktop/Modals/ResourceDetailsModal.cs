using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Modals;

public sealed class ResourceDetailsModal : Form
{
    private Resource _resource;
    private readonly Student? _student;
    private readonly ResourceService _resourceService;
    private readonly CommentService _commentService;
    private readonly ModerationService _moderationService;

    public ResourceDetailsModal(
        Resource resource,
        Student? student,
        ResourceService resourceService,
        CommentService commentService,
        ModerationService moderationService)
    {
        _resource = resource;
        _student = student;
        _resourceService = resourceService;
        _commentService = commentService;
        _moderationService = moderationService;

        if (_student != null)
        {
            _student.AddToRecentlyViewed(_resource.ResourceId);
            _resourceService.RecordView(_student.GetUserId(), _resource.ResourceId);
        }

        Text = _resource.Title;
        Size = new Size(720, 620);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = StudyHubTheme.CardWhite;
        DoubleBuffered = true;
        StudyHubTheme.ApplyRoundedRegion(this, 18);

        RenderModal();
    }

    private void RenderModal()
    {
        SuspendLayout();
        Controls.Clear();

        var fresh = _resourceService.GetById(_resource.ResourceId);
        if (fresh == null)
        {
            Close();
            return;
        }
        _resource = fresh;

        bool isAdmin = _student == null;
        bool isOwner = _student != null && _resource.IsOwnedBy(_student.GetUserId());
        bool isPdf = _resource.ResourceType.Equals("PDF", StringComparison.OrdinalIgnoreCase);

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = StudyHubTheme.DeepSpaceSparkle };
        var typeTag = new Label
        {
            Text = isAdmin ? (isPdf ? "PDF File" : "External Link") : (isPdf ? "PDF" : "Link"),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = StudyHubTheme.LinkPillBg,
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            Location = new Point(22, 16)
        };
        StudyHubTheme.ApplyRoundedRegion(typeTag, 8);

        var titleLbl = new Label
        {
            Text = _resource.Title,
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoEllipsis = true,
            Size = new Size(Width - typeTag.Right - 36, 26),
            Location = new Point(typeTag.Right + 12, 16)
        };
        header.Controls.AddRange(new Control[] { typeTag, titleLbl });
        Controls.Add(header);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 58, BackColor = StudyHubTheme.CardWhite };
        if (_student != null)
        {
            bool isBookmarked = _resourceService.GetBookmarkedResources(_student.GetUserId())
                .Any(b => b.ResourceId == _resource.ResourceId);
            var bmBtn = StudyHubTheme.CreateRoundedButton(
                isBookmarked ? "Bookmarked ✓" : "☆ Bookmark Resource",
                isBookmarked ? StudyHubTheme.MustardGreen : Color.White,
                isBookmarked ? Color.White : StudyHubTheme.TextDark,
                8,
                new Font("Segoe UI", 9f, FontStyle.Bold),
                isBookmarked ? null : StudyHubTheme.BorderSubtle);
            bmBtn.Size = new Size(164, 34);
            bmBtn.Location = new Point(24, 12);
            bmBtn.Click += (_, _) =>
            {
                _resourceService.ToggleBookmark(_student.GetUserId(), _resource.ResourceId);
                RenderModal();
            };
            footer.Controls.Add(bmBtn);
        }

        var closeBtn = StudyHubTheme.CreateRoundedButton("Close", StudyHubTheme.DeepSpaceSparkle, Color.White, 8, new Font("Segoe UI", 9f, FontStyle.Bold));
        closeBtn.Size = new Size(76, 34);
        closeBtn.Location = new Point(Width - 100, 12);
        closeBtn.Click += (_, _) => Close();
        footer.Controls.Add(closeBtn);
        Controls.Add(footer);

        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24, 14, 24, 14), BackColor = StudyHubTheme.CardWhite };
        Controls.Add(body);
        body.BringToFront();

        body.Controls.Add(new Label
        {
            Text = $"Subject: {_resource.Subject}",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            AutoSize = true,
            Location = new Point(24, 14)
        });
        body.Controls.Add(new Label
        {
            Text = $"Author: {_resource.AuthorName} • Uploaded on {_resource.DateUploaded:MMM dd, yyyy}",
            Font = new Font("Segoe UI", 8.8f),
            ForeColor = StudyHubTheme.TextMuted,
            AutoSize = true,
            Location = new Point(24, 34)
        });

        if (isAdmin)
        {
            var adminRemoveBtn = StudyHubTheme.CreateRoundedButton("Remove Resource", StudyHubTheme.MustardGreen, Color.White, 8, new Font("Segoe UI", 8.5f, FontStyle.Bold));
            adminRemoveBtn.Size = new Size(146, 32);
            adminRemoveBtn.Location = new Point(Width - 174, 16);
            adminRemoveBtn.Click += (_, _) =>
            {
                bool confirmed = ConfirmModal.ConfirmWithDim(
                    this,
                    "Remove Resource",
                    $"Remove \"{_resource.Title}\" from the platform?",
                    confirmText: "Remove Resource",
                    headerColor: StudyHubTheme.DangerBrick,
                    confirmButtonColor: StudyHubTheme.DangerBrick);
                if (confirmed)
                {
                    _resourceService.DeleteResource(_resource.ResourceId);
                    Close();
                }
            };
            body.Controls.Add(adminRemoveBtn);
        }
        else if (isOwner && _student != null)
        {
            var delBtn = StudyHubTheme.CreateRoundedButton("Delete", Color.White, StudyHubTheme.TextDark, 8, new Font("Segoe UI", 8.5f, FontStyle.Bold), StudyHubTheme.BorderSubtle);
            delBtn.Size = new Size(64, 28);
            delBtn.Location = new Point(Width - 150, 18);
            delBtn.Click += (_, _) =>
            {
                bool confirmed = ConfirmModal.ConfirmWithDim(
                    this,
                    "Delete Uploaded Resource",
                    $"Delete \"{_resource.Title}\" from your uploads?",
                    confirmText: "Delete Resource",
                    headerColor: StudyHubTheme.DangerBrick,
                    confirmButtonColor: StudyHubTheme.DangerBrick);
                if (confirmed)
                {
                    _resourceService.DeleteResource(_resource.ResourceId);
                    Close();
                }
            };

            var editBtn = StudyHubTheme.CreateRoundedButton("Edit", StudyHubTheme.MustardGreen, Color.White, 8, new Font("Segoe UI", 8.5f, FontStyle.Bold));
            editBtn.Size = new Size(56, 28);
            editBtn.Location = new Point(Width - 80, 18);
            editBtn.Click += (_, _) =>
            {
                using var editModal = new UploadEditResourceModal(_student, _resourceService, _resource);
                if (editModal.ShowDialog(this) == DialogResult.OK)
                    RenderModal();
            };
            body.Controls.AddRange(new Control[] { delBtn, editBtn });
        }
        else if (_student != null)
        {
            var reportBtn = StudyHubTheme.CreateRoundedButton("Report", StudyHubTheme.DangerBrick, Color.White, 8, new Font("Segoe UI", 8.5f, FontStyle.Bold));
            reportBtn.Size = new Size(68, 28);
            reportBtn.Location = new Point(Width - 96, 18);
            reportBtn.Click += (_, _) => SubmitReport(_resource.ResourceId, "Resource", _resource.Title);
            body.Controls.Add(reportBtn);
        }

        var descCard = new TransparentPanel { Location = new Point(24, 66), Size = new Size(Width - 52, 168) };
        descCard.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, descCard.Width, descCard.Height), 12, StudyHubTheme.CardWhite, StudyHubTheme.BorderSubtle);
        descCard.Controls.Add(new Label
        {
            Text = "RESOURCE DESCRIPTION",
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            AutoSize = true,
            Location = new Point(16, 14)
        });
        descCard.Controls.Add(new Label
        {
            Text = _resource.Description,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = StudyHubTheme.TextDark,
            Size = new Size(descCard.Width - 32, 48),
            Location = new Point(16, 36)
        });

        var fileBar = new TransparentPanel { Location = new Point(16, 94), Size = new Size(descCard.Width - 32, 56) };
        fileBar.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, fileBar.Width, fileBar.Height), 10, Color.White, StudyHubTheme.BorderSubtle);
        fileBar.Controls.Add(new Label
        {
            Text = isPdf ? "LOCAL DESKTOP PDF DOCUMENT" : "EXTERNAL LEARNING RESOURCE URL",
            Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            AutoSize = true,
            Location = new Point(14, 9)
        });
        fileBar.Controls.Add(new Label
        {
            Text = isPdf ? Path.GetFileName(_resource.FilePathOrUrl) : _resource.FilePathOrUrl,
            Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.TextDark,
            AutoEllipsis = true,
            Size = new Size(fileBar.Width - 200, 20),
            Location = new Point(14, 28)
        });

        var openDocBtn = StudyHubTheme.CreateRoundedButton(
            isPdf ? "View PDF Document" : "Open External Link",
            StudyHubTheme.PhthaloGreen,
            Color.White,
            8,
            new Font("Segoe UI", 8.5f, FontStyle.Bold));
        openDocBtn.Size = new Size(156, 34);
        openDocBtn.Location = new Point(fileBar.Width - 170, 11);
        openDocBtn.Click += (_, _) =>
        {
            if (isPdf)
            {
                using var pdfViewer = new PdfViewerForm(_resource.Title, _resource.FilePathOrUrl);
                pdfViewer.ShowDialog(this);
            }
            else
            {
                if (!SecurityHelper.IsSafeHttpUrl(_resource.FilePathOrUrl))
                {
                    MessageBox.Show("Blocked unsafe URL scheme.", "Security Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Process.Start(new ProcessStartInfo { FileName = _resource.FilePathOrUrl, UseShellExecute = true });
            }
        };
        fileBar.Controls.Add(openDocBtn);
        descCard.Controls.Add(fileBar);
        body.Controls.Add(descCard);

        var comments = _commentService.GetCommentsByResource(_resource.ResourceId);
        int y = 250;
        body.Controls.Add(new Label
        {
            Text = $"Resource Discussion ({comments.Count})",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = StudyHubTheme.PhthaloGreen,
            AutoSize = true,
            Location = new Point(24, y)
        });
        y += 28;

        if (_student != null)
        {
            var inputPill = new TransparentPanel { Location = new Point(24, y), Size = new Size(Width - 144, 38) };
            inputPill.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, inputPill.Width, 38), 8, StudyHubTheme.SoftFieldBg);
            var commentInput = new TextBox
            {
                Location = new Point(12, 10),
                Size = new Size(inputPill.Width - 24, 20),
                BackColor = StudyHubTheme.SoftFieldBg,
                ForeColor = StudyHubTheme.TextDark,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f),
                PlaceholderText = "Write a comment or study note about this resource..."
            };
            inputPill.Controls.Add(commentInput);

            var postBtn = StudyHubTheme.CreateRoundedButton("Post", StudyHubTheme.PhthaloGreen, Color.White, 8, new Font("Segoe UI", 9f, FontStyle.Bold));
            postBtn.Size = new Size(80, 38);
            postBtn.Location = new Point(Width - 110, y);
            postBtn.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(commentInput.Text)) return;
                _commentService.AddComment(_resource.ResourceId, _student.GetUserId(), commentInput.Text.Trim());
                RenderModal();
            };
            body.Controls.AddRange(new Control[] { inputPill, postBtn });
            y += 50;
        }

        foreach (var c in comments)
        {
            var cCard = new TransparentPanel { Location = new Point(24, y), Size = new Size(Width - 52, 68) };
            cCard.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, cCard.Width, cCard.Height), 10, StudyHubTheme.SoftFieldBg, StudyHubTheme.BorderSubtle);
            cCard.Controls.Add(new Label
            {
                Text = $"{c.StudentName}  •  {c.DatePosted:MMM dd, yyyy}",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = StudyHubTheme.PhthaloGreen,
                AutoSize = true,
                Location = new Point(14, 10)
            });
            cCard.Controls.Add(new Label
            {
                Text = c.Content,
                Font = new Font("Segoe UI", 9f),
                ForeColor = StudyHubTheme.TextDark,
                Size = new Size(cCard.Width - 28, 32),
                Location = new Point(14, 30)
            });

            if (isAdmin)
            {
                var removeCLbl = new Label
                {
                    Text = "Remove",
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = StudyHubTheme.MustardGreen,
                    AutoSize = true,
                    Cursor = Cursors.Hand,
                    Location = new Point(cCard.Width - 68, 10)
                };
                removeCLbl.Click += (_, _) =>
                {
                    bool confirmed = ConfirmModal.ConfirmWithDim(
                        this,
                        "Remove Comment",
                        $"Remove this comment by {c.StudentName}?",
                        confirmText: "Remove Comment",
                        headerColor: StudyHubTheme.DangerBrick,
                        confirmButtonColor: StudyHubTheme.DangerBrick);
                    if (!confirmed) return;

                    _commentService.DeleteComment(c.CommentId);
                    RenderModal();
                };
                cCard.Controls.Add(removeCLbl);
            }
            else if (_student != null && c.StudentId == _student.GetUserId())
            {
                var editCLbl = new Label
                {
                    Text = "Edit",
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = StudyHubTheme.DeepSpaceSparkle,
                    AutoSize = true,
                    Cursor = Cursors.Hand,
                    Location = new Point(cCard.Width - 88, 10)
                };
                editCLbl.Click += (_, _) =>
                {
                    string? updated = UiHelpers.PromptSingleInput("Edit Comment", "Update your comment:", c.Content);
                    if (string.IsNullOrWhiteSpace(updated)) return;

                    bool confirmed = ConfirmModal.ConfirmWithDim(
                        this,
                        "Save Comment Edit",
                        "Update this comment with your new text?",
                        confirmText: "Save Changes",
                        headerColor: StudyHubTheme.DeepSpaceSparkle,
                        confirmButtonColor: StudyHubTheme.PhthaloGreen);
                    if (!confirmed) return;

                    _commentService.EditComment(c.CommentId, _student.GetUserId(), updated.Trim());
                    RenderModal();
                };

                var delCLbl = new Label
                {
                    Text = "Delete",
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = StudyHubTheme.DangerBrick,
                    AutoSize = true,
                    Cursor = Cursors.Hand,
                    Location = new Point(cCard.Width - 52, 10)
                };
                delCLbl.Click += (_, _) =>
                {
                    bool confirmed = ConfirmModal.ConfirmWithDim(
                        this,
                        "Delete Comment",
                        "Are you sure you want to delete your comment?",
                        confirmText: "Delete Comment",
                        headerColor: StudyHubTheme.DangerBrick,
                        confirmButtonColor: StudyHubTheme.DangerBrick);
                    if (!confirmed) return;

                    _commentService.DeleteComment(c.CommentId, _student.GetUserId());
                    RenderModal();
                };
                cCard.Controls.AddRange(new Control[] { editCLbl, delCLbl });
            }
            else if (_student != null)
            {
                var repCLbl = new Label
                {
                    Text = "Report",
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = StudyHubTheme.DangerBrick,
                    AutoSize = true,
                    Cursor = Cursors.Hand,
                    Location = new Point(cCard.Width - 54, 10)
                };
                repCLbl.Click += (_, _) => SubmitReport(c.CommentId, "Comment", c.Content);
                cCard.Controls.Add(repCLbl);
            }

            body.Controls.Add(cCard);
            y += 78;
        }

        ResumeLayout();
    }

    private void SubmitReport(int targetId, string targetType, string targetSummary)
    {
        if (_student == null) return;
        string? reason = UiHelpers.PromptSingleInput($"Report {targetType}", "Please state why this content should be reviewed:", "");
        if (string.IsNullOrWhiteSpace(reason)) return;

        bool confirmed = ConfirmModal.ConfirmWithDim(
            this,
            $"Submit {targetType} Report",
            $"Send this {targetType.ToLowerInvariant()} report to the administrator queue?",
            confirmText: "Submit Report",
            headerColor: StudyHubTheme.DangerBrick,
            confirmButtonColor: StudyHubTheme.DangerBrick);
        if (!confirmed) return;

        _moderationService.SubmitReport(_student.GetUserId(), targetId, targetType, reason, targetSummary);
        MessageBox.Show("Thank you. Your report has been submitted to the administrator queue.", "Report Submitted", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}