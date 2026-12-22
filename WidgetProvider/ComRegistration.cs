using System.Runtime.InteropServices;
using Microsoft.Windows.Widgets.Providers;
using WinRT;

namespace AntigravityHUD.WidgetProvider;

internal static class ComGuids
{
    public const string IClassFactory = "00000001-0000-0000-C000-000000000046";
    public const string IUnknown = "00000000-0000-0000-C000-000000000046";
}

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid(ComGuids.IClassFactory)]
internal interface IClassFactory
{
    [PreserveSig]
    int CreateInstance(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppvObject);

    [PreserveSig]
    int LockServer(bool fLock);
}

internal static class ClassObject
{
    private const uint CLSCTX_LOCAL_SERVER = 0x4;
    private const uint REGCLS_MULTIPLEUSE = 0x1;

    [DllImport("ole32.dll")]
    private static extern int CoRegisterClassObject(
        [MarshalAs(UnmanagedType.LPStruct)] Guid rclsid,
        [MarshalAs(UnmanagedType.IUnknown)] object pUnk,
        uint dwClsContext,
        uint flags,
        out uint lpdwRegister);

    [DllImport("ole32.dll")]
    private static extern int CoRevokeClassObject(uint dwRegister);

    public static uint Register(Guid clsid, object factory)
    {
        int hr = CoRegisterClassObject(clsid, factory, CLSCTX_LOCAL_SERVER, REGCLS_MULTIPLEUSE, out uint cookie);
        if (hr != 0)
            Marshal.ThrowExceptionForHR(hr);
        return cookie;
    }

    public static int Revoke(uint cookie) => CoRevokeClassObject(cookie);
}

internal sealed class WidgetProviderFactory<T> : IClassFactory
    where T : IWidgetProvider, new()
{
    private const int CLASS_E_NOAGGREGATION = unchecked((int)0x80040110);
    private const int E_NOINTERFACE = unchecked((int)0x80004002);

    private static readonly Guid IUnknownGuid = new(ComGuids.IUnknown);

    public int CreateInstance(IntPtr pUnkOuter, ref Guid riid, out IntPtr ppvObject)
    {
        ppvObject = IntPtr.Zero;
        if (pUnkOuter != IntPtr.Zero)
            return CLASS_E_NOAGGREGATION;

        if (riid == typeof(T).GUID || riid == IUnknownGuid)
        {
            ppvObject = MarshalInspectable<IWidgetProvider>.FromManaged(new T());
            return 0;
        }

        return E_NOINTERFACE;
    }

    public int LockServer(bool fLock) => 0;
}

internal sealed class RegistrationManager<TWidgetProvider> : IDisposable
    where TWidgetProvider : IWidgetProvider, new()
{
    private readonly uint _cookie;
    private readonly ManualResetEvent _disposedEvent = new(false);
    private bool _disposed;

    private RegistrationManager(uint cookie) => _cookie = cookie;

    public static RegistrationManager<TWidgetProvider> RegisterProvider()
    {
        var clsid = typeof(TWidgetProvider).GUID;
        uint cookie = ClassObject.Register(clsid, new WidgetProviderFactory<TWidgetProvider>());
        return new RegistrationManager<TWidgetProvider>(cookie);
    }

    public ManualResetEvent GetDisposedEvent() => _disposedEvent;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ClassObject.Revoke(_cookie);
        _disposedEvent.Set();
    }
}
