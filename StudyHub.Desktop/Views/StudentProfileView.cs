using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Views;

public sealed class StudentProfileView : UserControl
{
    private readonly Student _student;
    private readonly AuthenticationService _authService;

    public StudentProfileView(Student student, AuthenticationService authService)
    {
        _student = student;
        _authService = authService;

        Dock = DockStyle.Fill;
        AutoScroll = true;
        BackColor = StudyHubTheme.CanvasBg;
        DoubleBuffered = true;

        Resize += (_, _) => RenderView();
        RenderView();
    }

    private void RenderView()
    {
        SuspendLayout();
        Controls.Clear();

        int scrollbarBuffer = SystemInformation.VerticalScrollBarWidth + 4;
        int contentWidth = Math.Max(680, ClientSize.Width - 72 - scrollbarBuffer);

        var card = new TransparentPanel
        {
            Location = new Point(36, 24),
            Size = new Size(contentWidth, 390)
        };
        card.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 18, StudyHubTheme.CardWhite);
            using var pen = new Pen(StudyHubTheme.BorderSubtle, 1f);
            e.Graphics.DrawLine(pen, 34, 114, card.Width - 34, 114);
        };

        string initials = string.Concat(_student.GetFullName()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(s => char.ToUpperInvariant(s[0])));
        if (string.IsNullOrEmpty(initials)) initials = "SH";

        var avatar = new TransparentPanel { Location = new Point(34, 28), Size = new Size(64, 64) };
        avatar.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, 64, 64), 12, StudyHubTheme.PhthaloGreen);
            TextRenderer.DrawText(e.Graphics, initials, new Font("Segoe UI", 17f, FontStyle.Bold),
                new Rectangle(0, 0, 64, 64), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        var heading = new Label
        {
            Text = "Student Profile Management",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = StudyHubTheme.PhthaloGreen,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(114, 34)
        };

        var subEmail = new Label
        {
            Text = $"{_student.GetEmail()} • Role: Student",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(114, 64)
        };

        int fieldWidth = contentWidth - 68;
        var nameBox = UiHelpers.CreateLabeledInput(card, "USERNAME", _student.GetFullName(), 34, 134, fieldWidth, 38);

        int halfW = (fieldWidth - 20) / 2;
        var courseBox = UiHelpers.CreateLabeledInput(card, "COURSE / PROGRAM", _student.Course, 34, 214, halfW, 38);

        var yearLbl = new Label
        {
            Text = "YEAR LEVEL",
            Font = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(34 + halfW + 20, 214)
        };
        var yearCombo = new ComboBox
        {
            Location = new Point(34 + halfW + 20, 234),
            Size = new Size(halfW, 38),
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = StudyHubTheme.SoftFieldBg,
            ForeColor = StudyHubTheme.TextDark,
            Font = new Font("Segoe UI", 9.5f)
        };
        yearCombo.Items.AddRange(new object[] { "1st Year", "2nd Year", "3rd Year", "4th Year", "5th Year" });
        yearCombo.SelectedItem = yearCombo.Items.Contains(_student.YearLevel) ? _student.YearLevel : "1st Year";

        var saveBtn = StudyHubTheme.CreateRoundedButton("Save Profile Changes", StudyHubTheme.PhthaloGreen, Color.White, 10, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        saveBtn.Size = new Size(190, 42);
        saveBtn.Location = new Point(contentWidth - 224, 314);
        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text))
            {
                MessageBox.Show("Username cannot be empty.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _student.UpdateProfile(nameBox.Text.Trim(), courseBox.Text.Trim(), yearCombo.SelectedItem?.ToString() ?? "1st Year");
            _authService.UpdateStudentProfile(_student);
            MessageBox.Show("Profile updated successfully!", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RenderView();
        };

        card.Controls.AddRange(new Control[] { avatar, heading, subEmail, yearLbl, yearCombo, saveBtn });
        Controls.Add(card);
        ResumeLayout();
    }
}