using System.Runtime.InteropServices;

namespace KhmerWordAddIn.Interop;

/// <summary>
/// Registers an OLE IOleMessageFilter on the current STA thread to automatically retry transient
/// Word COM busy rejections (RPC_E_CALL_REJECTED / SERVERCALL_RETRYLATER).
/// </summary>
public static class ComMessageFilter
{
    private const int ServerCallIsHandled = 0;
    private const int ServerCallRetryLater = 2;
    private const int PendingMsgWaitDefProcess = 2;

    private static IOleMessageFilter? _previousFilter;

    public static void Register()
    {
        try
        {
            var newFilter = new MessageFilterImpl();
            CoRegisterMessageFilter(newFilter, out _previousFilter);
        }
        catch
        {
            // Non-STA or restricted environment
        }
    }

    public static void Revoke()
    {
        try
        {
            CoRegisterMessageFilter(_previousFilter, out _);
            _previousFilter = null;
        }
        catch
        {
            // Ignore during shutdown
        }
    }

    [DllImport("Ole32.dll")]
    private static extern int CoRegisterMessageFilter(IOleMessageFilter? newFilter, out IOleMessageFilter? oldFilter);

    [ComImport]
    [Guid("00000016-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IOleMessageFilter
    {
        [PreserveSig]
        int HandleInComingCall(int dwCallType, IntPtr hTaskCaller, int dwTickCount, IntPtr lpInterfaceInfo);

        [PreserveSig]
        int RetryRejectedCall(IntPtr hTaskCallee, int dwTickCount, int dwRejectType);

        [PreserveSig]
        int MessagePending(IntPtr hTaskCallee, int dwTickCount, int dwPendingType);
    }

    private sealed class MessageFilterImpl : IOleMessageFilter
    {
        public int HandleInComingCall(int dwCallType, IntPtr hTaskCaller, int dwTickCount, IntPtr lpInterfaceInfo) =>
            ServerCallIsHandled;

        public int RetryRejectedCall(IntPtr hTaskCallee, int dwTickCount, int dwRejectType)
        {
            // Retry after 100 ms when Word is momentarily busy (up to 3 seconds)
            if (dwRejectType == ServerCallRetryLater && dwTickCount < 3000)
            {
                return 100;
            }
            return -1;
        }

        public int MessagePending(IntPtr hTaskCallee, int dwTickCount, int dwPendingType) =>
            PendingMsgWaitDefProcess;
    }
}
