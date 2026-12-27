using System;
using System.IO;
using System.Windows.Forms;

class BindingTests {
    static void CheckTransfer(byte[] source,byte[] destination) {
        var mapped=Bindings.WithBinding(source,0,1,0,3,1002);
        mapped=Bindings.WithBinding(mapped,1,1,2,3,11);
        mapped=Bindings.WithBinding(mapped,0,0,0,3,1000);
        mapped=Bindings.WithBinding(mapped,1,0,2,3,10);
        var feedback=new BoundaryFeedback(mapped,Keys.Down);
        if(!feedback.PadDown(0,18000) || !feedback.PadDown(1<<11,65535) ||
           new BoundaryFeedback(null,Keys.Down).PadDown(0,0) || feedback.PadDown(0,65535))
            throw new Exception("Mapped down inputs for Exit");
        var up=new BoundaryFeedback(mapped,Keys.Up);
        if(!up.PadDown(0,0) || !up.PadDown(1<<10,65535) ||
           up.PadDown(0,65535) || new BoundaryFeedback(null,Keys.Up).PadDown(0,18000))
            throw new Exception("Mapped up inputs for Difficulty");
        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
        string first=Path.Combine(dir,"first.cfg"),second=Path.Combine(dir,"controls.cfg");
        string json=Path.Combine(dir,"bindings.json");
        try {
            var duplicate=Bindings.WithKeyboardKey(SnowboyExample(source),1,11,2,Keys.W);
            duplicate=Bindings.WithBinding(duplicate,0,6,1,3,0);
            File.WriteAllBytes(first,duplicate);
            File.WriteAllBytes(second,destination);
            File.WriteAllBytes(json,Bindings.Export(File.ReadAllBytes(first)));
            var pending=Bindings.WithKeyboardKey(destination,0,2,0,Keys.A);
            var imported=Bindings.Import(pending,File.ReadAllBytes(json));
            var expected=Bindings.WithBinding(Bindings.WithKeyboardKey(SnowboyExample(destination),1,11,2,Keys.W),0,6,1,3,0);
            if(!System.Linq.Enumerable.SequenceEqual(imported,expected)) throw new Exception("Transfer changed graphics");
            foreach(string question in new[]{"confirmImport","confirmRestore"}) {
                bool accepted=BindingViewer.ConfirmChanges(destination,pending,question,false,"",(message,warning)=>{
                    if(warning || message!=Loc.T(question) || message.Contains("Ctrl+S") || !message.EndsWith("?"))
                        throw new Exception("Unexpected confirmation: "+message);
                    return DialogResult.Yes;
                });
                if(!accepted) throw new Exception("Confirmation rejected");
            }
            foreach(string question in new[]{"confirmImport","confirmRestore",null})
            foreach(var answer in new[]{DialogResult.No,DialogResult.Yes}) {
                bool asked=false;
                bool apply=BindingViewer.ConfirmChanges(pending,imported,question,true,"",(message,warning)=>{
                    asked=true;
                    if(!warning || !message.EndsWith(Loc.T(question ?? "keepBindings")) ||
                       message.IndexOf('?')!=message.Length-1 || message.Contains("Ctrl+S") ||
                       message.Contains(Loc.T("pendingBindings"))!=(question!=null) ||
                       !message.Contains("Игрок 1.") || !message.Contains("Игрок 2."))
                        throw new Exception("Incomplete conflict warning");
                    return answer;
                });
                if(!asked || apply!=(answer==DialogResult.Yes) ||
                   !System.Linq.Enumerable.SequenceEqual(pending,Bindings.WithKeyboardKey(destination,0,2,0,Keys.A)) ||
                   !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(second),destination))
                    throw new Exception("Conflict confirmation changed pending or saved bindings");
            }
            string backup=Bindings.Save(second,destination,imported);
            var saved=File.ReadAllBytes(second);
            var restored=Bindings.Restore(saved,File.ReadAllBytes(backup));
            string undo=Bindings.Save(second,saved,restored);
            if(!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(undo),expected) ||
               !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(second),destination) ||
               !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(first),duplicate))
                throw new Exception("Transfer or recovery failed");
            Console.WriteLine("PASS: JSON file transfer, conflict No/Yes, save, restore and recovery backup");
        } finally {
            foreach(string file in Directory.GetFiles(dir)) File.Delete(file);
            Directory.Delete(dir);
        }
    }

    static byte[] SnowboyExample(byte[] source) {
        var result=Bindings.WithKeyboardKey(source,0,0,0,Keys.W);
        result=Bindings.WithKeyboardKey(result,0,1,1,Keys.Down);
        return Bindings.WithKeyboardKey(result,1,11,2,Keys.Space);
    }

    static void CheckFighterGrid() {
        if(GameMenu.Viewport(640,460)!=new System.Drawing.Rectangle(0,0,640,460) ||
           GameMenu.Viewport(1920,1080)!=new System.Drawing.Rectangle(240,0,1440,1080) ||
           GameMenu.Viewport(1152,864)!=new System.Drawing.Rectangle(0,0,1152,864))
            throw new Exception("Game viewport in windowed and fullscreen modes");
        int total=0;
        for(int i=0;i<40;i++) {
            int cx=137+126*(i%8),cy=134+141*(i/8);
            int cell=FighterGrid.Detect((x,y)=>{
                int dx=Math.Abs(x-cx),dy=Math.Abs(y-cy);
                bool border=dx<=72 && dy<=77 && (dx>=58 || dy>=63);
                return border?System.Drawing.Color.Lime:System.Drawing.Color.Black;
            });
            string id=FighterGrid.Name(i);
            if(cell!=(id==null?-1:i)) throw new Exception("Fighter outline "+i);
            if(id==null) continue;
            total++;
            if(Loc.Lookup("fighter."+id)==null) throw new Exception("Missing fighter "+id);
        }
        if(total!=30 || FighterGrid.Name(1)!="noob" || FighterGrid.Name(2)!="baraka" ||
            FighterGrid.Detect((x,y)=>System.Drawing.Color.Lime)!=-1)
            throw new Exception("Unexpected fighter grid");
        Console.WriteLine("PASS: 30 fighter cells, empty spaces and ambiguous focus");
    }
    static void CheckMenuSpeech() {
        CheckFighterGrid();
        try {
            Loc.Select("ru");
            foreach(string name in Arena.Names) {
                if(Arena.Match("KOMBAT ZONE: "+name)!=name ||
                   Loc.Lookup("arena."+name)==null || Loc.T("arena."+name)==name)
                    throw new Exception("Arena mapping: "+name);
            }
            if(Arena.Match("KOMBRT ZONE' THE PIT")!="The Pit" ||
               Arena.Match("KOMBAT ZONE: THE PIT 11")!="The Pit II" ||
               Arena.Match("KOMBAT ZONE: THE PIT 4")!=null ||
               Arena.Match("THE PIT")!=null ||
               Arena.Caption((x,y)=>System.Drawing.Color.Black)!=null)
                throw new Exception("Arena caption recognition");
            var strokes=Arena.Caption((x,y)=>y>=777 && y<806 &&
                ((x>=350 && x<760) || (x>=780 && x<787) || (x>=790 && x<797))
                ? System.Drawing.Color.Yellow : System.Drawing.Color.Black);
            if(!Arena.HasRomanTwo(strokes)) throw new Exception("Missing II suffix");
            for(int y=0;y<56;y++) for(int x=790;x<797;x++) strokes[y*960+x-96]=255;
            if(Arena.HasRomanTwo(strokes)) throw new Exception("False II suffix");
            var spoken=new System.Collections.Generic.List<string>();
            var announcer=new MenuAnnouncer(s=>{spoken.Add(s);return true;});
            announcer.ReportArena("The Tower");
            announcer.Observe("fighters","Выбор","a","А");
            announcer.Observe("fighters","Выбор","a","А");
            announcer.Observe("fighters","Выбор","b","Б");
            announcer.ReportArena("The Pit");
            announcer.ReportArena("The Pit");
            announcer.ReportArena(null);
            announcer.Leave();
            announcer.ReportArena("The Tower");
            announcer.Observe("fighters","Выбор","b","Б");
            if(String.Join("|",spoken)!="А|Б|Арена. Яма|Арена. Яма|Не удалось распознать арену|Б")
                throw new Exception("Arena speech: "+String.Join("|",spoken));
            spoken.Clear();
            for(int i=0;i<4;i++) {
                int center=181+260*i;
                int tower=GameMenu.Tower((x,y)=>((y>=84 && y<=112) ||
                    (y>=744 && y<=768 && Math.Abs(x-center)<72)) ?
                    System.Drawing.Color.White : System.Drawing.Color.Black);
                if(tower!=i) throw new Exception("Tower column "+i);
                for(int frame=0;frame<3;frame++)
                    announcer.Observe("towers",Loc.T("towerSelect"),"tower"+i,Loc.T("tower"+i));
                announcer.ReportArena("The Pit");
            }
            if(String.Join("|",spoken)!="Новичок|Воин|Мастер|Чемпион" ||
               GameMenu.Tower((x,y)=>System.Drawing.Color.White)!=-1 ||
               GameMenu.Tower((x,y)=>y<120 ? System.Drawing.Color.White : System.Drawing.Color.Black)!=-1)
                throw new Exception("Tower selection and speech");
            Console.WriteLine("PASS: tower columns, ambiguous frames and single announcements");
            spoken.Clear();
            for(int i=0;i<2;i++) {
                int choice=GameMenu.PauseChoice((x,y)=>x%10<5 ? System.Drawing.Color.Black :
                    ((y<470)==(i==0) ? System.Drawing.Color.Yellow : System.Drawing.Color.White));
                if(choice!=i) throw new Exception("Pause menu selection");
                announcer.PauseChoice(choice);
                announcer.PauseChoice(choice);
            }
            announcer.Leave();
            announcer.PauseChoice(0);
            if(String.Join("|",spoken)!="Продолжить|Выйти|Продолжить" ||
               GameMenu.PauseChoice((x,y)=>System.Drawing.Color.White)!=-1 ||
               GameMenu.PauseChoice((x,y)=>y<470 ? System.Drawing.Color.Yellow : System.Drawing.Color.Black)!=-1)
                throw new Exception("Pause menu speech and silent pause");
            Console.WriteLine("PASS: Continue, Quit, silent pause and re-entry");
            spoken.Clear();
            foreach(int row in new[]{0,0,1,0}) {
                int choice=GameMenu.PauseChoice((x,y)=>Math.Abs(x-574)>(y<470?48:60) ?
                    System.Drawing.Color.Black : ((y<470)==(row==0) ?
                    System.Drawing.Color.Yellow : System.Drawing.Color.White));
                if(choice!=row+2) throw new Exception("Quit confirmation selection");
                announcer.PauseChoice(choice);
            }
            announcer.PauseChoice(1);
            announcer.PauseChoice(2);
            if(String.Join("|",spoken)!="Выйти из игры? Нет|Да|Нет|Выйти|Выйти из игры? Нет")
                throw new Exception("Quit question and re-entry");
            Console.WriteLine("PASS: quit question, No and Yes");
            if(CreateButton.Mask("054C:0CE6")!=256 || CreateButton.Mask("unknown")!=0)
                throw new Exception("Create mapping");
            var button=new CreateButton();
            if(button.Update(true) || button.Update(false) || !button.Update(true) ||
               button.Update(true) || button.Update(false) || !button.Update(true))
                throw new Exception("Create edge");
            Console.WriteLine("PASS: fighter names, Create requests, holds and re-entry");
            spoken.Clear();
            Func<int,int,int,bool> outline=(x,y,i)=>{
                int dx=Math.Abs(x-106-230*i),dy=Math.Abs(y-151);
                return dx<=96 && dy<=88 && (dx>=88 || dy>=82);
            };
            var borderColor=System.Drawing.Color.FromArgb(128,0,0);
            for(int i=0;i<5;i++) {
                int selected=GameMenu.Options((x,y)=>outline(x,y,i)?borderColor:System.Drawing.Color.Black);
                if(selected!=i) throw new Exception("Options outline "+i);
                announcer.Option(i);
                announcer.Option(i);
            }
            if(spoken.Count!=5 || spoken[0]!="GAME KONFIGURE 1 из 5" || spoken[4]!="EXIT KOMBAT 5 из 5" ||
               GameMenu.Options((x,y)=>borderColor)!=-1 ||
               GameMenu.Options((x,y)=>outline(x,y,0)||outline(x,y,1)?borderColor:System.Drawing.Color.Black)!=-1)
                throw new Exception("Options speech or ambiguous selection");
            Console.WriteLine("PASS: five options, single announcements and ambiguous frames");
            spoken.Clear();
            if(!GameMenu.HasOptionsNotice((x,y)=>y>340 && y<390?System.Drawing.Color.White:borderColor) ||
               GameMenu.HasOptionsNotice((x,y)=>borderColor) ||
               GameMenu.HasOptionsNotice((x,y)=>System.Drawing.Color.White))
                throw new Exception("Options notice detection");
            announcer.Option(1);
            foreach(bool notice in new[]{true,true,true,false,false,true,true,false})
                announcer.Option(1,notice);
            if(String.Join("|",spoken)!="KONTROL KONFIGURE 2 из 5|USE OPTIONS MENU|USE OPTIONS MENU")
                throw new Exception("Options notice speech: "+String.Join("|",spoken));
            Console.WriteLine("PASS: USE OPTIONS MENU once per appearance without repeating the icon");
            spoken.Clear();
            foreach(int choice in new[]{24,125,129,125,252,SoundConfig.Exit}) {
                int detected=SoundConfig.Detect((x,y)=>{
                    int row=choice/SoundConfig.Stride;
                    if(x<700) return Math.Abs(y-(row==0?250:row==1?423:740))<22?
                        System.Drawing.Color.Yellow:System.Drawing.Color.White;
                    if(x>=798+2*(y==245?choice%SoundConfig.Editing:50)) return System.Drawing.Color.Gray;
                    return y==245 && choice<202 && choice>=101?System.Drawing.Color.Gold:System.Drawing.Color.Blue;
                });
                if(detected!=choice) throw new Exception("Sound row "+choice);
                announcer.Sound(detected);
                announcer.Sound(detected);
            }
            if(String.Join("|",spoken)!="EFFECTS VOLUME. 24%|Изменение. 24%|28%|24%|MUSIC VOLUME. 50%|EXIT" ||
                SoundConfig.Detect((x,y)=>System.Drawing.Color.White)!=-1)
                throw new Exception("Sound feedback: "+String.Join("|",spoken));
            var levels=new SoundConfig.LevelChanges();
            if(!levels.Ready(125,0) || levels.Ready(129,20) || levels.Ready(133,45) ||
               levels.Ready(133,110) || !levels.Ready(133,115) || levels.Ready(137,120) ||
               !levels.Ready(252,130) || !levels.Ready(SoundConfig.Exit,140))
                throw new Exception("Volume changes must settle without delaying navigation");
            Console.WriteLine("PASS: sound levels, adjustment and exit");
            spoken.Clear();
            for(int row=0;row<9;row++) {
                int code=GameConfig.Detect((x,y)=>{
                    if(x<620) {
                        bool focus=Math.Abs(y-(row==8?644:124+row*57.6))<18;
                        return focus?System.Drawing.Color.Yellow:System.Drawing.Color.White;
                    }
                    int start=row==0?924:row==2?912:row==7?1010:1032;
                    return x>=start && x<=1084?System.Drawing.Color.White:System.Drawing.Color.Black;
                });
                int expected=row==8?0:row==0?GameConfig.Medium:row==7?GameConfig.Off:GameConfig.On;
                if(code!=row*GameConfig.Stride+expected) throw new Exception("Config row "+row);
            }
            if(GameConfig.Detect((x,y)=>System.Drawing.Color.Yellow)!=-1 ||
               GameConfig.Detect((x,y)=>System.Drawing.Color.White)!=-1)
                throw new Exception("False config detection");
            foreach(int code in new[]{GameConfig.Medium,GameConfig.Editing+GameConfig.Medium,
                GameConfig.Editing+GameConfig.Hard,GameConfig.Hard,GameConfig.Stride+GameConfig.On,8*GameConfig.Stride}) {
                announcer.Config(code);
                announcer.Config(code);
            }
            if(String.Join("|",spoken)!="DIFFICULTY. MEDIUM|Изменение. MEDIUM|HARD|DIFFICULTY. HARD|BLOOD. ON|EXIT")
                throw new Exception("Config speech: "+String.Join("|",spoken));
            Console.WriteLine("PASS: game settings rows, editing, changes and exit");
            spoken.Clear();
            announcer.Leave();
            foreach(bool enabled in new[]{true,false,false,true}) {
                int timerCode=GameConfig.Detect((x,y)=>{
                    bool timerRow=Math.Abs(y-239)<=16;
                    if(x<620) return timerRow?System.Drawing.Color.Yellow:System.Drawing.Color.White;
                    bool ink=enabled ? x>=914 : (x>=907 && x<=911) || x>=921;
                    return ink && x<=1084?System.Drawing.Color.Yellow:System.Drawing.Color.Black;
                });
                if(timerCode!=2*GameConfig.Stride+GameConfig.Editing+(enabled?GameConfig.On:GameConfig.Off))
                    throw new Exception("Timer D/E detection");
                announcer.Config(timerCode);
            }
            if(String.Join("|",spoken)!="Изменение. TIMER. ENABLED|DISABLED|ENABLED")
                throw new Exception("Timer feedback: "+String.Join("|",spoken));
            Console.WriteLine("PASS: timer transitions in both directions without duplicate speech");
            spoken.Clear();
            foreach(int row in new[]{4,5,6}) {
                foreach(bool editing in new[]{false,true}) {
                    int detected=GameConfig.Detect((x,y)=>{
                        if(x<620) return Math.Abs(y-(124+row*57.6))<18?
                            System.Drawing.Color.Yellow:System.Drawing.Color.White;
                        if(x<986 || x>1084) return System.Drawing.Color.Black;
                        return editing?System.Drawing.Color.Yellow:System.Drawing.Color.White;
                    });
                    int expected=row*GameConfig.Stride+(editing?GameConfig.Editing:0)+
                        (row==6?GameConfig.Unknown:GameConfig.Auto);
                    if(detected!=expected) throw new Exception("AUTO detection "+row);
                    if(row==6 || !editing) continue;
                    announcer.Config(row*GameConfig.Stride+GameConfig.Editing+GameConfig.On);
                    announcer.Config(detected);
                    announcer.Config(detected);
                    announcer.Config(row*GameConfig.Stride+GameConfig.Editing+GameConfig.Off);
                }
            }
            if(String.Join("|",spoken)!="Изменение. KOMBOS P1. ON|AUTO|OFF|Изменение. KOMBOS P2. ON|AUTO|OFF")
                throw new Exception("Kombo changes: "+String.Join("|",spoken));
            Console.WriteLine("PASS: AUTO only on KOMBOS P1 and P2, announced once on change");
            spoken.Clear();
            announcer.Leave();
            var feedback=new BoundaryFeedback(null,Keys.Down);
            foreach(bool down in new[]{true,true,false,false,true,true,true,false,true}) {
                announcer.Config(GameConfig.Exit,feedback.Update(true,down));
            }
            feedback.Update(false,false);
            if(feedback.Update(true,true)) throw new Exception("Held Down on reentry");
            announcer.Config(7*GameConfig.Stride+GameConfig.Off);
            announcer.Config(7*GameConfig.Stride+GameConfig.Off,true);
            if(String.Join("|",spoken)!="EXIT|EXIT|EXIT|BUY IN SCREEN. OFF")
                throw new Exception("Exit boundary feedback: "+String.Join("|",spoken));
            Console.WriteLine("PASS: repeat Exit once per new Down press, ignore holds and reentry");
            spoken.Clear();
            var up=new BoundaryFeedback(null,Keys.Up);
            foreach(bool pressed in new[]{true,true,false,true,true,false,true})
                announcer.Config(GameConfig.Medium,up.Update(true,pressed));
            announcer.Config(GameConfig.Editing+GameConfig.Medium);
            announcer.Config(GameConfig.Editing+GameConfig.Hard);
            up.Update(true,false);
            announcer.Config(GameConfig.Editing+GameConfig.Hard,up.Update(true,true));
            up.Update(false,false);
            if(up.Update(true,true) || String.Join("|",spoken)!=
               "DIFFICULTY. MEDIUM|DIFFICULTY. MEDIUM|DIFFICULTY. MEDIUM|Изменение. MEDIUM|HARD|DIFFICULTY. HARD")
                throw new Exception("Difficulty boundary feedback: "+String.Join("|",spoken));
            Console.WriteLine("PASS: repeat Difficulty and its current value only for a new Up press");
            spoken.Clear();
            announcer.Leave();
            foreach(int level in new[]{GameConfig.VeryEasy,GameConfig.Easy,GameConfig.Medium,GameConfig.Hard,GameConfig.VeryHard})
                announcer.Config(level);
            if(String.Join("|",spoken)!="DIFFICULTY. VERY EASY|EASY|MEDIUM|HARD|VERY HARD")
                throw new Exception("Difficulty must use visible game labels");
            spoken.Clear();
            announcer.Mode(2);
            announcer.Mode(3);
            announcer.Config(2*GameConfig.Stride+GameConfig.On);
            announcer.Config(2*GameConfig.Stride+GameConfig.Off);
            announcer.Config(4*GameConfig.Stride+GameConfig.On);
            if(String.Join("|",spoken)!="Главное меню. PRACTICE MODE 3 из 4|OPTIONS 4 из 4|TIMER. ENABLED|DISABLED|KOMBOS P1. ON")
                throw new Exception("Russian menu position");
            Loc.Select("en");
            spoken.Clear();
            announcer.Mode(2);
            if(spoken[0]!="Main menu. PRACTICE MODE 3 of 4")
                throw new Exception("English menu position");
        } finally { Loc.Select(System.Globalization.CultureInfo.CurrentUICulture.Name); }
        for(int i=0;i<4;i++) {
            int center=154+279*i;
            int detected=GameMenu.Detect((x,y)=>{
                int dx=Math.Abs(x-center),dy=Math.Abs(y-438);
                bool border=dx<134 && dy<159 && (dx>107 || dy>132);
                return border?System.Drawing.Color.Red:System.Drawing.Color.Black;
            });
            if(detected!=i) throw new Exception("Missed menu outline "+i);
        }
        if(GameMenu.Detect((x,y)=>System.Drawing.Color.Red)!=-1 ||
           GameMenu.Detect((x,y)=>System.Drawing.Color.Black)!=-1)
            throw new Exception("False menu detection");
        var lines=new System.Collections.Generic.List<string>();
        bool ready=false;
        var menu=new MenuAnnouncer(line=>{
            if(!ready) return false;
            lines.Add(line);
            return true;
        });
        menu.Observe("main","Menu","a","One");
        ready=true;
        menu.Observe("main","Menu","a","One");
        menu.Observe("main","Menu",null,null);
        menu.Observe("main","Menu","a","One");
        menu.Observe("main","Menu","b","Two");
        menu.Observe("sub","Sub","b","Two");
        menu.Leave();
        menu.Observe("sub","Sub","b","Two");
        if(String.Join("|",lines)!="Menu. One|Two|Sub. Two|Sub. Two")
            throw new Exception("Unexpected menu speech: "+String.Join("|",lines));
        Console.WriteLine("PASS: game menu outlines, focus changes and re-entry");
    }
    static void CheckSnowboyReady() {
        string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        string local=Path.Combine(root,"launcher"),gog=Path.Combine(root,"GOG Games"),custom=Path.Combine(root,"custom");
        string saved=Path.Combine(custom,GameLocation.Exe);
        string installed=Path.Combine(gog,GameLocation.Exe);
        string portable=Path.Combine(local,GameLocation.Exe);
        string other=Path.Combine(gog,"MKTRILW.EXE");
        try {
            foreach(string folder in new[]{local,gog,custom}) Directory.CreateDirectory(folder);
            File.WriteAllText(other,"");
            if(GameLocation.Find(other,local,gog)!=null) throw new Exception("Wrong executable");
            File.WriteAllText(installed,"");
            var start=GameLocation.StartInfo(GameLocation.Find(saved,local,gog));
            if(start.FileName!=installed || start.WorkingDirectory!=gog || start.UseShellExecute)
                throw new Exception("Direct game launch");
            File.WriteAllText(portable,"");
            if(GameLocation.Find(null,local,gog)!=portable) throw new Exception("Portable game");
            File.WriteAllText(saved,"");
            if(GameLocation.Find(saved,local,gog)!=saved) throw new Exception("Custom game path");
        } finally {
            foreach(string file in new[]{saved,installed,portable,other}) File.Delete(file);
            foreach(string folder in new[]{local,gog,custom,root}) if(Directory.Exists(folder)) Directory.Delete(folder);
        }
        Console.WriteLine("PASS: direct launch, working directory, missing, portable and custom paths");
        var gate=new SnowboyReady();
        var a=new IntPtr(1);
        var b=new IntPtr(2);
        if(gate.Observe(a,true) || gate.Observe(a,true) || gate.Observe(a,false) ||
           gate.Observe(a,true) || gate.Observe(b,true) || gate.Observe(b,true) ||
           !gate.Observe(b,true)) throw new Exception("Unstable selector");
        bool online=false,retry=false,busy=false,offline=false;
        Func<int,int,System.Drawing.Color> sample=(x,y)=>{
            if(busy && y==128 && x>200 && x<250) return System.Drawing.Color.Gold;
            if(retry && (x>=324 && x<=380 || x>=386 && x<=484) && y==107)
                return System.Drawing.Color.FromArgb(150,110,50);
            if(y>=175 && y<=188 && (x<210?online:offline)) return System.Drawing.Color.White;
            return System.Drawing.Color.Black;
        };
        if(SnowboyReady.Ready(sample)) throw new Exception("Blank selector");
        offline=true;
        if(SnowboyReady.Ready(sample)) throw new Exception("Offline alone");
        retry=true;
        if(!SnowboyReady.Ready(sample)) throw new Exception("No connection");
        retry=false;
        online=true;
        if(!SnowboyReady.Ready(sample)) throw new Exception("Connected");
        busy=true;
        if(SnowboyReady.Ready(sample)) throw new Exception("Update check in progress");
        if(!SnowboyReady.UpdateSize(520,654) || !SnowboyReady.UpdateSize(780,981) ||
           SnowboyReady.UpdateSize(520,486) || SnowboyReady.UpdateSize(0,0))
            throw new Exception("Selector dimensions");
        bool border=true,install=true;
        Func<int,int,System.Drawing.Color> offer=(x,y)=>{
            if(y==290 && border) return System.Drawing.Color.Gold;
            if((install && y==310) || (offline && y==370)) return System.Drawing.Color.White;
            return System.Drawing.Color.Black;
        };
        if(!SnowboyReady.UpdateLayout(offer)) throw new Exception("Missed update");
        border=false;
        if(SnowboyReady.UpdateLayout(offer)) throw new Exception("Missing border");
        border=true; install=false;
        if(SnowboyReady.UpdateLayout(offer)) throw new Exception("Missing install button");
        install=true; offline=false;
        if(SnowboyReady.UpdateLayout(offer)) throw new Exception("Missing offline button");
        if(UpdateDialog.Clean("v1.o.2 v1.O.6")!="v1.0.2 v1.0.6") throw new Exception("Version OCR");
        if(UpdateDialog.Clean("ЧТО НОВОГО: v1.o.2 v1.O.6",true)!="v1.0.2 v1.0.6" ||
           UpdateDialog.Clean("Что нового: ",true)!="" ||
           UpdateDialog.Clean("Ф Настройки управления: Shift, Ctd")!="Настройки управления: Shift, Ctrl" ||
           UpdateDialog.Clean("Ф назначена")!="Ф назначена" ||
           UpdateDialog.Clean("Файл настроек")!="Файл настроек" ||
           UpdateDialog.Clean("Что нового: пример")!="Что нового: пример")
            throw new Exception("Release notes heading or bullet");
        if(UpdateDialog.Clean("v1.о.2 v1.О.7")!="v1.0.2 v1.0.7") throw new Exception("Cyrillic OCR zeros");
        using(var source=new System.Drawing.Bitmap(520,654)) {
            using(var g=System.Drawing.Graphics.FromImage(source)) g.Clear(System.Drawing.Color.White);
            var data=UpdateDialog.NotesPixels(source,900,340);
            if(data[20*900+20]!=0 || data[90*900+20]!=255 || data[90*900+70]!=0)
                throw new Exception("Update OCR gutter");
        }
        var rows=new byte[900*340];
        for(int i=0;i<rows.Length;i++) rows[i]=255;
        for(int y=257;y<274;y++) for(int x=49;x<71;x++) rows[y*900+x]=0;
        for(int x=0;x<900;x++) rows[200*900+x]=0;
        var shortRows=new System.Collections.Generic.List<System.Drawing.Rectangle>(UpdateDialog.ShortRows(rows,900,340));
        if(shortRows.Count!=1 || shortRows[0]!=new System.Drawing.Rectangle(49,257,22,17))
            throw new Exception("Missing wrapped note or spurious separator");
        string normalized=UpdateDialog.Clean("Jax (МК2 и МКЗ) MK2 MК3 МK2 МК3 (Р2)");
        if(normalized!="Jax (MK2 и MK3) MK2 MK3 MK2 MK3 (P2)" ||
           UpdateDialog.Clean(normalized)!=normalized ||
           UpdateDialog.Clean("АМК2 МК23 МКЗавод МК2_А З Р2")!="АМК2 МК23 МКЗавод МК2_А З Р2")
            throw new Exception("Game abbreviations must be isolated and stable");
        if(UpdateDialog.MergeName("Кипд Lao)","Kung Lao)")!="Kung Lao)" ||
           UpdateDialog.Clean("МКЗ (Р2)")!="MK3 (P2)" ||
           UpdateDialog.MergeName("Кипд [ао","Kung Lao")!="Kung Lao" ||
           UpdateDialog.MergeName("Имя","Bad")!="Имя" ||
           UpdateDialog.MergeName("МК2","Jax")!="МК2")
            throw new Exception("Mixed language names");
        using(var d=new UpdateDialog("Main","Other")) {
            d.Show();
            var field=(TextBox)d.Panel.Controls[0];
            var toggle=(Button)d.Panel.Controls[1];
            toggle.PerformClick();
            if(d.ActiveControl!=field || field.Text!="Other" || !field.ReadOnly ||
               d.DialogResult!=DialogResult.None) throw new Exception("Alternative notes");
            toggle.PerformClick();
            if(d.ActiveControl!=field || field.Text!="Main" || field.SelectionStart!=0)
                throw new Exception("Return to notes");
            d.Close();
        }
        using(var dialog=new UpdateDialog("Notes")) {
            var notes=(TextBox)dialog.Panel.Controls[0];
            var peer=dialog.AccessibilityObject;
            if(peer.Role!=AccessibleRole.Dialog || peer.Name!=Loc.T("updateAvailable") ||
               peer.Description!="\u200B" || dialog.ActiveControl!=notes ||
               notes.AccessibleName!=Loc.T("updateNotes") || notes.SelectionStart!=0 ||
               notes.SelectionLength!=0)
                throw new Exception("Update dialog role, name or initial focus");
            if(!notes.ReadOnly || !notes.Multiline || !notes.TabStop || notes.Text!="Notes" ||
               dialog.AcceptButton!=null || dialog.CancelButton!=dialog.Panel.Controls[5])
                throw new Exception("Update dialog keyboard defaults");
            dialog.Show();
            dialog.Enabled=false;
            if(dialog.Panel.Visible || notes.Visible) throw new Exception("Disabled update notes exposed");
            dialog.Enabled=true;
            if(!notes.Visible || notes.Text!="Notes") throw new Exception("Lost update notes");
            var installButton=(Button)dialog.Panel.Controls[4];
            installButton.PerformClick();
            if(dialog.DialogResult!=DialogResult.OK || installButton!=dialog.InstallButton)
                throw new Exception("Installation must request confirmation");
            dialog.Close();
        }
        using(var confirm=new UpdateConfirmation()) {
            var peer=confirm.AccessibilityObject;
            if(peer.Role!=AccessibleRole.Dialog || peer.Name!=Loc.T("updateConfirm") ||
               confirm.ActiveControl.Text!=Loc.T("updateNo") ||
               confirm.CancelButton!=confirm.ActiveControl || confirm.AcceptButton!=null)
                throw new Exception("Confirmation role, question or focus");
            confirm.Show();
            ((Button)confirm.ActiveControl).PerformClick();
            if(confirm.DialogResult!=DialogResult.Cancel) throw new Exception("Cancel confirmation");
            confirm.Close();
        }
        Console.WriteLine("PASS: Snowboy selector readiness, update layout, version and dialog");
    }
    static void CheckProgressScan() {
        foreach(var window in new[]{IntPtr.Zero,new IntPtr(1)}) {
            using(var dialog=new UpdateProgress(window)) {
                var close=(Button)dialog.CancelButton;
                if(close.Text!=Loc.T("close") || close.AccessibleName!=close.Text)
                    throw new Exception("Short progress dialog close button");
            }
        }
        var scan=new ProgressScan();
        var pixels=new byte[ProgressScan.Width*60];
        Action<int> draw=percent=>{
            Array.Clear(pixels,0,pixels.Length);
            for(int y=20;y<34;y++)
                for(int x=120;x<920;x++)
                    pixels[y*ProgressScan.Width+x]=(byte)(x<120+percent*8?15:210);
        };
        draw(20);
        if(scan.Bar(pixels,0,60,null)!=null || scan.Bar(pixels,0,60,null)!=null)
            throw new Exception("Static line mistaken for a moving bar");
        draw(42);
        if(scan.Bar(pixels,0,60,null)!=42 || scan.Bar(pixels,0,60,70)!=null)
            throw new Exception("Moving bar or OCR disagreement");
        draw(50);
        if(scan.Bar(pixels,0,60,null)!=null) throw new Exception("Lost calibration");
        draw(10);
        if(scan.Bar(pixels,0,60,null)!=null) throw new Exception("Regressing progress");
        draw(99);
        if(scan.Bar(pixels,0,60,null)!=99) throw new Exception("Near-full progress");
        draw(100);
        if(scan.Bar(pixels,0,60,null)!=null) throw new Exception("Full bar is not completion");
        var downloading=new UpdateStatus("downloading");
        scan.Reset();
        draw(10);
        if(scan.Observe(pixels,60,downloading,12).Percent.HasValue ||
           scan.Observe(pixels,60,null,-1)!=null)
            throw new Exception("Unconfirmed download percentage");
        draw(38);
        if(scan.Observe(pixels,60,downloading,12).Percent!=38)
            throw new Exception("Lost bar after a single OCR miss");
        scan.Observe(pixels,60,null,-1);
        scan.Observe(pixels,60,null,-1);
        draw(56);
        if(scan.Observe(pixels,60,downloading,12).Percent.HasValue)
            throw new Exception("Stale bar after repeated misses");
        scan.Observe(pixels,60,new UpdateStatus("installing"),-1);
        draw(75);
        if(scan.Observe(pixels,60,downloading,12).Percent.HasValue)
            throw new Exception("Stale bar across phases");
        using(var bmp=new System.Drawing.Bitmap(520,30)) {
            bmp.SetPixel(11,4,System.Drawing.Color.FromArgb(80,170,240));
            var gray=ProgressScan.Pixels(bmp,60);
            if(gray[8*1040+22]!=85 || gray[9*1040+23]!=85 || gray[0]!=255)
                throw new Exception("Progress OCR conversion");
        }
        decimal? size=UpdateStatus.PackageSize("v1.0.7 v1.0.9 1 файл • 24.7 МБ");
        if(UpdateStatus.PackageSize("v1.0.9 v1.0.10\r\n1 файл • 24.8 МБ\r\nBaraka")!=24.8m ||
           UpdateStatus.PackageSize("v1.0.9 v1.0.10\n2 files • 12,5 MB")!=12.5m ||
           UpdateStatus.PackageSize("v1.0.9 v1.0.10\nDescription 24.8 MB")!=null)
            throw new Exception("Split package header");
        if(size!=24.7m || !new UpdateStatus("downloading").Describe(size).Contains(Loc.T("packageOnly",24.7m.ToString("0.##"))) ||
           !new UpdateStatus("downloading",50).Describe(size).Contains(12.35m.ToString("0.##")))
            throw new Exception("Known size and estimate");
        Console.WriteLine("PASS: progress pixels, moving bar, invalid readings and estimates");
    }
    static void Main(string[] args) {
        CheckSnowboyReady();
        CheckMenuSpeech();
        const string header="v1.0.2 v1.0.7 2 файла • 24.5 МБ";
        string target=UpdateStatus.Target(header);
        if(target!="1.0.7" || UpdateStatus.PackageSize(header)!=24.5m ||
           !UpdateStatus.Installed("✓ Версия 1.0.7 - Актуальна",target) ||
           UpdateStatus.Installed("Версия 1.0.2 - Актуальна",target) ||
           UpdateStatus.Installed("Версия 1.0.7 - Не актуальна",target) ||
           UpdateStatus.Installed("Версия 1.0.7 - Актуальна",null) ||
           UpdateStatus.Target("v1.0.2")!=null || UpdateStatus.PackageSize("")!=null)
            throw new Exception("Updated selector and package metadata");
        var progress=UpdateStatus.Parse("Загрузка обновления 12,25 МБ из 24,5 МБ");
        var installing=UpdateStatus.Parse("Установка…\nЗагрузка 100%");
        if(installing==null || installing.Phase!="installing" || installing.Percent.HasValue ||
           UpdateStatus.Parse("Загрузка 100%\nУстановка файлов: 15%").Percent!=15 ||
           UpdateStatus.Parse("Установка и настройка игры")!=null ||
           UpdateStatus.Parse("Установка...\nОбновление установлено").Phase!="progressDone")
            throw new Exception("Installation phase and stale download percentage");
        if(progress==null || progress.Percent!=50 || progress.Done!=12.25m || progress.Total!=24.5m ||
           UpdateStatus.Parse("Downloading 10 / 20 MB").Percent!=50 ||
           UpdateStatus.Parse("Загрузка 100%").Phase!="downloading" ||
           UpdateStatus.Parse("Скачано 90%").Done.HasValue ||
           UpdateStatus.Parse("Установка обновления").Percent.HasValue ||
           UpdateStatus.Parse("Загрузка 26 / 24 МБ").Done.HasValue ||
           UpdateStatus.Parse("Ошибка установки").Phase!="progressFailed" ||
           UpdateStatus.Parse("Обновление установлено").Phase!="progressDone" ||
           UpdateStatus.Parse("Загрузить и установить (24,5 МБ)")!=null ||
           UpdateStatus.Parse("")!=null) throw new Exception("Update status");
        Console.WriteLine("PASS: amounts, percent, unknown status, installation and failure");
        CheckProgressScan();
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
                var peer=viewer.AccessibilityObject;
                if(peer.Description!=Loc.T("gridHelp")) throw new Exception("Missing dialog description");
                foreach(string title in new[]{"viewer","viewerDirty","viewer"}) {
                    viewer.Text=Loc.T(title);
                    if(peer.Role!=AccessibleRole.Dialog || peer.Name!=viewer.Text)
                        throw new Exception("Bindings dialog role or title: "+peer.Role+" / "+peer.Name);
                }
                if(viewer.CancelButton==null || !viewer.ShowInTaskbar)
                    throw new Exception("Bindings dialog cancellation or visibility");
                Console.WriteLine("PASS: bindings dialog role, dynamic title and cancellation button");
            }
            foreach(Keys key in new[]{Keys.W,Keys.Down,Keys.Space,Keys.Escape}) {
                using(var capture=new KeyCapture()) {
                    if(capture.AccessibilityObject.Role!=AccessibleRole.Dialog ||
                       capture.ShowInTaskbar || capture.Text!="" || capture.Controls.Count!=1 ||
                       capture.Controls[0].CanSelect ||
                       capture.Controls[0].AccessibilityObject.Name!="Нажмите клавишу на клавиатуре или кнопку на геймпаде, Escape для отмены.")
                        throw new Exception("Unexpected capture prompt");
                    var repeat=Message.Create(capture.Handle,0x100,(IntPtr)Keys.Enter,(IntPtr)(1<<30));
                    if(!capture.PreProcessMessage(ref repeat) || capture.DialogResult!=DialogResult.None)
                        throw new Exception("Repeated Enter captured");
                    var press=Message.Create(capture.Handle,0x100,(IntPtr)key,IntPtr.Zero);
                    if(!capture.PreProcessMessage(ref press)) throw new Exception("Key not handled");
                    if(key==Keys.Escape) {
                        if(capture.DialogResult!=DialogResult.Cancel || capture.Result!=Keys.None)
                            throw new Exception("Capture cancellation");
                    } else if(capture.DialogResult!=DialogResult.OK || capture.Result!=key)
                        throw new Exception("Capture failed: "+key);
                }
            }
            Console.WriteLine("PASS: W, Down, Space, Escape and repeated Enter");
            using(var grid=new BindingGrid()) {
                string[] names,values;
                bool clearVisible=false;
                grid.SelectionUpdated+=delegate { clearVisible=grid.CanClear; };
                var empty=Bindings.Parse(File.ReadAllBytes(path),out names,out values);
                grid.ShowPlayer(0,names,values,empty);
                if(clearVisible || Loc.T("clearKey")!="Очистить назначение")
                    throw new Exception("Unexpected clear button or shortcut");
                var descriptions=Bindings.Parse(SnowboyExample(File.ReadAllBytes(path)),out names,out values);
                for(int player=0;player<2;player++) {
                    grid.ShowPlayer(player,names,values,descriptions);
                    if(!clearVisible) throw new Exception("Missing clear button");
                    int stops=0;
                    for(int i=0;i<36;i++) {
                        if(grid.Cell(i).TabStop) stops++;
                        if(grid.Cell(i).AccessibilityObject.Name!=descriptions[player*36+i])
                            throw new Exception("Grid name "+i);
                        if(BindingGrid.Destination(i,Keys.Left)!=Math.Max(i-i%3,i-1) ||
                           BindingGrid.Destination(i,Keys.Right)!=Math.Min(i-i%3+2,i+1) ||
                           BindingGrid.Destination(i,Keys.Up)!=(i<3?i:i-3) ||
                           BindingGrid.Destination(i,Keys.Down)!=(i>=33?i:i+3))
                            throw new Exception("Grid focus "+i);
                    }
                    if(stops!=1) throw new Exception("Grid tab stops");
                }
                var last=grid.Cell(35);
                if(last.Text!="Пробел") throw new Exception("Player two key");
                descriptions=Bindings.Parse(File.ReadAllBytes(path),out names,out values);
                grid.ShowPlayer(1,names,values,descriptions);
                grid.ShowPlayer(0,names,values,descriptions);
                if(clearVisible) throw new Exception("Clear button still shown");
                if(last!=grid.Cell(35) || last.Text!="—" || !last.AccessibilityObject.Name.EndsWith("Не назначено"))
                    throw new Exception("Cleared grid key");
                Console.WriteLine("PASS: grid names, navigation, one tab stop and clear");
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
            var utf8=System.Text.Encoding.UTF8;
            string fixture="\uFEFF"+sample.ToString().Replace("Code = 0","Code = 0  ")+
                "\n[Settings]\r\nBind_2_Code = 0\nHD_Mode = 1";
            var source=utf8.GetBytes(fixture);
            int[] dpad={1000,-1,1001,-1,1002,-1,1003,-1};
            for(int i=0;i<8;i++) if(KeyCapture.ToPadCode(32+i)!=dpad[i]) throw new Exception("D-pad mapping");
            var square=Bindings.WithBinding(source,0,7,1,3,KeyCapture.ToPadCode(0));
            var cross=Bindings.WithBinding(square,0,6,1,3,KeyCapture.ToPadCode(1));
            var padConfig=Bindings.WithBinding(cross,0,1,1,3,1002);
            string[] padNames,padValues;
            const string sony="054C:0CE6", generic="1234:5678";
            if(KeyCapture.CommonProfile(new string[0])!="" ||
               KeyCapture.CommonProfile(new[]{sony,generic})!="" ||
               KeyCapture.CommonProfile(new[]{sony,sony})!=sony)
                throw new Exception("Ambiguous gamepad profile");
            Bindings.Parse(padConfig,out padNames,out padValues,KeyCapture.CommonProfile(new[]{generic}));
            if(padValues[22]!="Геймпад, Кнопка 1" || padValues[19]!="Геймпад, Кнопка 2" ||
               padValues[4]!="Геймпад, Крестовина вниз") throw new Exception("Generic gamepad labels");
            string[] directions={"вверх","вправо","вниз","влево"};
            for(int i=0;i<directions.Length;i++) {
                var direction=Bindings.WithBinding(source,0,0,0,3,1000+i);
                var labels=Bindings.Parse(direction,out padNames,out padValues);
                if(padValues[0]!="Геймпад, Крестовина "+directions[i] || !labels[0].EndsWith(padValues[0]))
                    throw new Exception("D-pad label "+i);
            }
            Bindings.Parse(padConfig,out padNames,out padValues,sony);
            if(padValues[22]!="Геймпад, Квадрат" || padValues[19]!="Геймпад, Крест" ||
               padValues[4]!="Геймпад, Крестовина вниз" ||
               Bindings.NewConflicts(square,Bindings.WithBinding(square,0,1,0,3,0)).Length!=2 ||
               !System.Linq.Enumerable.SequenceEqual(Bindings.Import(source,Bindings.Export(padConfig)),padConfig))
                throw new Exception("DualSense labels, duplicate button zero or transfer");
            Console.WriteLine("PASS: DualSense buttons, D-pad, duplicate zero and JSON");
            var single=Bindings.WithKeyboardKey(source,0,0,0,Keys.W);
            var pair=Bindings.WithKeyboardKey(single,1,11,2,Keys.W);
            var clashes=Bindings.NewConflicts(single,pair);
            if(clashes.Length!=2 || !clashes[0].Contains("Игрок 1. Action0, клавиша 1: W") ||
               !clashes[1].Contains("Игрок 2. Action11, клавиша 3: W"))
                throw new Exception("Conflict locations");
            var samePlayer=Bindings.WithKeyboardKey(single,0,1,1,Keys.W);
            var otherDevice=Bindings.WithBinding(single,1,0,0,7,(int)Keys.W);
            if(Bindings.NewConflicts(single,samePlayer).Length!=2 ||
               Bindings.NewConflicts(single,Bindings.Import(single,Bindings.Export(pair))).Length!=2 ||
               Bindings.NewConflicts(single,Bindings.Restore(single,pair)).Length!=2 ||
               Bindings.NewConflicts(pair,Bindings.WithKeyboardKey(pair,0,5,0,Keys.A)).Length!=0 ||
               Bindings.NewConflicts(pair,single).Length!=0 || Bindings.NewConflicts(single,otherDevice).Length!=0 ||
               Bindings.NewConflicts(pair,pair).Length!=0)
                throw new Exception("Keyboard conflict detection");
            Console.WriteLine("PASS: new conflicts across slots, players, import and restore");
            var profile=Bindings.Export(SnowboyExample(source));
            if(utf8.GetString(profile).Contains("[Settings]") || utf8.GetString(profile).Contains("HD_Mode"))
                throw new Exception("Export contains graphics settings");
            var destination=utf8.GetBytes(fixture.Replace("HD_Mode = 1","HD_Mode = 0"));
            var expected=SnowboyExample(destination);
            CheckTransfer(source,destination);
            if(!System.Linq.Enumerable.SequenceEqual(Bindings.Import(destination,profile),expected))
                throw new Exception("Import changed unrelated settings");
            if(!System.Linq.Enumerable.SequenceEqual(Bindings.Restore(destination,SnowboyExample(source)),expected))
                throw new Exception("Restore changed unrelated settings");
            try { Bindings.Import(destination,source); throw new Exception("CFG accepted as JSON"); }
            catch(InvalidDataException) {}
            string json=utf8.GetString(profile);
            if(json.Contains("_comment")) throw new Exception("Unexpected comment in JSON");
            if(!json.Contains("\"Player1\"") || !json.Contains("\"Up\": \"W\"") ||
               !json.Contains("\"Down\": \", Down\"") || !json.Contains("\"Player2\"") ||
               !json.Contains("\"Run\": \", , Space\"") || !json.Contains("\"Up\": \"7:0\""))
                throw new Exception("JSON key names or empty slots");
            Loc.Select("en-US");
            if(utf8.GetString(Bindings.Export(SnowboyExample(source)))!=json)
                throw new Exception("Localized profile");
            Loc.Select("ru-RU");
            var legacyIni=utf8.GetBytes("\uFEFF; notes\n[player1]\nUp = w, Up ; test\n# comment\n[Player2]\nRun=\n");
            var partial=Bindings.WithKeyboardKey(expected,0,0,1,Keys.Up);
            partial=Bindings.WithBinding(partial,1,11,2,0,0);
            try { Bindings.Import(expected,legacyIni); throw new Exception("INI accepted as JSON"); }
            catch(InvalidDataException) {}
            var editedJson=utf8.GetBytes("\uFEFF{\"Player1\":{\"Up\":\"W, Up\"},\"Player2\":{\"Run\":\"\"}}");
            if(!System.Linq.Enumerable.SequenceEqual(Bindings.Import(expected,editedJson),partial))
                throw new Exception("JSON partial update and clearing");
            var raw=Bindings.WithBinding(destination,1,0,0,9,-45);
            raw=Bindings.WithKeyboardKey(raw,0,0,1,Keys.D2);
            raw=Bindings.WithKeyboardKey(raw,0,0,2,Keys.Enter);
            if(!System.Linq.Enumerable.SequenceEqual(Bindings.Import(destination,Bindings.Export(raw)),raw))
                throw new Exception("JSON raw codes and keyboard round trip");
            foreach(string broken in new[]{"",json.Replace("\"Up\"","\"Other\""),json.Replace("Space","WrongKey"),
                "{}", "{", "{\"Player1\":{\"Up\":null}}", "{\"Player1\":{\"Up\":\"A,B,C,D\"}}",
                "[Player1]\nUp=W\nUp=S","[Player2]\nRun=A,B,C,D","[Player3]\nUp=W",
                utf8.GetString(source).Replace("Action0","Other")}) {
                try { Bindings.Import(destination,utf8.GetBytes(broken)); throw new Exception("Bad profile accepted"); }
                catch(InvalidDataException) {}
            }
            if(Loc.T("viewer")!="Назначения — MKT-Access" ||
               Loc.T("viewerDirty")!="Назначения не сохранены — MKT-Access" ||
               Loc.T("importBindings")!="Импортировать назначения")
                throw new Exception("Editor localization");
            Console.WriteLine("PASS: profile transfer, both players, graphics preserved, invalid profiles rejected");
            var keyboardRows=Bindings.Parse(SnowboyExample(source));
            if(!keyboardRows[0].EndsWith(": W") || !keyboardRows[4].EndsWith(": Стрелка вниз") ||
               !keyboardRows[71].EndsWith(": Пробел") || Bindings.Compare(rows,keyboardRows).Count!=3)
                throw new Exception("Snowboy keyboard names");
            if(!Bindings.Parse(Bindings.WithBinding(source,0,0,0,1,999))[0].EndsWith("Тип 1, код 999"))
                throw new Exception("Unknown keyboard code");
            if(args.Length==2) {
                if(!System.Linq.Enumerable.SequenceEqual(SnowboyExample(File.ReadAllBytes(args[0])),File.ReadAllBytes(args[1])))
                    throw new Exception("Snowboy file mismatch");
                Console.WriteLine("PASS: byte-for-byte match with Snowboy W, Down, Space");
            }
            for(int i=0;i<72;i++) {
                int player=i/36, action=i/3%12, slot=i%3;
                var edited=Bindings.WithBinding(source,player,action,slot,13,456);
                var next=Bindings.Parse(edited);
                if(Bindings.Compare(rows,next).Count!=1 || !next[i].EndsWith("Тип 13, код 456"))
                    throw new Exception("Wrong binding "+i);
                var restored=Bindings.WithBinding(edited,player,action,slot,i==36 ? 7 : 0,0);
                if(utf8.GetString(restored)!=fixture || utf8.GetString(source)!=fixture)
                    throw new Exception("Formatting changed "+i);
            }
            Console.WriteLine("PASS: isolated edits and exact restoration for all 72 slots");
            var baseline=File.ReadAllBytes(path);
            var editedFile=SnowboyExample(baseline);
            string saved=Bindings.Save(path,baseline,editedFile);
            try {
                if(!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(saved),baseline) ||
                   !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path),editedFile))
                    throw new Exception("Incorrect save or backup");
                try { Bindings.Save(path,baseline,baseline); throw new Exception("Stale save"); }
                catch(IOException) {}
                var backup=File.ReadAllBytes(saved);
                var settings="\r\n[Settings]\r\nHD_Mode = 1\r\nFPS_Mode = 1\r\n";
                var currentConfig=utf8.GetBytes(utf8.GetString(editedFile)+settings);
                if(utf8.GetString(Bindings.Restore(currentConfig,backup))!=utf8.GetString(baseline)+settings)
                    throw new Exception("Restoring bindings changed current settings");
                string undo=Bindings.Save(path,editedFile,Bindings.Restore(editedFile,backup));
                File.Delete(undo);
                if(!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path),baseline))
                    throw new Exception("Restore failed");
            } finally { File.Delete(saved); }
            Console.WriteLine("PASS: save, backup, stale change rejection and restore");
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
                var bytes=File.ReadAllBytes(args[0]);
                var preview=Bindings.WithBinding(bytes,1,11,2,13,456);
                if(Bindings.Compare(Bindings.Parse(bytes),Bindings.Parse(preview)).Count>1)
                    throw new Exception("Unrelated config changes");
                if(Bindings.Read(args[0]).Length!=72 || File.ReadAllText(args[0])!=original)
                    throw new Exception("External config");
            }
            Console.WriteLine("PASS: 72 slots, order, nonzero type, invalid data, original unchanged");
        } finally { File.Delete(path); }
    }
}
