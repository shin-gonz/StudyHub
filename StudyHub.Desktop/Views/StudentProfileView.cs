using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Modals;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Views;

public sealed class StudentProfileView : UserControl
{
    private readonly User _user;
    private readonly AuthenticationService _authService;

    public StudentProfileView(User user, AuthenticationService authService)
    {
        _user = user;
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

        bool isStudent = _user is Student;
        int cardHeight = isStudent ? 630 : 550;

        var card = new TransparentPanel
        {
            Location = new Point(36, 24),
            Size = new Size(contentWidth, cardHeight)
        };
        card.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, card.Width, card.Height), 18, StudyHubTheme.CardWhite);
            using var pen = new Pen(StudyHubTheme.BorderSubtle, 1f);
            e.Graphics.DrawLine(pen, 34, 114, card.Width - 34, 114);
        };

        string initials = string.Concat(_user.GetFullName()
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

        string roleLabel = _user.CanModerateContent() ? "Administrator" : "Student";
        var heading = new Label
        {
            Text = $"{roleLabel} Profile Management",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = StudyHubTheme.PhthaloGreen,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(114, 34)
        };
        var subEmail = new Label
        {
            Text = $"{_user.GetEmail()} • Role: {roleLabel}",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = StudyHubTheme.DeepSpaceSparkle,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(114, 64)
        };

        int fieldWidth = contentWidth - 68;
        int y = 132;

        var nameBox = UiHelpers.CreateLabeledInput(card, "USERNAME", _user.GetFullName(), 34, y, fieldWidth, 38, "Enter username");
        y += 76;

        TextBox? courseBox = null;
        ComboBox? yearCombo = null;
        if (_user is Student s)
        {
            int halfW = (fieldWidth - 20) / 2;
            courseBox = UiHelpers.CreateLabeledInput(card, "COURSE / PROGRAM", s.Course, 34, y, halfW, 38, "e.g., BS Computer Science");

            var yearLbl = new Label
            {
                Text = "YEAR LEVEL",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = StudyHubTheme.DeepSpaceSparkle,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(34 + halfW + 20, y)
            };
            yearCombo = new ComboBox
            {
                Location = new Point(34 + halfW + 20, y + 20),
                Size = new Size(halfW, 38),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = StudyHubTheme.SoftFieldBg,
                ForeColor = StudyHubTheme.TextDark,
                Font = new Font("Segoe UI", 9.5f)
            };
            yearCombo.Items.AddRange(new object[] { "1st Year", "2nd Year", "3rd Year", "4th Year", "5th Year" });
            yearCombo.SelectedItem = yearCombo.Items.Contains(s.YearLevel) ? s.YearLevel : "1st Year";
            card.Controls.AddRange(new Control[] { yearLbl, yearCombo });
            y += 78;
        }

        var saveBtn = StudyHubTheme.CreateRoundedButton("Save Profile Changes", StudyHubTheme.PhthaloGreen, Color.White, 10, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        saveBtn.Size = new Size(190, 40);
        saveBtn.Location = new Point(contentWidth - 224, y);
        saveBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text))
            {
                MessageBox.Show("Username cannot be empty.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool confirmed = ConfirmModal.ConfirmWithDim(
                FindForm(),
                "Save Profile Changes",
                "Update your account profile information?",
                confirmText: "Save Changes",
                headerColor: StudyHubTheme.DeepSpaceSparkle,
                confirmButtonColor: StudyHubTheme.PhthaloGreen);
            if (!confirmed)
                return;

            try
            {
                if (_user is Student stu && courseBox != null && yearCombo != null)
                {
                    stu.UpdateProfile(nameBox.Text.Trim(), courseBox.Text.Trim(), yearCombo.SelectedItem?.ToString() ?? "1st Year");
                    _authService.UpdateStudentProfile(stu);
                }
                else if (_user is Administrator adm)
                {
                    adm.UpdateProfile(nameBox.Text.Trim());
                    _authService.UpdateUsername(adm, nameBox.Text.Trim());
                }

                MessageBox.Show("Profile updated successfully!", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RenderView();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not update profile:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
        card.Controls.Add(saveBtn);
        y += 58;

        int passSectionY = y;
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(StudyHubTheme.BorderSubtle, 1f);
            e.Graphics.DrawLine(pen, 34, passSectionY - 12, card.Width - 34, passSectionY - 12);
        };
        card.Controls.Add(new Label
        {
            Text = "Change Password",
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = StudyHubTheme.PhthaloGreen,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(34, passSectionY)
        });
        y = passSectionY + 30;

        int thirdW = (fieldWidth - 32) / 3;
        var currentPassBox = UiHelpers.CreateLabeledInput(card, "CURRENT PASSWORD", "", 34, y, thirdW, 38, "Enter current password");
        currentPassBox.UseSystemPasswordChar = true;

        var newPassBox = UiHelpers.CreateLabeledInput(card, "NEW PASSWORD", "", 34 + thirdW + 16, y, thirdW, 38, "At least 6 characters");
        newPassBox.UseSystemPasswordChar = true;

        var confirmPassBox = UiHelpers.CreateLabeledInput(card, "CONFIRM NEW PASSWORD", "", 34 + (thirdW + 16) * 2, y, thirdW, 38, "Re-enter new password");
        confirmPassBox.UseSystemPasswordChar = true;
        y += 78;

        var changePassBtn = StudyHubTheme.CreateRoundedButton("Change Password", StudyHubTheme.MustardGreen, Color.White, 10, new Font("Segoe UI", 9.5f, FontStyle.Bold));
        changePassBtn.Size = new Size(170, 40);
        changePassBtn.Location = new Point(contentWidth - 204, y);
        changePassBtn.Click += (_, _) =>
        {
            if (newPassBox.Text != confirmPassBox.Text)
            {
                MessageBox.Show("New password and confirmation do not match.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool confirmed = ConfirmModal.ConfirmWithDim(
                FindForm(),
                "Change Password",
                "Are you sure you want to change your account password?",
                confirmText: "Change Password",
                headerColor: StudyHubTheme.DeepSpaceSparkle,
                confirmButtonColor: StudyHubTheme.MustardGreen);
            if (!confirmed)
                return;

            try
            {
                if (!_authService.ChangePassword(_user, currentPassBox.Text, newPassBox.Text, out string error))
                {
                    MessageBox.Show(error, "Password Change Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                currentPassBox.Text = "";
                newPassBox.Text = "";
                confirmPassBox.Text = "";
                MessageBox.Show("Password changed successfully!", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not change password:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        card.Controls.AddRange(new Control[] { avatar, heading, subEmail, changePassBtn });
        Controls.Add(card);
        ResumeLayout();
    }
}