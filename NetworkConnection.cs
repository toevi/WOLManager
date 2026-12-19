using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WOLManager
{
    // Authenticates to an SMB host through the Windows networking API (what `net use` does
    // internally), so the password never appears on a process command line where any other
    // process of the same user could read it.
    internal static class NetworkConnection
    {
        private const int RESOURCETYPE_ANY = 0x0;
        private const int ERROR_SESSION_CREDENTIAL_CONFLICT = 1219;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private sealed class NETRESOURCE
        {
            public int dwScope;
            public int dwType;
            public int dwDisplayType;
            public int dwUsage;
            public string? lpLocalName;
            public string? lpRemoteName;
            public string? lpComment;
            public string? lpProvider;
        }

        [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
        private static extern int WNetAddConnection2(NETRESOURCE netResource, string? password, string? username, int flags);

        // uncHost is "\\host". Connects to its IPC$ share, which is enough for Explorer to
        // open \\host afterwards with these credentials. Not persistent (gone after sign-out).
        // Returns null on success, otherwise a readable error.
        public static string? Connect(string uncHost, string username, string password)
        {
            var resource = new NETRESOURCE
            {
                dwType = RESOURCETYPE_ANY,
                lpRemoteName = uncHost.TrimEnd('\\') + "\\IPC$"
            };

            int rc = WNetAddConnection2(resource, password, username, 0);
            if (rc == 0) return null;

            string message = new Win32Exception(rc).Message;
            if (rc == ERROR_SESSION_CREDENTIAL_CONFLICT)
            {
                message += "\n\nWindows already holds a connection to this host with other credentials. " +
                           "Close open windows to it, or run 'net use' to see and remove the existing connection.";
            }
            return $"{message} (error {rc})";
        }
    }
}
