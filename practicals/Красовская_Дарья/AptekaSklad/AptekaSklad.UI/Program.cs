using AptekaSklad.BusinessLogic.Services;
using AptekaSklad.DataAccess;
using AptekaSklad.UI.Forms;

namespace AptekaSklad.UI;

internal static class Program
{
    public static string ConnectionString { get; private set; }

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (s, e) => Messages.Error("Непредвиденная ошибка: " + e.Exception.Message);

        string dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AptekaSklad");
        Directory.CreateDirectory(dataFolder);
        ConnectionString = DatabaseInitializer.ConnectionStringFor(Path.Combine(dataFolder, "apteka.sqlite"));

        try
        {
            DatabaseInitializer.EnsureCreated(ConnectionString);
            if (new AuthService(ConnectionString).CreateFirstAdminIfNeeded("admin", "Admin#2026"))
                Messages.Info("Создана учётная запись администратора.\nЛогин: admin\nПароль: Admin#2026\n\nСмените пароль после первого входа.");
        }
        catch (Exception ex)
        {
            Messages.Error("База данных недоступна: " + ex.Message);
            return;
        }

        // Повторный вход после «Сменить пользователя»
        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) break;
            using var main = new MainForm();
            Application.Run(main);
            if (!main.SwitchUserRequested) break;
        }
    }
}
