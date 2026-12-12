using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

internal static class Loc {
    static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
    static readonly Dictionary<string,string> fallback;
    static Dictionary<string,string> strings;
    static Loc() {
        using(var reader=new StreamReader(typeof(Loc).Assembly.GetManifestResourceStream("MKTAccess.pot")))
            fallback=Po.Load(reader,null);
        Select(System.Globalization.CultureInfo.CurrentUICulture.Name);
    }
    internal static void Select(string language) {
        strings=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        if(!Regex.IsMatch(language,"^[a-zA-Z0-9_-]+$")) return;
        string tag="";
        foreach(string part in language.Replace('_','-').Split('-')) {
            tag=tag.Length==0?part:tag+"-"+part;
            string path=Path.Combine(root,"locales",tag+".po");
            if(!File.Exists(path)) path=Path.Combine(root,"locales",tag.Replace('-','_')+".po");
            try {
                if(File.Exists(path)) using(var reader=new StreamReader(path,new System.Text.UTF8Encoding(false,true)))
                    foreach(var pair in Po.Load(reader,fallback)) strings[pair.Key]=pair.Value;
            } catch(IOException) {} catch(UnauthorizedAccessException) {} catch(System.Text.DecoderFallbackException) {}
        }
    }
    internal static string Lookup(string key) {
        string value;
        return strings.TryGetValue(key,out value) || fallback.TryGetValue(key,out value) ? value : null;
    }
    internal static string T(string key,params object[] args) {
        string value=Lookup(key) ?? "["+key+"]";
        try { return String.Format(value,args); }
        catch(FormatException) {
            string original;
            if(fallback.TryGetValue(key,out original)) {
                try { return String.Format(original,args); } catch(FormatException) {}
            }
            return "["+key+"]";
        }
    }
}
