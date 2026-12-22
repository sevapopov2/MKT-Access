using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;

static class Prism {
    internal const char QueuePrefix='\x01';
    const string Lib="prism.dll";
    [DllImport(Lib)] static extern IntPtr prism_init(IntPtr config);
    [DllImport(Lib)] static extern void prism_shutdown(IntPtr c);
    [DllImport(Lib)] static extern IntPtr prism_registry_count(IntPtr c);
    [DllImport(Lib)] static extern ulong prism_registry_id_at(IntPtr c,IntPtr i);
    [DllImport(Lib)] static extern IntPtr prism_registry_name(IntPtr c,ulong id);
    [DllImport(Lib)] static extern IntPtr prism_registry_acquire(IntPtr c,ulong id);
    [DllImport(Lib)] static extern int prism_backend_initialize(IntPtr b);
    [DllImport(Lib)] static extern ulong prism_backend_get_features(IntPtr b);
    [DllImport(Lib)] static extern void prism_backend_free(IntPtr b);
    [DllImport(Lib)] static extern int prism_backend_speak(IntPtr b,byte[] text,byte interrupt);
    [DllImport(Lib)] static extern int prism_backend_stop(IntPtr b);

    public static int Probe(bool test,bool reader=false) {
        IntPtr ctx=IntPtr.Zero, backend=IntPtr.Zero;
        try {
            if(!File.Exists(Path.Combine(Application.StartupPath,Lib))) throw new Exception(Loc.T("noDll"));
            ctx=prism_init(IntPtr.Zero);
            if(ctx==IntPtr.Zero) throw new Exception(Loc.T("initError"));
            var names=new List<string>();
            var ids=new Dictionary<string,ulong>();
            for(int i=0;i<prism_registry_count(ctx).ToInt64();i++) {
                ulong id=prism_registry_id_at(ctx,new IntPtr(i));
                string name=Marshal.PtrToStringAnsi(prism_registry_name(ctx,id));
                if(!String.IsNullOrEmpty(name)){names.Add(name);ids[name]=id;}
            }
            string report=Loc.T("engines",String.Join(", ",names));
            if(test) Console.WriteLine(report);
            string selected=null;
            foreach(string name in new[]{"NVDA","JAWS","SAPI"}) {
                if(!ids.ContainsKey(name)) continue;
                IntPtr b=prism_registry_acquire(ctx,ids[name]);
                if(b==IntPtr.Zero) continue;
                int status=prism_backend_initialize(b);
                if(test) Console.WriteLine(name+" init="+status);
                if(status==0 && (prism_backend_get_features(b)&5)==5) {
                    selected=name;backend=b;break;
                }
                prism_backend_free(b);
            }
            if(selected==null) throw new Exception(Loc.T("noEngine",report));
            if(reader) {
                using(var input=new StreamReader(Console.OpenStandardInput(),Encoding.UTF8)) {
                    string line;
                    while((line=input.ReadLine())!=null) {
                        bool queue=line.Length>0 && line[0]==QueuePrefix;
                        if(queue) line=line.Substring(1);
                        if(prism_backend_speak(backend,Encoding.UTF8.GetBytes(line+"\0"),queue?(byte)0:(byte)1)!=0) return 1;
                    }
                }
                return 0;
            }
            if(test) {Console.WriteLine("Selected: "+selected);return 0;}
            var form=new AccessWindow(Loc.T("speechTitle",selected));
            var box=new TextBox { ReadOnly=true,Multiline=true,Dock=DockStyle.Top,
                Height=form.Font.Height*6,ScrollBars=ScrollBars.Vertical,
                AccessibleName=Loc.T("engineList"),Text=report };
            int index=0;
            foreach(string label in new[]{Loc.T("speak"),Loc.T("interrupt"),Loc.T("stop"),Loc.T("close")}) {
                int command=index++;
                form.Add(label,delegate {
                    if(command==3){form.Close();return;}
                    string phrase=command==0?Loc.T("phrase",selected):Loc.T("interrupted");
                    int rc=command==2?prism_backend_stop(backend):prism_backend_speak(backend,Encoding.UTF8.GetBytes(phrase+"\0"),(byte)command);
                    if(rc!=0) MessageBox.Show(Loc.T("speechFailure",rc));
                });
            }
            form.Panel.Controls.Add(box);
            Application.Run(form);
            return 0;
        } catch(Exception e) {
            if(reader) return 1;
            if(test) Console.WriteLine(e.Message);else MessageBox.Show(e.Message,Loc.T("speechError"));
            return 1;
        } finally {
            if(backend!=IntPtr.Zero) prism_backend_free(backend);
            if(ctx!=IntPtr.Zero) prism_shutdown(ctx);
        }
    }
}
