using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

internal static class GameLocation {
    internal const string Exe="mktrilw_snowboy.exe";
    const string Gog=@"C:\GOG Games\Mortal Kombat Trilogy";
    static readonly string settings=Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MKT-Access","game-path.txt");
    static string selected;

    internal static bool Valid(string path) {
        return File.Exists(path) && Path.IsPathRooted(path) &&
            String.Equals(Path.GetFileName(path),Exe,StringComparison.OrdinalIgnoreCase);
    }

    internal static string Find(string saved,string local,string gog) {
        foreach(string path in new[]{saved,Path.Combine(local,Exe),Path.Combine(gog,Exe)})
            if(Valid(path)) return path;
        return null;
    }

    internal static string Resolve(IWin32Window owner) {
        if(Valid(selected)) return selected;
        string saved=null;
        try { if(File.Exists(settings)) saved=File.ReadAllText(settings).Trim(); }
        catch(IOException) {}
        catch(UnauthorizedAccessException) {}
        selected=Find(saved,Application.StartupPath,Gog);
        if(selected!=null) return selected;
        using(var picker=new OpenFileDialog {
            Title=Loc.T("selectGame",Exe), Filter=Exe+"|"+Exe, RestoreDirectory=true,
            CheckFileExists=true,Multiselect=false
        }) {
            while(picker.ShowDialog(owner)==DialogResult.OK) {
                if(!Valid(picker.FileName)) {
                    MessageBox.Show(owner,Loc.T("selectGame",Exe));
                    continue;
                }
                selected=picker.FileName;
                try {
                    Directory.CreateDirectory(Path.GetDirectoryName(settings));
                    File.WriteAllText(settings,selected);
                } catch(IOException e) { MessageBox.Show(owner,e.Message); }
                catch(UnauthorizedAccessException e) { MessageBox.Show(owner,e.Message); }
                return selected;
            }
        }
        return null;
    }

    internal static ProcessStartInfo StartInfo(string path) {
        return new ProcessStartInfo(path) {
            WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false
        };
    }
}
