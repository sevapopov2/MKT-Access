using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// The session-local event also carries activation requests during startup.
internal sealed class SingleInstance : IDisposable {
    readonly EventWaitHandle request;
    readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer { Interval=150 };
    internal readonly bool IsFirst;

    [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr owner);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int command);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);

    internal SingleInstance(string role) {
        request=new EventWaitHandle(false,EventResetMode.AutoReset,
            @"LocalMKTAccess.sevapopov2."+role,out IsFirst);
        if(!IsFirst) {
            request.Set();
            return;
        }
        timer.Tick+=Activate;
        timer.Start();
    }

    void Activate(object sender,EventArgs args) {
        if(Application.OpenForms.Count==0 || !request.WaitOne(0)) return;
        IntPtr main=Application.OpenForms[0].Handle;
        if(IsIconic(main)) ShowWindow(main,9);
        IntPtr target=GetLastActivePopup(main);
        if(!IsWindowVisible(target)) target=main;
        if(IsIconic(target)) ShowWindow(target,9);
        SetForegroundWindow(target);
    }

    public void Dispose() {
        timer.Dispose();
        request.Dispose();
    }
}
