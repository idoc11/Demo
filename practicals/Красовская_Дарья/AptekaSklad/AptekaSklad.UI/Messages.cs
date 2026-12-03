using AptekaSklad.BusinessLogic.Models;

namespace AptekaSklad.UI;

/// <summary>Единый вид сообщений: заголовок и пиктограмма соответствуют типу сообщения.</summary>
internal static class Messages
{
    public static void Info(string text) => MessageBox.Show(text, "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static void Warn(string text) => MessageBox.Show(text, "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public static void Error(string text) => MessageBox.Show(text, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static bool Confirm(string text) =>
        MessageBox.Show(text, "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    public static bool Show(OperationResult result)
    {
        if (result.Success) Info(result.Message); else Warn(result.Message);
        return result.Success;
    }
}
