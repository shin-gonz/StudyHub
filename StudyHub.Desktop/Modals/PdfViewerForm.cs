using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using StudyHub.Services;
using StudyHub.Desktop.Theme;

namespace StudyHub.Desktop.Modals;

public sealed class PdfViewerForm : Form
{
    private readonly string _pdfPath;
    private readonly string _resourceTitle;
    private readonly LibreOfficePdfViewerService _viewerService = new();
    private readonly FlowLayoutPanel _pageContainer;
    private readonly Label _statusLabel;
    private readonly List<Image> _loadedImages = new();
    private readonly bool _hasLibreOffice;
    private string? _tempDir;
    private float _zoom = 1.0f;

    public PdfViewerForm(string resourceTitle, string pdfPath)
    {
        _resourceTitle = resourceTitle;
        _pdfPath = pdfPath;
        _hasLibreOffice = _viewerService.IsLibreOfficeAvailable();

        Text = $"StudyHub PDF Viewer — {resourceTitle}";
        Size = new Size(1020, 780);
        MinimumSize = new Size(800, 600);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = StudyHubTheme.CanvasBg;
        DoubleBuffered = true;

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = StudyHubTheme.DeepSpaceSparkle,
            Padding = new Padding(18, 10, 18, 10)
        };

        var titleLbl = new Label
        {
            Text = $"PDF Document: {_resourceTitle}",
            Font = new Font("Georgia", 12f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(18, 17)
        };

        var zoomOutBtn = StudyHubTheme.CreateRoundedButton("− Zoom", StudyHubTheme.CardWhite, StudyHubTheme.TextDark, 8, new Font("Segoe UI", 9f, FontStyle.Bold));
        zoomOutBtn.Size = new Size(82, 34);
        zoomOutBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        zoomOutBtn.Enabled = _hasLibreOffice;
        zoomOutBtn.Click += (_, _) => AdjustZoom(-0.15f);

        var zoomInBtn = StudyHubTheme.CreateRoundedButton("+ Zoom", StudyHubTheme.CardWhite, StudyHubTheme.TextDark, 8, new Font("Segoe UI", 9f, FontStyle.Bold));
        zoomInBtn.Size = new Size(82, 34);
        zoomInBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        zoomInBtn.Enabled = _hasLibreOffice;
        zoomInBtn.Click += (_, _) => AdjustZoom(0.15f);

        string extBtnText = _hasLibreOffice ? "Open in LibreOffice" : "Open with Default Viewer";
        var openExternalBtn = StudyHubTheme.CreateRoundedButton(extBtnText, StudyHubTheme.BrightLimeBtn, Color.White, 8, new Font("Segoe UI", 9f, FontStyle.Bold));
        openExternalBtn.Size = new Size(184, 34);
        openExternalBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        openExternalBtn.Click += (_, _) => OpenExternally();

        void PositionTopBarButtons()
        {
            openExternalBtn.Location = new Point(topBar.Width - 204, 12);
            zoomInBtn.Location = new Point(openExternalBtn.Left - 90, 12);
            zoomOutBtn.Location = new Point(zoomInBtn.Left - 90, 12);
        }
        PositionTopBarButtons();
        topBar.Resize += (_, _) => PositionTopBarButtons();

        topBar.Controls.AddRange(new Control[] { titleLbl, zoomOutBtn, zoomInBtn, openExternalBtn });
        Controls.Add(topBar);

        var bottomBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 54,
            BackColor = StudyHubTheme.CardWhite
        };

        var closeBtn = StudyHubTheme.CreateRoundedButton("Close", StudyHubTheme.DeepSpaceSparkle, Color.White, 8, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        closeBtn.Size = new Size(92, 34);
        closeBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        closeBtn.Location = new Point(bottomBar.Width - 112, 10);
        closeBtn.Click += (_, _) => Close();
        bottomBar.Resize += (_, _) => closeBtn.Left = bottomBar.Width - 112;
        bottomBar.Controls.Add(closeBtn);
        Controls.Add(bottomBar);

        _pageContainer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.FromArgb(62, 68, 65),
            Padding = new Padding(24)
        };
        Controls.Add(_pageContainer);
        _pageContainer.BringToFront();

        _statusLabel = new Label
        {
            Text = _hasLibreOffice
                ? "Rendering PDF via LibreOffice..."
                : "LibreOffice is not installed on this PC.",
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Margin = new Padding(20)
        };
        _pageContainer.Controls.Add(_statusLabel);

        Shown += async (_, _) => await LoadDocumentAsync();
        FormClosed += (_, _) => CleanupResources();
    }

    private void OpenExternally()
    {
        try
        {
            _viewerService.OpenInLibreOfficeOrDefault(_pdfPath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "PDF Viewer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowFallbackPanel(string message)
    {
        _pageContainer.SuspendLayout();
        _pageContainer.Controls.Clear();

        var card = new TransparentPanel
        {
            Size = new Size(540, 210),
            Margin = new Padding(20)
        };
        card.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(
            e.Graphics,
            new Rectangle(0, 0, card.Width, card.Height),
            16,
            StudyHubTheme.CardWhite,
            StudyHubTheme.BorderSubtle);

        card.Controls.Add(new Label
        {
            Text = "External Viewer Required",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = StudyHubTheme.PhthaloGreen,
            AutoSize = true,
            Location = new Point(28, 24)
        });

        card.Controls.Add(new Label
        {
            Text = message,
            Font = new Font("Segoe UI", 9.8f),
            ForeColor = StudyHubTheme.TextDark,
            Size = new Size(card.Width - 56, 70),
            Location = new Point(28, 58)
        });

        var openBtn = StudyHubTheme.CreateRoundedButton(
            "Open with Default PDF Viewer",
            StudyHubTheme.PhthaloGreen,
            Color.White,
            8,
            new Font("Segoe UI", 9.5f, FontStyle.Bold));
        openBtn.Size = new Size(236, 38);
        openBtn.Location = new Point(28, 142);
        openBtn.Click += (_, _) =>
        {
            try
            {
                _viewerService.OpenWithDefaultViewer(_pdfPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Unable to Open File", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        card.Controls.Add(openBtn);
        _pageContainer.Controls.Add(card);
        _pageContainer.ResumeLayout();
    }

    private async System.Threading.Tasks.Task LoadDocumentAsync()
    {
        if (!File.Exists(_pdfPath))
        {
            ShowFallbackPanel("This PDF file could not be found on disk. It may have been moved or deleted.");
            return;
        }

        if (!_hasLibreOffice)
        {
            ShowFallbackPanel(
                "LibreOffice was not detected on this PC, so built-in preview is unavailable.\n" +
                "StudyHub still works normally — click below to open this document in your default PDF viewer (e.g., Edge, Chrome, or Adobe Reader).");
            return;
        }

        try
        {
            var (imagePaths, tempDir) = await _viewerService.RenderPdfToImagesAsync(_pdfPath);
            _tempDir = tempDir;

            foreach (string imgPath in imagePaths)
            {
                using var fs = new FileStream(imgPath, FileMode.Open, FileAccess.Read);
                _loadedImages.Add(Image.FromStream(fs));
            }
            RenderPages();
        }
        catch (Exception ex)
        {
            ShowFallbackPanel(
                $"LibreOffice could not render the preview inside the app:\n{ex.Message}\n\n" +
                "You can still open the file using your default PDF viewer below.");
        }
    }

    private void AdjustZoom(float delta)
    {
        _zoom = Math.Clamp(_zoom + delta, 0.5f, 2.2f);
        RenderPages();
    }

    private void RenderPages()
    {
        if (_loadedImages.Count == 0) return;

        _pageContainer.SuspendLayout();
        _pageContainer.Controls.Clear();

        int targetBaseWidth = Math.Max(640, (int)((_pageContainer.ClientSize.Width - 80) * _zoom));

        for (int i = 0; i < _loadedImages.Count; i++)
        {
            Image img = _loadedImages[i];
            float ratio = (float)img.Height / img.Width;
            int w = targetBaseWidth;
            int h = (int)(w * ratio);

            var pageBox = new PictureBox
            {
                Image = img,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(w, h),
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, 18)
            };
            _pageContainer.Controls.Add(pageBox);
        }

        _pageContainer.ResumeLayout();
    }

    private void CleanupResources()
    {
        foreach (var img in _loadedImages)
            img.Dispose();
        _loadedImages.Clear();

        if (!string.IsNullOrWhiteSpace(_tempDir) && Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); }
            catch { /* ignore OS lock */ }
        }
    }
}