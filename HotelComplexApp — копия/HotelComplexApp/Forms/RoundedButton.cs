using System.Drawing.Drawing2D;

namespace HotelComplexApp;

// Кнопка с полностью скруглёнными концами.
// Цвета берутся из обычных свойств Button, поэтому оформление AppTheme работает как раньше.
public class RoundedButton : Button
{
    private bool _hover;
    private bool _pressed;

    public RoundedButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = true;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? SystemColors.Control);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Color fill = BackColor;
        Color textColor = ForeColor;

        if (!Enabled)
        {
            fill = Color.FromArgb(225, 220, 215);
            textColor = Color.FromArgb(140, 135, 130);
        }
        else if (_pressed && FlatAppearance.MouseDownBackColor != Color.Empty)
        {
            fill = FlatAppearance.MouseDownBackColor;
        }
        else if (_hover && FlatAppearance.MouseOverBackColor != Color.Empty)
        {
            fill = FlatAppearance.MouseOverBackColor;
        }

        var rect = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);
        using (var path = Pill(rect))
        using (var brush = new SolidBrush(fill))
        {
            g.FillPath(brush, path);

            if (FlatAppearance.BorderSize > 0)
            {
                using var pen = new Pen(FlatAppearance.BorderColor, FlatAppearance.BorderSize);
                g.DrawPath(pen, path);
            }
        }

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    // Прямоугольник с полукруглыми левым и правым краями
    private static GraphicsPath Pill(RectangleF r)
    {
        float d = Math.Min(r.Height, r.Width);
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 90, 180);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 180);
        path.CloseFigure();
        return path;
    }
}
