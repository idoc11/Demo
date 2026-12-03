namespace AptekaSklad.UI;

internal static class GridStyle
{
    public static DataGridView Create()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None
        };
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 247, 250);
        return grid;
    }

    /// <summary>Подписи столбцов; отсутствующие в словаре служебные столбцы скрываются.</summary>
    public static void Columns(DataGridView grid, params (string Name, string Header)[] visible)
    {
        foreach (DataGridViewColumn column in grid.Columns)
        {
            var match = visible.FirstOrDefault(v => v.Name == column.Name);
            column.Visible = match.Name != null;
            if (match.Name != null) column.HeaderText = match.Header;
        }
    }
}
