using System.Data;
using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

/// <summary>Отчёты: остатки (с подсветкой сроков годности и экспортом в Excel) и движение товара за период.</summary>
public class ReportForm : Form
{
    private readonly ReportService _reportService = new(Program.ConnectionString);

    private DataGridView gridStock;
    private DataGridView gridMovement;
    private DateTimePicker dtpFrom;
    private DateTimePicker dtpTo;
    private Label lblTotal;

    public ReportForm()
    {
        InitializeComponent();
        Load += (s, e) => { LoadStock(); LoadMovement(); };
    }

    private void InitializeComponent()
    {
        Text = "Отчёты";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(980, 560);

        var tabs = new TabControl { Dock = DockStyle.Fill };

        // --- Вкладка «Остатки» ---
        var tabStock = new TabPage("Остатки на складе");
        gridStock = GridStyle.Create();
        gridStock.CellFormatting += GridStock_CellFormatting;
        var stockBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
        var btnExport = new Button { Text = "Экспорт в Excel…", AutoSize = true };
        var btnRefreshStock = new Button { Text = "Обновить", AutoSize = true };
        lblTotal = new Label { AutoSize = true, Padding = new Padding(12, 7, 0, 0) };
        var legend = new Label { AutoSize = true, Padding = new Padding(12, 7, 0, 0), ForeColor = Color.DimGray, Text = "розовый — срок истёк, жёлтый — истекает в течение 30 дней" };
        btnExport.Click += BtnExport_Click;
        btnRefreshStock.Click += (s, e) => LoadStock();
        stockBar.Controls.AddRange(new Control[] { btnRefreshStock, btnExport, lblTotal, legend });
        tabStock.Controls.Add(gridStock);
        tabStock.Controls.Add(stockBar);

        // --- Вкладка «Движение товара» ---
        var tabMovement = new TabPage("Движение товара");
        gridMovement = GridStyle.Create();
        var movementBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
        dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Value = DateTime.Today.AddDays(-30) };
        dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 110, Value = DateTime.Today };
        var btnShow = new Button { Text = "Показать", AutoSize = true };
        btnShow.Click += (s, e) => LoadMovement();
        movementBar.Controls.AddRange(new Control[]
        {
            new Label { Text = "с", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, dtpFrom,
            new Label { Text = "по", AutoSize = true, Padding = new Padding(0, 7, 0, 0) }, dtpTo, btnShow
        });
        tabMovement.Controls.Add(gridMovement);
        tabMovement.Controls.Add(movementBar);

        tabs.TabPages.AddRange(new[] { tabStock, tabMovement });
        Controls.Add(tabs);
    }

    private void LoadStock()
    {
        try
        {
            var table = _reportService.GetStockSummary();
            gridStock.DataSource = table;
            gridStock.Columns["DaysLeft"].Visible = false;
            double total = table.AsEnumerable().Sum(r => Convert.ToDouble(r["Стоимость, руб."]));
            lblTotal.Text = $"Партий: {table.Rows.Count}, стоимость остатков: {total:N2} руб.";
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось построить отчёт по остаткам: " + ex.Message);
        }
    }

    private void LoadMovement()
    {
        if (dtpFrom.Value.Date > dtpTo.Value.Date)
        {
            Messages.Warn("Дата начала периода позже даты окончания. Исправьте период.");
            return;
        }
        try
        {
            gridMovement.DataSource = _reportService.GetMovement(dtpFrom.Value, dtpTo.Value);
            if (gridMovement.Rows.Count == 0 && Visible)
                Messages.Info("За выбранный период операций нет.");
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось загрузить движение товара: " + ex.Message);
        }
    }

    // Подсветка строк по сроку годности
    private void GridStock_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (gridStock.Rows[e.RowIndex].DataBoundItem is not DataRowView row) return;
        long daysLeft = Convert.ToInt64(row["DaysLeft"]);
        if (daysLeft < 0) e.CellStyle.BackColor = Color.MistyRose;
        else if (daysLeft <= 30) e.CellStyle.BackColor = Color.LightYellow;
    }

    private void BtnExport_Click(object sender, EventArgs e)
    {
        if (gridStock.DataSource is not DataTable table || table.Rows.Count == 0)
        {
            Messages.Warn("Нет данных для выгрузки: на складе нет партий с остатком.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить отчёт",
            Filter = "Книга Excel (*.xlsx)|*.xlsx",
            FileName = $"Остатки_аптеки_{DateTime.Today:yyyyMMdd}.xlsx"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            _reportService.ExportStockReport(table, dialog.FileName);
            Messages.Info("Файл сохранён:\n" + dialog.FileName);
        }
        catch (IOException)
        {
            Messages.Error("Файл занят другой программой. Закройте его в Excel и повторите выгрузку.");
        }
        catch (Exception ex)
        {
            Messages.Error("Ошибка выгрузки: " + ex.Message);
        }
    }
}
