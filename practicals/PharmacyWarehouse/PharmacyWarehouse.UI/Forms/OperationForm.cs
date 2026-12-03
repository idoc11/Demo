using System.Data;
using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.UI.Forms
{
    /// <summary>Оформление операции (OperationForm): товар → партия → приход/расход → количество.</summary>
    public class OperationForm : Form
    {
        private readonly ProductService _productService = new ProductService(Program.ConnectionString);
        private readonly StockService _stockService = new StockService(Program.ConnectionString);

        private ComboBox cmbProduct;
        private DataGridView dgvBatches;
        private RadioButton rbIn;
        private RadioButton rbOut;
        private NumericUpDown numQuantity;
        private TextBox txtComment;
        private Button btnRegister;
        private TextBox txtBatchNumber;
        private DateTimePicker dtpExpiryDate;
        private Button btnAddBatch;

        public OperationForm()
        {
            InitializeComponent();
            Load += (s, e) => LoadProducts();
        }

        private void InitializeComponent()
        {
            Text = "Приход и расход товара";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(760, 520);
            MinimumSize = new Size(700, 480);

            var panelTop = new Panel { Dock = DockStyle.Top, Height = 45 };
            cmbProduct = new ComboBox { Location = new Point(90, 10), Width = 400, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbProduct.SelectedIndexChanged += (s, e) => LoadBatches();
            panelTop.Controls.AddRange(new Control[] { UiHelper.Caption("Товар:", 10, 10), cmbProduct });

            dgvBatches = UiHelper.CreateGrid();

            var panelBottom = new Panel { Dock = DockStyle.Bottom, Height = 190 };

            var grpOperation = new GroupBox { Text = "Операция с выбранной партией", Location = new Point(10, 5), Size = new Size(400, 175) };
            rbIn = new RadioButton { Text = "Приход", Location = new Point(15, 25), AutoSize = true, Checked = true };
            rbOut = new RadioButton { Text = "Расход", Location = new Point(120, 25), AutoSize = true };
            numQuantity = new NumericUpDown { Location = new Point(110, 55), Width = 120, Minimum = 0, Maximum = 100000 };
            txtComment = new TextBox { Location = new Point(110, 88), Width = 270 };
            btnRegister = new Button { Text = "Провести операцию", Location = new Point(110, 125), Size = new Size(180, 30) };
            btnRegister.Click += BtnRegister_Click;
            grpOperation.Controls.AddRange(new Control[]
            {
                rbIn, rbOut,
                UiHelper.Caption("Количество:", 15, 55), numQuantity,
                UiHelper.Caption("Комментарий:", 15, 88), txtComment,
                btnRegister
            });

            var grpBatch = new GroupBox { Text = "Новая партия выбранного товара", Location = new Point(420, 5), Size = new Size(330, 175) };
            txtBatchNumber = new TextBox { Location = new Point(130, 25), Width = 180 };
            dtpExpiryDate = new DateTimePicker { Location = new Point(130, 58), Width = 180, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddYears(1) };
            btnAddBatch = new Button { Text = "Добавить партию", Location = new Point(130, 95), Size = new Size(180, 30) };
            btnAddBatch.Click += BtnAddBatch_Click;
            grpBatch.Controls.AddRange(new Control[]
            {
                UiHelper.Caption("Номер серии:", 15, 25), txtBatchNumber,
                UiHelper.Caption("Годен до:", 15, 58), dtpExpiryDate,
                btnAddBatch
            });

            panelBottom.Controls.AddRange(new Control[] { grpOperation, grpBatch });

            Controls.Add(dgvBatches);
            Controls.Add(panelTop);
            Controls.Add(panelBottom);
        }

        // SQLite возвращает INTEGER как Int64, поэтому приводим через Convert
        private int SelectedProductId => cmbProduct.SelectedValue is long or int ? Convert.ToInt32(cmbProduct.SelectedValue) : 0;

        private void LoadProducts()
        {
            try
            {
                cmbProduct.DisplayMember = "Name";
                cmbProduct.ValueMember = "ProductId";
                cmbProduct.DataSource = _productService.GetAll();
                if (cmbProduct.Items.Count == 0)
                    UiHelper.Info("Справочник товаров пуст. Сначала добавьте товар в разделе «Товары».");
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось загрузить товары:\n{ex.Message}");
            }
        }

        private void LoadBatches()
        {
            if (SelectedProductId == 0) return;
            try
            {
                dgvBatches.DataSource = _stockService.GetBatches(SelectedProductId);
                UiHelper.SetHeaders(dgvBatches, new Dictionary<string, string>
                {
                    ["BatchNumber"] = "Партия (серия)", ["Quantity"] = "Остаток", ["ExpiryDate"] = "Годен до"
                }, "BatchId");
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось загрузить партии:\n{ex.Message}");
            }
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            if (dgvBatches.CurrentRow?.DataBoundItem is not DataRowView batch)
            {
                UiHelper.Warning("Выберите партию в таблице. Если партии нет — добавьте её справа.");
                return;
            }

            string type = rbIn.Checked ? "IN" : "OUT";
            string result = _stockService.RegisterOperation(Convert.ToInt32(batch["BatchId"]), type,
                (int)numQuantity.Value, Session.UserId, txtComment.Text.Trim());

            if (result.StartsWith("Ошибка")) UiHelper.Error(result);
            else if (UiHelper.ShowResult(result))
            {
                numQuantity.Value = 0;
                txtComment.Clear();
                LoadBatches();
            }
        }

        private void BtnAddBatch_Click(object sender, EventArgs e)
        {
            try
            {
                if (UiHelper.ShowResult(_stockService.AddBatch(SelectedProductId, txtBatchNumber.Text, dtpExpiryDate.Value.Date)))
                {
                    txtBatchNumber.Clear();
                    LoadBatches();
                }
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось добавить партию:\n{ex.Message}");
            }
        }
    }
}
