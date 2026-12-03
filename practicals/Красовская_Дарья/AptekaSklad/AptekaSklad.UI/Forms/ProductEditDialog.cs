using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.BusinessLogic.Services;

namespace AptekaSklad.UI.Forms;

/// <summary>Карточка товара: добавление (productId = 0) и редактирование.</summary>
public class ProductEditDialog : Form
{
    private readonly ProductService _productService = new(Program.ConnectionString);
    private readonly Product _product;

    private TextBox txtName;
    private TextBox txtIngredient;
    private TextBox txtManufacturer;
    private ComboBox cmbDosageForm;
    private NumericUpDown numPrice;
    private CheckBox chkPrescription;
    private Button btnSave;
    private Button btnCancel;

    public ProductEditDialog(int productId)
    {
        _product = productId == 0 ? new Product() : _productService.Get(productId) ?? new Product();
        InitializeComponent();
        Text = _product.ProductId == 0 ? "Новый товар" : "Изменение товара";
        FillFields();
    }

    private void InitializeComponent()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));

        txtName = new TextBox { Dock = DockStyle.Fill, MaxLength = 200 };
        txtIngredient = new TextBox { Dock = DockStyle.Fill };
        txtManufacturer = new TextBox { Dock = DockStyle.Fill };
        cmbDosageForm = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
        cmbDosageForm.Items.AddRange(new object[] { "таблетки", "капсулы", "сироп", "раствор для инъекций", "мазь", "капли", "порошок" });
        numPrice = new NumericUpDown { Width = 140, DecimalPlaces = 2, Maximum = 999999, ThousandsSeparator = true };
        chkPrescription = new CheckBox { Text = "Отпуск по рецепту", AutoSize = true };

        AddRow(layout, "Наименование *", txtName);
        AddRow(layout, "Действующее вещество", txtIngredient);
        AddRow(layout, "Производитель", txtManufacturer);
        AddRow(layout, "Форма выпуска *", cmbDosageForm);
        AddRow(layout, "Цена, руб. *", numPrice);
        AddRow(layout, "", chkPrescription);

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, AutoSize = true };
        btnSave = new Button { Text = "Сохранить", AutoSize = true };
        btnSave.Click += BtnSave_Click;
        buttons.Controls.AddRange(new Control[] { btnCancel, btnSave });
        layout.Controls.Add(buttons, 0, layout.RowCount);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private static void AddRow(TableLayoutPanel layout, string caption, Control control)
    {
        int row = layout.RowCount++;
        layout.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        layout.Controls.Add(control, 1, row);
    }

    private void FillFields()
    {
        txtName.Text = _product.Name;
        txtIngredient.Text = _product.ActiveIngredient;
        txtManufacturer.Text = _product.Manufacturer;
        cmbDosageForm.Text = _product.DosageForm;
        numPrice.Value = (decimal)Math.Min(_product.Price, (double)numPrice.Maximum);
        chkPrescription.Checked = _product.RequiresPrescription;
    }

    private void BtnSave_Click(object sender, EventArgs e)
    {
        _product.Name = txtName.Text;
        _product.ActiveIngredient = txtIngredient.Text;
        _product.Manufacturer = txtManufacturer.Text;
        _product.DosageForm = cmbDosageForm.Text;
        _product.Price = (double)numPrice.Value;
        _product.RequiresPrescription = chkPrescription.Checked;

        try
        {
            var result = _productService.Save(_product);
            if (!result.Success) { Messages.Warn(result.Message); return; }
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            Messages.Error("Не удалось сохранить товар: " + ex.Message);
        }
    }
}
