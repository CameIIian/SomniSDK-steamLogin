using System;
using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace SomniumSteamLogin
{
    public static class WindowsPipeSecurity
    {
        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr memory);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetTokenInformation(IntPtr token, int informationClass, IntPtr buffer, int length, out int needed);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool ConvertSidToStringSidW(IntPtr sid, out IntPtr text);

        public static PipeSecurity CreateForCurrentUser()
        {
            // WindowsIdentity.User is not implemented by Unity 6000.3's Mono.
            // Query this process's Windows access token instead; do not use an account name lookup.
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(), 0x0008 /* TOKEN_QUERY */, out token)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                int needed;
                GetTokenInformation(token, 1 /* TokenUser */, IntPtr.Zero, 0, out needed);
                if (needed <= 0) throw new Win32Exception(Marshal.GetLastWin32Error());
                var buffer = Marshal.AllocHGlobal(needed);
                try
                {
                    if (!GetTokenInformation(token, 1, buffer, needed, out needed)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    IntPtr sidText;
                    if (!ConvertSidToStringSidW(Marshal.ReadIntPtr(buffer), out sidText)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    try
                    {
                        var sid = new SecurityIdentifier(Marshal.PtrToStringUni(sidText));
                        var security = new PipeSecurity();
                        security.SetAccessRuleProtection(true, false);
                        security.AddAccessRule(new PipeAccessRule(sid, PipeAccessRights.FullControl, AccessControlType.Allow));
                        return security;
                    }
                    finally { LocalFree(sidText); }
                }
                finally { Marshal.FreeHGlobal(buffer); }
            }
            finally { CloseHandle(token); }
        }
    }
}
