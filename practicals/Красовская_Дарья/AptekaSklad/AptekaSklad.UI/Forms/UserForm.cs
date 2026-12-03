using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

/// <summary>Учётные записи сотрудников (только для администратора).</summary>
public class UserForm : Form
{
    private readonly AuthService _authService = new(Program.ConnectionString);
    private int _editingUserId; // 0 — режим добавления

    private DataGridView gridUsers;
    private GroupBox grpCard;
    private TextBox txtLogin;
    private TextBox txtFullName;
    private TextBox txtPassword;
    private ComboBox cmbRole;
    private CheckBox chkActive;
    private Button btnSave;
    private Button btnNew;

    public UserForm()
    {
        InitializeComponent();
        Load += (s, e) => { RefreshUsers(); StartNew(); };
    }

    private void InitializeComponent()
    {
        Text = "Пользователи";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(900, 460);

        gridUsers = GridStyle.Create();
        gridUsers.SelectionChanged += (s, e) => ShowSelected();

        grpCard = new GroupBox { Dock = DockStyle.Right, Width = 320, Padding = new Padding(10) };
        txtLogin = new TextBox { Location = new Point(110, 30), Width = 190 };
        txtFullName = new TextBox { Location = new Point(110, 65), Width = 190 };
        txtPassword = new TextBox { Location = new Point(110, 100), Width = 190, UseSystemPasswordChar = true };
        cmbRole = new ComboBox { Location = new Point(110, 135), Width = 190, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbRole.Items.AddRange(new object[] { "Фармацевт", "Администратор" });
        chkActive = new CheckBox { Text = "Учётная запись активна", Location = new Point(110, 170), AutoSize = true };
        btnSave = new Button { Text = "Сохранить", Location = new Point(110, 210), Width = 92 };
        btnNew = new Button { Text = "Новый", Location = new Point(208, 210), Width = 92 };
        var hint = new Label
        {
            Location = new Point(12, 250), Size = new Size(295, 60), ForeColor = Color.DimGray,
            Text = "При изменении пароль можно оставить пустым — тогда он не меняется. Снимите «активна», чтобы заблокировать вход."
        };
        btnSave.Click += BtnSave_Click;
        btnNew.Click += (s, e) => StartNew();

        grpCard.Controls.AddRange(new Control[]
        {
            new Label { Text = "Логин *", Location = new Point(12, 33), AutoSize = true }, txtLogin,
            new Label { Text = "ФИО *", Location = new Point(12, 68), AutoSize = true }, txtFullName,
            new Label { Text = "Пароль", Location = new Point(12, 103), AutoSize = true }, txtPassword,
            new Label { Text = "Роль", Location = new Point(12, 138), AutoSize = true }, cmbRole,
            chkActive, btnSave, btnNew, hint
        });

        Controls.Add(gridUsers);
        Controls.Add(grpCard);
    }

    private void RefreshUsers()
    {
        try
        {
            gridUsers.DataSource = _authService.GetUserList(Session.User);
            GridStyle.Columns(gridUsers, ("Login", "Логин"), ("FullName", "ФИО"), ("RoleName", "Роль"), ("IsActive", "Активна"));
        }
        catch (UnauthorizedAccessException ex)
        {
            Messages.Warn(ex.Message);
            Close();
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось загрузить пользователей: " + ex.Message);
        }
    }

    private void StartNew()
    {
        _editingUserId = 0;
        grpCard.Text = "Новый сотрудник";
        txtLogin.Clear(); txtFullName.Clear(); txtPassword.Clear();
        txtPassword.PlaceholderText = "не менее 6 символов";
        cmbRole.SelectedIndex = 0;
        chkActive.Checked = true;
        gridUsers.ClearSelection();
        txtLogin.Focus();
    }

    private void ShowSelected()
    {
        if (gridUsers.CurrentRow == null || !gridUsers.CurrentRow.Selected) return;
        var cells = gridUsers.CurrentRow.Cells;
        _editingUserId = Convert.ToInt32(cells["UserId"].Value);
        grpCard.Text = "Изменение сотрудника";
        txtLogin.Text = cells["Login"].Value.ToString();
        txtFullName.Text = cells["FullName"].Value.ToString();
        txtPassword.Clear();
        txtPassword.PlaceholderText = "оставьте пустым, чтобы не менять";
        cmbRole.SelectedIndex = cells["RoleName"].Value.ToString() == User.AdminRole ? 1 : 0;
        chkActive.Checked = Convert.ToInt64(cells["IsActive"].Value) == 1;
    }

    private void BtnSave_Click(object sender, EventArgs e)
    {
        var user = new User
        {
            UserId = _editingUserId,
            Login = txtLogin.Text,
            FullName = txtFullName.Text,
            RoleName = cmbRole.SelectedIndex == 1 ? User.AdminRole : User.PharmacistRole,
            IsActive = chkActive.Checked
        };

        try
        {
            var result = _editingUserId == 0
                ? _authService.Register(Session.User, user, txtPassword.Text)
                : _authService.Edit(Session.User, user, txtPassword.Text);
            if (Messages.Show(result))
            {
                RefreshUsers();
                StartNew();
            }
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось сохранить: " + ex.Message);
        }
    }
}
