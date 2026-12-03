using System.Data;
using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.UI.Forms
{
    /// <summary>Управление пользователями (UserForm) — только для администратора.</summary>
    public class UserForm : Form
    {
        private readonly AuthService _authService = new AuthService(Program.ConnectionString);
        private int _selectedUserId;

        private DataGridView dgvUsers;
        private TextBox txtLogin;
        private TextBox txtFullName;
        private TextBox txtPassword;
        private ComboBox cmbRole;
        private Button btnAdd;
        private Button btnUpdate;
        private Button btnBlock;
        private Button btnUnblock;

        // Отображаемое название роли → значение в БД
        private static readonly Dictionary<string, string> Roles = new()
        {
            ["Фармацевт"] = AuthService.PharmacistRole,
            ["Администратор"] = AuthService.AdminRole
        };

        public UserForm()
        {
            InitializeComponent();
            Load += (s, e) => LoadUsers();
        }

        private void InitializeComponent()
        {
            Text = "Пользователи";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(800, 500);

            dgvUsers = UiHelper.CreateGrid();
            dgvUsers.SelectionChanged += DgvUsers_SelectionChanged;

            var panelEdit = new Panel { Dock = DockStyle.Bottom, Height = 150 };
            txtLogin = new TextBox { Location = new Point(110, 10), Width = 220 };
            txtFullName = new TextBox { Location = new Point(110, 40), Width = 220 };
            txtPassword = new TextBox { Location = new Point(110, 70), Width = 220, UseSystemPasswordChar = true, PlaceholderText = "не менее 6 символов" };
            cmbRole = new ComboBox { Location = new Point(460, 10), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbRole.Items.AddRange(Roles.Keys.ToArray());
            cmbRole.SelectedIndex = 0;
            btnAdd = new Button { Text = "Добавить", Location = new Point(110, 108), Size = new Size(110, 30) };
            btnUpdate = new Button { Text = "Сохранить", Location = new Point(230, 108), Size = new Size(110, 30) };
            btnBlock = new Button { Text = "Заблокировать", Location = new Point(350, 108), Size = new Size(130, 30) };
            btnUnblock = new Button { Text = "Разблокировать", Location = new Point(490, 108), Size = new Size(130, 30) };
            btnAdd.Click += (s, e) => Run(() => _authService.CreateUser(Session.CurrentUser, txtLogin.Text, txtPassword.Text, txtFullName.Text, SelectedRole));
            btnUpdate.Click += (s, e) => RunForSelected(id => _authService.UpdateUser(Session.CurrentUser, id, txtLogin.Text, txtFullName.Text, SelectedRole, txtPassword.Text));
            btnBlock.Click += (s, e) => RunForSelected(id => _authService.SetActive(Session.CurrentUser, id, false));
            btnUnblock.Click += (s, e) => RunForSelected(id => _authService.SetActive(Session.CurrentUser, id, true));

            panelEdit.Controls.AddRange(new Control[]
            {
                UiHelper.Caption("Логин*:", 10, 10), txtLogin,
                UiHelper.Caption("ФИО*:", 10, 40), txtFullName,
                UiHelper.Caption("Пароль:", 10, 70), txtPassword,
                UiHelper.Caption("Роль:", 400, 10), cmbRole,
                btnAdd, btnUpdate, btnBlock, btnUnblock
            });

            Controls.Add(dgvUsers);
            Controls.Add(panelEdit);
        }

        private string SelectedRole => Roles[cmbRole.SelectedItem.ToString()];

        private void LoadUsers()
        {
            try
            {
                dgvUsers.DataSource = _authService.GetUsers(Session.CurrentUser);
                UiHelper.SetHeaders(dgvUsers, new Dictionary<string, string>
                {
                    ["Login"] = "Логин", ["FullName"] = "ФИО", ["RoleName"] = "Роль", ["IsActive"] = "Активен (1/0)"
                }, "UserId");
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось загрузить пользователей:\n{ex.Message}");
            }
        }

        private void DgvUsers_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow?.DataBoundItem is not DataRowView row) return;
            _selectedUserId = Convert.ToInt32(row["UserId"]);
            txtLogin.Text = row["Login"].ToString();
            txtFullName.Text = row["FullName"].ToString();
            txtPassword.Clear();
            cmbRole.SelectedItem = Roles.First(r => r.Value == row["RoleName"].ToString()).Key;
        }

        private void RunForSelected(Func<int, string> operation)
        {
            if (_selectedUserId <= 0) { UiHelper.Warning("Выберите пользователя в таблице."); return; }
            Run(() => operation(_selectedUserId));
        }

        private void Run(Func<string> operation)
        {
            try
            {
                if (UiHelper.ShowResult(operation()))
                {
                    txtPassword.Clear();
                    LoadUsers();
                }
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Ошибка при работе с базой данных:\n{ex.Message}");
            }
        }
    }
}
