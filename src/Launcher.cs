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
        if (args.Length != 0 && args[0]=="--probe") return Prism.Probe(args.Length>1);
        Application.Run(new Launcher());
        return 0;
    }
}

class Launcher : Form {
    readonly FlowLayoutPanel panel = new FlowLayoutPanel {
        Dock=DockStyle.Fill, FlowDirection=FlowDirection.TopDown, WrapContents=false,
        Padding=new Padding(12), AutoScroll=true
    };
    public Launcher() {
        Text="MKT Access — Snowboy 1.0.2";
        Font=new Font("Segoe UI", 12);
        ClientSize=new Size(500,350);
        StartPosition=FormStartPosition.CenterScreen;
        Controls.Add(panel);
        Add("Офлайн — аркада и тренировка", delegate { Open(378,185); });
        Add("Онлайн — меню Kaillera", delegate { Open(140,185); });
        Add("Настройки Snowboy (исходное окно)", delegate { Open(130,256); });
        Add("Проверить речевой вывод Prism", delegate {
            Process.Start(Application.ExecutablePath,"--probe");
        });
        Add("Выход", delegate { Close(); });
    }
    void Add(string label, EventHandler handler) {
        var b=new Button { Text=label, Width=450, Height=54, UseVisualStyleBackColor=true };
        b.Click+=handler;
        panel.Controls.Add(b);
    }
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder name,int n);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,int w, int l);
    async void Open(int x,int y) {
        Enabled=false;
        try {
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Mortal Kombat Trilogy (Snowboy).lnk");
            const string game="mktrilw_snowboy";
            if(Process.GetProcessesByName(game).Length==0) {
                if(!File.Exists(path)) throw new Exception("Не найден ярлык "+path);
                Process.Start(path);
            }
            for(int i=0;i<60;i++) {
                await System.Threading.Tasks.Task.Delay(250);
                var procs=Process.GetProcessesByName(game);
                if(procs.Length!=1) continue;
                IntPtr h=procs[0].MainWindowHandle;
                if(h==IntPtr.Zero || !IsWindowEnabled(h)) continue;
                var name=new StringBuilder(128);
                GetClassName(h,name,128);
                if(name.ToString()!="MktLaunchSelectorWnd") continue;
                if(IsIconic(h)){ShowWindow(h,9);continue;}
                Rect r;
                if(!GetClientRect(h,out r) || r.right<400 || Math.Abs(r.bottom*520.0/r.right-486)>3) continue;
                // Client-relative centres for the up-to-date layout only.
                int point=(y*r.bottom/486 << 16) | (x*r.right/520);
                SetForegroundWindow(h);
                if(!PostMessage(h,0x201,1,point) || !PostMessage(h,0x202,0,point))
                    throw new Exception("Snowboy не принял сообщение мыши.");
                return;
            }
            throw new Exception("Не найдено главное меню Snowboy 1.0.2. Проверьте обновления и закройте другие окна игры.");
        } catch(Exception e) { MessageBox.Show(this,e.Message,"Ошибка запуска"); }
        finally { Enabled=true; }
    }
}
