using System;
using System.IO;
using System.Windows.Forms;

class BindingTests {
    static void Main(string[] args) {
        string path=Path.GetTempFileName();
        try {
            var profiles=ControllerProfiles.Current;
            string[] keys="square,cross,circle,triangle,L1,R1,L2,R2,create,options,L3,R3,PS,touch,mic".Split(',');
            for(int i=0;i<keys.Length;i++)
                if(profiles.ButtonKey("054c:0ce6",i+1)!=keys[i]) throw new Exception("DualSense button "+(i+1));
            File.WriteAllText(path,@"{""controllers"":{""sample"":{""vendorId"":""1234"",""productId"":""ABCD"",""name"":""Sample"",""buttons"":{""3"":""circle"",""1"":""square""}}}}");
            var sampleProfile=new ControllerProfiles(path);
            if(sampleProfile.Name("1234:abcd")!="Sample" || sampleProfile.ButtonKey("1234:ABCD",2)!="" ||
               sampleProfile.ButtonKey("1234:ABCD",3)!="circle") throw new Exception("Sparse profile");
            File.WriteAllText(path,"{broken");
            if(new ControllerProfiles(path).Name("054C:0CE6")!="") throw new Exception("Invalid JSON");
            Console.WriteLine("PASS: 15 buttons, sparse numbering, invalid JSON");
            Console.WriteLine("UI: "+System.Globalization.CultureInfo.CurrentUICulture.Name+" / "+Loc.T("offline"));
            Loc.Select("en-US");
            var english=new InputTest.Announcements();
            if(english.Next(InputTest.Source.Gamepad,InputTest.Button("054C:0CE6",1))!="Gamepad, Cross" ||
               english.Next(InputTest.Source.Keyboard,InputTest.KeyName(Keys.Space))!="Keyboard, Space" ||
               InputTest.Button("unknown",4)!="Button 5" || Loc.T("hat.4")!="D-pad Down" ||
               Loc.T("offline")!="Offline" || Loc.T("slot","UP",1,"A")!="UP, key 1: A")
                throw new Exception("English locale");
            var originalCatalog=Po.Load(new StringReader("msgctxt \"test\"\nmsgid \"Press {0}\"\nmsgstr \"\""),null);
            string entry="msgctxt \"test\"\nmsgid \"Press {0}\"\nmsgstr \"\"\n\"Test \"\n\"{0}\"";
            if(Po.Load(new StringReader(entry),originalCatalog)["test"]!="Test {0}" ||
               Po.Load(new StringReader("#, fuzzy\n"+entry),originalCatalog).Count!=0 ||
               Po.Load(new StringReader(entry.Replace("Test ","Test {1} ")),originalCatalog).Count!=0 ||
               Po.Load(new StringReader(entry.Replace("Press ","Old ")),originalCatalog).Count!=0)
                throw new Exception("PO validation");
            Loc.Select("zz-ZZ");
            if(Loc.T("offline")!="Offline") throw new Exception("Fallback");
            Loc.Select("ru-RU");
            if(Loc.T("offline")!="Оффлайн") throw new Exception("Regional fallback");
            Console.WriteLine("PASS: English, Russian, device profile, generic button, fallback");
            foreach(var shift in new[]{Keys.ShiftKey,Keys.LShiftKey,Keys.RShiftKey})
                if(InputTest.KeyName(shift)!="Shift" || InputTest.KeyName(shift|Keys.Shift)!="Shift")
                    throw new Exception("Shift name");
            if(InputTest.KeyName(Keys.A|Keys.Shift)!="Shift + A")
                throw new Exception("Shift combination");
            Console.WriteLine("PASS: Shift, left/right Shift, Shift+A");
            var speech=new InputTest.Announcements();
            var keyboard=InputTest.Source.Keyboard;
            var pad=InputTest.Source.Gamepad;
            if(speech.Next(keyboard,"A")!="Клавиатура, A" ||
               speech.Next(keyboard,"S")!="S" || speech.Next(keyboard,"S")!="S" ||
               speech.Next(pad,"Крест")!="Геймпад, Крест" ||
               speech.Next(pad,"Крест")!="Крест" || speech.Next(pad,"A")!="A" ||
               speech.Next(keyboard,"A")!="Клавиатура, A") throw new Exception("Device switch");
            speech.Reset();
            if(speech.Next(keyboard,"D")!="Клавиатура, D") throw new Exception("Device reset");
            Console.WriteLine("PASS: first input, repeats, source switch, reset");
            using(var display=new InputTest.InputDisplay()) {
                int repeats=0;
                foreach(string line in new[]{"Нажмите кнопку геймпада или клавишу.","Крестовина вниз","Крестовина вниз"}) {
                    if(display.ShowInput(line)) repeats++;
                    var peer=display.AccessibilityObject;
                    if(peer.Name!="Проверка ввода" || peer.Value!=line || peer.GetChildCount()>0)
                        throw new Exception("Unexpected accessible input value");
                }
                if(repeats!=1 || display.ShowInput("Крест")) throw new Exception("Repeat routing");
            }
            int[] old=new int[13], current=new int[13];
            old[10]=65535; current[8]=2; current[10]=9000;
            string diff=String.Join("|",InputTest.Changes("054C:0CE6",old,current));
            if(diff!="Крест|Крестовина вправо") throw new Exception(diff);
            var filter=new InputTest.EchoFilter();
            if(!filter.Accept("L1",0,100) || filter.Accept("L1",1,130) ||
               !filter.Accept("R1",1,130) || !filter.Accept("L1",0,150) ||
               !filter.Accept("L1",1,250)) throw new Exception("Input echo");
            if(InputTest.Button("unknown",1)!="Кнопка 2") throw new Exception("Wrong profile");
            if(String.Join("",InputTest.Changes("unknown",current,current))!="") throw new Exception("Repeat");
            var sample=new System.Text.StringBuilder();
            for(int p=1;p<=2;p++) for(int a=0;a<12;a++) {
                sample.AppendLine("[P"+p+"_Action_"+a+"]").AppendLine("Name = P"+p+" Action"+a);
                for(int s=0;s<3;s++) {
                    sample.AppendLine("Bind_"+s+"_Type = "+(p==2 && a==0 && s==0?7:0));
                    sample.AppendLine("Bind_"+s+"_Code = 0");
                }
            }
            File.WriteAllText(path,sample.ToString());
            var rows=Bindings.Read(path);
            using(var small=new AccessibleList("Sample",3)) {
                small.CreateControl();
                var peer=small.AccessibilityObject;
                if(small.SelectedIndex!=-1 || peer.GetSelected()!=null) throw new Exception("Empty list");
                small.SetItems(new[]{"A","B","C"});
                small.SelectIndex(2);
                var last=peer.GetSelected();
                small.SetItems(new[]{"D","E","F"});
                if(peer.Name!="Sample" || peer.GetChildCount()!=3 || small.SelectedIndex!=2 ||
                   peer.GetSelected()!=last || last.Name!="F 3 из 3")
                    throw new Exception("Reusable list selection");
                try { small.SetItems(new[]{"A"}); throw new Exception("Unexpected row count"); }
                catch(ArgumentException) {}
                Console.WriteLine("PASS: reusable list preserves row identity and selection");
            }
            using(var viewer=new BindingViewer()) {
                foreach(Control control in viewer.Panel.Controls) {
                    if(control is Label) continue;
                    var box=control as ComboBox;
                    int before=box==null ? -1 : box.SelectedIndex;
                    var list=control as AccessibleList;
                    if(list!=null) {
                        list.SetItems(Bindings.ForSlot(rows,0,0));
                        list.Enabled=true;
                        list.SelectIndex(5);
                    }
                    viewer.ActiveControl=control;
                    foreach(var key in new[]{Keys.Left,Keys.Right}) {
                        var msg=Message.Create(control.Handle,0x100,(IntPtr)key,IntPtr.Zero);
                        if(!control.PreProcessMessage(ref msg) || viewer.ActiveControl!=control ||
                           (box!=null && box.SelectedIndex!=before) ||
                           (list!=null && list.AccessibilityObject.GetSelected()!=list.AccessibilityObject.GetChild(5)))
                            throw new Exception("Horizontal navigation: "+control.GetType().Name);
                    }
                }
                Console.WriteLine("PASS: horizontal arrows keep focus and selection in binding viewer");
            }
            using(var list=new AccessibleList(Loc.T("bindings"),Bindings.ActionCount) { Enabled=false }) {
                list.CreateControl();
                list.SetItems(Bindings.ForSlot(rows,0,0));
                list.Enabled=true;
                var peer=list.AccessibilityObject;
                if(peer.GetChildCount()!=12 || peer.Name!=Loc.T("bindings") ||
                   peer.Role!=AccessibleRole.List || peer.GetSelected()!=peer.GetChild(0) ||
                   peer.GetChild(0).Name!=rows[0]+" 1 из 12") throw new Exception("Initial binding list");
                for(int i=0;i<12;i++) {
                    var item=peer.GetChild(i);
                    if(item.Role!=AccessibleRole.ListItem || item.Parent!=peer ||
                       item.Navigate(AccessibleNavigation.Next)!=peer.GetChild(i+1) ||
                       item.Navigate(AccessibleNavigation.Previous)!=peer.GetChild(i-1))
                        throw new Exception("Binding list navigation");
                }
                foreach(int index in new[]{0,5,11}) {
                    var selected=peer.GetChild(index);
                    selected.Select(AccessibleSelection.TakeSelection);
                    for(int p=0;p<2;p++) for(int s=0;s<3;s++) {
                        list.SetItems(Bindings.ForSlot(rows,p,s));
                        if(peer.GetSelected()!=selected || (selected.State & AccessibleStates.Selected)==0 ||
                           selected.Name!=rows[p*36+index*3+s]+" "+(index+1)+" из 12")
                            throw new Exception("Binding value and position");
                    }
                }
                Console.WriteLine("PASS: accessible list, 12 rows, navigation, selection and position");
            }
            for(int player=0;player<2;player++) for(int slot=0;slot<3;slot++) {
                var actions=Bindings.ForSlot(rows,player,slot);
                if(actions.Length!=12) throw new Exception("Action count");
                for(int action=0;action<12;action++)
                    if(actions[action]!=rows[player*36+action*3+slot]) throw new Exception("Slot order");
            }
            if(rows.Length!=72 || !rows[0].StartsWith("Action0,") || !rows[71].StartsWith("Action11,")) throw new Exception("Order");
            if(File.ReadAllText(path)!=sample.ToString()) throw new Exception("Config changed");
            if(!rows[36].EndsWith("Тип 7, код 0") || !rows[0].EndsWith("Не назначено")) throw new Exception("Zero code");
            string copy=path+".cfg";
            Bindings.Backup(path,copy);
            try {
                var before=Bindings.Read(copy);
                if(!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path),File.ReadAllBytes(copy)))
                    throw new Exception("Backup bytes");
                File.WriteAllText(path,sample.ToString().Replace("Type = 7","Type = 9"));
                try { Bindings.Backup(path,copy);throw new Exception("Backup overwritten"); } catch(IOException) {}
                var diffRows=Bindings.Compare(Bindings.Read(copy),Bindings.Read(path));
                if(diffRows.Count!=1 || !diffRows[0].Contains("Игрок 2") ||
                   !diffRows[0].Contains("Тип 7") || !diffRows[0].Contains("Тип 9") ||
                   Bindings.Compare(before,Bindings.Read(copy)).Count!=0) throw new Exception("Backup diff");
                Console.WriteLine("PASS: exact backup, overwrite protection, single change for player 2");
            } finally {File.Delete(copy);}
            File.WriteAllText(path,sample.ToString().Replace("Bind_1_Code = 0","Bind_1_Code = ?"));
            try {Bindings.Read(path);throw new Exception("Invalid data accepted");} catch(InvalidDataException) {}
            if(args.Length>0) {
                string original=File.ReadAllText(args[0]);
                if(Bindings.Read(args[0]).Length!=72 || File.ReadAllText(args[0])!=original)
                    throw new Exception("External config");
            }
            Console.WriteLine("PASS: 72 slots, order, nonzero type, invalid data, original unchanged");
        } finally { File.Delete(path); }
    }
}
