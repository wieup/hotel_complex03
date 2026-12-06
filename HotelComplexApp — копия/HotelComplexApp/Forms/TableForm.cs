using System.Data;
using HotelComplexApp.Data;
using HotelComplexApp.Models;
using HotelComplexApp.Services;

namespace HotelComplexApp;

// Универсальная форма справочника / таблицы: просмотр, добавление, изменение, удаление, поиск.
// Встраивается в рабочую область главного окна.
public class TableForm : Form
{
    private const string AllColumns = "Все столбцы";
    private const string SearchAllName = "__sall";

    private readonly TableDef _def;
    private readonly AppUser _user;
    private readonly string _ops;

    private readonly DataGridView _grid = new();
    private readonly ComboBox _searchColumn = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
    private readonly TextBox _search = new() { Width = 260 };
    private readonly Label _count = new();
    private readonly ToolTip _tip = new();
    private readonly System.Windows.Forms.Timer _searchTimer = new() { Interval = 300 };

    private DataView? _view;
    private int _total;
    private bool _loading;

    public TableForm(TableDef def)
    {
        _def = def;
        _user = Session.Current!;
        _ops = Permissions.TableOps(def.Table);

        Text = $"{def.Title} — {Permissions.RoleTitle(_user.Role)}";

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.MultiSelect = false;
        GridNumbering.Enable(_grid);   // столбец «№»
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.DataBindingComplete += (_, _) => FormatColumns();
        _grid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _ops.Contains('U')) EditRecord();
        };

        _count.Dock = DockStyle.Bottom;
        _count.Height = 28;
        _count.TextAlign = ContentAlignment.MiddleLeft;
        _count.Padding = new Padding(2, 0, 0, 0);

        _search.TextChanged += (_, _) =>
        {
            _searchTimer.Stop();
            _searchTimer.Start();            // поиск запускается после короткой паузы в наборе
        };
        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            _searchTimer.Stop();
            ApplyFilter();
        };
        _searchColumn.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading) ApplyFilter();
        };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            ApplyFilter();
        };

        Controls.Add(_grid);
        Controls.Add(_count);
        Controls.Add(BuildToolbar());

        Load += (_, _) => LoadData();
        FormClosed += (_, _) =>
        {
            _searchTimer.Dispose();
            _tip.Dispose();
        };
        AppSettings.Apply(this);
    }

    // Панель кнопок и поиска: все элементы выровнены по центру одной строки
    private Control BuildToolbar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 8)      // кнопки начинаются от левого края таблицы
        };
        bar.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        void Add(Control c, int gapBefore = 0)
        {
            c.Anchor = AnchorStyles.Left;      // без Top/Bottom: элемент по центру строки
            c.Margin = new Padding(gapBefore, 0, 8, 0);
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnCount++;
            bar.Controls.Add(c, bar.ColumnCount - 1, 0);
        }

        if (_ops.Contains('C')) Add(MakeButton("Добавить", AddRecord, "Добавить запись (Insert)"));
        if (_ops.Contains('U')) Add(MakeButton("Изменить", EditRecord, "Изменить выбранную запись (F2)"));
        if (_ops.Contains('D')) Add(MakeButton("Удалить", DeleteRecord, "Удалить выбранную запись (Delete)"));
        Add(MakeButton("Обновить", LoadData, "Перечитать данные из базы (F5)"));

        Add(new Label { Text = "Поиск:", AutoSize = true }, 90);   // отступ от кнопок слева
        Add(_searchColumn);
        Add(_search);
        Add(MakeButton("Найти", ApplyFilter, "Найти (Enter)", 90));
        Add(MakeButton("Очистить", ClearSearch, "Показать все записи", 100));

        _tip.SetToolTip(_search, "Введите текст и нажмите Enter (Ctrl+F — переход к поиску)");
        _tip.SetToolTip(_searchColumn, "В каком столбце искать");
        return bar;
    }

    private Button MakeButton(string text, Action onClick, string tip, int width = 110)
    {
        var b = new RoundedButton { Text = text, Width = width, Height = 34 };
        b.Click += (_, _) => onClick();
        _tip.SetToolTip(b, tip);
        return b;
    }

    private void ClearSearch()
    {
        _search.Clear();
        _searchTimer.Stop();
        ApplyFilter();
        _search.Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5:
                LoadData();
                return true;
            case Keys.Control | Keys.F:
                _search.Focus();
                _search.SelectAll();
                return true;
            case Keys.Insert when _ops.Contains('C'):
                AddRecord();
                return true;
            case Keys.F2 when _ops.Contains('U'):
                EditRecord();
                return true;
            case Keys.Delete when _grid.Focused && _ops.Contains('D'):
                DeleteRecord();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // Загрузка данных. Сортировка, поисковая строка и выбранная запись сохраняются.
    private void LoadData()
    {
        try
        {
            string? sort = _view?.Sort;
            object?[]? selectedKeys = Selected() is { } current ? KeysOf(current) : null;

            var table = TableRepository.Load(_def);
            PrepareSearch(table);
            _total = table.Rows.Count;

            _view = table.DefaultView;
            if (!string.IsNullOrEmpty(sort))
            {
                try { _view.Sort = sort; } catch { /* столбец мог измениться */ }
            }

            _grid.DataSource = _view;
            ApplyFilter();
            RestoreSelection(selectedKeys);
        }
        catch (Exception ex)
        {
            AuditLogger.Log(_user.Id, "ERROR", $"Загрузка {_def.Table}: {ex.Message}");
            MessageBox.Show("Не удалось загрузить данные:\n" + DbErrors.Explain(ex), "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // К таблице добавляются скрытые столбцы с текстом так, как его видит пользователь
    // (даты дд.мм.гггг, суммы с разделителями): поиск идёт именно по ним.
    private void PrepareSearch(DataTable table)
    {
        var visible = table.Columns.Cast<DataColumn>()
            .Where(c => !c.ColumnName.StartsWith("__"))
            .ToList();

        for (int i = 0; i < visible.Count; i++)
            table.Columns.Add($"__s{i}", typeof(string));
        table.Columns.Add(SearchAllName, typeof(string));

        foreach (DataRow row in table.Rows)
        {
            var parts = new string[visible.Count];
            for (int i = 0; i < visible.Count; i++)
            {
                parts[i] = DisplayText(row[visible[i]]);
                row[$"__s{i}"] = parts[i];
            }
            row[SearchAllName] = string.Join("\u0001", parts);
        }

        _loading = true;
        try
        {
            string? selected = _searchColumn.SelectedItem as string;
            _searchColumn.Items.Clear();
            _searchColumn.Items.Add(AllColumns);
            foreach (var c in visible) _searchColumn.Items.Add(c.ColumnName);

            int index = selected == null ? -1 : _searchColumn.Items.IndexOf(selected);
            _searchColumn.SelectedIndex = index >= 0 ? index : 0;
        }
        finally
        {
            _loading = false;
        }
    }

    private static string DisplayText(object? value)
    {
        if (value == null || value is DBNull) return "";

        switch (value)
        {
            case DateTime d:
                return d.ToString("dd.MM.yyyy").ToLowerInvariant();
            case DateOnly d:
                return d.ToString("dd.MM.yyyy").ToLowerInvariant();
            case bool b:
                return b ? "да" : "нет";
            case decimal m:
            {
                string shown = m.ToString("N2");
                string compact = shown.Replace("\u00A0", "").Replace(" ", "");
                return $"{shown} {compact} {compact.Replace(',', '.')}".ToLowerInvariant();
            }
            default:
                return (Convert.ToString(value) ?? "").ToLowerInvariant();
        }
    }

    private void FormatColumns()
    {
        foreach (DataGridViewColumn col in _grid.Columns)
        {
            if (col.Name.StartsWith("__"))
            {
                col.Visible = false;
                continue;
            }
            if (col.ValueType == typeof(DateTime)) col.DefaultCellStyle.Format = "dd.MM.yyyy";
            else if (col.ValueType == typeof(decimal)) col.DefaultCellStyle.Format = "N2";
        }

        // Последний столбец растягивается до правого края: все таблицы одной ширины
        var visibleColumns = _grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
        if (visibleColumns.Count > 0)
        {
            var last = visibleColumns[^1];
            last.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            last.MinimumWidth = Math.Min(600, Math.Max(100,
                last.GetPreferredWidth(DataGridViewAutoSizeColumnMode.AllCells, true)));
        }

        if (_grid.CurrentCell == null && _grid.Rows.Count > 0)
        {
            var firstVisible = _grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.Visible);
            if (firstVisible != null)
                _grid.CurrentCell = _grid.Rows[0].Cells[firstVisible.Index];
        }
    }

    private void ApplyFilter()
    {
        if (_view == null) return;

        string text = _search.Text.Trim().ToLowerInvariant();
        string filter = "";

        if (text.Length > 0)
        {
            string column = _searchColumn.SelectedIndex > 0
                ? $"__s{_searchColumn.SelectedIndex - 1}"
                : SearchAllName;

            // Каждое слово должно встретиться в строке (в любом порядке)
            var conditions = text
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(w => w.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]"))
                .Select(w => $"[{column}] LIKE '%{w}%'");
            filter = string.Join(" AND ", conditions);
        }

        try
        {
            _view.RowFilter = filter;
        }
        catch (Exception ex)
        {
            _view.RowFilter = "";
            MessageBox.Show("Не удалось выполнить поиск. Измените запрос.\n" + ex.Message, "Поиск",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _count.Text = text.Length == 0
            ? $"Записей: {_view.Count}"
            : $"Найдено: {_view.Count} из {_total}";
    }

    private void RestoreSelection(object?[]? keys)
    {
        if (keys == null || _grid.Rows.Count == 0) return;

        var firstVisible = _grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.Visible);
        if (firstVisible == null) return;

        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.DataBoundItem is not DataRowView view) continue;

            var current = KeysOf(view);
            if (current.Length == keys.Length &&
                current.Zip(keys, (a, b) => Equals(a, b)).All(same => same))
            {
                _grid.CurrentCell = row.Cells[firstVisible.Index];
                return;
            }
        }
    }

    private DataRowView? Selected()
    {
        DataGridViewRow? gridRow = _grid.CurrentRow;
        if (gridRow == null && _grid.SelectedRows.Count > 0)
            gridRow = _grid.SelectedRows[0];
        return gridRow?.DataBoundItem as DataRowView;
    }

    private object?[] KeysOf(DataRowView row)
        => _def.Pk.Select((_, i) => (object?)row[$"__pk{i}"]).ToArray();

    private void AddRecord()
    {
        if (!_ops.Contains('C')) return;

        try
        {
            using var form = new RecordForm(_def, null, values => TableRepository.Insert(_def, values));
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                AuditLogger.Log(_user.Id, "INSERT", _def.Table);
                LoadData();
            }
        }
        catch (Exception ex)
        {
            ShowFormError("добавления", ex);
        }
    }

    private void EditRecord()
    {
        if (!_ops.Contains('U')) return;

        var row = Selected();
        if (row == null)
        {
            MessageBox.Show("Выберите запись в таблице.", "Изменение",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var keys = KeysOf(row);
            using var form = new RecordForm(_def, row, values => TableRepository.Update(_def, keys, values));
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                AuditLogger.Log(_user.Id, "UPDATE", $"{_def.Table}: {string.Join(", ", keys)}");
                LoadData();
            }
        }
        catch (Exception ex)
        {
            ShowFormError("изменения", ex);
        }
    }

    private void DeleteRecord()
    {
        if (!_ops.Contains('D')) return;

        var row = Selected();
        if (row == null)
        {
            MessageBox.Show("Выберите запись в таблице.", "Удаление",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var answer = MessageBox.Show(
            "Удалить выбранную запись?\nДействие нельзя отменить.",
            "Подтверждение удаления",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        var keys = KeysOf(row);
        try
        {
            TableRepository.Delete(_def, keys);
            AuditLogger.Log(_user.Id, "DELETE", $"{_def.Table}: {string.Join(", ", keys)}");
            LoadData();
        }
        catch (Exception ex)
        {
            AuditLogger.Log(_user.Id, "ERROR", $"Удаление {_def.Table}: {ex.Message}");
            MessageBox.Show(DbErrors.Explain(ex), "Не удалось удалить",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowFormError(string action, Exception ex)
    {
        AuditLogger.Log(_user.Id, "ERROR", $"Окно {action} {_def.Table}: {ex.Message}");
        MessageBox.Show(
            $"Не удалось открыть окно {action}:\n{ex.GetType().Name}: {ex.Message}",
            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
