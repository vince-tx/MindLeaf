using System;
using System.Runtime.InteropServices;

namespace MindLeaf;
static class Entry
{
    [ComImport, Guid("AA80E801-2021-11D2-93E0-0060B067B86E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IThreadManager
    {
        [PreserveSig] int Activate(out uint clientId);
        [PreserveSig] int Deactivate();
    }
    [STAThread]
    static void Main()
    {
        IThreadManager? manager = null;
        try
        {
            var t = Type.GetTypeFromCLSID(new Guid("529A9E6B-6587-4F23-AB9E-9C7D683E3C50"));
            if (t != null && Activator.CreateInstance(t) is IThreadManager service && service.Activate(out _) >= 0) manager = service;
        }
        catch (COMException) { }
        try
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();
            Microsoft.UI.Xaml.Application.Start(_ =>
            {
                var context = new Microsoft.UI.Dispatching.DispatcherQueueSynchronizationContext(Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread());
                System.Threading.SynchronizationContext.SetSynchronizationContext(context);
                new App();
            });
        }
        finally { manager?.Deactivate(); }
    }
}
