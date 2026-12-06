using System.Drawing.Drawing2D;
using HotelComplexApp.Data;
using HotelComplexApp.Models;
using HotelComplexApp.Services;

namespace HotelComplexApp;

public partial class LoginForm : Form
{
    private Image? _bgImage;

    public LoginForm()
    {
        InitializeComponent();
        AppSettings.Load();
        ApplyDesign();
    }

    private void ApplyDesign()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(28, 24, 22);
        ForeColor = Color.White;
        Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10F, FontStyle.Regular);

        LoadBackgroundImage("login_bg", darkenAlpha: 110);

        lblTitle.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 18F, FontStyle.Bold);
        lblTitle.ForeColor = Color.FromArgb(245, 235, 220);

        lblHint.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 9.5F, FontStyle.Regular);
        lblHint.ForeColor = Color.FromArgb(225, 215, 200);

        lblLogin.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10F, FontStyle.Bold);
        lblLogin.ForeColor = Color.FromArgb(245, 235, 220);

        lblPassword.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10F, FontStyle.Bold);
        lblPassword.ForeColor = Color.FromArgb(245, 235, 220);

        chkShow.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 9.5F, FontStyle.Regular);
        chkShow.ForeColor = Color.FromArgb(235, 225, 210);
        chkShow.Height = 25;

        foreach (var txt in new[] { txtLogin, txtPassword })
        {
            txt.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10.5F, FontStyle.Regular);
            txt.BackColor = Color.FromArgb(56, 42, 33);
            txt.ForeColor = Color.White;
            txt.BorderStyle = BorderStyle.FixedSingle;
        }

        btnLogin.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10.5F, FontStyle.Bold);
        btnLogin.BackColor = Color.FromArgb(245, 235, 220);
        btnLogin.ForeColor = Color.FromArgb(56, 42, 33);
        btnLogin.FlatStyle = FlatStyle.Flat;
        btnLogin.FlatAppearance.BorderSize = 0;
        btnLogin.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 218, 198);

        btnExit.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10F, FontStyle.Bold);
        btnExit.BackColor = Color.FromArgb(60, 45, 35);
        btnExit.ForeColor = Color.FromArgb(245, 235, 220);
        btnExit.FlatStyle = FlatStyle.Flat;
        btnExit.FlatAppearance.BorderSize = 1;
        btnExit.FlatAppearance.BorderColor = Color.FromArgb(140, 115, 92);
        btnExit.FlatAppearance.MouseOverBackColor = Color.FromArgb(78, 59, 46);

        LoadLogoImage("logo");

        chkShow.CheckedChanged += (_, _) => txtPassword.UseSystemPasswordChar = !chkShow.Checked;
        Shown += (_, _) => txtLogin.Focus();
        FormClosed += (_, _) => _bgImage?.Dispose();
    }

    private void LoadBackgroundImage(string fileNameWithoutExt, int darkenAlpha = 0)
    {
        string? foundPath = FindAssetFile(fileNameWithoutExt);

        if (foundPath == null) return;

        try
        {
            using var fs = File.OpenRead(foundPath);
            using var temp = Image.FromStream(fs);
            var bmp = new Bitmap(temp);

            if (darkenAlpha > 0)
            {
                using var g = Graphics.FromImage(bmp);
                g.CompositingQuality = CompositingQuality.HighQuality;
                using var brush = new SolidBrush(Color.FromArgb(Math.Clamp(darkenAlpha, 0, 255), 15, 10, 8));
                g.FillRectangle(brush, 0, 0, bmp.Width, bmp.Height);
            }

            _bgImage?.Dispose();
            _bgImage = bmp;
            this.Invalidate();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при чтении картинки:\n{ex.Message}", "Ошибка");
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);

        if (_bgImage != null)
        {
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(_bgImage, this.ClientRectangle);
        }
    }

    private void LoadLogoImage(string fileNameWithoutExt)
    {
        try
        {
            string? foundPath = FindAssetFile(fileNameWithoutExt);
            if (foundPath == null) return;

            using var fs = File.OpenRead(foundPath);
            using var temp = Image.FromStream(fs);
            pbLogo.SizeMode = PictureBoxSizeMode.Zoom;
            pbLogo.Image = new Bitmap(temp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[LoginForm] Ошибка загрузки логотипа: {ex.Message}");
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

    private void btnLogin_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrEmpty(txtPassword.Text))
        {
            MessageBox.Show("Введите логин и пароль.", "Вход", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtLogin.Focus();
            return;
        }

        var login = txtLogin.Text.Trim();

        try
        {
            var user = AuthRepository.Login(login, txtPassword.Text);
            if (user == null)
            {
                AuditLogger.Log(null, "LOGIN_FAIL", $"Логин: {login}");
                MessageBox.Show("Неверный логин или пароль.", "Вход", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.Clear();
                txtPassword.Focus();
                return;
            }

            Session.Current = user;
            AuditLogger.Log(user.Id, "LOGIN");
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка подключения к базе данных:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnExit_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}