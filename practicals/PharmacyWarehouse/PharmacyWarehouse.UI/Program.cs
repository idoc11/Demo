using PharmacyWarehouse.BusinessLogic.Services;
using PharmacyWarehouse.DataAccess;
using PharmacyWarehouse.UI.Forms;

namespace PharmacyWarehouse.UI
{
    internal static class Program
    {
        /// <summary>Строка подключения к файлу pharmacy.db рядом с программой.</summary>
        public static string ConnectionString { get; private set; }

        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();

            string dbPath = Path.Combine(AppContext.BaseDirectory, "pharmacy.db");
            ConnectionString = DatabaseInitializer.BuildConnectionString(dbPath);

            try
            {
                DatabaseInitializer.Initialize(ConnectionString);
                new AuthService(ConnectionString).EnsureDefaultAdmin();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть базу данных:\n{ex.Message}", "Ошибка запуска",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            using var loginForm = new LoginForm(new AuthService(ConnectionString));
            if (loginForm.ShowDialog() == DialogResult.OK)
                Application.Run(new MainForm());
        }
    }
}
