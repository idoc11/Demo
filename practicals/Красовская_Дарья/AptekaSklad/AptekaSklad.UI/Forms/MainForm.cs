using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

public class MainForm : Form
{
    private MenuStrip menuMain;
    private ToolStripMenuItem mnuAdministration;
    private StatusStrip statusMain;
    private ToolStripStatusLabel lblStatusUser;
    private ToolStripStatusLabel lblStatusExpiring;

    public bool SwitchUserRequested { get; private set; }

    public MainForm()
    {
        InitializeComponent();
        Load += MainForm_Load;
    }

    private void InitializeComponent()
    {
        Text = "Учёт товара на складе аптеки";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(820, 480);

        menuMain = new MenuStrip();
        var mnuFile = new ToolStripMenuItem("Файл");
        mnuFile.DropDownItems.Add("Сменить пользователя", null, (s, e) => { SwitchUserRequested = true; Close(); });
        mnuFile.DropDownItems.Add(new ToolStripSeparator());
        mnuFile.DropDownItems.Add("Выход", null, (s, e) => Close());

        var mnuCatalog = new ToolStripMenuItem("Справочники");
        mnuCatalog.DropDownItems.Add("Товары…", null, (s, e) => Open(new ProductForm()));

        var mnuStock = new ToolStripMenuItem("Склад");
        mnuStock.DropDownItems.Add("Приход и расход…", null, (s, e) => Open(new OperationForm()));

        var mnuReports = new ToolStripMenuItem("Отчёты");
        mnuReports.DropDownItems.Add("Остатки и движение…", null, (s, e) => Open(new ReportForm()));

        mnuAdministration = new ToolStripMenuItem("Администрирование");
        mnuAdministration.DropDownItems.Add("Пользователи…", null, (s, e) => Open(new UserForm()));

        menuMain.Items.AddRange(new ToolStripItem[] { mnuFile, mnuCatalog, mnuStock, mnuReports, mnuAdministration });

        statusMain = new StatusStrip();
        lblStatusUser = new ToolStripStatusLabel();
        lblStatusExpiring = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleRight };
        statusMain.Items.AddRange(new ToolStripItem[] { lblStatusUser, lblStatusExpiring });

        var lblWelcome = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.DimGray,
            Font = new Font(Font.FontFamily, 12),
            Text = "Выберите раздел в меню:\nСправочники → Товары, Склад → Приход и расход, Отчёты"
        };

        Controls.Add(lblWelcome);
        Controls.Add(statusMain);
        Controls.Add(menuMain);
        MainMenuStrip = menuMain;
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        lblStatusUser.Text = $"{Session.UserName} — {Session.User.RoleTitle}";

        // Разграничение доступа: раздел пользователей виден только администратору
        if (Session.RoleName != "Admin")
        {
            mnuAdministration.Visible = false;
        }

        CheckExpiryDates(showWarning: true);
    }

    private void CheckExpiryDates(bool showWarning = false)
    {
        try
        {
            var expiring = new StockService(Program.ConnectionString).GetExpiringBatches(30);
            lblStatusExpiring.Text = expiring.Count == 0 ? "Партий с истекающим сроком нет" : $"Истекает срок: {expiring.Count} парт.";
            lblStatusExpiring.ForeColor = expiring.Count == 0 ? Color.DarkGreen : Color.DarkRed;
            if (showWarning && expiring.Count > 0)
                Messages.Warn("В течение 30 дней истекает срок годности:\n\n" + string.Join("\n", expiring) +
                              "\n\nПроверьте эти партии в отчёте «Остатки и движение».");
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось проверить сроки годности: " + ex.Message);
        }
    }

    private void Open(Form form)
    {
        using (form)
            form.ShowDialog(this);
        CheckExpiryDates(); // остатки могли измениться — обновляем строку состояния
    }
}
