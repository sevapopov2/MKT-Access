using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

internal static class Bindings {
    public const int ActionCount=12;
    public static string[] ForSlot(string[] data,int playerIndex,int slotIndex) {
        var actions=new string[ActionCount];
        for(int action=0;action<actions.Length;action++)
            actions[action]=data[(playerIndex*actions.Length+action)*3+slotIndex];
        return actions;
    }

    public static string[] Read(string path) {
        return Parse(File.ReadAllBytes(path));
    }

    public static string[] Parse(byte[] bytes) {
        string[] names,values;
        return Parse(bytes,out names,out values);
    }

    public static string[] Parse(byte[] bytes,out string[] names,out string[] values,string padId="") {
        var fields=Fields(bytes);
        names=new string[ActionCount*2];
        values=new string[names.Length*3];
        var rows=new List<string>();
        for(int player=1;player<=2;player++) {
            for(int action=0;action<ActionCount;action++) {
                string prefix="P"+player+"_Action_"+action+"/";
                string name;
                if(!fields.TryGetValue(prefix+"Name",out name) || name.Length==0)
                    throw new InvalidDataException(Loc.T("missingName",prefix));
                if(name.StartsWith("P"+player+" ")) name=name.Substring(3);
                name=Loc.Lookup("action."+name) ?? name;
                names[rows.Count/3]=name;
                for(int slot=0;slot<3;slot++) {
                    string bind=prefix+"Bind_"+slot+"_";
                    long type=Number(fields,bind+"Type"), code=Number(fields,bind+"Code");
                    string value=BindingName(type,code,padId);
                    values[rows.Count]=value;
                    rows.Add(Loc.T("slot",name,slot+1,value));
                }
            }
        }
        return rows.ToArray();
    }

    static Dictionary<string,string> Fields(byte[] bytes) {
        var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        string section="";
        using(var reader=new StreamReader(new MemoryStream(bytes))) {
            string raw;
            while((raw=reader.ReadLine())!=null) {
                string line=raw.Trim();
                if(line.StartsWith("[") && line.EndsWith("]")) {
                    section=line.Substring(1,line.Length-2)+"/";
                    continue;
                }
                int split=line.IndexOf('=');
                if(split<1 || !section.Contains("_Action_")) continue;
                string key=section+line.Substring(0,split).Trim();
                if(fields.ContainsKey(key)) throw new InvalidDataException(Loc.T("duplicate",key));
                fields.Add(key,line.Substring(split+1).Trim());
            }
        }
        return fields;
    }

    public static byte[] Export(byte[] source) {
        Parse(source);
        return BindingProfile.Write(Fields(source));
    }

    public static byte[] Import(byte[] current,byte[] profile) {
        Parse(current);
        var target=Fields(current);
        var edits=BindingProfile.Read(profile);
        foreach(string field in edits.Keys.ToArray())
            if(edits[field]==Number(target,field)) edits.Remove(field);
        return edits.Count==0 ? current : ReplaceFields(current,edits);
    }

    public static byte[] Restore(byte[] current,byte[] backup) {
        Parse(current);
        Parse(backup);
        var target=Fields(current);
        var source=Fields(backup);
        var changes=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        for(int p=1;p<=2;p++) for(int a=0;a<ActionCount;a++) {
            string prefix="P"+p+"_Action_"+a+"/";
            if(source[prefix+"Name"]!=target[prefix+"Name"])
                throw new InvalidDataException(Loc.T("actionMismatch",prefix));
            for(int i=0;i<3;i++) {
                string key=prefix+"Bind_"+i+"_";
                foreach(string field in new[]{key+"Type",key+"Code"}) {
                    long value=Number(source,field);
                    if(value!=Number(target,field)) changes.Add(field,value);
                }
            }
        }
        return changes.Count==0 ? current : ReplaceFields(current,changes);
    }

    static Tuple<long,long>[] InputCodes(byte[] bytes) {
        var fields=Fields(bytes);
        var codes=new Tuple<long,long>[2*ActionCount*3];
        for(int i=0;i<codes.Length;i++) {
            string key="P"+(i/(ActionCount*3)+1)+"_Action_"+(i/3%ActionCount)+"/Bind_"+(i%3)+"_";
            long type=Number(fields,key+"Type"),code=Number(fields,key+"Code");
            if((type==1 && code>0) || (type==3 && code>=0)) codes[i]=Tuple.Create(type,code);
        }
        return codes;
    }

    internal static IEnumerable<Tuple<long,long>> DirectionInputs(byte[] bytes,Keys direction) {
        var codes=InputCodes(bytes);
        // Each player has three slots for action 0 (UP) and action 1 (DOWN).
        int action=direction==Keys.Up?0:1;
        return codes.Where((code,i)=>code!=null && i/3%ActionCount==action).Distinct();
    }

    // Compare the final assignments so swaps and unrelated existing duplicates stay quiet.
    internal static string[] NewConflicts(byte[] before,byte[] after,string padId="") {
        var previous=InputCodes(before);
        var next=InputCodes(after);
        var conflicts=new List<string>();
        string[] labels=null;
        foreach(var group in Enumerable.Range(0,next.Length).Where(i=>next[i]!=null).GroupBy(i=>next[i])) {
            if(group.Count()<2 || !group.Any(i=>!next[i].Equals(previous[i]))) continue;
            if(labels==null) { string[] names,values; labels=Parse(after,out names,out values,padId); }
            foreach(int i in group)
                conflicts.Add(Loc.T("conflictSlot",i/(ActionCount*3)+1,labels[i]));
        }
        return conflicts.ToArray();
    }

    static string BindingName(long type,long code,string padId) {
        if(type==3 && code>=1000 && code<=1003) return Loc.T("gamepad",Loc.T("hat."+((code-1000)*2)));
        if(type==3 && code>=0 && code<32) return Loc.T("gamepad",InputTest.Button(padId,(int)code));
        if(type==0 && code==0) return Loc.T("unbound");
        if(type==1 && code>0 && code<256 && Enum.IsDefined(typeof(Keys),(int)code)) {
            Keys key=(Keys)code;
            // KeyName merges both Shift keys. Keep distinct codes visible for comparison.
            if(key!=Keys.LShiftKey && key!=Keys.RShiftKey) return InputTest.KeyName(key);
        }
        return Loc.T("raw",type,code);
    }

    public static byte[] WithKeyboardKey(byte[] source,int player,int action,int slot,Keys key) {
        if((int)key<=0 || (int)key>=256 || !Enum.IsDefined(typeof(Keys),key))
            throw new ArgumentOutOfRangeException("key");
        return WithBinding(source,player,action,slot,1,(int)key);
    }

    // Zero-based indices, as in ForSlot. Keep the original line endings and spacing.
    public static byte[] WithBinding(byte[] source,int player,int action,int slot,long type,long code) {
        if(player<0 || player>=2) throw new ArgumentOutOfRangeException("player");
        if(action<0 || action>=ActionCount) throw new ArgumentOutOfRangeException("action");
        if(slot<0 || slot>=3) throw new ArgumentOutOfRangeException("slot");
        Parse(source);
        string key="P"+(player+1)+"_Action_"+action+"/Bind_"+slot+"_";
        return ReplaceFields(source,new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase) {
            {key+"Type",type},{key+"Code",code}
        });
    }

    static byte[] ReplaceFields(byte[] source,Dictionary<string,long> changes) {
        var utf8=new UTF8Encoding(false,true);
        string text=utf8.GetString(source);
        int start=text.StartsWith("\uFEFF",StringComparison.Ordinal) ? 1 : 0;
        string section="";
        int changed=0;
        var result=new StringBuilder(text.Substring(0,start));
        while(start<text.Length) {
            int end=start;
            while(end<text.Length && text[end]!='\r' && text[end]!='\n') end++;
            string line=text.Substring(start,end-start);
            string trimmed=line.Trim();
            if(trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                section=trimmed.Substring(1,trimmed.Length-2)+"/";
            int split=line.IndexOf('=');
            if(split>0) {
                string key=line.Substring(0,split).Trim();
                long replacement;
                if(changes.TryGetValue(section+key,out replacement)) {
                    string value=line.Substring(split+1);
                    int first=line.Length-value.TrimStart().Length;
                    line=line.Substring(0,first)+replacement.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        +line.Substring(line.TrimEnd().Length);
                    changed++;
                }
            }
            result.Append(line);
            start=end;
            while(start<text.Length && (text[start]=='\r' || text[start]=='\n')) result.Append(text[start++]);
        }
        if(changed!=changes.Count) throw new InvalidDataException(Loc.T("readError"));
        return utf8.GetBytes(result.ToString());
    }

    public static string Save(string path,byte[] baseline,byte[] edited) {
        Parse(edited);
        string stem=path+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N");
        string temp=stem+".tmp", backup=stem+".cfg";
        using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))
            stream.Write(edited,0,edited.Length);
        try {
            if(!File.ReadAllBytes(path).SequenceEqual(baseline))
                throw new IOException(Loc.T("externalChange"));
            File.Replace(temp,path,backup);
            return backup;
        } finally { File.Delete(temp); }
    }

    public static void Backup(string source,string destination) {
        byte[] bytes=File.ReadAllBytes(source);
        Parse(bytes);
        using(var output=new FileStream(destination,FileMode.CreateNew,FileAccess.Write))
            output.Write(bytes,0,bytes.Length);
    }

    public static List<string> Compare(string[] before,string[] after) {
        var differences=new List<string>();
        for(int i=0;i<after.Length;i++)
            if(before[i]!=after[i]) differences.Add(Loc.T("difference",1+i/36,before[i],after[i]));
        return differences;
    }

    internal static long Number(Dictionary<string,string> fields,string key) {
        string text;
        long n;
        if(!fields.TryGetValue(key,out text) || !long.TryParse(text,out n))
            throw new InvalidDataException(Loc.T("invalid",key));
        return n;
    }
}

internal sealed class KeyCapture : Form {
    public Keys Result;
    internal int PadCode=-1;
    internal string PadId="";
    internal static string CommonProfile(IEnumerable<string> ids) {
        // The configuration stores a button number without a device identifier.
        var models=ids.Distinct().Take(2).ToArray();
        return models.Length==1 ? models[0] : "";
    }
    internal static string ConnectedProfile(IEnumerable<int> indices) {
        return CommonProfile(indices.Select(i=>InputTest.Identity(i)));
    }
    readonly Timer poll=new Timer { Interval=20 };
    readonly Dictionary<int,int[]> devices=new Dictionary<int,int[]>();
    internal static int ToPadCode(int input) {
        if(input>=0 && input<32) return input;
        if(input>=32 && input<=38 && input%2==0) return 1000+(input-32)/2;
        return -1;
    }
    protected override void OnShown(EventArgs e) {
        base.OnShown(e);
        for(int i=0;i<16;i++) {
            var state=InputTest.Read(i);
            if(state!=null) devices.Add(i,state);
        }
        if(devices.Count>0) poll.Start();
    }
    void Scan(object sender,EventArgs e) {
        foreach(int i in devices.Keys.ToArray()) {
            var now=InputTest.Read(i);
            if(now==null) { devices.Remove(i); continue; }
            var before=devices[i];
            devices[i]=now;
            if(ActiveForm!=this) continue;
            foreach(int input in InputTest.ChangedCodes(before,now)) {
                int code=ToPadCode(input);
                if(code<0) continue;
                poll.Stop();
                PadCode=code;
                PadId=ConnectedProfile(devices.Keys);
                DialogResult=DialogResult.OK;
                return;
            }
        }
    }
    protected override void Dispose(bool disposing) {
        if(disposing) poll.Dispose();
        base.Dispose(disposing);
    }
    public KeyCapture() {
        ShowInTaskbar=false;
        AccessibleRole=AccessibleRole.Dialog;
        poll.Tick+=Scan;
        var prompt=new Label { Text=Loc.T("capture"), Dock=DockStyle.Fill, UseMnemonic=false };
        StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=MinimizeBox=false;
        int width=Math.Min(440,Screen.PrimaryScreen.WorkingArea.Width-64);
        var size=TextRenderer.MeasureText(prompt.Text,Font,new System.Drawing.Size(width,0),TextFormatFlags.WordBreak);
        ClientSize=new System.Drawing.Size(width+32,size.Height+32);
        Padding=new Padding(16);
        Controls.Add(prompt);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==Keys.Escape) { DialogResult=DialogResult.Cancel; return true; }
        if(key==(Keys.Alt|Keys.F4)) return base.ProcessCmdKey(ref msg,key);
        if((msg.LParam.ToInt64() & (1L<<30))!=0) return true;
        Keys code=key & Keys.KeyCode;
        if(code==Keys.ShiftKey || code==Keys.ControlKey || code==Keys.Menu) key=code;
        if(key!=code || !Enum.IsDefined(typeof(Keys),code)) return true;
        Result=code;
        DialogResult=DialogResult.OK;
        return true;
    }
}

internal sealed class BindingViewer : AccessWindow {
    readonly BindingGrid grid=new BindingGrid();
    string padId="";
    string[] names,values;
    readonly ComboBox player=new ComboBox { Dock=DockStyle.Top, DropDownStyle=ComboBoxStyle.DropDownList, AccessibleName=Loc.T("player") };
    readonly ContextMenuStrip tools=new ContextMenuStrip();
    string[] data;
    string path;
    byte[] original,working;
    bool Dirty { get { return working!=null && !original.SequenceEqual(working); } }
    bool Discard() {
        return !Dirty || MessageBox.Show(this,Loc.T("discard"),Text,MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }
    void Preview(byte[] next) {
        string[] n,v;
        data=Bindings.Parse(next,out n,out v,padId);
        names=n; values=v;
        working=next;
        Text=Loc.T(Dirty ? "viewerDirty" : "viewer");
        ShowRows();
    }
    internal static bool ConfirmChanges(byte[] current,byte[] next,string questionKey,bool dirty,string padId,
        Func<string,bool,DialogResult> ask) {
        var conflicts=Bindings.NewConflicts(current,next,padId);
        if(conflicts.Length==0 && questionKey==null) return true;
        var lines=new List<string>();
        if(conflicts.Length>0) {
            lines.Add(Loc.T("conflictWarning"));
            lines.AddRange(conflicts);
        }
        if(dirty && questionKey!=null) lines.Add(Loc.T("pendingBindings"));
        lines.Add(Loc.T(questionKey ?? "keepBindings"));
        return ask(String.Join(Environment.NewLine,lines),conflicts.Length>0)==DialogResult.Yes;
    }
    bool ConfirmChanges(byte[] next,string questionKey=null) {
        return ConfirmChanges(working,next,questionKey,Dirty,padId,(message,warning)=>
            MessageBox.Show(this,message,warning ? Loc.T("conflictTitle") : Text,
                MessageBoxButtons.YesNo,warning ? MessageBoxIcon.Warning : MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2));
    }
    void Edit(int index,bool clear) {
        int p=player.SelectedIndex,a=index/3,s=index%3;
        if(working==null || a<0) return;
        try {
            byte[] next;
            if(clear) next=Bindings.WithBinding(working,p,a,s,0,0);
            else using(var dialog=new KeyCapture()) {
                if(dialog.ShowDialog(this)!=DialogResult.OK) return;
                if(dialog.PadCode>=0) {
                    padId=dialog.PadId;
                    next=Bindings.WithBinding(working,p,a,s,3,dialog.PadCode);
                } else next=Bindings.WithKeyboardKey(working,p,a,s,dialog.Result);
            }
            if(clear || ConfirmChanges(next)) Preview(next);
            grid.Cell(index).Focus();
        } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("readError")); }
    }
    void SaveChanges() {
        if(!Dirty) { MessageBox.Show(this,Loc.T("unchanged")); return; }
        try {
            string backup=Bindings.Save(path,original,working);
            original=working;
            Preview(working);
            MessageBox.Show(this,Loc.T("saved",backup));
        } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("saveFailed")); }
    }
    void Import(bool restore) {
        using(var dialog=new OpenFileDialog {
            Filter=restore ? Loc.T("fileFilter")+"|controls.cfg.*.cfg;controls-*.cfg" : Loc.T("profileFilter")+"|*.json",
            Title=Loc.T(restore ? "restore" : "importBindings") }) {
            if(restore) dialog.InitialDirectory=Path.GetDirectoryName(path);
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            try {
                if(!restore && !String.Equals(Path.GetExtension(dialog.FileName),".json",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(Loc.T("profileExtension"));
                byte[] copy=File.ReadAllBytes(dialog.FileName);
                byte[] next=restore ? Bindings.Restore(working,copy) : Bindings.Import(working,copy);
                if(next.SequenceEqual(working)) { MessageBox.Show(this,Loc.T("unchanged")); return; }
                if(!ConfirmChanges(next,restore ? "confirmRestore" : "confirmImport")) return;
                Preview(next);
                grid.Cell(grid.SelectedIndex).Focus();
            } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("readError")); }
        }
    }

    void Export() {
        using(var dialog=new SaveFileDialog { Filter=Loc.T("profileFilter")+"|*.json",
            FileName="bindings.json",DefaultExt="json",Title=Loc.T("exportBindings") }) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            try {
                if(!String.Equals(Path.GetExtension(dialog.FileName),".json",StringComparison.OrdinalIgnoreCase))
                    throw new IOException(Loc.T("profileExtension"));
                File.WriteAllBytes(dialog.FileName,Bindings.Export(working));
                MessageBox.Show(this,Loc.T("exportDone",dialog.FileName));
            } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("saveFailed")); }
        }
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==(Keys.Control|Keys.S)) { SaveChanges(); return true; }
        return base.ProcessCmdKey(ref msg,key);
    }

    protected override void Dispose(bool disposing) {
        if(disposing) tools.Dispose();
        base.Dispose(disposing);
    }

    protected override System.Drawing.Size InitialClientSize(System.Drawing.Rectangle area) {
        int width=Math.Min(area.Width-48,Font.Height*35);
        int height=Panel.GetPreferredSize(new System.Drawing.Size(width,0)).Height;
        return new System.Drawing.Size(width,Math.Min(area.Height-80,height+12));
    }

    public BindingViewer() : base(Loc.T("viewer")) {
        AccessibleRole=AccessibleRole.Dialog;
        AccessibleDescription=Loc.T("gridHelp");
        player.Items.AddRange(new object[]{Loc.T("player1"),Loc.T("player2")});
        player.SelectedIndex=0;
        player.SelectedIndexChanged+=delegate { ShowRows(); };
        Panel.Controls.Add(player);
        Panel.Controls.Add(new Label {AutoSize=true,Text=AccessibleDescription});
        grid.Edit+=Edit;
        Panel.Controls.Add(grid);
        FormClosing+=delegate(object sender,FormClosingEventArgs e) { if(!Discard()) e.Cancel=true; };
        var footer=new FlowLayoutPanel {AutoSize=true,Dock=DockStyle.Top};
        var clear=new Button {Text=Loc.T("clearKey"),AutoSize=true,Visible=false};
        grid.SelectionUpdated+=delegate { clear.Visible=grid.CanClear; };
        clear.Click+=delegate { Edit(grid.SelectedIndex,true); };
        var save=new Button {Text=Loc.T("saveGrid"),AutoSize=true};
        var cancel=new Button {Text=Loc.T("cancelGrid"),AutoSize=true};
        var more=new Button {Text=Loc.T("gridTools"),AutoSize=true};
        save.Click+=delegate { SaveChanges(); };
        cancel.Click+=delegate { Close(); };
        more.Click+=delegate { tools.Show(more,0,more.Height); };
        footer.Controls.AddRange(new Control[]{clear,save,cancel,more});
        Panel.Controls.Add(footer);
        CancelButton=cancel;
        tools.Items.Add(Loc.T("undoKeys"),null,delegate { if(Dirty && Discard()) Preview(original); });
        tools.Items.Add(Loc.T("importBindings"),null,delegate { Import(false); });
        tools.Items.Add(Loc.T("exportBindings"),null,delegate { Export(); });
        tools.Items.Add(Loc.T("restore"),null,delegate { Import(true); });
    }

    // Populate the grid before ShowDialog creates native controls and exposes them to NVDA.
    internal bool TryLoadBindings(IWin32Window owner) {
        try {
            string exe=GameLocation.Resolve(owner);
            if(exe==null) return false;
            path=Path.Combine(Path.GetDirectoryName(exe),"controls.cfg");
            padId=KeyCapture.ConnectedProfile(Enumerable.Range(0,16).Where(i=>InputTest.Read(i)!=null));
            original=File.ReadAllBytes(path);
            Preview(original);
            return true;
        } catch(Exception ex) {
            MessageBox.Show(owner,ex.Message,Loc.T("readError"));
            return false;
        }
    }

    void ShowRows() {
        if(data!=null && player.SelectedIndex>=0)
            grid.ShowPlayer(player.SelectedIndex,names,values,data);
    }
}
