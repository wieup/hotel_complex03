namespace HotelComplexApp.Services;

// Первый столбец «№» с номерами строк для любой таблицы (номера идут по порядку на экране,
// поэтому при сортировке и поиске нумерация всегда 1, 2, 3...)
public static class GridNumbering
{
    public static void Enable(DataGridView grid)
    {
        grid.RowHeadersVisible = true;
        grid.RowHeadersWidthSizeMode = DataGridViewRowHeadersWidthSizeMode.DisableResizing;
        grid.RowHeadersWidth = 56;
        grid.TopLeftHeaderCell.Value = "№";

        grid.RowPostPaint += (sender, e) =>
        {
            var g = (DataGridView)sender!;
            var style = g.RowHeadersDefaultCellStyle;
            var bounds = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, g.RowHeadersWidth, e.RowBounds.Height);

            TextRenderer.DrawText(e.Graphics, (e.RowIndex + 1).ToString(), style.Font ?? g.Font, bounds,
                style.ForeColor.IsEmpty ? g.ForeColor : style.ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
    }
}
