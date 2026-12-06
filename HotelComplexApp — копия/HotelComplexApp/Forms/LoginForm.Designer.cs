namespace HotelComplexApp;

partial class LoginForm
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.pbLogo = new PictureBox();
        this.lblTitle = new Label();
        this.lblHint = new Label();
        this.lblLogin = new Label();
        this.txtLogin = new TextBox();
        this.lblPassword = new Label();
        this.txtPassword = new TextBox();
        this.chkShow = new CheckBox();
        this.btnLogin = new Button();
        this.btnExit = new Button();
        this.mainLayout = new TableLayoutPanel();
        this.buttonLayout = new FlowLayoutPanel();

        ((System.ComponentModel.ISupportInitialize)(this.pbLogo)).BeginInit();
        this.mainLayout.SuspendLayout();
        this.buttonLayout.SuspendLayout();
        this.SuspendLayout();

        this.mainLayout.ColumnCount = 1;
        this.mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.mainLayout.Controls.Add(this.pbLogo, 0, 0);
        this.mainLayout.Controls.Add(this.lblTitle, 0, 1);
        this.mainLayout.Controls.Add(this.lblHint, 0, 2);
        this.mainLayout.Controls.Add(this.lblLogin, 0, 3);
        this.mainLayout.Controls.Add(this.txtLogin, 0, 4);
        this.mainLayout.Controls.Add(this.lblPassword, 0, 5);
        this.mainLayout.Controls.Add(this.txtPassword, 0, 6);
        this.mainLayout.Controls.Add(this.chkShow, 0, 7);
        this.mainLayout.Controls.Add(this.buttonLayout, 0, 8);
        this.mainLayout.BackColor = Color.Transparent;
        this.mainLayout.Dock = DockStyle.Fill;
        this.mainLayout.Padding = new Padding(25, 15, 25, 0);

        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 35F));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        this.mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

        this.pbLogo.Dock = DockStyle.Fill;
        this.pbLogo.SizeMode = PictureBoxSizeMode.Zoom;
        this.pbLogo.TabStop = false;
        this.pbLogo.Margin = new Padding(0, 0, 0, 10);
        this.pbLogo.BackColor = Color.Transparent;

        this.lblTitle.Dock = DockStyle.Fill;
        this.lblTitle.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 13F, FontStyle.Bold);
        this.lblTitle.ForeColor = Color.White;
        this.lblTitle.Text = "Вход в систему гостиничного комплекса";
        this.lblTitle.TextAlign = ContentAlignment.MiddleCenter;
        this.lblTitle.AutoSize = false;

        this.lblHint.Dock = DockStyle.Fill;
        this.lblHint.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 9.5F);
        this.lblHint.ForeColor = Color.LightGray;
        this.lblHint.Text = "Введите имя пользователя и пароль";
        this.lblHint.TextAlign = ContentAlignment.MiddleCenter;
        this.lblHint.AutoSize = false;

        this.lblLogin.AutoSize = true;
        this.lblLogin.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 9.5F);
        this.lblLogin.ForeColor = Color.White;
        this.lblLogin.Text = "Имя пользователя";
        this.lblLogin.Margin = new Padding(0, 5, 0, 2);

        this.txtLogin.Dock = DockStyle.Fill;
        this.txtLogin.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 11F);
        this.txtLogin.BackColor = Color.FromArgb(45, 45, 45);
        this.txtLogin.ForeColor = Color.White;
        this.txtLogin.BorderStyle = BorderStyle.FixedSingle;
        this.txtLogin.Margin = new Padding(0, 0, 0, 10);

        this.lblPassword.AutoSize = true;
        this.lblPassword.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 9.5F);
        this.lblPassword.ForeColor = Color.White;
        this.lblPassword.Text = "Пароль";
        this.lblPassword.Margin = new Padding(0, 5, 0, 2);

        this.txtPassword.Dock = DockStyle.Fill;
        this.txtPassword.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 11F);
        this.txtPassword.BackColor = Color.FromArgb(45, 45, 45);
        this.txtPassword.ForeColor = Color.White;
        this.txtPassword.BorderStyle = BorderStyle.FixedSingle;
        this.txtPassword.UseSystemPasswordChar = true;
        this.txtPassword.Margin = new Padding(0, 0, 0, 10);

        this.chkShow.AutoSize = true;
        this.chkShow.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 9F);
        this.chkShow.ForeColor = Color.LightGray;
        this.chkShow.Text = "Показать пароль";
        this.chkShow.Margin = new Padding(0, 5, 0, 10);

        this.buttonLayout.Dock = DockStyle.Fill;
        this.buttonLayout.FlowDirection = FlowDirection.LeftToRight;
        this.buttonLayout.WrapContents = false;
        this.buttonLayout.Margin = new Padding(0);
        this.buttonLayout.BackColor = Color.Transparent;
        this.buttonLayout.Controls.Add(this.btnLogin);
        this.buttonLayout.Controls.Add(this.btnExit);

        this.btnLogin.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10F, FontStyle.Bold);
        this.btnLogin.Text = "Войти";
        this.btnLogin.Size = new Size(140, 40);
        this.btnLogin.BackColor = Color.FromArgb(30, 120, 70);
        this.btnLogin.ForeColor = Color.White;
        this.btnLogin.FlatStyle = FlatStyle.Flat;
        this.btnLogin.FlatAppearance.BorderSize = 0;
        this.btnLogin.Margin = new Padding(0, 0, 20, 0);
        this.btnLogin.Click += btnLogin_Click;

        this.btnExit.Font = new Font(HotelComplexApp.Services.AppSettings.FontFamily, 10F);
        this.btnExit.Text = "Отмена";
        this.btnExit.Size = new Size(140, 40);
        this.btnExit.BackColor = Color.FromArgb(60, 60, 60);
        this.btnExit.ForeColor = Color.White;
        this.btnExit.FlatStyle = FlatStyle.Flat;
        this.btnExit.FlatAppearance.BorderSize = 0;
        this.btnExit.Margin = new Padding(0, 0, 0, 0);
        this.btnExit.Click += btnExit_Click;

        this.AcceptButton = this.btnLogin;
        this.CancelButton = this.btnExit;
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(375, 430);
        this.Controls.Add(this.mainLayout);
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "Вход в систему";
        this.Name = "LoginForm";

        ((System.ComponentModel.ISupportInitialize)(this.pbLogo)).EndInit();
        this.mainLayout.ResumeLayout(false);
        this.mainLayout.PerformLayout();
        this.buttonLayout.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    private PictureBox pbLogo;
    private Label lblTitle;
    private Label lblHint;
    private Label lblLogin;
    private TextBox txtLogin;
    private Label lblPassword;
    private TextBox txtPassword;
    private CheckBox chkShow;
    private Button btnLogin;
    private Button btnExit;
    private TableLayoutPanel mainLayout;
    private FlowLayoutPanel buttonLayout;
}