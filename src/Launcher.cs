using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Drawing;

static class Program {
    [STAThread]
    static int Main(string[] args) {
        Application.EnableVisualStyles();
        if(args.Length==1 && args[0]=="--repeat-reader") return Prism.Probe(false,true);
        bool probe=args.Length!=0 && args[0]=="--probe";
        if(probe && args.Length>1) return Prism.Probe(true);
        using(var instance=new SingleInstance(probe?"SpeechTest":"Launcher")) {
            if(!instance.IsFirst) return 0;
            if(probe) return Prism.Probe(false);
            var launcher=new Launcher();
            if(args.Length==1 && args[0]=="--input-test")
                launcher.Shown+=delegate { launcher.BeginInvoke(new Action(launcher.OpenTest)); };
            Application.Run(launcher);
        }
        return 0;
    }
}

class AccessWindow : Form {
    public TableLayoutPanel Panel { get { return panel; } }
    protected readonly TableLayoutPanel panel = new TableLayoutPanel {
        Dock=DockStyle.Top, ColumnCount=1, AutoSize=true, Padding=new Padding(12)
    };
    public AccessWindow(string title) {
        Text=title;
        Font=new Font("Segoe UI", 12);
        AutoScroll=true;
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        StartPosition=FormStartPosition.CenterScreen;
        Controls.Add(panel);
    }
    protected virtual Size InitialClientSize(Rectangle area) {
        int width=Math.Min(area.Width-48,Math.Max(490,Font.Height*23));
        return new Size(width,Math.Min(area.Height-80,panel.GetPreferredSize(new Size(width,0)).Height+8));
    }
    protected override void OnLoad(EventArgs e) {
        ClientSize=InitialClientSize(Screen.FromControl(this).WorkingArea);
        MinimumSize=new Size(Math.Min(390,Width),Math.Min(240,Height));
        CenterToScreen();
        base.OnLoad(e);
    }
    public void Add(string label, EventHandler handler, string detail=null) {
        var b=new Button {
            Text=detail==null?label:label+Environment.NewLine+detail,
            AccessibleName=label, AccessibleDescription=detail,
            Dock=DockStyle.Top, AutoSize=true, Padding=new Padding(6),
            MinimumSize=new Size(0,48), UseVisualStyleBackColor=true
        };
        b.FlatStyle=FlatStyle.Flat;
        b.FlatAppearance.BorderColor=SystemColors.WindowFrame;
        b.GotFocus+=delegate {
            b.BackColor=b.FlatAppearance.MouseOverBackColor=b.FlatAppearance.MouseDownBackColor=SystemColors.Highlight;
            b.ForeColor=SystemColors.HighlightText;
        };
        b.LostFocus+=delegate {
            b.BackColor=SystemColors.Control;
            b.ForeColor=SystemColors.ControlText;
            b.FlatAppearance.MouseOverBackColor=b.FlatAppearance.MouseDownBackColor=Color.Empty;
        };
        b.Click+=handler;
        panel.Controls.Add(b);
    }
}

class Launcher : AccessWindow {
    GameMenu monitor;
    void WatchGame(int pid) {
        if(monitor!=null) monitor.Dispose();
        try { monitor=new GameMenu(Process.GetProcessById(pid)); }
        catch(ArgumentException) { monitor=null; }
    }
    public Launcher() : base("MKT Access — Snowboy") {
        FormClosed+=delegate { if(monitor!=null) monitor.Dispose(); };
        Shown+=delegate {
            var games=Process.GetProcessesByName("mktrilw_snowboy");
            try {
                // Snowboy can replace the selector window before the game title is ready.
                // GameMenu only reads the foreground window of this process.
                if(games.Length==1) WatchGame(games[0].Id);
            } finally { foreach(var game in games) game.Dispose(); }
        };
        Add(Loc.T("offline"), delegate { Open(378,185,true); }, Loc.T("offlineDetail"));
        Add(Loc.T("online"), delegate { Open(140,185); }, Loc.T("onlineDetail"));
        Add(Loc.T("settings"), delegate { Open(130,256); }, Loc.T("settingsDetail"));
        Add(Loc.T("testSpeech"), delegate {
            Process.Start(Application.ExecutablePath,"--probe");
        });
        Add(Loc.T("view"), delegate(object sender,EventArgs e) {
            using(var viewer=new BindingViewer()) {
                if(!viewer.TryLoadBindings(this)) return;
                // Keep a foreground window throughout both sides of the modal handoff.
                viewer.Activated+=delegate { if(Visible) Hide(); };
                viewer.FormClosed+=delegate {
                    if(!IsDisposed && !Disposing && !Visible) Show();
                };
                try { viewer.ShowDialog(this); }
                finally {
                    if(!IsDisposed && !Disposing) {
                        Show();
                        Activate();
                        ((Button)sender).Focus();
                    }
                }
            }
        }, Loc.T("devices"));
        Add(Loc.T("testInput"), delegate { OpenTest(); });
        Add(Loc.T("exit"), delegate { Close(); });
    }
    internal void OpenTest() {
        using(var test=new InputTest()) test.ShowDialog(this);
    }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int n);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,int w, int l);
    async void Open(int x,int y,bool waitForCheck=false) {
        string title=Text;
        if(waitForCheck) Text=Loc.T("waitingForSnowboy");
        Enabled=false;
        try {
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Mortal Kombat Trilogy (Snowboy).lnk");
            const string game="mktrilw_snowboy";
            var running=Process.GetProcessesByName(game);
            foreach(var proc in running) proc.Dispose();
            if(running.Length==0) {
                if(!File.Exists(path)) throw new Exception(Loc.T("shortcut",path));
                using(Process.Start(path)) {}
            }
            var ready=new SnowboyReady();
            IntPtr selector=IntPtr.Zero;
            int watchedPid=0;
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<(selector!=IntPtr.Zero?60000:15000)) {
                await System.Threading.Tasks.Task.Delay(250);
                if(IsDisposed) return;
                var procs=Process.GetProcessesByName(game);
                int pid=procs.Length==1?procs[0].Id:0;
                IntPtr h;
                bool inGame;
                try {
                    h=procs.Length==1?procs[0].MainWindowHandle:IntPtr.Zero;
                    inGame=waitForCheck && h!=IntPtr.Zero && procs[0].MainWindowTitle=="MK Trilogy";
                }
                finally { foreach(var proc in procs) proc.Dispose(); }
                // Manual offline launch from the update screen bypasses our click.
                if(waitForCheck && pid!=0 && watchedPid!=pid) {
                    WatchGame(pid);
                    watchedPid=pid;
                }
                // Closing Snowboy or manually entering the game cancels the pending click.
                if(inGame || (selector!=IntPtr.Zero && h!=selector)) return;
                if(h==IntPtr.Zero || !IsWindowEnabled(h)) { ready.Observe(h,false); continue; }
                var name=new StringBuilder(128);
                GetClassName(h,name,128);
                if(name.ToString()!="MktLaunchSelectorWnd") continue;
                if(IsIconic(h)){ready.Observe(h,false);ShowWindow(h,9);continue;}
                Rect r;
                if(!GetClientRect(h,out r) || r.right<400 || Math.Abs(r.bottom*520.0/r.right-486)>3) continue;
                if(waitForCheck) {
                    selector=h;
                    if(!ready.Observe(h,SnowboyReady.Read(h))) continue;
                }
                // Client-relative centres for the up-to-date layout only.
                int point=(y*r.bottom/486 << 16) | (x*r.right/520);
                SetForegroundWindow(h);
                if(!PostMessage(h,0x201,1,point) || !PostMessage(h,0x202,0,point))
                    throw new Exception(Loc.T("clickFailed"));
                return;
            }
            throw new Exception(Loc.T(selector!=IntPtr.Zero?"snowboyTimeout":"menuMissing"));
        } catch(Exception e) { MessageBox.Show(this,e.Message,Loc.T("launchError")); }
        finally { if(!IsDisposed) { Text=title; Enabled=true; } }
    }
}
