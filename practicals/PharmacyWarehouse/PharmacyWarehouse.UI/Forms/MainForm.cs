using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.UI.Forms
{
    /// <summary>Главная форма с навигацией по разделам.</summary>
    public class MainForm : Form
    {
        private Label lblUser;
        private Button btnProducts;
        private Button btnOperations;
        private Button btnReports;
        private Button btnManageUsers;
        private Button btnLogout;

        public MainForm()
        {
            InitializeComponent();
            Load += MainForm_Load;
        }

        private void InitializeComponent()
        {
            Text = "Склад аптеки";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(360, 300);

            lblUser = new Label { Location = new Point(20, 15), AutoSize = true };
            btnProducts = MakeButton("Товары", 50);
            btnOperations = MakeButton("Приход / расход", 95);
            btnReports = MakeButton("Отчёты", 140);
            btnManageUsers = MakeButton("Пользователи", 185);
            btnLogout = MakeButton("Выход", 240);

            btnProducts.Click += (s, e) => OpenDialog(new ProductForm());
            btnOperations.Click += (s, e) => OpenDialog(new OperationForm());
            btnReports.Click += (s, e) => OpenDialog(new ReportForm());
            btnManageUsers.Click += (s, e) => OpenDialog(new UserForm());
            btnLogout.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { lblUser, btnProducts, btnOperations, btnReports, btnManageUsers, btnLogout });
        }

        private static Button MakeButton(string text, int y) =>
            new Button { Text = text, Location = new Point(20, y), Size = new Size(320, 35) };

        private void MainForm_Load(object sender, EventArgs e)
        {
            lblUser.Text = $"Пользователь: {Session.UserName} ({(Session.IsAdmin ? "администратор" : "фармацевт")})";

            if (Session.RoleName != "Admin")
            {
                btnManageUsers.Visible = false; // управление пользователями только для администратора
            }

            // Предупреждение о партиях с истекающим сроком годности (раздел 5.4)
            try
            {
                List<string> expiring = new StockService(Program.ConnectionString).GetExpiringBatches(30);
                if (expiring.Count > 0)
                {
                    MessageBox.Show("Истекает срок годности (в ближайшие 30 дней):\n\n" + string.Join("\n", expiring),
                        "Предупреждение о сроках годности", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось проверить сроки годности:\n{ex.Message}");
            }
        }

        private static void OpenDialog(Form form)
        {
            using (form) form.ShowDialog();
        }
    }
}
