using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

// Singular gettext entries with msgctxt. Accept Poedit line wrapping and comments.
internal static class Po {
    internal static Dictionary<string,string> Load(TextReader reader, Dictionary<string,string> source) {
        var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        string[] entry=new string[3];
        int part=-1;
        bool skip=false;
        string raw;
        while((raw=reader.ReadLine())!=null) {
            string line=raw.Trim();
            if(part==2 && !line.StartsWith("\"") && !line.StartsWith("msgstr[")) {
                Add(result,source,entry,skip);
                entry=new string[3]; part=-1; skip=false;
            }
            if(line.Length==0 || line.StartsWith("#")) {
                if(line.StartsWith("#,") && line.Contains("fuzzy")) skip=true;
                continue;
            }
            if(!line.StartsWith("\"")) {
                int quote=line.IndexOf('"');
                if(quote<0) {skip=true;continue;}
                switch(line.Substring(0,quote).Trim()) {
                    case "msgctxt": part=0; break;
                    case "msgid": part=1; break;
                    case "msgstr": part=2; break;
                    default: skip=true;part=2;continue;
                }
                line=line.Substring(quote);
            }
            if(part<0 || line.Length<2 || !line.EndsWith("\"")) {skip=true;continue;}
            try { entry[part]+=Regex.Unescape(line.Substring(1,line.Length-2)); }
            catch(ArgumentException) {skip=true;}
        }
        if(part==2) Add(result,source,entry,skip);
        return result;
    }
    static void Add(Dictionary<string,string> result,Dictionary<string,string> source,string[] entry,bool skip) {
        string key=entry[0], id=entry[1], value=entry[2];
        if(skip || String.IsNullOrEmpty(key) || String.IsNullOrEmpty(id)) return;
        if(source==null) {result.Add(key,id);return;}
        string original;
        if(!source.TryGetValue(key,out original) || original!=id || String.IsNullOrWhiteSpace(value)) return;
        if(Parameters(id)==Parameters(value)) result[key]=value;
    }
    static string Parameters(string value) {
        var tokens=new List<string>();
        foreach(Match token in Regex.Matches(value,@"\{\d+\}")) tokens.Add(token.Value);
        tokens.Sort();
        return String.Join(",",tokens);
    }
}
