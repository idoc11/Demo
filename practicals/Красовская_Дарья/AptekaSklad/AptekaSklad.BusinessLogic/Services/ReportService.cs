using System.Data;
using ClosedXML.Excel;
using AptekaSklad.DataAccess.Repositories;

namespace AptekaSklad.BusinessLogic.Services;

public class ReportService
{
    private readonly StockRepository _repository;

    public ReportService(string connectionString) => _repository = new StockRepository(connectionString);

    public DataTable GetStockSummary() => _repository.GetStockSummary();

    public DataTable GetMovement(DateTime from, DateTime to) => _repository.GetOperations(from.Date, to.Date);

    /// <summary>Выгрузка таблицы в .xlsx через ClosedXML (раздел 5.3). Служебные столбцы (DaysLeft) не выгружаются.</summary>
    public void ExportStockReport(DataTable data, string filePath)
    {
        var columns = data.Columns.Cast<DataColumn>().Where(c => c.ColumnName != "DaysLeft").ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Остатки на складе");

        worksheet.Cell(1, 1).Value = $"Остатки на складе на {DateTime.Now:dd.MM.yyyy HH:mm}";
        worksheet.Cell(1, 1).Style.Font.Bold = true;
        worksheet.Cell(1, 1).Style.Font.FontSize = 14;

        // Заголовки
        for (int col = 0; col < columns.Count; col++)
        {
            var cell = worksheet.Cell(3, col + 1);
            cell.Value = columns[col].ColumnName;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        // Данные
        for (int row = 0; row < data.Rows.Count; row++)
        {
            for (int col = 0; col < columns.Count; col++)
            {
                worksheet.Cell(row + 4, col + 1).Value = data.Rows[row][columns[col]]?.ToString() ?? "";
            }
        }

        worksheet.Range(3, 1, data.Rows.Count + 3, columns.Count).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        worksheet.Columns().AdjustToContents();
        workbook.SaveAs(filePath);
    }
}
