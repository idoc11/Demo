using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.UI.Forms
{
    /// <summary>Отчёты (ReportForm): сводка остатков с экспортом в Excel и история операций.</summary>
    public class ReportForm : Form
    {
        private readonly ReportService _reportService = new ReportService(Program.ConnectionString);
        private readonly StockService _stockService = new StockService(Program.ConnectionString);

        private DataGridView dgvStock;
        private DataGridView dgvOperations;
        private Button btnRefresh;
        private Button btnExportExcel;

        public ReportForm()
        {
            InitializeComponent();
            Load += (s, e) => LoadReports();
        }

        private void InitializeComponent()
        {
            Text = "Отчёты";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 540);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            var tabStock = new TabPage("Остатки на складе");
            var tabOperations = new TabPage("История операций");
            dgvStock = UiHelper.CreateGrid();
            dgvOperations = UiHelper.CreateGrid();
            tabStock.Controls.Add(dgvStock);
            tabOperations.Controls.Add(dgvOperations);
            tabs.TabPages.AddRange(new[] { tabStock, tabOperations });

            var panelButtons = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            btnRefresh = new Button { Text = "Обновить", Location = new Point(10, 10), Size = new Size(130, 30) };
            btnExportExcel = new Button { Text = "Экспорт в Excel", Location = new Point(150, 10), Size = new Size(150, 30) };
            btnRefresh.Click += (s, e) => LoadReports();
            btnExportExcel.Click += BtnExportExcel_Click;
            panelButtons.Controls.AddRange(new Control[] { btnRefresh, btnExportExcel });

            Controls.Add(tabs);
            Controls.Add(panelButtons);
        }

        private void LoadReports()
        {
            try
            {
                dgvStock.DataSource = _reportService.GetStockSummary();
                dgvOperations.DataSource = _stockService.GetOperations();
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось построить отчёт:\n{ex.Message}");
            }
        }

        private void BtnExportExcel_Click(object sender, EventArgs e)
        {
            var data = _reportService.GetStockSummary();
            if (data.Rows.Count == 0)
            {
                UiHelper.Info("На складе нет партий — отчёт пуст.");
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                FileName = $"Остатки_{DateTime.Now:yyyy-MM-dd}.xlsx"
            };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                _reportService.ExportStockReport(data, dialog.FileName);
                UiHelper.Info($"Отчёт сохранён:\n{dialog.FileName}");
            }
            catch (IOException)
            {
                UiHelper.Error("Не удалось сохранить файл. Возможно, он открыт в Excel — закройте его и повторите.");
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Ошибка экспорта:\n{ex.Message}");
            }
        }
    }
}
