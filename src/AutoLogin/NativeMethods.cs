using System.Runtime.InteropServices;

namespace AutoLogin;

internal static class NativeMethods
{
    internal const uint PolicyGetPrivateInformation = 0x00000004;
    internal const uint PolicyCreateSecret = 0x00000020;

    [StructLayout(LayoutKind.Sequential)]
    internal struct LsaObjectAttributes
    {
        public uint Length;
        public IntPtr RootDirectory;
        public IntPtr ObjectName;
        public uint Attributes;
        public IntPtr SecurityDescriptor;
        public IntPtr SecurityQualityOfService;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct LsaUnicodeString
    {
        public ushort Length;
        public ushort MaximumLength;
        public IntPtr Buffer;
    }

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true, PreserveSig = true)]
    internal static extern uint LsaOpenPolicy(
        IntPtr systemName,
        ref LsaObjectAttributes objectAttributes,
        uint desiredAccess,
        out IntPtr policyHandle);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true, PreserveSig = true)]
    internal static extern uint LsaStorePrivateData(
        IntPtr policyHandle,
        ref LsaUnicodeString keyName,
        ref LsaUnicodeString privateData);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true, PreserveSig = true)]
    internal static extern uint LsaStorePrivateData(
        IntPtr policyHandle,
        ref LsaUnicodeString keyName,
        IntPtr privateData);

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true, PreserveSig = true)]
    internal static extern uint LsaRetrievePrivateData(
        IntPtr policyHandle,
        ref LsaUnicodeString keyName,
        out IntPtr privateData);

    [DllImport("advapi32.dll", ExactSpelling = true, PreserveSig = true)]
    internal static extern uint LsaNtStatusToWinError(uint status);

    [DllImport("advapi32.dll", ExactSpelling = true, PreserveSig = true)]
    internal static extern uint LsaClose(IntPtr objectHandle);

    [DllImport("advapi32.dll", ExactSpelling = true, PreserveSig = true)]
    internal static extern uint LsaFreeMemory(IntPtr buffer);
}
