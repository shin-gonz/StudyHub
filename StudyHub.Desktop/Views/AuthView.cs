using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using StudyHub.Desktop.Theme;
using StudyHub.Models;
using StudyHub.Services;

namespace StudyHub.Desktop.Views;

public sealed class AuthView : UserControl
{
    private readonly AuthenticationService _authService;
    private readonly Action<User> _onLoginSuccess;
    private readonly GradientCanvasPanel _canvas;
    private bool _registerMode;

    public AuthView(AuthenticationService authService, Action<User> onLoginSuccess, bool startInRegisterMode = false)
    {
        _authService = authService;
        _onLoginSuccess = onLoginSuccess;
        _registerMode = startInRegisterMode;

        Dock = DockStyle.Fill;
        DoubleBuffered = true;

        _canvas = new GradientCanvasPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true
        };
        Controls.Add(_canvas);

        _canvas.Resize += (_, _) => BuildLayout();
        BuildLayout();
    }

    private void BuildLayout()
    {
        _canvas.SuspendLayout();
        _canvas.Controls.Clear();

        int w = Math.Max(960, _canvas.ClientSize.Width);
        int centerX = w / 2;
        int brandLeft = Math.Max(64, centerX - 360);

        // Logo & Title
        var logoBox = new TransparentPanel { Location = new Point(brandLeft, 34), Size = new Size(64, 64) };
        logoBox.Paint += (_, e) => StudyHubTheme.DrawBrandLogo(e.Graphics, new Rectangle(0, 0, 64, 64));

        var titleLbl = new Label
        {
            Text = "StudyHub",
            Font = new Font("Georgia", 26f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(brandLeft + 80, 44)
        };

        var heroHeading = new Label
        {
            Text = "A Learning Community Platform",
            Font = new Font("Georgia", 21f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(_registerMode ? centerX - 180 : brandLeft, 114)
        };

        _canvas.Controls.AddRange(new Control[] { logoBox, titleLbl, heroHeading });

        if (!_registerMode)
        {
            _canvas.Controls.Add(new Label
            {
                Text = "Discover, share, organize, and discuss free educational resources in one centralized\nstudent library.",
                Font = new Font("Georgia", 11.5f),
                ForeColor = Color.FromArgb(235, 240, 235),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(brandLeft + 18, 162)
            });
        }

        // Pill Switcher [ Log in | Register ]
        int pillWidth = Math.Min(680, w - 160);
        int pillLeft = centerX - (pillWidth / 2);
        int pillTop = _registerMode ? 174 : 234;

        var switcher = new TransparentPanel
        {
            Location = new Point(pillLeft, pillTop),
            Size = new Size(pillWidth, 50),
            Cursor = Cursors.Hand
        };
        switcher.Paint += (_, e) =>
        {
            StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, switcher.Width, switcher.Height), 25, Color.FromArgb(95, 130, 115));
            int half = switcher.Width / 2;
            var activeRect = !_registerMode
                ? new Rectangle(0, 0, half, switcher.Height)
                : new Rectangle(half, 0, switcher.Width - half, switcher.Height);

            StudyHubTheme.DrawRoundedCard(e.Graphics, activeRect, 25, StudyHubTheme.BrightLimeBtn);

            var font = new Font("Georgia", 13f);
            TextRenderer.DrawText(e.Graphics, "Log in", font, new Rectangle(0, 0, half, switcher.Height),
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, "Register", font, new Rectangle(half, 0, switcher.Width - half, switcher.Height),
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        switcher.MouseClick += (_, e) =>
        {
            bool clickedRegister = e.X > switcher.Width / 2;
            if (clickedRegister != _registerMode)
            {
                _registerMode = clickedRegister;
                BuildLayout();
            }
        };
        _canvas.Controls.Add(switcher);

        if (!_registerMode)
            BuildLoginForm(centerX, pillTop);
        else
            BuildRegisterForm(centerX, pillTop);

        _canvas.ResumeLayout();
    }

    private void BuildLoginForm(int centerX, int pillTop)
    {
        _canvas.Controls.Add(new Label
        {
            Text = "Log in to your account",
            Font = new Font("Georgia", 14f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(centerX - 102, pillTop + 72)
        });

        int fieldW = 390;
        int fieldX = centerX - (fieldW / 2);

        var emailBox = MakeRoundedInput("EMAIL ADDRESS", "student@studyhub.edu", fieldX, pillTop + 120, fieldW, isPassword: false);
        var passBox = MakeRoundedInput("PASSWORD", "Enter your password", fieldX, pillTop + 204, fieldW, isPassword: true);

        var loginBtn = StudyHubTheme.CreateRoundedButton("Log in", Color.FromArgb(72, 152, 82), Color.White, 10, new Font("Georgia", 12.5f));
        loginBtn.Size = new Size(200, 44);
        loginBtn.Location = new Point(centerX - 100, pillTop + 296);
        loginBtn.Click += (_, _) => AttemptLogin(emailBox.Text.Trim(), passBox.Text);
        _canvas.Controls.Add(loginBtn);

        if (FindForm() is Form parentForm)
            parentForm.AcceptButton = loginBtn;
    }

    private void BuildRegisterForm(int centerX, int pillTop)
    {
        _canvas.Controls.Add(new Label
        {
            Text = "Create an account",
            Font = new Font("Georgia", 14.5f),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(centerX - 82, pillTop + 68)
        });

        int colW = 245;
        int gap = 74;
        int leftX = centerX - colW - (gap / 2);
        int rightX = centerX + (gap / 2);
        int row1Y = pillTop + 112;
        int row2Y = pillTop + 190;
        int row3Y = pillTop + 268;

        var userBox = MakeRoundedInput("USERNAME", "Enter username", leftX, row1Y, colW, false);
        var progBox = MakeRoundedInput("PROGRAM", "e.g., BS Computer Science", rightX, row1Y, colW, false);
        var emailBox = MakeRoundedInput("EMAIL ADDRESS", "student@studyhub.edu", leftX, row2Y, colW, false);
        var yearCombo = MakeRoundedDropdown("YEAR LEVEL", rightX, row2Y, colW, new[] { "1st Year", "2nd Year", "3rd Year", "4th Year", "5th Year" });
        var passBox = MakeRoundedInput("PASSWORD", "Create a password", leftX, row3Y, colW, true);

        var createBtn = StudyHubTheme.CreateRoundedButton("Create Account", Color.FromArgb(72, 152, 82), Color.White, 10, new Font("Georgia", 12.5f));
        createBtn.Size = new Size(216, 44);
        createBtn.Location = new Point(centerX - 108, row3Y + 84);
        createBtn.Click += (_, _) =>
        {
            if (new[] { userBox.Text, progBox.Text, emailBox.Text, passBox.Text }.Any(string.IsNullOrWhiteSpace))
            {
                MessageBox.Show("Please complete all registration fields.", "Missing Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (passBox.Text.Length < 6)
            {
                MessageBox.Show("Please use a password with at least 6 characters.", "Weak Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var created = _authService.RegisterStudent(
                userBox.Text.Trim(),
                emailBox.Text.Trim(),
                passBox.Text,
                progBox.Text.Trim(),
                yearCombo.SelectedItem?.ToString() ?? "1st Year");

            if (created == null)
            {
                MessageBox.Show("That email address is already registered.", "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show("Account created! You can now log in.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _registerMode = false;
            BuildLayout();
        };
        _canvas.Controls.Add(createBtn);

        if (FindForm() is Form parentForm)
            parentForm.AcceptButton = createBtn;
    }

    private void AttemptLogin(string email, string password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Please enter both your email address and password.", "Login Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var user = _authService.ValidateLogin(email, password);
            if (user == null)
            {
                MessageBox.Show("Invalid email or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _onLoginSuccess(user);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Database connection error:\n{ex.Message}", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private TextBox MakeRoundedInput(string caption, string placeholder, int x, int y, int width, bool isPassword)
    {
        var lbl = new Label
        {
            Text = caption,
            Font = new Font("Georgia", 9f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(x + 2, y)
        };

        var pill = new TransparentPanel { Location = new Point(x, y + 22), Size = new Size(width, 42) };
        pill.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, pill.Width, pill.Height), 12, Color.White);

        var tb = new TextBox
        {
            Location = new Point(14, 11),
            Size = new Size(isPassword ? width - 52 : width - 28, 22),
            BackColor = Color.White,
            ForeColor = StudyHubTheme.TextDark,
            BorderStyle = BorderStyle.None,
            Font = new Font("Georgia", 10f),
            UseSystemPasswordChar = isPassword,
            PlaceholderText = placeholder
        };
        pill.Controls.Add(tb);

        if (isPassword)
        {
            var eyeBtn = new Label
            {
                Text = "👁",
                Font = new Font("Segoe UI Emoji", 11f),
                ForeColor = StudyHubTheme.TextDark,
                BackColor = Color.White,
                AutoSize = true,
                Cursor = Cursors.Hand,
                Location = new Point(width - 34, 9)
            };
            eyeBtn.Click += (_, _) => tb.UseSystemPasswordChar = !tb.UseSystemPasswordChar;
            pill.Controls.Add(eyeBtn);
        }

        _canvas.Controls.AddRange(new Control[] { lbl, pill });
        return tb;
    }

    private ComboBox MakeRoundedDropdown(string caption, int x, int y, int width, string[] items)
    {
        var lbl = new Label
        {
            Text = caption,
            Font = new Font("Georgia", 9f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = new Point(x + 2, y)
        };

        var pill = new TransparentPanel { Location = new Point(x, y + 22), Size = new Size(width, 42) };
        pill.Paint += (_, e) => StudyHubTheme.DrawRoundedCard(e.Graphics, new Rectangle(0, 0, pill.Width, pill.Height), 12, Color.White);

        var cb = new ComboBox
        {
            Location = new Point(12, 9),
            Size = new Size(width - 24, 24),
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            ForeColor = StudyHubTheme.TextDark,
            Font = new Font("Georgia", 10f)
        };
        cb.Items.AddRange(items);
        cb.SelectedIndex = 1;
        pill.Controls.Add(cb);

        _canvas.Controls.AddRange(new Control[] { lbl, pill });
        return cb;
    }
}