namespace PharmacyWarehouse.UI
{
    /// <summary>Общие настройки таблиц и окна сообщений с правильными заголовком и пиктограммой.</summary>
    internal static class UiHelper
    {
        public static DataGridView CreateGrid() => new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = SystemColors.Window
        };

        /// <summary>Русские заголовки столбцов; служебные столбцы (Id) скрываются.</summary>
        public static void SetHeaders(DataGridView grid, Dictionary<string, string> headers, params string[] hidden)
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (headers.TryGetValue(column.Name, out string text)) column.HeaderText = text;
                if (hidden.Contains(column.Name)) column.Visible = false;
            }
        }

        public static void Info(string text) =>
            MessageBox.Show(text, "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Warning(string text) =>
            MessageBox.Show(text, "Предупреждение", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Error(string text) =>
            MessageBox.Show(text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);

        /// <summary>Сообщение сервиса: «успешно…» — информация, иначе — предупреждение.</summary>
        public static bool ShowResult(string message)
        {
            bool ok = message.Contains("успешно");
            if (ok) Info(message); else Warning(message);
            return ok;
        }

        public static Label Caption(string text, int x, int y) => new Label { Text = text, Location = new Point(x, y + 3), AutoSize = true };
    }
}
