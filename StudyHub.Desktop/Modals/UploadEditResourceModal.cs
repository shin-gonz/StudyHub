using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Modals;

public sealed class UploadEditResourceModal : Form
{
    private readonly Student _student;
    private readonly ResourceService _resourceService;
    private readonly Resource? _existingResource;
    private string _selectedType;
    private string _selectedPdfSourcePath = "";

    public UploadEditResourceModal(Student student, ResourceService resourceService, Resource? existingResource)
    {
        _student = student;
        _resourceService = resourceService;
        _existingResource = existingResource;
        _selectedType = existingResource?.ResourceType ?? "PDF";

        bool isEdit = existingResource != null;
        Text = isEdit ? "Edit Uploaded Resource" : "Upload Study Resource";
        Size = new Size(640, 560);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = StudyHubTheme.CardWhite;
        DoubleBuffered = true;
        StudyHubTheme.ApplyRoundedRegion(this, 18);

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = StudyHubTheme.DeepSpaceSparkle };
        header.Controls.Add(new Label
        {
            Text = isEdit ? "Edit Uploaded Resource" : "Upload Study Resource",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(24, 17)
        });
        Controls.Add(header);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 18, 26, 18), BackColor = StudyHubTheme.CardWhite };
        Controls.Add(body);
        body.BringToFront();

        var titleBox = UiHelpers.CreateLabeledInput(body, "RESOURCE TITLE", existingResource?.Title ?? "", 26, 16, 588, 36, "e.g., Data Structures & Asymptotic Analysis Notes");
        var subjBox = UiHelpers.CreateLabeledInput(body, "SUBJECT (FREE TEXT)", existingResource?.Subject ?? "", 26, 86, 282, 36, "e.g., Computer Science");
        var authorBox = UiHelpers.CreateLabeledInput(body, "AUTHOR NAME", existingResource?.AuthorName ?? student.GetFullName(), 332, 86, 282, 36, student.GetFullName());

        body.Controls.Add(new Label
        {
            Text = "RESOURCE TYPE",
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            AutoSize = true,
            Location = new Point(26, 156)
        });

        var pdfRadio = new TransparentPanel { Location = new Point(26, 178), Size = new Size(282, 42), Cursor = Cursors.Hand };
        var linkRadio = new TransparentPanel { Location = new Point(332, 178), Size = new Size(282, 42), Cursor = Cursors.Hand };
        var dynamicSlot = new Panel { Location = new Point(26, 232), Size = new Size(588, 86), BackColor = StudyHubTheme.CardWhite };

        var urlBox = new TextBox
        {
            Location = new Point(12, 9),
            Size = new Size(564, 22),
            BackColor = StudyHubTheme.SoftFieldBg,
            ForeColor = StudyHubTheme.TextDark,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            PlaceholderText = "https://example.edu/lecture-notes",
            Text = existingResource != null && existingResource.ResourceType == "Link" ? existingResource.FilePathOrUrl : ""
        };

        var chosenFileLbl = new Label
        {
            Text = "No file chosen",
            Font = new Font("Georgia", 9f),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = StudyHubTheme.SoftFieldBg,
            AutoEllipsis = true,
            Size = new Size(420, 22),
            Location = new Point(136, 11)
        };

        void RefreshTypeControls()
        {
            pdfRadio.Invalidate();
            linkRadio.Invalidate();
            dynamicSlot.Controls.Clear();

            if (_selectedType == "PDF")
            {
                dynamicSlot.Controls.Add(new Label
                {
                    Text = "SELECT PDF FILE (.PDF ONLY)",
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    ForeColor = StudyHubTheme.DeepSpaceSparkle,
                    AutoSize = true,
                    Location = new Point(0, 0)
                });

                var pickerBar = new TransparentPanel { Location = new Point(0, 20), Size = new Size(588, 42) };
                pickerBar.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, 588, 42), 8, StudyHubTheme.SoftFieldBg);

                var chooseBtn = StudyHubTheme.CreateRoundedButton("Choose File", Color.FromArgb(62, 92, 42), Color.White, 6, new Font("Georgia", 8.5f, FontStyle.Bold));
                chooseBtn.Size = new Size(106, 26);
                chooseBtn.Location = new Point(16, 8);
                chooseBtn.Click += (_, _) =>
                {
                    using var ofd = new OpenFileDialog { Filter = "PDF Documents (*.pdf)|*.pdf", Title = "Select a PDF Study Resource" };
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        _selectedPdfSourcePath = ofd.FileName;
                        chosenFileLbl.Text = Path.GetFileName(ofd.FileName);
                    }
                };
                pickerBar.Controls.AddRange(new Control[] { chooseBtn, chosenFileLbl });
                dynamicSlot.Controls.Add(pickerBar);

                string noteText = isEdit && existingResource!.ResourceType == "PDF"
                    ? $"Current file: {Path.GetFileName(existingResource.FilePathOrUrl)}"
                    : "Only PDF documents (.pdf) are supported.";
                dynamicSlot.Controls.Add(new Label
                {
                    Text = noteText,
                    Font = new Font("Georgia", 8.5f),
                    ForeColor = StudyHubTheme.TextDark,
                    AutoSize = true,
                    Location = new Point(0, 66)
                });
            }
            else
            {
                dynamicSlot.Controls.Add(new Label
                {
                    Text = "EXTERNAL LEARNING URL",
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    ForeColor = StudyHubTheme.DeepSpaceSparkle,
                    AutoSize = true,
                    Location = new Point(0, 0)
                });

                var urlPill = new TransparentPanel { Location = new Point(0, 22), Size = new Size(588, 40) };
                urlPill.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, 588, 40), 8, StudyHubTheme.SoftFieldBg);
                urlPill.Controls.Add(urlBox);
                dynamicSlot.Controls.Add(urlPill);
            }
        }

        pdfRadio.Paint += (_, e) => DrawRadioOption(e.Graphics, "PDF File (.pdf)", _selectedType == "PDF");
        pdfRadio.Click += (_, _) => { if (!isEdit) { _selectedType = "PDF"; RefreshTypeControls(); } };
        linkRadio.Paint += (_, e) => DrawRadioOption(e.Graphics, "External Learning Link", _selectedType == "Link");
        linkRadio.Click += (_, _) => { if (!isEdit) { _selectedType = "Link"; RefreshTypeControls(); } };

        body.Controls.AddRange(new Control[] { pdfRadio, linkRadio, dynamicSlot });
        RefreshTypeControls();

        var descBox = UiHelpers.CreateLabeledInput(body, "DESCRIPTION", existingResource?.Description ?? "", 26, 326, 588, 66,
            "Describe the contents and topic covered in this study resource...", multiline: true);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = StudyHubTheme.SoftFieldBg };
        var cancelBtn = StudyHubTheme.CreateRoundedButton("Cancel", Color.White, StudyHubTheme.TextDark, 8, new Font("Georgia", 9.5f), StudyHubTheme.BorderSubtle);
        cancelBtn.Size = new Size(106, 36);
        cancelBtn.Location = new Point(Width - 294, 14);
        cancelBtn.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        var submitBtn = StudyHubTheme.CreateRoundedButton(isEdit ? "Save Changes" : "Publish Resource", Color.FromArgb(62, 92, 42), Color.White, 8, new Font("Georgia", 9.5f));
        submitBtn.Size = new Size(154, 36);
        submitBtn.Location = new Point(Width - 176, 14);
        submitBtn.Click += (_, _) => SaveResource(titleBox.Text, subjBox.Text, authorBox.Text, descBox.Text, urlBox.Text);

        footer.Controls.AddRange(new Control[] { cancelBtn, submitBtn });
        Controls.Add(footer);
    }

    private static void DrawRadioOption(Graphics g, string label, bool active)
    {
        StudyHubTheme.DrawRoundedCard(g, new Rectangle(0, 0, 282, 42), 8, StudyHubTheme.SoftFieldBg, active ? StudyHubTheme.TextDark : null);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(StudyHubTheme.TextDark, 1.5f);
        g.DrawEllipse(pen, 18, 13, 15, 15);
        if (active)
        {
            using var b = new SolidBrush(StudyHubTheme.TextDark);
            g.FillEllipse(b, 22, 17, 7, 7);
        }
        TextRenderer.DrawText(g, label, new Font("Georgia", 9.5f, FontStyle.Bold),
            new Rectangle(44, 0, 220, 42), StudyHubTheme.TextDark, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void SaveResource(string title, string subject, string author, string description, string url)
    {
        if (new[] { title, subject, author, description }.Any(string.IsNullOrWhiteSpace))
        {
            MessageBox.Show("Please fill in Title, Subject, Author Name, and Description.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            string finalLocation;
            if (_selectedType == "PDF")
            {
                if (!string.IsNullOrWhiteSpace(_selectedPdfSourcePath))
                    finalLocation = SecurityHelper.StorePdfSafely(_selectedPdfSourcePath);
                else if (_existingResource != null)
                    finalLocation = _existingResource.FilePathOrUrl;
                else
                {
                    MessageBox.Show("Please choose a valid .pdf file to upload.", "PDF Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                if (!SecurityHelper.IsSafeHttpUrl(url.Trim()))
                {
                    MessageBox.Show("Please enter a valid http:// or https:// URL.", "Invalid URL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                finalLocation = url.Trim();
            }

            bool isEdit = _existingResource != null;
            bool confirmed = ConfirmModal.ConfirmWithDim(
                this,
                isEdit ? "Save Resource Changes" : "Publish Study Resource",
                isEdit
                    ? $"Save changes to \"{title.Trim()}\"?"
                    : $"Publish \"{title.Trim()}\" to the StudyHub community?",
                confirmText: isEdit ? "Save Changes" : "Publish",
                headerColor: StudyHubTheme.DeepSpaceSparkle,
                confirmButtonColor: StudyHubTheme.PhthaloGreen);

            if (!confirmed)
                return;

            if (_existingResource != null)
            {
                _existingResource.Update(title, description, subject, author, finalLocation);
                _resourceService.UpdateResource(_existingResource);
            }
            else
            {
                _resourceService.UploadResource(_student.GetUserId(), title, description, subject, author, _selectedType, finalLocation);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Upload Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}