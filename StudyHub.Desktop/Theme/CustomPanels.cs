using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StudyHub.Desktop.Theme;

public sealed class TransparentPanel : Panel
{
    public TransparentPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.SupportsTransparentBackColor,
            true);
        BackColor = Color.Transparent;
    }
}

public sealed class SidebarGradientPanel : Panel
{
    public SidebarGradientPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new LinearGradientBrush(
            ClientRectangle,
            StudyHubTheme.PhthaloGreen,
            StudyHubTheme.SidebarBottomTeal,
            LinearGradientMode.Vertical);
        e.Graphics.FillRectangle(brush, ClientRectangle);

        using var linePen = new Pen(Color.FromArgb(65, 255, 255, 255), 1f);
        e.Graphics.DrawLine(linePen, 0, 96, Width, 96);
    }
}

public sealed class GradientCanvasPanel : Panel
{
    public GradientCanvasPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var brush = new LinearGradientBrush(
            ClientRectangle,
            StudyHubTheme.PhthaloGreen,
            StudyHubTheme.SidebarBottomTeal,
            35f);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }
}