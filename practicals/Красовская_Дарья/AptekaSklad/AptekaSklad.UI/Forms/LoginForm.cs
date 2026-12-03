using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

public class LoginForm : Form
{
    private readonly AuthService _authService = new(Program.ConnectionString);
    private readonly ErrorProvider errorProvider = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private TextBox txtLogin;
    private TextBox txtPassword;
    private CheckBox chkShowPassword;
    private Button btnSignIn;
    private Button btnCancel;

    public LoginForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "Авторизация";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);

        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));

        var lblTitle = new Label
        {
            Text = "Склад аптеки", AutoSize = true, Font = new Font(Font.FontFamily, 14, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 12)
        };
        layout.Controls.Add(lblTitle, 0, 0);
        layout.SetColumnSpan(lblTitle, 2);

        txtLogin = new TextBox { Dock = DockStyle.Fill };
        txtPassword = new TextBox { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
        chkShowPassword = new CheckBox { Text = "Показать пароль", AutoSize = true };
        chkShowPassword.CheckedChanged += (s, e) => txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;

        layout.Controls.Add(new Label { Text = "Логин", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(txtLogin, 1, 1);
        layout.Controls.Add(new Label { Text = "Пароль", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        layout.Controls.Add(txtPassword, 1, 2);
        layout.Controls.Add(chkShowPassword, 1, 3);

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, AutoSize = true };
        btnSignIn = new Button { Text = "Войти", AutoSize = true };
        btnSignIn.Click += BtnSignIn_Click;
        buttons.Controls.AddRange(new Control[] { btnCancel, btnSignIn });
        layout.Controls.Add(buttons, 0, 4);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = btnSignIn;
        CancelButton = btnCancel;
    }

    private void BtnSignIn_Click(object sender, EventArgs e)
    {
        // Визуальные подсказки у пустых полей
        errorProvider.SetError(txtLogin, string.IsNullOrWhiteSpace(txtLogin.Text) ? "Введите логин" : "");
        errorProvider.SetError(txtPassword, txtPassword.Text.Length == 0 ? "Введите пароль" : "");

        try
        {
            var result = _authService.SignIn(txtLogin.Text, txtPassword.Text, out var user);
            if (!result.Success)
            {
                Messages.Warn(result.Message);
                txtPassword.SelectAll();
                txtPassword.Focus();
                return;
            }

            Session.Start(user);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось проверить учётные данные: " + ex.Message);
        }
    }
}
