using System.Drawing.Drawing2D;
using HotelComplexApp.Data;
using HotelComplexApp.Models;
using HotelComplexApp.Services;

namespace HotelComplexApp;

public class MainForm : Form
{
    public bool LogoutRequested { get; private set; }

    private readonly AppUser _user;
    private readonly MenuStrip _menu = new();

    private readonly Panel _headerPanel = new();
    private readonly PictureBox _pbHeaderLogo = new();
    private readonly Label _lblHeaderTitle = new();
    private readonly Label _lblHeaderRole = new();   // роль текущего пользователя, справа в шапке

    private readonly Panel _centerPanel = new();
    private readonly Panel _contentLayer = new();
    private readonly PictureBox _pbCenterLogo = new();
    private readonly Label _lblWelcome = new();
    private readonly Label _lblSubtext = new();

    private Image? _bgImage;
    // Рабочая область: разделы открываются внутри главного окна
    private readonly Panel _workArea = new();
    private readonly Panel _sectionBar = new();
    private readonly Label _sectionTitle = new();
    private readonly Button _btnCloseSection = new();
    private readonly Panel _host = new();
    private Form? _section;
    private Form? _card;
    private Action _layoutWelcome = () => { };
    private Color _headerLine = Color.FromArgb(200, 180, 160);   // цвета, зависящие от темы
    private Color _overlay = Color.FromArgb(130, 18, 13, 10);

    public MainForm()
    {
        _user = Session.Current!;
        AppSettings.Load();

        Text = "Гостиничный комплекс — Информационная система";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(28, 24, 22);
        ForeColor = Color.White;
        Font = Ui(0);

        BuildHeader();
        BuildMenu();
        BuildCenter();
        BuildWorkArea();
        ApplyTheme();

        Controls.Add(_centerPanel);
        Controls.Add(_menu);
        Controls.Add(_headerPanel);
        MainMenuStrip = _menu;

        _menu.Font = Ui(0);

        FormClosed += (_, _) =>
        {
            _bgImage?.Dispose();
            AuditLogger.Log(_user.Id, LogoutRequested ? "LOGOUT" : "EXIT");
        };
    }

    private void BuildHeader()
    {
        _headerPanel.Dock = DockStyle.Top;
        _headerPanel.Height = 70;
        _headerPanel.BackColor = Color.FromArgb(245, 235, 220); 

        _headerPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(_headerLine);
            e.Graphics.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
        };

        _pbHeaderLogo.Size = new Size(48, 48);
        _pbHeaderLogo.SizeMode = PictureBoxSizeMode.Zoom;
        _pbHeaderLogo.Location = new Point(15, 11);
        LoadImageStrict(_pbHeaderLogo, "logo");

        _lblHeaderTitle.Text = "Гостиничный комплекс";
        _lblHeaderTitle.Font = Ui(4);
        _lblHeaderTitle.ForeColor = Color.FromArgb(45, 32, 24); 
        _lblHeaderTitle.AutoSize = true;
        _lblHeaderTitle.Location = new Point(75, 21);

        // Роль текущего пользователя - в правом углу шапки
        _lblHeaderRole.Text = Permissions.RoleTitle(_user.Role);
        _lblHeaderRole.Font = Ui(2, FontStyle.Bold);
        _lblHeaderRole.ForeColor = Color.FromArgb(45, 32, 24);
        _lblHeaderRole.BackColor = Color.Transparent;
        _lblHeaderRole.AutoSize = true;

        _headerPanel.Controls.Add(_pbHeaderLogo);
        _headerPanel.Controls.Add(_lblHeaderTitle);
        _headerPanel.Controls.Add(_lblHeaderRole);
        _headerPanel.Resize += (_, _) => PlaceHeaderRole();
        Shown += (_, _) => PlaceHeaderRole();
        PlaceHeaderRole();
    }

    private void PlaceHeaderRole()
    {
        _lblHeaderRole.Left = Math.Max(0, _headerPanel.ClientSize.Width - _lblHeaderRole.Width - 28);
        _lblHeaderRole.Top = Math.Max(0, (_headerPanel.ClientSize.Height - _lblHeaderRole.Height) / 2);
    }

    private void BuildMenu()
    {
        _menu.Dock = DockStyle.Top;
        _menu.BackColor = Color.FromArgb(245, 235, 220);
        _menu.ForeColor = Color.FromArgb(45, 32, 24);
        _menu.Padding = new Padding(0, 5, 0, 5);
        _menu.Resize += (_, _) => DistributeMenuItems();

        _menu.Renderer = new CustomMenuRenderer(AppTheme.Current);

        // Структура меню и права текущего пользователя берутся из БД (menu, user_rights)
        List<MenuItemInfo> items;
        try
        {
            items = MenuRepository.LoadForUser(_user.Id);
        }
        catch (Exception ex)
        {
            items = new List<MenuItemInfo>();
            AuditLogger.Log(_user.Id, "ERROR", "Загрузка меню: " + ex.Message);
            Shown += (_, _) => MessageBox.Show(
                "Не удалось загрузить меню из базы данных.\n" + ex.Message +
                "\n\nПроверьте, что выполнен скрипт kr_step3_menu.sql.",
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        Permissions.Init(items);

        // Родитель 0 (или пусто) - пункт первого уровня; сама строка 0 - служебный корень
        var byParent = items.ToLookup(m => m.ParentId ?? 0);
        foreach (var top in byParent[0].Where(m => m.Id != 0).OrderBy(m => m.SortOrder).ThenBy(m => m.Id))
        {
            var children = byParent[top.Id].OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToList();

            if (children.Count == 0)
            {
                // Пункт без вложенности (Документы, Аналитика, Выход)
                if (top.CanRead) AddMenuLeaf(_menu.Items, top, top.Name);
                continue;
            }

            var group = new ToolStripMenuItem(top.Name);
            foreach (var child in children)
            {
                if (child.IsSeparator)
                {
                    int count = group.DropDownItems.Count;
                    if (count > 0 && group.DropDownItems[count - 1] is not ToolStripSeparator)
                        group.DropDownItems.Add(new ToolStripSeparator());
                    continue;
                }
                if (child.CanRead) AddMenuLeaf(group.DropDownItems, child, top.Name);
            }

            // Разделитель не должен оставаться последним пунктом
            int last = group.DropDownItems.Count - 1;
            if (last >= 0 && group.DropDownItems[last] is ToolStripSeparator)
                group.DropDownItems.RemoveAt(last);

            // Группа без доступных пунктов не показывается
            if (group.DropDownItems.Count > 0) _menu.Items.Add(group);
        }

        // Страховка: выйти из программы можно, даже если меню не загрузилось
        if (!items.Any(m => m.FuncName == "Exit"))
        {
            var exit = new ToolStripMenuItem("Выход") { ShortcutKeys = Keys.Control | Keys.Q };
            exit.Click += (_, _) => ExitToLogin();
            _menu.Items.Add(exit);
        }

        DistributeMenuItems();
    }

    // Пункты верхнего меню равномерно распределены по всей ширине окна
    private void DistributeMenuItems()
    {
        int count = _menu.Items.Count;
        int width = _menu.ClientSize.Width - _menu.Padding.Horizontal;
        if (count == 0 || width <= 0) return;

        _menu.SuspendLayout();

        int itemsWidth = 0;
        foreach (ToolStripItem item in _menu.Items)
        {
            item.Padding = new Padding(0, 5, 0, 5);
            itemsWidth += item.GetPreferredSize(Size.Empty).Width;
        }

        int pad = Math.Max(6, (width - itemsWidth) / (count * 2) - 1);
        foreach (ToolStripItem item in _menu.Items)
            item.Padding = new Padding(pad, 5, pad, 5);

        _menu.ResumeLayout(true);
    }

    private void BuildCenter()
    {
        typeof(Panel).InvokeMember(
            "DoubleBuffered",
            System.Reflection.BindingFlags.SetProperty |
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic,
            null,
            _centerPanel,
            new object[] { true });

        _centerPanel.Dock = DockStyle.Fill;
        _centerPanel.BackColor = Color.FromArgb(28, 24, 22);

        string? bgPath = FindAssetFile("background");
        if (bgPath != null)
        {
            try
            {
                using var fs = File.OpenRead(bgPath);
                using var temp = Image.FromStream(fs);
                _bgImage = new Bitmap(temp);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки фона: {ex.Message}");
            }
        }

        _centerPanel.Paint += (_, e) =>
        {
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

            if (_bgImage != null)
            {
                Rectangle destRect = GetCoverRectangle(_bgImage.Size, _centerPanel.ClientSize);
                e.Graphics.DrawImage(_bgImage, destRect);
            }

            using var overlayBrush = new SolidBrush(_overlay);
            e.Graphics.FillRectangle(overlayBrush, _centerPanel.ClientRectangle);
        };

        _contentLayer.Size = new Size(800, 400);
        _contentLayer.BackColor = Color.Transparent;

        _pbCenterLogo.Size = new Size(160, 160);
        _pbCenterLogo.SizeMode = PictureBoxSizeMode.Zoom;
        _pbCenterLogo.BackColor = Color.Transparent;
        LoadImageStrict(_pbCenterLogo, "logo");

        _lblWelcome.Text = $"Добро пожаловать,\n{_user.FullName}!";
        _lblWelcome.Font = Ui(16, FontStyle.Bold);
        _lblWelcome.ForeColor = Color.FromArgb(245, 235, 220);
        _lblWelcome.AutoSize = true;
        _lblWelcome.BackColor = Color.Transparent;
        _lblWelcome.TextAlign = ContentAlignment.MiddleCenter;

        _lblSubtext.Text = "Выберите раздел в меню";
        _lblSubtext.Font = Ui(3.5f);
        _lblSubtext.ForeColor = Color.FromArgb(218, 194, 162);
        _lblSubtext.AutoSize = true;
        _lblSubtext.BackColor = Color.Transparent;
        _lblSubtext.TextAlign = ContentAlignment.MiddleCenter;

        _contentLayer.Controls.Add(_pbCenterLogo);
        _contentLayer.Controls.Add(_lblWelcome);
        _contentLayer.Controls.Add(_lblSubtext);

        _layoutWelcome = () =>
        {
            int maxWidth = Math.Max(400, _centerPanel.ClientSize.Width - 40);
            _contentLayer.Width = Math.Min(900, maxWidth);

            _pbCenterLogo.Left = (_contentLayer.Width - _pbCenterLogo.Width) / 2;
            _pbCenterLogo.Top = 0;

            _lblWelcome.Left = (_contentLayer.Width - _lblWelcome.Width) / 2;
            _lblWelcome.Top = _pbCenterLogo.Bottom + 18;

            _lblSubtext.Left = (_contentLayer.Width - _lblSubtext.Width) / 2;
            _lblSubtext.Top = _lblWelcome.Bottom + 12;

            _contentLayer.Height = _lblSubtext.Bottom;

            _contentLayer.Left = (_centerPanel.ClientSize.Width - _contentLayer.Width) / 2;
            _contentLayer.Top = (_centerPanel.ClientSize.Height - _contentLayer.Height) / 2;
        };

        _centerPanel.Resize += (_, _) =>
        {
            _layoutWelcome();
            _centerPanel.Invalidate();
        };
        Shown += (_, _) => _layoutWelcome();

        _centerPanel.Controls.Add(_contentLayer);
        _layoutWelcome();
    }

    private static Rectangle GetCoverRectangle(Size imageSize, Size containerSize)
    {
        if (imageSize.Width <= 0 || imageSize.Height <= 0 || containerSize.Width <= 0 || containerSize.Height <= 0)
            return new Rectangle(Point.Empty, containerSize);

        float scale = Math.Max(
            (float)containerSize.Width / imageSize.Width,
            (float)containerSize.Height / imageSize.Height);

        int width = (int)Math.Ceiling(imageSize.Width * scale);
        int height = (int)Math.Ceiling(imageSize.Height * scale);
        int x = (containerSize.Width - width) / 2;
        int y = (containerSize.Height - height) / 2;

        return new Rectangle(x, y, width, height);
    }

    private void LoadImageStrict(PictureBox pb, string fileNameWithoutExt)
    {
        try
        {
            string? foundPath = FindAssetFile(fileNameWithoutExt);
            if (foundPath == null) return;

            using var fs = File.OpenRead(foundPath);
            using var temp = Image.FromStream(fs);
            pb.Image = new Bitmap(temp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки картинки '{fileNameWithoutExt}': {ex.Message}");
        }
    }

    private static string? FindAssetFile(string fileNameWithoutExt)
    {
        string baseDir = AppContext.BaseDirectory;
        string[] extensions = { ".png", ".jpg", ".jpeg", ".bmp", ".webp" };

        foreach (var ext in extensions)
        {
            string candidate = Path.Combine(baseDir, fileNameWithoutExt + ext);
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    // Добавляет пункт меню, который выполняет функцию, записанную в БД (func_name)
    private void AddMenuLeaf(ToolStripItemCollection target, MenuItemInfo info, string groupName)
    {
        var action = ResolveAction(info, groupName);
        if (action == null) return;   // неизвестная функция - пункт не показываем

        var item = new ToolStripMenuItem(info.Name);
        var shortcut = ShortcutFor(info.FuncName);
        if (shortcut != Keys.None) item.ShortcutKeys = shortcut;
        item.Click += (_, _) => action();
        target.Add(item);
    }

    // Соответствие «имя функции из БД» -> действие программы
    private Action? ResolveAction(MenuItemInfo info, string groupName)
    {
        string? table = info.FuncParam;

        switch (info.FuncName)
        {
            case "OpenTable" when !string.IsNullOrEmpty(table):
                return () => ShowSection(() => new TableForm(TableDefs.Get(table!)), groupName + " — " + info.Name);
            case "OpenDocuments":
                return () => ShowSection(() => new DocumentsForm(), "Документы");
            case "OpenDocument":
                int query = int.TryParse(info.FuncParam, out var parsed) ? parsed : 1;
                return () => ShowSection(() => new DocumentsForm(query), "Документы — " + info.Name);
            case "OpenAnalytics":
                return () => ShowSection(() => new AnalyticsForm(), "Аналитика");
            case "OpenManual":
                return () => ShowSection(() => new HelpForm(), "Справка — Руководство пользователя");
            case "OpenAbout":
                return () => ShowSection(() => new AboutForm(), "Справка — О программе", new Size(540, 340));
            case "OpenSettings":
                return OpenSettings;
            case "OpenChangePassword":
                return () => ShowSection(() => new ChangePasswordForm(), "Разное — Смена пароля", new Size(480, 310));
            case "Exit":
                return ExitToLogin;
            default:
                return null;
        }
    }

    private static Keys ShortcutFor(string? funcName) => funcName switch
    {
        "OpenDocuments" => Keys.Control | Keys.D,
        "OpenManual" => Keys.F1,
        "Exit" => Keys.Control | Keys.Q,
        _ => Keys.None
    };

    // «Выход»: подтверждение и возврат к окну входа
    private void ExitToLogin()
    {
        var answer = MessageBox.Show("Выйти из учётной записи и вернуться к окну входа?", "Выход",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        LogoutRequested = true;   // Program.cs покажет окно входа
        Close();
    }

    // Шрифт интерфейса по настройкам пользователя
    private static Font Ui(float delta, FontStyle style = FontStyle.Regular)
        => new(AppSettings.FontFamily, AppSettings.FontSize + delta, style);

    // Цвета главного окна по выбранной теме
    private void ApplyTheme()
    {
        var p = AppTheme.Current;

        BackColor = p.PrimaryDark;
        _centerPanel.BackColor = p.PrimaryDark;
        _overlay = Color.FromArgb(190, ControlPaint.Dark(p.PrimaryDark, 0.5f));   // фон затемнён, чтобы текст читался
        _headerLine = ControlPaint.Dark(p.Border, 0.1f);

        _headerPanel.BackColor = p.OnPrimary;
        _lblHeaderTitle.ForeColor = p.Text;
        _lblHeaderRole.ForeColor = p.Text;

        _menu.BackColor = p.OnPrimary;
        _menu.ForeColor = p.Text;
        _menu.Renderer = new CustomMenuRenderer(p);

        _lblWelcome.ForeColor = p.OnPrimary;
        _lblSubtext.ForeColor = p.Selection;

        _workArea.BackColor = p.Bg;
        _host.BackColor = p.Bg;
        _sectionBar.BackColor = p.Primary;
        _btnCloseSection.BackColor = p.Accent;

        _headerPanel.Invalidate();
        _centerPanel.Invalidate();
    }

    private void BuildWorkArea()
    {
        var p = AppTheme.Current;

        _workArea.Dock = DockStyle.Fill;
        _workArea.BackColor = p.Bg;
        _workArea.Visible = false;

        _sectionBar.Dock = DockStyle.Top;
        _sectionBar.Height = 46;
        _sectionBar.BackColor = p.Primary;

        _sectionTitle.Dock = DockStyle.Fill;
        _sectionTitle.TextAlign = ContentAlignment.MiddleLeft;
        _sectionTitle.Padding = new Padding(14, 0, 0, 0);
        _sectionTitle.ForeColor = Color.White;
        _sectionTitle.Font = Ui(2, FontStyle.Bold);

        _btnCloseSection.Text = "Закрыть раздел";
        _btnCloseSection.Dock = DockStyle.Right;
        _btnCloseSection.Width = 160;
        _btnCloseSection.FlatStyle = FlatStyle.Flat;
        _btnCloseSection.FlatAppearance.BorderSize = 0;
        _btnCloseSection.BackColor = p.Accent;
        _btnCloseSection.ForeColor = Color.White;
        _btnCloseSection.Cursor = Cursors.Hand;
        _btnCloseSection.Click += (_, _) => CloseSection();

        // Fill-элемент добавляется первым, затем Top/Right
        _sectionBar.Controls.Add(_sectionTitle);
        _sectionBar.Controls.Add(_btnCloseSection);

        _host.Dock = DockStyle.Fill;
        _host.BackColor = p.Bg;
        _host.Padding = new Padding(16, 12, 16, 12);   // одинаковые небольшие отступы слева и справа
        _host.Resize += (_, _) => CenterCard();

        _workArea.Controls.Add(_host);
        _workArea.Controls.Add(_sectionBar);
        _centerPanel.Controls.Add(_workArea);
    }

    // Открывает раздел внутри главного окна (card — небольшое окно по центру)
    private void ShowSection(Func<Form> create, string caption, Size? card = null)
    {
        try
        {
            CloseSection(returnHome: false);

            var form = create();
            form.TopLevel = false;
            form.FormBorderStyle = FormBorderStyle.None;
            AppSettings.Apply(form);

            if (card.HasValue)
            {
                form.Dock = DockStyle.None;
                form.ClientSize = card.Value;
                _card = form;
            }
            else
            {
                form.Dock = DockStyle.Fill;
            }

            // Раздел закрыт кнопкой внутри формы (Отмена, Закрыть) — возвращаемся на главный экран
            form.FormClosed += (_, _) =>
            {
                if (!ReferenceEquals(_section, form)) return;
                _section = null;
                _card = null;
                ShowHome();
            };

            _section = form;
            _sectionTitle.Text = caption;
            _host.Controls.Add(form);
            _workArea.Visible = true;
            _workArea.BringToFront();
            form.Show();
            CenterCard();
        }
        catch (Exception ex)
        {
            AuditLogger.Log(_user.Id, "ERROR", $"Открытие «{caption}»: {ex.Message}");
            CloseSection();
            MessageBox.Show("Не удалось открыть раздел:\n" + ex.Message, "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CloseSection(bool returnHome = true)
    {
        var form = _section;
        _section = null;
        _card = null;

        if (form != null && !form.IsDisposed) form.Close();
        if (returnHome) ShowHome();
    }

    private void ShowHome()
    {
        _workArea.Visible = false;
        _layoutWelcome();
    }

    private void CenterCard()
    {
        if (_card == null || _card.IsDisposed) return;
        _card.Left = Math.Max(0, (_host.ClientSize.Width - _card.Width) / 2);
        _card.Top = Math.Max(0, (_host.ClientSize.Height - _card.Height) / 3);
    }

    private void OpenSettings()
    {
        ShowSection(() =>
        {
            var form = new SettingsForm();
            form.Saved += () =>
            {
                ApplyAppearance();
                AuditLogger.Log(_user.Id, "SETTINGS", "Изменён внешний вид программы");
            };
            return form;
        }, "Разное — Настройка", new Size(560, 420));
    }

    // Применяет шрифт из настроек ко всему главному окну и открытому разделу
    private void ApplyAppearance()
    {
        ApplyTheme();
        Font = Ui(0);
        _menu.Font = Ui(0);
        DistributeMenuItems();
        _lblHeaderTitle.Font = Ui(4);
        _lblWelcome.Font = Ui(16, FontStyle.Bold);
        _lblSubtext.Font = Ui(3.5f);
        _sectionTitle.Font = Ui(2, FontStyle.Bold);
        _lblHeaderRole.Font = Ui(2, FontStyle.Bold);
        PlaceHeaderRole();
        if (_section != null && !_section.IsDisposed) AppSettings.Apply(_section);
        _layoutWelcome();
        CenterCard();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.W) && _section != null)
        {
            CloseSection();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private class CustomMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly Palette _p;

        public CustomMenuRenderer(Palette p) : base(new DarkColorTable(p))
        {
            _p = p;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            Color bg = e.ToolStrip is ToolStripDropDown ? _p.PrimaryDark : e.ToolStrip.BackColor;

            using var brush = new SolidBrush(bg);
            e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            bool isDropDownItem = e.ToolStrip is ToolStripDropDown;
            bool highlighted = e.Item.Selected || e.Item.Pressed;

            Color fillColor;
            if (highlighted) fillColor = _p.AccentHover;
            else if (isDropDownItem) fillColor = _p.PrimaryDark;
            else fillColor = e.ToolStrip.BackColor;

            using var brush = new SolidBrush(fillColor);
            e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.Item.Size));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            bool isDropDownItem = e.ToolStrip is ToolStripDropDown;
            bool highlighted = e.Item.Selected || e.Item.Pressed;

            if (highlighted) e.TextColor = Color.White;
            else if (isDropDownItem) e.TextColor = _p.OnPrimary;
            else e.TextColor = _p.Text;

            base.OnRenderItemText(e);
        }
    }

    private class DarkColorTable : ProfessionalColorTable
    {
        private readonly Palette _p;

        public DarkColorTable(Palette p) => _p = p;

        public override Color ToolStripDropDownBackground => _p.PrimaryDark;
        public override Color MenuItemSelected => _p.AccentHover;
        public override Color MenuItemSelectedGradientBegin => _p.AccentHover;
        public override Color MenuItemSelectedGradientEnd => _p.AccentHover;
        public override Color MenuItemPressedGradientBegin => _p.AccentHover;
        public override Color MenuItemPressedGradientEnd => _p.AccentHover;
        public override Color MenuBorder => ControlPaint.Light(_p.PrimaryDark, 0.2f);
        public override Color ImageMarginGradientBegin => ControlPaint.Dark(_p.PrimaryDark, 0.1f);
        public override Color ImageMarginGradientMiddle => ControlPaint.Dark(_p.PrimaryDark, 0.1f);
        public override Color ImageMarginGradientEnd => ControlPaint.Dark(_p.PrimaryDark, 0.1f);
    }
}
