namespace HotelComplexApp.Services;

public record Palette(
    Color Primary, Color PrimaryDark, Color Accent, Color AccentHover, Color Bg,
    Color Text, Color Muted, Color Border, Color HoverLight, Color GridAlt,
    Color Selection, Color Danger, Color OnPrimary);

public static class AppTheme
{
    // Темы оформления: имена совпадают со списком AppSettings.Themes
    private static readonly Palette Coffee = new(
        Hex("3B2B20"), Hex("2A1E15"), Hex("8C6A4F"), Hex("785A42"), Hex("F4EFEA"),
        Hex("2B1F16"), Hex("7C6A5E"), Hex("D8CDBF"), Hex("E6DACF"), Hex("F9F6F3"),
        Hex("DBC1A9"), Hex("C0392B"), Hex("F5EBDC"));

    private static readonly Palette Ocean = new(
        Hex("1F3A5F"), Hex("152A47"), Hex("2F6DB5"), Hex("255A98"), Hex("EEF3F9"),
        Hex("1B2A3A"), Hex("5E7287"), Hex("C9D6E4"), Hex("DCE7F4"), Hex("F7FAFD"),
        Hex("B9D2EE"), Hex("C0392B"), Hex("E8F0FA"));

    private static readonly Palette Forest = new(
        Hex("1F4D3A"), Hex("143528"), Hex("3F8F6B"), Hex("2F7556"), Hex("EFF5F0"),
        Hex("1C2B22"), Hex("5F7A68"), Hex("CBDACF"), Hex("DDEBE0"), Hex("F8FBF8"),
        Hex("BADBC6"), Hex("C0392B"), Hex("E9F5EC"));

    private static readonly Palette Graphite = new(
        Hex("2E3238"), Hex("1F2226"), Hex("5B6470"), Hex("49515B"), Hex("F1F2F4"),
        Hex("22262B"), Hex("6B7480"), Hex("D3D7DC"), Hex("E3E6EA"), Hex("F8F9FA"),
        Hex("C9CFD6"), Hex("C0392B"), Hex("EEF0F2"));

    public static Palette PaletteFor(string theme) => theme switch
    {
        "Океан" => Ocean,
        "Лес" => Forest,
        "Графит" => Graphite,
        _ => Coffee
    };

    public static Palette Current => PaletteFor(AppSettings.Theme);

    private static Color Hex(string rgb) => ColorTranslator.FromHtml("#" + rgb);

    private static readonly HashSet<string> SecondaryButtons = new()
    {
        "Отмена", "Выход", "Закрыть", "По умолчанию", "Очистить", "Обновить"
    };

    public static void Apply(Form form)
    {
        var p = Current;
        form.BackColor = p.Bg;
        form.ForeColor = p.Text;
        StyleChildren(form, p);
    }

    private static void StyleChildren(Control parent, Palette p)
    {
        foreach (Control c in parent.Controls)
        {
            StyleControl(c, p);
            StyleChildren(c, p);
        }
    }

    private static void StyleControl(Control c, Palette p)
    {
        switch (c)
        {
            case Button b:
                StyleButton(b, p);
                break;
            case DataGridView g:
                StyleGrid(g, p);
                break;
            case MenuStrip m:
                m.Renderer = new ThemeRenderer(p);
                m.BackColor = p.Primary;
                m.ForeColor = Color.White;
                m.Padding = new Padding(10, 5, 10, 5);
                break;
            case StatusStrip s:
                s.Renderer = new ThemeRenderer(p);
                s.BackColor = p.PrimaryDark;
                s.ForeColor = Color.White;
                foreach (ToolStripItem item in s.Items) item.ForeColor = Color.White;
                break;
            case TextBox t:
                t.BorderStyle = BorderStyle.FixedSingle;
                break;
            case ComboBox cb:
                cb.FlatStyle = FlatStyle.Flat;
                cb.BackColor = Color.White;
                break;
            case ListBox lb:
                lb.BorderStyle = BorderStyle.None;
                lb.BackColor = p.Bg;
                lb.ForeColor = p.Text;
                break;
        }
    }

    private static void StyleButton(Button b, Palette p)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.UseVisualStyleBackColor = false;
        b.Cursor = Cursors.Hand;

        if (b.Text.StartsWith("Удалить"))
        {
            b.BackColor = p.Danger;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(p.Danger, 0.1f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(p.Danger, 0.2f);
        }
        else if (SecondaryButtons.Contains(b.Text))
        {
            b.BackColor = p.HoverLight;
            b.ForeColor = p.Text;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = p.Border;
            b.FlatAppearance.MouseOverBackColor = p.Selection;
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(p.Selection, 0.1f);
        }
        else
        {
            b.BackColor = p.Accent;
            b.ForeColor = Color.White;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = p.AccentHover;
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(p.AccentHover, 0.15f);
        }
    }

    private static void StyleGrid(DataGridView g, Palette p)
    {
        g.EnableHeadersVisualStyles = false;
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = p.Bg;
        g.GridColor = p.Border;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;

        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 36;
        g.ColumnHeadersDefaultCellStyle.BackColor = p.Primary;
        g.ColumnHeadersDefaultCellStyle.ForeColor = p.OnPrimary;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = p.Primary;
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = p.OnPrimary;
        g.ColumnHeadersDefaultCellStyle.Font = new Font(g.Font, FontStyle.Bold);
        g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

        g.DefaultCellStyle.BackColor = p.GridAlt;
        g.DefaultCellStyle.ForeColor = p.Text;
        g.DefaultCellStyle.SelectionBackColor = p.Selection;
        g.DefaultCellStyle.SelectionForeColor = p.Text;
        g.DefaultCellStyle.Padding = new Padding(6, 3, 6, 3);
        g.AlternatingRowsDefaultCellStyle.BackColor = p.Bg;
        g.RowHeadersDefaultCellStyle.BackColor = p.HoverLight;
        g.RowHeadersDefaultCellStyle.ForeColor = p.Text;
        g.RowHeadersDefaultCellStyle.SelectionBackColor = p.Selection;
        g.RowHeadersDefaultCellStyle.SelectionForeColor = p.Text;
        g.RowTemplate.Height = 30;
    }

    public sealed class ThemeRenderer : ToolStripProfessionalRenderer
    {
        private readonly Palette _p;

        public ThemeRenderer(Palette p) : base(new ProfessionalColorTable())
        {
            _p = p;
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using var brush = new SolidBrush(e.ToolStrip is ToolStripDropDown ? Color.White : e.ToolStrip.BackColor);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown)
            {
                using var pen = new Pen(_p.Border);
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var item = e.Item;
            if (!(item.Selected || item.Pressed)) return;

            var rect = new Rectangle(Point.Empty, item.Size);
            if (item.IsOnDropDown) rect.Inflate(-2, -1);

            using var brush = new SolidBrush(item.IsOnDropDown ? _p.HoverLight : _p.Accent);
            e.Graphics.FillRectangle(brush, rect);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.IsOnDropDown ? _p.Text : Color.White;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item.IsOnDropDown ? _p.Text : Color.White;
            base.OnRenderArrow(e);
        }
    }
}