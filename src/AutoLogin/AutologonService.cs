using System.Security.Principal;
using Microsoft.Win32;

namespace AutoLogin;

internal sealed record AutologonStatus(
    bool Enabled,
    string? UserName,
    string? Domain,
    bool HelloOnlyEnabled,
    bool AzureAdJoined);

internal static class AutologonService
{
    private const string WinlogonKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon";
    private const string PasswordLessKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\PasswordLess\Device";
    private const string StateKeyPath = @"SOFTWARE\AutoLogin";

    private const string AutoAdminLogonValue = "AutoAdminLogon";
    private const string DefaultUserNameValue = "DefaultUserName";
    private const string DefaultDomainNameValue = "DefaultDomainName";
    private const string DefaultPasswordValue = "DefaultPassword";
    private const string AutoLogonCountValue = "AutoLogonCount";
    private const string MicrosoftAccountDomain = "MicrosoftAccount";

    private const string PasswordLessBuildVersionValue = "DevicePasswordLessBuildVersion";
    private const string PreviousPasswordLessValue = "PasswordLessPrevious";

    public static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static AutologonStatus ReadStatus()
    {
        using var winlogon = Registry.LocalMachine.OpenSubKey(WinlogonKeyPath);
        string? userName = winlogon?.GetValue(DefaultUserNameValue) as string;
        string? domain = winlogon?.GetValue(DefaultDomainNameValue) as string;
        bool enabled = string.Equals(
            winlogon?.GetValue(AutoAdminLogonValue) as string,
            "1",
            StringComparison.OrdinalIgnoreCase);

        bool helloOnly = false;
        using (var passwordLess = Registry.LocalMachine.OpenSubKey(PasswordLessKeyPath))
        {
            if (passwordLess?.GetValue(PasswordLessBuildVersionValue) is int value)
            {
                helloOnly = value != 0;
            }
        }

        return new AutologonStatus(
            Enabled: enabled && !string.IsNullOrWhiteSpace(userName),
            UserName: userName,
            Domain: domain,
            HelloOnlyEnabled: helloOnly,
            AzureAdJoined: IsAzureAdJoined());
    }

    public static void Enable(string rawLogin, string password, bool disableHelloOnly)
    {
        if (!IsAdministrator())
        {
            throw new UnauthorizedAccessException("Для изменения настроек нужны права администратора.");
        }

        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Пароль не может быть пустым.", nameof(password));
        }

        if (password.Length > 256)
        {
            throw new ArgumentException("Пароль слишком длинный (максимум 256 символов).", nameof(password));
        }

        var (userName, domain, _) = ParseLogin(rawLogin);

        using var winlogon = Registry.LocalMachine.OpenSubKey(WinlogonKeyPath, writable: true)
            ?? throw new InvalidOperationException("Не удалось открыть раздел Winlogon в реестре.");

        using var passwordLess = disableHelloOnly
            ? Registry.LocalMachine.OpenSubKey(PasswordLessKeyPath, writable: true)
            : null;

        var oldAutoAdminLogon = Capture(winlogon, AutoAdminLogonValue);
        var oldUserName = Capture(winlogon, DefaultUserNameValue);
        var oldDomain = Capture(winlogon, DefaultDomainNameValue);
        var oldPlainPassword = Capture(winlogon, DefaultPasswordValue);
        var oldLogonCount = Capture(winlogon, AutoLogonCountValue);

        int? previousPasswordLess = null;
        if (passwordLess?.GetValue(PasswordLessBuildVersionValue) is int helloValue && helloValue != 0)
        {
            previousPasswordLess = helloValue;
        }

        string? previousSecret = null;
        try
        {
            previousSecret = LsaSecret.ReadDefaultPassword();
        }
        catch
        {
        }

        bool secretStored = false;
        try
        {
            winlogon.SetValue(AutoAdminLogonValue, "1", RegistryValueKind.String);
            winlogon.SetValue(DefaultUserNameValue, userName, RegistryValueKind.String);
            winlogon.SetValue(DefaultDomainNameValue, domain, RegistryValueKind.String);

            winlogon.DeleteValue(DefaultPasswordValue, throwOnMissingValue: false);
            winlogon.DeleteValue(AutoLogonCountValue, throwOnMissingValue: false);
            winlogon.Flush();

            LsaSecret.StoreDefaultPassword(password);
            secretStored = true;

            if (!LsaSecret.DefaultPasswordExists())
            {
                throw new InvalidOperationException("Пароль не сохранился в защищённом хранилище Windows.");
            }

            if (previousPasswordLess is int previous)
            {
                passwordLess!.SetValue(PasswordLessBuildVersionValue, 0, RegistryValueKind.DWord);
                passwordLess.Flush();

                using var state = Registry.LocalMachine.CreateSubKey(StateKeyPath, writable: true);
                state?.SetValue(PreviousPasswordLessValue, previous, RegistryValueKind.DWord);
                state?.Flush();
            }
        }
        catch
        {
            if (previousSecret is not null)
            {
                try
                {
                    LsaSecret.StoreDefaultPassword(previousSecret);
                }
                catch
                {
                    TryDeleteNewSecret(secretStored);
                }
            }
            else
            {
                TryDeleteNewSecret(secretStored);
            }

            Restore(winlogon, AutoAdminLogonValue, oldAutoAdminLogon);
            Restore(winlogon, DefaultUserNameValue, oldUserName);
            Restore(winlogon, DefaultDomainNameValue, oldDomain);
            Restore(winlogon, DefaultPasswordValue, oldPlainPassword);
            Restore(winlogon, AutoLogonCountValue, oldLogonCount);

            if (previousPasswordLess is int restoreValue && passwordLess is not null)
            {
                try
                {
                    passwordLess.SetValue(PasswordLessBuildVersionValue, restoreValue, RegistryValueKind.DWord);
                    passwordLess.Flush();
                }
                catch
                {
                }
            }

            throw;
        }
    }

    public static void Disable()
    {
        if (!IsAdministrator())
        {
            throw new UnauthorizedAccessException("Для изменения настроек нужны права администратора.");
        }

        using (var winlogon = Registry.LocalMachine.OpenSubKey(WinlogonKeyPath, writable: true)
                   ?? throw new InvalidOperationException("Не удалось открыть раздел Winlogon в реестре."))
        {
            winlogon.SetValue(AutoAdminLogonValue, "0", RegistryValueKind.String);
            winlogon.DeleteValue(DefaultPasswordValue, throwOnMissingValue: false);
            winlogon.DeleteValue(AutoLogonCountValue, throwOnMissingValue: false);
            winlogon.DeleteValue(DefaultUserNameValue, throwOnMissingValue: false);
            winlogon.DeleteValue(DefaultDomainNameValue, throwOnMissingValue: false);
            winlogon.Flush();
        }

        LsaSecret.DeleteDefaultPassword();
        RestorePasswordLessRestriction();
    }

    public static (string UserName, string Domain, bool IsMicrosoftAccount) ParseLogin(string rawLogin)
    {
        string login = (rawLogin ?? string.Empty).Trim();
        if (login.Length == 0)
        {
            throw new ArgumentException("Введите логин.", nameof(rawLogin));
        }

        if (login.Length > 256)
        {
            throw new ArgumentException("Логин слишком длинный.", nameof(rawLogin));
        }

        if (login.StartsWith('\\') || login.EndsWith('\\'))
        {
            throw new ArgumentException("Некорректный логин.", nameof(rawLogin));
        }

        int slash = login.IndexOf('\\');
        if (slash > 0 && slash < login.Length - 1)
        {
            string domain = login[..slash].Trim();
            string user = login[(slash + 1)..].Trim();
            if (user.Length == 0)
            {
                throw new ArgumentException("После «\\» должно быть имя пользователя.", nameof(rawLogin));
            }

            bool isMsa = domain.Equals(MicrosoftAccountDomain, StringComparison.OrdinalIgnoreCase);
            return (user, isMsa ? MicrosoftAccountDomain : domain, isMsa);
        }

        if (login.Contains('@'))
        {
            if (login.Any(char.IsWhiteSpace))
            {
                throw new ArgumentException("Логин не должен содержать пробелы.", nameof(rawLogin));
            }

            return (login, MicrosoftAccountDomain, true);
        }

        if (login.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException("Логин не должен содержать пробелы.", nameof(rawLogin));
        }

        return (login, Environment.MachineName, false);
    }

    private static bool IsAzureAdJoined()
    {
        using var joinInfo = Registry.LocalMachine.OpenSubKey(
            @"SYSTEM\CurrentControlSet\Control\CloudDomainJoin\JoinInfo");
        return joinInfo is not null && joinInfo.SubKeyCount > 0;
    }

    private static void RestorePasswordLessRestriction()
    {
        using var state = Registry.LocalMachine.OpenSubKey(StateKeyPath);
        if (state?.GetValue(PreviousPasswordLessValue) is not int previous)
        {
            return;
        }

        using var passwordLess = Registry.LocalMachine.OpenSubKey(PasswordLessKeyPath, writable: true);
        passwordLess?.SetValue(PasswordLessBuildVersionValue, previous, RegistryValueKind.DWord);
        passwordLess?.Flush();

        using var writableState = Registry.LocalMachine.OpenSubKey(StateKeyPath, writable: true);
        writableState?.DeleteValue(PreviousPasswordLessValue, throwOnMissingValue: false);
    }

    private static void TryDeleteNewSecret(bool secretStored)
    {
        if (!secretStored)
        {
            return;
        }

        try
        {
            LsaSecret.DeleteDefaultPassword();
        }
        catch
        {
        }
    }

    private readonly record struct RegistrySnapshot(
        bool Exists,
        object? Value,
        RegistryValueKind Kind);

    private static RegistrySnapshot Capture(RegistryKey key, string name)
    {
        object? value = key.GetValue(name, defaultValue: null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (value is null)
        {
            return new RegistrySnapshot(false, null, RegistryValueKind.Unknown);
        }

        return new RegistrySnapshot(true, value, key.GetValueKind(name));
    }

    private static void Restore(RegistryKey key, string name, RegistrySnapshot snapshot)
    {
        try
        {
            if (snapshot.Exists && snapshot.Value is not null)
            {
                key.SetValue(name, snapshot.Value, snapshot.Kind);
            }
            else
            {
                key.DeleteValue(name, throwOnMissingValue: false);
            }

            key.Flush();
        }
        catch
        {
        }
    }
}
