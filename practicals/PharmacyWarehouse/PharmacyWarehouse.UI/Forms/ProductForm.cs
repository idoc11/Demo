using System.Data;
using PharmacyWarehouse.BusinessLogic.Models;
using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.UI.Forms
{
    /// <summary>Управление товарами (ProductForm): список, поиск, добавление, редактирование, удаление.</summary>
    public class ProductForm : Form
    {
        private readonly ProductService _productService = new ProductService(Program.ConnectionString);
        private int _selectedProductId;

        private DataGridView dgvProducts;
        private TextBox txtSearch;
        private TextBox txtName;
        private TextBox txtActiveIngredient;
        private TextBox txtManufacturer;
        private TextBox txtDosageForm;
        private NumericUpDown numPrice;
        private CheckBox chkRequiresPrescription;
        private Button btnAdd;
        private Button btnUpdate;
        private Button btnDelete;
        private Button btnClear;

        public ProductForm()
        {
            InitializeComponent();
            Load += (s, e) => LoadProducts();
        }

        private void InitializeComponent()
        {
            Text = "Товары";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 560);
            MinimumSize = new Size(800, 500);

            dgvProducts = UiHelper.CreateGrid();
            dgvProducts.SelectionChanged += DgvProducts_SelectionChanged;

            var panelSearch = new Panel { Dock = DockStyle.Top, Height = 40 };
            txtSearch = new TextBox { Location = new Point(130, 8), Width = 300, PlaceholderText = "наименование или действующее вещество" };
            txtSearch.TextChanged += (s, e) => LoadProducts();
            panelSearch.Controls.AddRange(new Control[] { UiHelper.Caption("Поиск:", 10, 8), txtSearch });

            var panelEdit = new Panel { Dock = DockStyle.Bottom, Height = 170 };
            txtName = new TextBox { Location = new Point(130, 10), Width = 300 };
            txtActiveIngredient = new TextBox { Location = new Point(130, 40), Width = 300 };
            txtManufacturer = new TextBox { Location = new Point(130, 70), Width = 300 };
            txtDosageForm = new TextBox { Location = new Point(130, 100), Width = 300 };
            numPrice = new NumericUpDown { Location = new Point(580, 10), Width = 120, DecimalPlaces = 2, Maximum = 1000000 };
            chkRequiresPrescription = new CheckBox { Text = "Рецептурный отпуск", Location = new Point(580, 42), AutoSize = true };
            btnAdd = new Button { Text = "Добавить", Location = new Point(130, 132), Size = new Size(110, 30) };
            btnUpdate = new Button { Text = "Сохранить", Location = new Point(250, 132), Size = new Size(110, 30) };
            btnDelete = new Button { Text = "Удалить", Location = new Point(370, 132), Size = new Size(110, 30) };
            btnClear = new Button { Text = "Очистить", Location = new Point(490, 132), Size = new Size(110, 30) };
            btnAdd.Click += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnClear.Click += (s, e) => ClearFields();

            panelEdit.Controls.AddRange(new Control[]
            {
                UiHelper.Caption("Наименование*:", 10, 10), txtName,
                UiHelper.Caption("Действ. вещество:", 10, 40), txtActiveIngredient,
                UiHelper.Caption("Производитель:", 10, 70), txtManufacturer,
                UiHelper.Caption("Форма выпуска:", 10, 100), txtDosageForm,
                UiHelper.Caption("Цена, ₽*:", 470, 10), numPrice, chkRequiresPrescription,
                btnAdd, btnUpdate, btnDelete, btnClear
            });

            // Сначала элемент с Dock = Fill, затем панели сверху и снизу
            Controls.Add(dgvProducts);
            Controls.Add(panelSearch);
            Controls.Add(panelEdit);

            // Справочник товаров редактирует только администратор
            bool canEdit = Session.IsAdmin;
            btnAdd.Enabled = btnUpdate.Enabled = btnDelete.Enabled = canEdit;
        }

        private void LoadProducts()
        {
            try
            {
                dgvProducts.DataSource = _productService.GetAll(txtSearch.Text);
                UiHelper.SetHeaders(dgvProducts, new Dictionary<string, string>
                {
                    ["Name"] = "Наименование", ["ActiveIngredient"] = "Действующее вещество",
                    ["Manufacturer"] = "Производитель", ["DosageForm"] = "Форма выпуска",
                    ["Price"] = "Цена, ₽", ["RequiresPrescription"] = "Рецептурный"
                }, "ProductId");
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Не удалось загрузить список товаров:\n{ex.Message}");
            }
        }

        private void DgvProducts_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvProducts.CurrentRow?.DataBoundItem is not DataRowView row) return;
            _selectedProductId = Convert.ToInt32(row["ProductId"]);
            txtName.Text = row["Name"].ToString();
            txtActiveIngredient.Text = row["ActiveIngredient"].ToString();
            txtManufacturer.Text = row["Manufacturer"].ToString();
            txtDosageForm.Text = row["DosageForm"].ToString();
            numPrice.Value = Convert.ToDecimal(row["Price"]);
            chkRequiresPrescription.Checked = Convert.ToInt32(row["RequiresPrescription"]) == 1;
        }

        private Product ReadProduct() => new Product
        {
            ProductId = _selectedProductId,
            Name = txtName.Text,
            ActiveIngredient = txtActiveIngredient.Text.Trim(),
            Manufacturer = txtManufacturer.Text.Trim(),
            DosageForm = txtDosageForm.Text.Trim(),
            Price = (double)numPrice.Value,
            RequiresPrescription = chkRequiresPrescription.Checked
        };

        private void BtnAdd_Click(object sender, EventArgs e) => Run(() => _productService.Add(ReadProduct()));

        private void BtnUpdate_Click(object sender, EventArgs e) => Run(() => _productService.Update(ReadProduct()));

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedProductId <= 0) { UiHelper.Warning("Выберите товар в таблице."); return; }
            if (MessageBox.Show($"Удалить товар «{txtName.Text}»?", "Подтверждение удаления",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Run(() => _productService.Delete(_selectedProductId));
        }

        /// <summary>Выполняет операцию сервиса, показывает результат и обновляет таблицу.</summary>
        private void Run(Func<string> operation)
        {
            try
            {
                if (UiHelper.ShowResult(operation()))
                {
                    LoadProducts();
                    ClearFields();
                }
            }
            catch (Exception ex)
            {
                UiHelper.Error($"Ошибка при работе с базой данных:\n{ex.Message}");
            }
        }

        private void ClearFields()
        {
            _selectedProductId = 0;
            txtName.Clear(); txtActiveIngredient.Clear(); txtManufacturer.Clear(); txtDosageForm.Clear();
            numPrice.Value = 0;
            chkRequiresPrescription.Checked = false;
            dgvProducts.ClearSelection();
        }
    }
}
