using System;
using System.Collections.Generic;
using System.IO;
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
        var rows=new List<string>();
        for(int player=1;player<=2;player++) {
            for(int action=0;action<ActionCount;action++) {
                string prefix="P"+player+"_Action_"+action+"/";
                string name;
                if(!fields.TryGetValue(prefix+"Name",out name) || name.Length==0)
                    throw new InvalidDataException(Loc.T("missingName",prefix));
                if(name.StartsWith("P"+player+" ")) name=name.Substring(3);
                name=Loc.Lookup("action."+name) ?? name;
                for(int slot=0;slot<3;slot++) {
                    string bind=prefix+"Bind_"+slot+"_";
                    long type=Number(fields,bind+"Type"), code=Number(fields,bind+"Code");
                    string value=type==0 && code==0 ? Loc.T("unbound") : Loc.T("raw",type,code);
                    rows.Add(Loc.T("slot",name,slot+1,value));
                }
            }
        }
        return rows.ToArray();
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

    static long Number(Dictionary<string,string> fields,string key) {
        string text;
        long n;
        if(!fields.TryGetValue(key,out text) || !long.TryParse(text,out n))
            throw new InvalidDataException(Loc.T("invalid",key));
        return n;
    }
}

internal sealed class BindingViewer : AccessWindow {
    readonly ComboBox slot=new ComboBox { Dock=DockStyle.Top, DropDownStyle=ComboBoxStyle.DropDownList, AccessibleName=Loc.T("slotLabel") };
    readonly ComboBox player=new ComboBox { Dock=DockStyle.Top, DropDownStyle=ComboBoxStyle.DropDownList, AccessibleName=Loc.T("player") };
    readonly AccessibleList rows=new AccessibleList(Loc.T("bindings"),Bindings.ActionCount) { Dock=DockStyle.Top };
    string[] data;
    string path;

    // This dialog has a single vertical column. Leave focus traversal to Tab.
    protected override bool ProcessCmdKey(ref Message msg,Keys key) {
        if(key==Keys.Left || key==Keys.Right) return true;
        return base.ProcessCmdKey(ref msg,key);
    }

    public BindingViewer() : base(Loc.T("viewer")) {
        player.Items.AddRange(new object[]{Loc.T("player1"),Loc.T("player2")});
        player.SelectedIndex=0;
        player.SelectedIndexChanged+=delegate { ShowRows(); };
        for(int i=1;i<=3;i++) slot.Items.Add(Loc.T("slotNumber",i));
        slot.SelectedIndex=0;
        slot.SelectedIndexChanged+=delegate { ShowRows(); };
        rows.Enabled=false;
        Panel.Controls.Add(new Label { AutoSize=true,Text=player.AccessibleName });
        Panel.Controls.Add(player);
        Panel.Controls.Add(new Label { AutoSize=true,Text=slot.AccessibleName });
        Panel.Controls.Add(slot);
        Panel.Controls.Add(rows);
        Add(Loc.T("reload"),delegate { LoadFile(path,true); });
        Add(Loc.T("backup"),delegate { Backup(); });
        Add(Loc.T("compareCopy"),delegate { CompareCopy(); });
        Add(Loc.T("open"),delegate { Choose(); });
        Add(Loc.T("close"),delegate { Close(); });
        CancelButton=(Button)Panel.Controls[Panel.Controls.Count-1];
        Shown+=delegate {
            string local=Path.Combine(Application.StartupPath,"controls.cfg");
            string installed=@"C:\GOG Games\Mortal Kombat Trilogy\controls.cfg";
            LoadFile(File.Exists(installed)?installed:local,false);
        };
    }

    void Backup() {
        if(path==null){Choose();return;}
        using(var dialog=new SaveFileDialog { Filter=Loc.T("fileFilter")+"|*.cfg",
            FileName="controls-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".cfg",
            Title=Loc.T("backup"),OverwritePrompt=false }) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            try {
                Bindings.Backup(path,dialog.FileName);
                MessageBox.Show(this,Loc.T("backupDone",dialog.FileName));
            } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("backupError")); }
        }
    }

    void CompareCopy() {
        if(path==null){Choose();return;}
        using(var dialog=new OpenFileDialog {Filter=Loc.T("fileFilter")+"|*.cfg",Title=Loc.T("compareCopy")}) {
            if(dialog.ShowDialog(this)!=DialogResult.OK) return;
            try { LoadFile(path,true,Bindings.Read(dialog.FileName)); }
            catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("readError")); }
        }
    }

    void Choose() {
        using(var dialog=new OpenFileDialog { Filter=Loc.T("fileFilter")+"|*.cfg",FileName="controls.cfg" })
            if(dialog.ShowDialog(this)==DialogResult.OK) LoadFile(dialog.FileName,false);
    }

    void LoadFile(string file,bool compare,string[] baseline=null) {
        if(file==null){Choose();return;}
        try {
            string[] next=Bindings.Read(file);
            var differences=compare ? Bindings.Compare(baseline ?? data,next) : null;
            data=next;
            path=file;
            Text=Loc.T("viewerPath",path);
            ShowRows();
            if(compare) {
                if(differences.Count>0) {
                    using(var report=new Form {Text=Loc.T("changes"),Font=Font,Width=740,Height=420,StartPosition=FormStartPosition.CenterParent}) {
                        report.Controls.Add(new TextBox {Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,Text=String.Join(Environment.NewLine,differences),AccessibleName=Loc.T("changesName")});
                        report.KeyPreview=true;
                        report.KeyDown+=delegate(object sender,KeyEventArgs e) {
                            if(e.KeyData==Keys.Escape) { e.SuppressKeyPress=true; report.Close(); }
                        };
                        report.ShowDialog(this);
                    }
                } else MessageBox.Show(this,Loc.T("unchanged"));
            }
        } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("readError")); }
    }

    void ShowRows() {
        if(data==null || player.SelectedIndex<0 || slot.SelectedIndex<0) return;
        rows.SetItems(Bindings.ForSlot(data,player.SelectedIndex,slot.SelectedIndex));
        rows.Enabled=true;
    }
}
