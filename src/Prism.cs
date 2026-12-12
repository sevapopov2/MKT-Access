using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;

static class Prism {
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

    public static int Probe(bool test) {
        IntPtr ctx=IntPtr.Zero, backend=IntPtr.Zero;
        try {
            if(!File.Exists(Path.Combine(Application.StartupPath,Lib))) throw new Exception("Нет prism.dll рядом с программой.");
            ctx=prism_init(IntPtr.Zero);
            if(ctx==IntPtr.Zero) throw new Exception("Prism не запущен.");
            var names=new List<string>();
            var ids=new Dictionary<string,ulong>();
            for(int i=0;i<prism_registry_count(ctx).ToInt64();i++) {
                ulong id=prism_registry_id_at(ctx,new IntPtr(i));
                string name=Marshal.PtrToStringAnsi(prism_registry_name(ctx,id));
                if(!String.IsNullOrEmpty(name)){names.Add(name);ids[name]=id;}
            }
            string report="В сборке Prism: "+String.Join(", ",names);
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
            if(selected==null) throw new Exception("Не удалось подключить NVDA, JAWS или SAPI. "+report);
            if(test) {Console.WriteLine("Selected: "+selected);return 0;}
            var form=new Form { Text="Проверка Prism — "+selected, Width=560, Height=330, StartPosition=FormStartPosition.CenterScreen };
            var box=new FlowLayoutPanel { Dock=DockStyle.Fill, FlowDirection=FlowDirection.TopDown, Padding=new Padding(12), WrapContents=false, AutoScroll=true };
            form.Controls.Add(box);
            foreach(string label in new[]{"Произнести тестовую фразу","Прервать и произнести короткое сообщение","Остановить речь","Закрыть"}) {
                int command=box.Controls.Count;
                var button=new Button {Text=label,Width=480,Height=38};
                button.Click+=delegate {
                    if(command==3){form.Close();return;}
                    string phrase=command==0?"Проверка речевого вывода. Программа Эм Ка Тэ Access использует "+selected+". Нажмите кнопку прерывания, чтобы заменить это сообщение.":"Прерывание работает.";
                    int rc=command==2?prism_backend_stop(backend):prism_backend_speak(backend,Encoding.UTF8.GetBytes(phrase+"\0"),(byte)command);
                    if(rc!=0) MessageBox.Show("Ошибка Prism "+rc+". Закройте проверку и откройте заново.");
                };
                box.Controls.Add(button);
            }
            box.Controls.Add(new TextBox { ReadOnly=true,Multiline=true,Width=480,Height=55,AccessibleName="Движки сборки, включая неустановленные",Text=report });
            Application.Run(form);
            return 0;
        } catch(Exception e) {
            if(test) Console.WriteLine(e.Message);else MessageBox.Show(e.Message,"Ошибка Prism");
            return 1;
        } finally {
            if(backend!=IntPtr.Zero) prism_backend_free(backend);
            if(ctx!=IntPtr.Zero) prism_shutdown(ctx);
        }
    }
}
