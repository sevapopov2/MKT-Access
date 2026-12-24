using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class UpdateStatus {
    internal readonly string Phase;
    internal readonly int? Percent;
    internal readonly decimal? Done,Total;
    internal UpdateStatus(string phase,int? percent=null,decimal? done=null,decimal? total=null) {
        Phase=phase; Percent=percent; Done=done; Total=total;
    }
    internal string Describe(decimal? package=null) {
        string line=Loc.T(Phase);
        if(Percent.HasValue) line+=" "+Percent+"%.";
        if(Done.HasValue && Total.HasValue)
            line+=" "+Loc.T("progressAmounts",Done.Value.ToString("0.##"),Total.Value.ToString("0.##"),(Total.Value-Done.Value).ToString("0.##"));
        else if(Phase=="downloading" && Percent.HasValue && package.HasValue) {
            decimal done=package.Value*(Percent.Value/100m);
            line+=" "+Loc.T("estimatedAmounts",done.ToString("0.##"),package.Value.ToString("0.##"),(package.Value-done).ToString("0.##"));
        }
        else if(Phase=="downloading" && package.HasValue)
            line+=" "+Loc.T("packageOnly",package.Value.ToString("0.##"));
        else if(Phase=="downloading") line+=" "+Loc.T("noAmounts");
        return line;
    }

    static bool Amount(string value,out decimal result) {
        return decimal.TryParse(value.Replace(',','.'),NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,out result);
    }

    internal static string Target(string notes) {
        var versions=Regex.Matches(notes.Split('\n')[0],@"\bv(\d+\.\d+\.\d+)\b",RegexOptions.IgnoreCase);
        if(versions.Count!=2 || versions[0].Groups[1].Value==versions[1].Groups[1].Value) return null;
        return versions[1].Groups[1].Value;
    }

    internal static bool Installed(string text,string target) {
        if(String.IsNullOrEmpty(target)) return false;
        return Regex.IsMatch(text,@"(?:версия|version)\s*v?"+Regex.Escape(target)+
            @"\s*[-–—•:]?\s*(?:актуальна|up to date)\b",RegexOptions.IgnoreCase);
    }

    internal static decimal? PackageSize(string notes) {
        // OCR may split the file count and size from the version pair.
        var lines=notes.Split('\n');
        const string sizePattern=@"(?<![\d.,])(\d+(?:[.,]\d+)?)\s*(?:МБ|MB)\b";
        var match=Regex.Match(lines[0],sizePattern,RegexOptions.IgnoreCase);
        if(!match.Success && lines.Length>1 && Target(notes)!=null)
            match=Regex.Match(lines[1],@"^\s*\d+\s*(?:файл(?:а|ов)?|files?)\s*[•·-]?\s*"+sizePattern+@"\s*$",RegexOptions.IgnoreCase);
        decimal size;
        return match.Success && Amount(match.Groups[1].Value,out size) && size>0 ? (decimal?)size : null;
    }

    internal static bool DownloadLine(string line) {
        return Regex.IsMatch(line,@"^(загрузка|скачивание|скачано|загружено|скачиваем|downloading|downloaded)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    }

    // Only accept explicit status lines. Never infer success from a closed
    // window, a full download bar or the available update's advertised size.
    internal static UpdateStatus Parse(string text) {
        const RegexOptions flags=RegexOptions.IgnoreCase|RegexOptions.CultureInvariant;
        string phase=null,installLine=null;
        foreach(string raw in text.Split('\n')) {
            string line=raw.Trim();
            if(Regex.IsMatch(line,@"^(ошибка (загрузки|установки|обновления)|не удалось (скачать|установить)|(?:download|installation|update) failed)",flags))
                return new UpdateStatus("progressFailed");
            if(Regex.IsMatch(line,@"^(обновление (успешно )?установлено|установка (успешно )?завершена|update installed|installation complete)\b",flags))
                return new UpdateStatus("progressDone");
            if(Regex.IsMatch(line,@"^(?:(?:установка обновления|устанавливаем|устанавливается|installing)\b|установка(?:\s+файлов)?[\s.:…]*(?:\d{1,3}\s*%)?[\s.…]*$)",flags)) {
                phase="installing";
                installLine=line;
            } else if(installLine==null && DownloadLine(line))
                phase="downloading";
        }
        if(phase==null) return null;
        // The previous download can still show 100% during installation.
        var pct=Regex.Match(installLine??text,@"(?<![\d.,])(\d{1,3}(?:[.,]\d+)?)\s*%");
        decimal n;
        int? percent=pct.Success && Amount(pct.Groups[1].Value,out n) && n<=100 ? (int?)n : null;
        if(phase=="downloading") {
            var amounts=Regex.Match(text,@"(?<![\d.,])(\d+(?:[.,]\d+)?)\s*(?:МБ|MB)?\s*(?:/|из|of)\s*(\d+(?:[.,]\d+)?)\s*(?:МБ|MB)\b",flags);
            decimal done,total;
            if(amounts.Success && Amount(amounts.Groups[1].Value,out done) &&
               Amount(amounts.Groups[2].Value,out total) && total>0 && done<=total) {
                int ratio=(int)(done/total*100);
                if(!percent.HasValue || Math.Abs(percent.Value-ratio)<=2)
                    return new UpdateStatus(phase,percent??ratio,done,total);
            }
        }
        return new UpdateStatus(phase,percent);
    }
}

internal sealed class UpdateProgress : AccessWindow {
    readonly ProgressBar bar=new ProgressBar {Dock=DockStyle.Top,Visible=false,Height=24};
    readonly Label status=new Label {Dock=DockStyle.Top,AutoSize=true};
    readonly Timer timer=new Timer();
    readonly PrismReader reader=new PrismReader();
    readonly string target;
    readonly decimal? package;
    IntPtr lastActivated;
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

    static IntPtr CurrentSelector() {
        var processes=Process.GetProcessesByName("mktrilw_snowboy");
        try { return processes.Length==1 ? processes[0].MainWindowHandle : IntPtr.Zero; }
        finally { foreach(var process in processes) process.Dispose(); }
    }
    readonly bool demo;
    readonly ProgressScan scan=new ProgressScan();
    readonly Stopwatch missing=new Stopwatch();
    IntPtr observed;
    int step;
    UpdateStatus current;

    internal UpdateProgress(IntPtr window,string notes="") : base(Loc.T(window==IntPtr.Zero?"progressDemo":"progressTitle")) {
        target=UpdateStatus.Target(notes);
        package=UpdateStatus.PackageSize(notes);
        demo=window==IntPtr.Zero;
        AccessibleName=Text;
        AccessibleRole=AccessibleRole.Dialog;
        panel.Controls.Add(status);
        panel.Controls.Add(bar);
        Add(Loc.T("readProgress"),delegate { Report(); });
        Add(Loc.T("close"),delegate { Close(); });
        CancelButton=(Button)panel.Controls[3];
        timer.Interval=demo?1000:100;
        timer.Tick+=Tick;
        Shown+=delegate {
            Display(new UpdateStatus(demo?"demoStart":"progressWait"));
            if(demo) timer.Start();
            else Tick(this,EventArgs.Empty);
        };
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key!=Keys.F1) return base.ProcessCmdKey(ref msg,key);
        Report();
        return true;
    }
    void Report() {
        if(current!=null && !reader.Speak(status.Text))
            MessageBox.Show(this,status.Text,Text);
    }
    void Display(UpdateStatus next) {
        bool changed=current==null || next.Phase!=current.Phase;
        bool firstPercent=!changed && next.Phase=="downloading" &&
            !current.Percent.HasValue && next.Percent.HasValue;
        current=next;
        status.Text=(demo?Loc.T("demoPrefix")+" ":"")+next.Describe(package);
        if(changed) {
            bar.AccessibleName=Loc.T(next.Phase);
            bool active=next.Phase=="downloading" || next.Phase=="installing";
            ((Button)CancelButton).AccessibleDescription=!demo && active ? Loc.T("closeMonitorHint") : null;
        }
        bar.Visible=next.Percent.HasValue;
        if(next.Percent.HasValue) bar.Value=next.Percent.Value;
        if(changed || firstPercent) reader.Queue(status.Text);
    }

    async void Tick(object sender,EventArgs args) {
        timer.Stop();
        var elapsed=Stopwatch.StartNew();
        if(demo) {
            step++;
            if(step<=4) { timer.Start(); return; }
            if(step<=25) Display(new UpdateStatus("downloading",(step-5)*5,(step-5)*24.5m/20,24.5m));
            else if(step<=31) Display(new UpdateStatus("installing"));
            else { Display(new UpdateStatus("demoDone")); return; }
        } else {
            UpdateStatus next=null;
            try {
                // Snowboy recreates its selector after applying the update.
                var selector=CurrentSelector();
                if(observed!=selector) { scan.Reset(); observed=selector; }
                using(var image=selector==IntPtr.Zero?null:SnowboyReady.ProgressScreen(selector)) {
                    if(image!=null) {
                        // Only reclaim focus once per selector, never from another app.
                        if(lastActivated!=selector && GetForegroundWindow()==selector) {
                            lastActivated=selector;
                            Activate();
                        }
                        bool menu=Math.Abs(image.Height*520.0/image.Width-486)<=3;
                        if(menu && SnowboyReady.Ready((x,y)=>image.GetPixel(
                            (2*x+1)*image.Width/1040,(2*y+1)*image.Height/972))) {
                            var area=new Rectangle(image.Width/16,image.Height*103/486,
                                image.Width*7/8,image.Height*32/486);
                            using(var strip=image.Clone(area,image.PixelFormat))
                                if(UpdateStatus.Installed(await UpdateDialog.Notes(strip,true),target))
                                    next=new UpdateStatus("progressDone");
                        } else next=await scan.Read(image);
                    }
                }
            } catch(Exception e) { System.Diagnostics.Debug.WriteLine(e); }
            if(IsDisposed || !Visible) return;
            if(next!=null && next.Phase=="downloading" && !next.Percent.HasValue &&
               current!=null && current.Phase=="downloading" && current.Percent.HasValue)
                next=null;
            if(next!=null) {
                missing.Reset();
                Display(next);
                if(next.Phase=="progressDone" || next.Phase=="progressFailed") return;
            } else {
                if(!missing.IsRunning) missing.Start();
                if(missing.ElapsedMilliseconds>=2500 && current.Phase!="progressUnknown")
                    Display(new UpdateStatus("progressUnknown"));
            }
            // No overlapping OCR jobs. Count recognition time toward the interval.
            int interval=current.Phase=="downloading" && !current.Percent.HasValue ? 40 : 100;
            timer.Interval=(int)Math.Max(1,interval-elapsed.ElapsedMilliseconds);
        }
        timer.Start();
    }
    protected override void Dispose(bool disposing) {
        if(disposing) { timer.Dispose(); reader.Dispose(); }
        base.Dispose(disposing);
    }
}
