namespace AutoLogin;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowFatalError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowFatalError(e.ExceptionObject as Exception);

        if (!AutologonService.IsAdministrator())
        {
            MessageBox.Show(
                "Программа должна быть запущена от имени администратора: она изменяет системные "
                + "настройки входа в Windows.\n\nЗакройте это окно и запустите файл ещё раз, "
                + "подтвердив запрос контроля учётных записей (UAC).",
                "Требуются права администратора",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        Application.Run(new MainForm());
    }

    private static void ShowFatalError(Exception? exception)
    {
        string message = exception?.Message ?? "Неизвестная ошибка.";
        MessageBox.Show(
            "Произошла непредвиденная ошибка:\n\n" + message,
            "Автовход в Windows",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
