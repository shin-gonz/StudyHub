using System.Drawing;
using System.Windows.Forms;
using StudyHub.Desktop.Theme;

namespace StudyHub.Desktop.Modals;

public sealed class ConfirmModal : Form
{
    public ConfirmModal(
        string title,
        string message,
        string confirmText = "Confirm",
        Color? headerColor = null,
        Color? confirmButtonColor = null)
    {
        Color topColor = headerColor ?? StudyHubTheme.DangerBrick;
        Color actionColor = confirmButtonColor ?? StudyHubTheme.DangerBrick;

        Text = title;
        Size = new Size(460, 255);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        BackColor = StudyHubTheme.CardWhite;
        DoubleBuffered = true;
        StudyHubTheme.ApplyRoundedRegion(this, 16);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 54,
            BackColor = topColor
        };
        header.Controls.Add(new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(22, 15)
        });
        Controls.Add(header);

        var messageLabel = new Label
        {
            Text = message,
            Font = new Font("Segoe UI", 10.5f),
            ForeColor = StudyHubTheme.TextDark,
            BackColor = Color.Transparent,
            Location = new Point(28, 76),
            Size = new Size(Width - 56, 78)
        };
        Controls.Add(messageLabel);

        var divider = new Panel
        {
            Location = new Point(28, 164),
            Size = new Size(Width - 56, 1),
            BackColor = StudyHubTheme.BorderSubtle
        };
        Controls.Add(divider);

        var cancelBtn = StudyHubTheme.CreateRoundedButton(
            "Cancel",
            Color.FromArgb(236, 239, 238),
            StudyHubTheme.TextDark,
            8,
            new Font("Segoe UI", 9.5f, FontStyle.Bold),
            StudyHubTheme.BorderSubtle);
        cancelBtn.Size = new Size(92, 36);
        cancelBtn.Location = new Point(Width - 236, 188);
        cancelBtn.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };
        Controls.Add(cancelBtn);

        var confirmBtn = StudyHubTheme.CreateRoundedButton(
            confirmText,
            actionColor,
            Color.White,
            8,
            new Font("Segoe UI", 9.5f, FontStyle.Bold));
        confirmBtn.Size = new Size(134, 36);
        confirmBtn.Location = new Point(Width - 134, 188);
        confirmBtn.Click += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };
        Controls.Add(confirmBtn);

        AcceptButton = confirmBtn;
        CancelButton = cancelBtn;
    }

    public static bool Show(
        IWin32Window? owner,
        string title,
        string message,
        string confirmText = "Confirm",
        Color? headerColor = null,
        Color? confirmButtonColor = null)
    {
        using var modal = new ConfirmModal(title, message, confirmText, headerColor, confirmButtonColor);
        return modal.ShowDialog(owner) == DialogResult.OK;
    }

    public static bool ConfirmWithDim(
        Form? owner,
        string title,
        string message,
        string confirmText = "Confirm",
        Color? headerColor = null,
        Color? confirmButtonColor = null)
    {
        if (owner == null)
            return Show(null, title, message, confirmText, headerColor, confirmButtonColor);

        using var dim = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Bounds = owner.Bounds,
            BackColor = Color.Black,
            Opacity = 0.45,
            Owner = owner
        };

        dim.Show();
        try
        {
            return Show(dim, title, message, confirmText, headerColor, confirmButtonColor);
        }
        finally
        {
            dim.Close();
        }
    }
}