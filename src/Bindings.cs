using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

internal static class Bindings {
    public static string[] Read(string path) {
        var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        string section="";
        foreach(string raw in File.ReadAllLines(path)) {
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
        var rows=new List<string>();
        for(int player=1;player<=2;player++) {
            for(int action=0;action<12;action++) {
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

    static long Number(Dictionary<string,string> fields,string key) {
        string text;
        long n;
        if(!fields.TryGetValue(key,out text) || !long.TryParse(text,out n))
            throw new InvalidDataException(Loc.T("invalid",key));
        return n;
    }
}

internal sealed class BindingViewer : AccessWindow {
    readonly ComboBox player=new ComboBox { Dock=DockStyle.Top, DropDownStyle=ComboBoxStyle.DropDownList, AccessibleName=Loc.T("player") };
    readonly ListBox rows=new ListBox { Dock=DockStyle.Top, HorizontalScrollbar=true, AccessibleName=Loc.T("bindings") };
    string[] data;
    string path;

    public BindingViewer() : base(Loc.T("viewer")) {
        player.Items.AddRange(new object[]{Loc.T("player1"),Loc.T("player2")});
        player.SelectedIndex=0;
        player.SelectedIndexChanged+=delegate { ShowRows(); };
        rows.Height=Font.Height*9;
        Panel.Controls.Add(player);
        Panel.Controls.Add(rows);
        Add(Loc.T("reload"),delegate { LoadFile(path,true); });
        Add(Loc.T("open"),delegate { Choose(); });
        Add(Loc.T("close"),delegate { Close(); });
        Shown+=delegate {
            string local=Path.Combine(Application.StartupPath,"controls.cfg");
            string installed=@"C:\GOG Games\Mortal Kombat Trilogy\controls.cfg";
            LoadFile(File.Exists(installed)?installed:local,false);
        };
    }

    void Choose() {
        using(var dialog=new OpenFileDialog { Filter=Loc.T("fileFilter")+"|*.cfg",FileName="controls.cfg" })
            if(dialog.ShowDialog(this)==DialogResult.OK) LoadFile(dialog.FileName,false);
    }

    void LoadFile(string file,bool compare) {
        if(file==null){Choose();return;}
        try {
            string[] next=Bindings.Read(file);
            var differences=new List<string>();
            if(compare && data!=null)
                for(int i=0;i<next.Length;i++)
                    if(next[i]!=data[i]) differences.Add(Loc.T("difference",1+i/36,data[i],next[i]));
            data=next;
            path=file;
            Text=Loc.T("viewerPath",path);
            ShowRows();
            if(compare) {
                if(differences.Count>0) {
                    using(var report=new Form {Text=Loc.T("changes"),Font=Font,Width=740,Height=420,StartPosition=FormStartPosition.CenterParent}) {
                        report.Controls.Add(new TextBox {Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,Text=String.Join(Environment.NewLine,differences),AccessibleName=Loc.T("changesName")});
                        report.ShowDialog(this);
                    }
                } else MessageBox.Show(this,Loc.T("unchanged"));
            }
        } catch(Exception ex) { MessageBox.Show(this,ex.Message,Loc.T("readError")); }
    }

    void ShowRows() {
        if(data==null) return;
        int selected=Math.Max(0,rows.SelectedIndex);
        rows.BeginUpdate();
        rows.Items.Clear();
        for(int i=0;i<36;i++) rows.Items.Add(data[36*player.SelectedIndex+i]);
        rows.SelectedIndex=selected;
        rows.EndUpdate();
    }
}
