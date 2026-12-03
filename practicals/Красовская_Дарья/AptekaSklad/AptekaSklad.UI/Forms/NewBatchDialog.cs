using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

public class NewBatchDialog : Form
{
    private readonly StockService _stockService = new(Program.ConnectionString);
    private readonly int _productId;
    private TextBox txtBatchNumber;
    private DateTimePicker dtpExpiry;

    public int CreatedBatchId { get; private set; }

    public NewBatchDialog(int productId, string productName)
    {
        _productId = productId;
        Text = "Новая партия: " + productName;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(380, 140);

        txtBatchNumber = new TextBox { Location = new Point(140, 18), Width = 220 };
        dtpExpiry = new DateTimePicker { Location = new Point(140, 52), Width = 220, Format = DateTimePickerFormat.Long, MinDate = DateTime.Today.AddDays(1) };
        var btnCreate = new Button { Text = "Создать", Location = new Point(140, 92), AutoSize = true };
        var btnCancel = new Button { Text = "Отмена", Location = new Point(250, 92), AutoSize = true, DialogResult = DialogResult.Cancel };
        btnCreate.Click += BtnCreate_Click;

        Controls.AddRange(new Control[]
        {
            new Label { Text = "Номер серии", Location = new Point(16, 21), AutoSize = true }, txtBatchNumber,
            new Label { Text = "Годен до", Location = new Point(16, 55), AutoSize = true }, dtpExpiry,
            btnCreate, btnCancel
        });
        AcceptButton = btnCreate;
        CancelButton = btnCancel;
    }

    private void BtnCreate_Click(object sender, EventArgs e)
    {
        try
        {
            var result = _stockService.CreateBatch(_productId, txtBatchNumber.Text, dtpExpiry.Value, out int batchId);
            if (!result.Success) { Messages.Warn(result.Message); return; }
            CreatedBatchId = batchId;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось создать партию: " + ex.Message);
        }
    }
}
