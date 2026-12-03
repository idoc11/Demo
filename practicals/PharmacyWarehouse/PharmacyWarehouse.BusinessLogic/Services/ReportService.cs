using System.Data;
using ClosedXML.Excel;
using PharmacyWarehouse.DataAccess.Repositories;

namespace PharmacyWarehouse.BusinessLogic.Services
{
    /// <summary>Отчёты: сводка остатков и экспорт в Excel через ClosedXML (раздел 5.3 методички).</summary>
    public class ReportService
    {
        private readonly StockRepository _stock;

        public ReportService(string connectionString) => _stock = new StockRepository(connectionString);

        public DataTable GetStockSummary() => _stock.GetStockSummary();

        public void ExportStockReport(DataTable data, string filePath)
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Остатки на складе");

            // Заголовки
            for (int col = 0; col < data.Columns.Count; col++)
            {
                worksheet.Cell(1, col + 1).Value = data.Columns[col].ColumnName;
                worksheet.Cell(1, col + 1).Style.Font.Bold = true;
                worksheet.Cell(1, col + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            // Данные
            for (int row = 0; row < data.Rows.Count; row++)
            {
                for (int col = 0; col < data.Columns.Count; col++)
                {
                    worksheet.Cell(row + 2, col + 1).Value = data.Rows[row][col]?.ToString() ?? "";
                }
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(filePath);
        }
    }
}
