using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

/// <summary>Оформление прихода и расхода по партии.</summary>
public class OperationForm : Form
{
    private readonly ProductService _productService = new(Program.ConnectionString);
    private readonly StockService _stockService = new(Program.ConnectionString);

    private ComboBox cmbProduct;
    private ComboBox cmbBatch;
    private Button btnNewBatch;
    private RadioButton rbIncome;
    private RadioButton rbOutcome;
    private NumericUpDown numQuantity;
    private TextBox txtComment;
    private Button btnApply;
    private Label lblBalance;

    public OperationForm()
    {
        InitializeComponent();
        Load += (s, e) => LoadProducts();
    }

    private void InitializeComponent()
    {
        Text = "Складская операция";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(14);

        var layout = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        cmbProduct = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbBatch = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        btnNewBatch = new Button { Text = "Новая партия…", AutoSize = true };
        var typePanel = new FlowLayoutPanel { AutoSize = true };
        rbIncome = new RadioButton { Text = "Приход", Checked = true, AutoSize = true };
        rbOutcome = new RadioButton { Text = "Расход", AutoSize = true };
        typePanel.Controls.AddRange(new Control[] { rbIncome, rbOutcome });
        numQuantity = new NumericUpDown { Width = 120, Maximum = 100000 };
        txtComment = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "№ накладной, причина списания…" };
        lblBalance = new Label { AutoSize = true, ForeColor = Color.DimGray };
        btnApply = new Button { Text = "Провести", AutoSize = true };

        layout.Controls.Add(new Label { Text = "Товар", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(cmbProduct, 1, 0);
        layout.Controls.Add(new Label { Text = "Партия", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(cmbBatch, 1, 1);
        layout.Controls.Add(btnNewBatch, 2, 1);
        layout.Controls.Add(lblBalance, 1, 2);
        layout.Controls.Add(new Label { Text = "Операция", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(typePanel, 1, 3);
        layout.Controls.Add(new Label { Text = "Количество, шт.", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        layout.Controls.Add(numQuantity, 1, 4);
        layout.Controls.Add(new Label { Text = "Комментарий", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
        layout.Controls.Add(txtComment, 1, 5);
        layout.Controls.Add(btnApply, 1, 6);

        cmbProduct.SelectedIndexChanged += (s, e) => LoadBatches();
        cmbBatch.SelectedIndexChanged += (s, e) => ShowBalance();
        btnNewBatch.Click += BtnNewBatch_Click;
        btnApply.Click += BtnApply_Click;

        Controls.Add(layout);
        AcceptButton = btnApply;
    }

    // Значения ключей из SQLite приходят как Int64 — приводим через Convert
    private int ProductId => cmbProduct.SelectedValue == null ? 0 : Convert.ToInt32(cmbProduct.SelectedValue);
    private int BatchId => cmbBatch.SelectedValue == null ? 0 : Convert.ToInt32(cmbBatch.SelectedValue);

    private void LoadProducts()
    {
        try
        {
            var products = _productService.Search();
            if (products.Rows.Count == 0)
            {
                Messages.Warn("В справочнике нет товаров. Добавьте товар: Справочники → Товары.");
                btnApply.Enabled = btnNewBatch.Enabled = false;
                return;
            }
            cmbProduct.DisplayMember = "Name";
            cmbProduct.ValueMember = "ProductId";
            cmbProduct.DataSource = products;
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось загрузить товары: " + ex.Message);
        }
    }

    private void LoadBatches(int selectBatchId = 0)
    {
        if (ProductId == 0) return;
        try
        {
            cmbBatch.DisplayMember = "Display";
            cmbBatch.ValueMember = "BatchId";
            cmbBatch.DataSource = _stockService.GetBatches(ProductId);
            if (selectBatchId > 0) cmbBatch.SelectedValue = (long)selectBatchId;
            ShowBalance();
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось загрузить партии: " + ex.Message);
        }
    }

    private void ShowBalance()
    {
        lblBalance.Text = BatchId == 0
            ? "У товара нет партий — создайте партию кнопкой «Новая партия…»."
            : $"Текущий остаток партии: {_stockService.GetQuantity(BatchId)} шт.";
    }

    private void BtnNewBatch_Click(object sender, EventArgs e)
    {
        using var dialog = new NewBatchDialog(ProductId, cmbProduct.Text);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadBatches(dialog.CreatedBatchId);
            rbIncome.Checked = true;
            numQuantity.Focus();
        }
    }

    private void BtnApply_Click(object sender, EventArgs e)
    {
        if (BatchId == 0) { Messages.Warn("Выберите партию или создайте новую."); return; }

        string type = rbIncome.Checked ? StockService.Income : StockService.Outcome;
        string result = _stockService.RegisterOperation(BatchId, type, (int)numQuantity.Value, Session.UserId, txtComment.Text.Trim());

        if (result.StartsWith("Ошибка")) Messages.Error(result);
        else if (!result.Contains("успешно")) Messages.Warn(result);
        else
        {
            Messages.Info(result);
            numQuantity.Value = 0;
            txtComment.Clear();
            LoadBatches(BatchId);
        }
    }
}
