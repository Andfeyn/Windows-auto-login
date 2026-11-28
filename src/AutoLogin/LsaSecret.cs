using System.ComponentModel;
using System.Runtime.InteropServices;
using static AutoLogin.NativeMethods;

namespace AutoLogin;

internal static class LsaSecret
{
    private const string DefaultPasswordSecret = "DefaultPassword";

    public static void StoreDefaultPassword(string password) => Store(DefaultPasswordSecret, password);

    public static void DeleteDefaultPassword() => Store(DefaultPasswordSecret, null);

    public static string? ReadDefaultPassword()
    {
        IntPtr policy = IntPtr.Zero;
        IntPtr nameBuffer = IntPtr.Zero;
        IntPtr data = IntPtr.Zero;
        try
        {
            OpenPolicy(PolicyGetPrivateInformation, out policy);
            var name = ToUnicodeString(DefaultPasswordSecret, out nameBuffer);
            uint status = LsaRetrievePrivateData(policy, ref name, out data);
            if (status != 0)
            {
                if (IsNotFound(status))
                {
                    return null;
                }

                throw Error(status, "Не удалось прочитать сохранённый пароль");
            }

            var value = Marshal.PtrToStructure<LsaUnicodeString>(data);
            if (value.Buffer == IntPtr.Zero || value.Length == 0)
            {
                return string.Empty;
            }

            return Marshal.PtrToStringUni(value.Buffer, value.Length / 2);
        }
        finally
        {
            if (data != IntPtr.Zero)
            {
                LsaFreeMemory(data);
            }

            if (nameBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(nameBuffer);
            }

            if (policy != IntPtr.Zero)
            {
                LsaClose(policy);
            }
        }
    }

    public static bool DefaultPasswordExists()
    {
        IntPtr policy = IntPtr.Zero;
        IntPtr nameBuffer = IntPtr.Zero;
        IntPtr data = IntPtr.Zero;
        try
        {
            OpenPolicy(PolicyGetPrivateInformation, out policy);
            var name = ToUnicodeString(DefaultPasswordSecret, out nameBuffer);
            uint status = LsaRetrievePrivateData(policy, ref name, out data);
            if (status == 0)
            {
                return true;
            }

            if (IsNotFound(status))
            {
                return false;
            }

            throw Error(status, "Не удалось проверить сохранённый пароль");
        }
        finally
        {
            if (data != IntPtr.Zero)
            {
                LsaFreeMemory(data);
            }

            if (nameBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(nameBuffer);
            }

            if (policy != IntPtr.Zero)
            {
                LsaClose(policy);
            }
        }
    }

    private static void Store(string name, string? value)
    {
        IntPtr policy = IntPtr.Zero;
        IntPtr nameBuffer = IntPtr.Zero;
        IntPtr valueBuffer = IntPtr.Zero;
        int valueByteCount = 0;

        try
        {
            OpenPolicy(PolicyCreateSecret, out policy);
            var key = ToUnicodeString(name, out nameBuffer);

            uint status;
            if (value is null)
            {
                status = LsaStorePrivateData(policy, ref key, IntPtr.Zero);
            }
            else
            {
                var data = ToUnicodeString(value, out valueBuffer);
                valueByteCount = data.Length;
                status = LsaStorePrivateData(policy, ref key, ref data);
            }

            if (status != 0)
            {
                if (value is null && IsNotFound(status))
                {
                    return;
                }

                throw Error(status, value is null
                    ? "Не удалось удалить сохранённый пароль"
                    : "Не удалось сохранить пароль в хранилище Windows");
            }
        }
        finally
        {
            if (valueBuffer != IntPtr.Zero)
            {
                ZeroMemory(valueBuffer, valueByteCount);
                Marshal.FreeHGlobal(valueBuffer);
            }

            if (nameBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(nameBuffer);
            }

            if (policy != IntPtr.Zero)
            {
                LsaClose(policy);
            }
        }
    }

    private static void OpenPolicy(uint access, out IntPtr handle)
    {
        handle = IntPtr.Zero;
        var attributes = new LsaObjectAttributes
        {
            Length = (uint)Marshal.SizeOf<LsaObjectAttributes>(),
        };

        uint status = LsaOpenPolicy(IntPtr.Zero, ref attributes, access, out handle);
        if (status != 0)
        {
            handle = IntPtr.Zero;
            throw Error(status, "Не удалось открыть локальную политику безопасности");
        }
    }

    private static LsaUnicodeString ToUnicodeString(string value, out IntPtr buffer)
    {
        if (value.Length > 16000)
        {
            throw new ArgumentException("Слишком длинное значение для LSA-секрета.", nameof(value));
        }

        buffer = Marshal.StringToHGlobalUni(value);
        return new LsaUnicodeString
        {
            Buffer = buffer,
            Length = (ushort)(value.Length * 2),
            MaximumLength = (ushort)((value.Length + 1) * 2),
        };
    }

    private static void ZeroMemory(IntPtr pointer, int byteCount)
    {
        if (byteCount > 0)
        {
            Marshal.Copy(new byte[byteCount], 0, pointer, byteCount);
        }
    }

    private static bool IsNotFound(uint status)
    {
        if (status == 0)
        {
            return false;
        }

        int error = (int)LsaNtStatusToWinError(status);

        return status is 0xC0000034 or 0xC000003A or 0xC0000225
            || error is 2 or 3 or 1168;
    }

    private static Win32Exception Error(uint status, string message)
    {
        int code = (int)LsaNtStatusToWinError(status);
        return new Win32Exception(code, $"{message} (NTSTATUS 0x{status:X8}).");
    }
}
