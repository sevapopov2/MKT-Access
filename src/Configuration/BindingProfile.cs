using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal static class BindingProfile {
    // Stable identifiers in Snowboy action order, independent of the UI language.
    static readonly string[] actions={
        "Up","Down","Left","Right","Select","Start","HighPunch","LowPunch",
        "HighKick","LowKick","Block","Run"
    };
    static readonly Dictionary<string,int> keys=KeyNames();
    static Dictionary<string,int> KeyNames() {
        var result=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        foreach(string name in Enum.GetNames(typeof(Keys))) {
            int code=(int)Enum.Parse(typeof(Keys),name);
            if(code>0 && code<256) result[name]=code;
        }
        for(int i=0;i<10;i++) result[i.ToString()]=(int)Keys.D0+i;
        result["Shift"]=(int)Keys.ShiftKey;
        result["Ctrl"]=(int)Keys.ControlKey;
        result["Alt"]=(int)Keys.Menu;
        return result;
    }

    static string Format(long type,long code) {
        if(type==0 && code==0) return "";
        if(type==1 && code>0 && code<256 && Enum.IsDefined(typeof(Keys),(int)code)) {
            if(code>=48 && code<=57) return ((char)code).ToString();
            switch((Keys)code) {
                case Keys.Return: return "Enter";
                case Keys.ShiftKey: return "Shift";
                case Keys.ControlKey: return "Ctrl";
                case Keys.Menu: return "Alt";
                default: return ((Keys)code).ToString();
            }
        }
        return type.ToString(CultureInfo.InvariantCulture)+":"+code.ToString(CultureInfo.InvariantCulture);
    }

    public static byte[] Write(Dictionary<string,string> fields) {
        var text=new StringBuilder();
        var json=new JavaScriptSerializer();
        text.AppendLine("{");
        for(int p=1;p<=2;p++) {
            text.AppendLine("  \"Player"+p+"\": {");
            for(int a=0;a<actions.Length;a++) {
                string prefix="P"+p+"_Action_"+a+"/Bind_";
                var slots=new string[3];
                for(int i=0;i<3;i++) {
                    string k=prefix+i+"_";
                    slots[i]=Format(Bindings.Number(fields,k+"Type"),Bindings.Number(fields,k+"Code"));
                }
                int count=3;
                while(count>0 && slots[count-1]=="") count--;
                text.Append("    ").Append(json.Serialize(actions[a])).Append(": ")
                    .Append(json.Serialize(String.Join(", ",slots,0,count)))
                    .AppendLine(a==actions.Length-1 ? "" : ",");
            }
            text.AppendLine(p==2 ? "  }" : "  },");
        }
        text.AppendLine("}");
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    static void ParseKey(string token,string location,out long type,out long code) {
        type=code=0;
        if(token.Length==0) return;
        int key;
        if(keys.TryGetValue(token,out key)) { type=1; code=key; return; }
        string[] pair=token.Split(':');
        if(pair.Length==2 &&
           long.TryParse(pair[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out type) &&
           long.TryParse(pair[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out code)) return;
        throw new InvalidDataException(Loc.T("profileError",location));
    }

    static void AddAction(Dictionary<string,long> changes,int player,string name,string value,string location) {
        int action=Array.FindIndex(actions,x=>x.Equals(name,StringComparison.OrdinalIgnoreCase));
        string prefix="P"+player+"_Action_"+action+"/Bind_";
        if(value==null || action<0 || changes.ContainsKey(prefix+"0_Type"))
            throw new InvalidDataException(Loc.T("profileError",location));
        string[] slots=value.Split(',');
        if(slots.Length>3) throw new InvalidDataException(Loc.T("profileError",location));
        for(int i=0;i<3;i++) {
            long type,code;
            ParseKey(i<slots.Length ? slots[i].Trim() : "",location,out type,out code);
            changes.Add(prefix+i+"_Type",type);
            changes.Add(prefix+i+"_Code",code);
        }
    }

    public static Dictionary<string,long> Read(byte[] input) {
        string text=new UTF8Encoding(false,true).GetString(input).TrimStart('\uFEFF').TrimStart();
        if(!text.StartsWith("{")) throw new InvalidDataException(Loc.T("profileError","JSON"));
        var changes=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string,object> root;
        try {
            root=new JavaScriptSerializer { RecursionLimit=8 }.DeserializeObject(text) as Dictionary<string,object>;
        } catch(ArgumentException) { throw new InvalidDataException(Loc.T("profileError","JSON")); }
        if(root==null) throw new InvalidDataException(Loc.T("profileError","JSON"));
        foreach(var group in root) {
            int player=group.Key=="Player1" ? 1 : group.Key=="Player2" ? 2 : 0;
            var bindings=group.Value as Dictionary<string,object>;
            if(player==0 || bindings==null) throw new InvalidDataException(Loc.T("profileError",group.Key));
            foreach(var pair in bindings)
                AddAction(changes,player,pair.Key,pair.Value as string,group.Key+"."+pair.Key);
        }
        if(changes.Count==0) throw new InvalidDataException(Loc.T("profileError","JSON"));
        return changes;
    }
}
