using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

/// <summary>Справочник товаров: список с поиском и суммарным остатком; добавление и правка — в диалоге.</summary>
public class ProductForm : Form
{
    private readonly ProductService _productService = new(Program.ConnectionString);
    private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 300 };

    private ToolStrip toolProducts;
    private ToolStripTextBox txtFilter;
    private ToolStripButton btnNew;
    private ToolStripButton btnEdit;
    private ToolStripButton btnRemove;
    private DataGridView gridProducts;
    private Label lblEmpty;

    public ProductForm()
    {
        InitializeComponent();
        Load += (s, e) => RefreshList();
    }

    private void InitializeComponent()
    {
        Text = "Справочник товаров";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(940, 520);

        toolProducts = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 4, 6, 4) };
        btnNew = new ToolStripButton("Добавить");
        btnEdit = new ToolStripButton("Изменить");
        btnRemove = new ToolStripButton("Удалить");
        txtFilter = new ToolStripTextBox { Width = 260, ToolTipText = "Название, действующее вещество или производитель" };
        toolProducts.Items.AddRange(new ToolStripItem[]
        {
            btnNew, btnEdit, btnRemove, new ToolStripSeparator(), new ToolStripLabel("Поиск:"), txtFilter
        });
        btnNew.Click += (s, e) => OpenEditor(0);
        btnEdit.Click += (s, e) =>
        {
            if (SelectedId == 0) Messages.Warn("Выберите товар в списке.");
            else OpenEditor(SelectedId);
        };
        btnRemove.Click += BtnRemove_Click;

        // Поиск запускается после паузы в наборе, а не на каждую букву
        txtFilter.TextChanged += (s, e) => { searchDelay.Stop(); searchDelay.Start(); };
        searchDelay.Tick += (s, e) => { searchDelay.Stop(); RefreshList(); };

        gridProducts = GridStyle.Create();
        gridProducts.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && Session.User.IsAdmin) OpenEditor(SelectedId); };

        lblEmpty = new Label { Dock = DockStyle.Bottom, Height = 24, ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft };

        Controls.Add(gridProducts);
        Controls.Add(lblEmpty);
        Controls.Add(toolProducts);

        // Правка справочника — право администратора (п. 1.2 методички)
        btnNew.Enabled = btnEdit.Enabled = btnRemove.Enabled = Session.User.IsAdmin;
    }

    private int SelectedId =>
        gridProducts.CurrentRow == null ? 0 : Convert.ToInt32(gridProducts.CurrentRow.Cells["ProductId"].Value);

    private void RefreshList()
    {
        try
        {
            var table = _productService.Search(txtFilter.Text);
            gridProducts.DataSource = table;
            GridStyle.Columns(gridProducts,
                ("Name", "Наименование"), ("ActiveIngredient", "Действующее вещество"), ("Manufacturer", "Производитель"),
                ("DosageForm", "Форма"), ("Price", "Цена, руб."), ("TotalQuantity", "Остаток, шт."));
            lblEmpty.Text = table.Rows.Count == 0
                ? (txtFilter.Text.Length > 0 ? "  По запросу ничего не найдено. Измените условие поиска." : "  Справочник пуст.")
                : $"  Найдено товаров: {table.Rows.Count}";
        }
        catch (Exception ex)
        {
            Messages.Error("Ошибка загрузки справочника: " + ex.Message);
        }
    }

    private void OpenEditor(int productId)
    {
        using var dialog = new ProductEditDialog(productId);
        if (dialog.ShowDialog(this) == DialogResult.OK) RefreshList();
    }

    private void BtnRemove_Click(object sender, EventArgs e)
    {
        if (SelectedId == 0) { Messages.Warn("Выберите товар в списке."); return; }
        string name = gridProducts.CurrentRow.Cells["Name"].Value.ToString();
        if (!Messages.Confirm($"Удалить товар «{name}» из справочника?")) return;
        try
        {
            if (Messages.Show(_productService.Delete(SelectedId))) RefreshList();
        }
        catch (Exception ex)
        {
            Messages.Error("Ошибка удаления: " + ex.Message);
        }
    }
}
