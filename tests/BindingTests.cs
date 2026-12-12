using System;
using System.IO;
using System.Windows.Forms;

class BindingTests {
    static void Main(string[] args) {
        string path=Path.GetTempFileName();
        try {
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
            string original=File.ReadAllText(args[0]);
            var rows=Bindings.Read(args[0]);
            if(rows.Length!=72 || !rows[0].StartsWith("UP,") || !rows[71].StartsWith("RUN,")) throw new Exception("Order");
            var sample=new System.Text.StringBuilder();
            for(int p=1;p<=2;p++) for(int a=0;a<12;a++) {
                sample.AppendLine("[P"+p+"_Action_"+a+"]").AppendLine("Name = P"+p+" Action"+a);
                for(int s=0;s<3;s++) {
                    sample.AppendLine("Bind_"+s+"_Type = "+(p==2 && a==0 && s==0?7:0));
                    sample.AppendLine("Bind_"+s+"_Code = 0");
                }
            }
            File.WriteAllText(path,sample.ToString());
            rows=Bindings.Read(path);
            if(!rows[36].EndsWith("Тип 7, код 0") || !rows[0].EndsWith("Не назначено")) throw new Exception("Zero code");
            File.WriteAllText(path,sample.ToString().Replace("Bind_1_Code = 0","Bind_1_Code = ?"));
            try {Bindings.Read(path);throw new Exception("Invalid data accepted");} catch(InvalidDataException) {}
            if(File.ReadAllText(args[0])!=original) throw new Exception("Config changed");
            Console.WriteLine("PASS: 72 slots, order, nonzero type, invalid data, original unchanged");
        } finally { File.Delete(path); }
    }
}
