using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class InputTest : AccessWindow {
    [DllImport("winmm.dll")] static extern int joyGetPosEx(int id,[In,Out] int[] info);
    [DllImport("winmm.dll",CharSet=CharSet.Unicode)] static extern int joyGetDevCapsW(UIntPtr id,IntPtr caps,int size);
    readonly Timer poll=new Timer {Interval=30};
    // One focus target, with no selected child. Only new input raises a value event.
    internal sealed class InputDisplay : Control {
        string current=String.Empty;
        public InputDisplay() {
            AccessibleName=Loc.T("input");
            AccessibleRole=AccessibleRole.Text;
            TabStop=true;
            DoubleBuffered=true;
            SetStyle(ControlStyles.Selectable,true);
        }
        sealed class Peer : ControlAccessibleObject {
            public Peer(InputDisplay owner) : base(owner) {}
            public override string Value { get { return ((InputDisplay)Owner).current; } set {} }
            public override AccessibleStates State { get { return base.State | AccessibleStates.ReadOnly; } }
        }
        protected override AccessibleObject CreateAccessibilityInstance() { return new Peer(this); }
        public bool ShowInput(string line) {
            if(current==line) return true;
            current=line;
            Invalidate();
            if(Focused) AccessibilityNotifyClients(AccessibleEvents.ValueChange,-1);
            return false;
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) {
            var bg=Focused?System.Drawing.SystemColors.Highlight:System.Drawing.SystemColors.Window;
            var fg=Focused?System.Drawing.SystemColors.HighlightText:System.Drawing.SystemColors.WindowText;
            e.Graphics.Clear(bg);
            TextRenderer.DrawText(e.Graphics,current,Font,ClientRectangle,fg,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix);
            if(Focused) ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle,fg,bg);
        }
    }
    readonly InputDisplay log=new InputDisplay {Dock=DockStyle.Top};
    readonly Queue<string> historyLines=new Queue<string>();
    readonly EchoFilter echoes=new EchoFilter();
    internal enum Source { Keyboard, Gamepad }
    internal sealed class Announcements {
        Source? last;
        public void Reset() { last=null; }
        public string Next(Source source,string name) {
            if(last==source) return name;
            last=source;
            return Loc.T(source==Source.Keyboard?"keyboard":"gamepad",name);
        }
    }
    readonly Announcements announcements=new Announcements();
    readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
    internal sealed class EchoFilter {
        readonly Dictionary<string,Tuple<int,long>> last=new Dictionary<string,Tuple<int,long>>();
        public bool Accept(string name,int source,long time) {
            Tuple<int,long> prior;
            if(last.TryGetValue(name,out prior) && prior.Item1!=source && time-prior.Item2<=75)
                return false;
            last[name]=Tuple.Create(source,time);
            return true;
        }
    }
    readonly Dictionary<int,int[]> previous=new Dictionary<int,int[]>();
    readonly Dictionary<int,string> devices=new Dictionary<int,string>();
    internal static string Button(string id,int bit) {
        string key=ControllerProfiles.Current.ButtonKey(id,bit+1);
        return Loc.Lookup("pad."+key) ?? Loc.T("button",bit+1);
    }
    internal static string Identity(int index) {
        IntPtr caps=Marshal.AllocHGlobal(728);
        try {
            if(joyGetDevCapsW((UIntPtr)index,caps,728)!=0) return Loc.T("unknown");
            return Marshal.ReadInt16(caps).ToString("X4")+":"+Marshal.ReadInt16(caps,2).ToString("X4");
        } finally { Marshal.FreeHGlobal(caps); }
    }
    void Record(string line) {
        if(historyLines.Count>=80) historyLines.Dequeue();
        historyLines.Enqueue(Loc.T("timestamp",clock.ElapsedMilliseconds,line));
    }
    System.Diagnostics.Process reader;
    System.IO.StreamWriter speech;
    void SpeakRepeat(string line) {
        try {
            if(reader==null || reader.HasExited) {
                CloseReader();
                reader=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    Application.ExecutablePath,"--repeat-reader") {
                    UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true
                });
                speech=new System.IO.StreamWriter(reader.StandardInput.BaseStream,new System.Text.UTF8Encoding(false));
                speech.AutoFlush=true;
            }
            speech.WriteLine(line);
        } catch(Exception ex) {
            Record("Prism: "+ex.Message);
            CloseReader();
        }
    }
    void CloseReader() {
        if(speech!=null) {
            try { speech.Dispose(); } catch(System.IO.IOException) {}
            speech=null;
        }
        if(reader!=null) { reader.Dispose(); reader=null; }
    }
    void Report(string line,bool record=true) {
        if(record) Record(line);
        if(log.ShowInput(line) && log.Focused) SpeakRepeat(line);
    }
    void Detect() {
        announcements.Reset();
        devices.Clear(); previous.Clear();
        for(int i=0;i<16;i++) {
            int[] data=Read(i);
            if(data==null) continue;
            string id=Identity(i);
            devices[i]=id;
            previous[i]=data;
            Record(Loc.T("connected",i+1,ControllerProfiles.Current.Name(id),id));
        }
        Report(devices.Count==0?Loc.T("noPad"):Loc.T("prompt"));
        log.Focus();
    }
    internal static int[] Read(int index) {
        int[] data=new int[13]; data[0]=52; data[1]=255;
        return joyGetPosEx(index,data)==0?data:null;
    }
    internal static IEnumerable<string> Changes(string id,int[] before,int[] now) {
        foreach(int code in ChangedCodes(before,now)) yield return LabelFor(id,code);
    }
    static string LabelFor(string id,int code) {
        return code<32 ? Button(id,code) : Loc.T("hat."+(code-32));
    }
    internal static IEnumerable<int> ChangedCodes(int[] before,int[] now) {
        int down=now[8] & ~before[8];
        for(int bit=0;bit<32;bit++)
            if((down & (1<<bit))!=0) yield return bit;
        int angle=now[10]&65535;
        if(angle<36000 && angle!=(before[10]&65535))
            yield return 32+((angle+2250)/4500)%8;
    }
    void Scan() {
        if(!log.Focused || Form.ActiveForm!=this) return;
        long time=clock.ElapsedMilliseconds;
        foreach(int i in new List<int>(devices.Keys)) {
            int[] now=Read(i);
            if(now==null) {
                devices.Remove(i);
                Record(Loc.T("lost",i+1));
                if(devices.Count==0) Report(Loc.T("disconnected"),false);
                continue;
            }
            foreach(int bit in ChangedCodes(previous[i],now)) {
                string name=LabelFor(devices[i],bit);
                bool known=bit<32 && Loc.Lookup("pad."+ControllerProfiles.Current.ButtonKey(devices[i],bit+1))!=null;
                Record(Loc.T("padLog",i+1,known?Loc.T("numbered",name,bit+1):name));
                if(echoes.Accept(devices[i]+"/"+bit,i,time))
                    Report(announcements.Next(Source.Gamepad,name),false);
            }
            previous[i]=now;
        }
    }
    public InputTest() : base(Loc.T("testInput")+" — MKT Access") {
        log.Height=Font.Height*4;
        Panel.Controls.Add(log);
        Panel.Controls.Add(new Label {AutoSize=true,Text=Loc.T("hint")});
        Add(Loc.T("showLog"),delegate {
            using(var history=new Form { Text=Loc.T("log"), Font=Font, Width=600, Height=420, StartPosition=FormStartPosition.CenterParent }) {
                history.Controls.Add(new TextBox {Text=String.Join(Environment.NewLine,historyLines),ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill});
                history.ShowDialog(this);
            }
        });
        Add(Loc.T("refresh"),delegate {Detect();});
        Add(Loc.T("close"),delegate {Close();});
        poll.Tick+=delegate { Scan(); };
        Load+=delegate {Detect();};
        Shown+=delegate {poll.Start();};
        FormClosed+=delegate {poll.Dispose();CloseReader();};
    }
    internal static string KeyName(Keys key) {
        switch(key & Keys.KeyCode) {
            case Keys.ShiftKey:
            case Keys.LShiftKey:
            case Keys.RShiftKey:
                return Loc.T("key.Shift");
            default:
                string code=(key & Keys.KeyCode).ToString();
                string name=Loc.Lookup("key."+code) ?? code;
                return (key & Keys.Shift)!=0 ? Loc.T("modified",Loc.T("key.Shift"),name) : name;
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==Keys.Escape){Close();return true;}
        if(log.Focused && (key&Keys.KeyCode)!=Keys.Tab && (key&(Keys.Alt|Keys.Control))==0) {
            if((msg.LParam.ToInt64() & (1L<<30))!=0) return true;
            Record(Loc.T("keyboardLog",key));
            Report(announcements.Next(Source.Keyboard,KeyName(key)),false);
            return true;
        }
        return base.ProcessCmdKey(ref msg,key);
    }
}
