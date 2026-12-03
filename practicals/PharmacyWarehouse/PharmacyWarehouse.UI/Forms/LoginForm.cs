using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.UI.Forms
{
    /// <summary>Форма входа (LoginForm).</summary>
    public class LoginForm : Form
    {
        private readonly AuthService _authService;
        private TextBox txtLogin;
        private TextBox txtPassword;
        private Button btnLogin;

        public LoginForm(AuthService authService)
        {
            _authService = authService;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Склад аптеки — вход";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(330, 150);

            txtLogin = new TextBox { Location = new Point(110, 20), Width = 190 };
            txtPassword = new TextBox { Location = new Point(110, 55), Width = 190, UseSystemPasswordChar = true };
            btnLogin = new Button { Text = "Войти", Location = new Point(110, 95), Size = new Size(190, 30) };
            btnLogin.Click += BtnLogin_Click;
            AcceptButton = btnLogin; // вход по Enter

            Controls.AddRange(new Control[]
            {
                UiHelper.Caption("Логин:", 20, 20), txtLogin,
                UiHelper.Caption("Пароль:", 20, 55), txtPassword,
                btnLogin
            });
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            try
            {
                var user = _authService.Login(txtLogin.Text, txtPassword.Text, out string message);
                if (user == null)
                {
                    MessageBox.Show(message, "Ошибка входа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtPassword.Clear();
                    txtPassword.Focus();
                    return;
                }

                Session.UserId = user.UserId;
                Session.UserName = user.FullName;
                Session.RoleName = user.RoleName;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Ошибка подключения к базе данных:\n{ex.Message}");
            }
        }
    }
}
