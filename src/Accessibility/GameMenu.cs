using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading.Tasks;

sealed class GameMenu : IDisposable {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rectangle bounds);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dest,int x,int y,int width,int height,
        IntPtr source,int sx,int sy,int op);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    const int NormalInterval=100, MenuInterval=20;
    readonly Timer timer=new Timer { Interval=NormalInterval };
    readonly MenuAnnouncer menu;
    readonly Process game;
    readonly PrismReader reader=new PrismReader();
    Bitmap strip;
    const int FighterBase=4, TowerBase=FighterBase+40;

    // The dragon spins, but the white name stays centered on its column.
    static bool White(Color c) { return c.R>195 && c.G>195 && c.B>195; }

    internal static int Tower(Func<int,int,Color> pixel) {
        // Require white lettering across all three words of the heading.
        foreach(int start in new[]{316,503,645}) {
            int hits=0;
            for(int x=start;x<start+112;x+=6)
                for(int y=86;y<=110;y+=4)
                    if(White(pixel(x,y))) hits++;
            if(hits<15) return -1;
        }
        int choice=-1;
        for(int i=0;i<4;i++) {
            int center=181+260*i;
            int left=0,right=0;
            for(int dx=12;dx<=75;dx+=4)
                for(int y=745;y<=767;y+=3) {
                    if(White(pixel(center-dx,y))) left++;
                    if(White(pixel(center+dx,y))) right++;
                }
            if(left<16 || right<16) continue;
            if(choice>=0) return -1;
            choice=i;
        }
        return choice;
    }
    IntPtr activeWindow;
    int last=-1,missing;
    Task<string> reading;
    readonly Timer buttons=new Timer { Interval=20 };
    readonly CreateButton create=new CreateButton();
    readonly SoundConfig.LevelChanges levels=new SoundConfig.LevelChanges();
    readonly Stopwatch menuClock=Stopwatch.StartNew();
    BoundaryFeedback upFeedback,downFeedback;
    bool requested;

    internal GameMenu(Process process) {
        game=process;
        menu=new MenuAnnouncer(reader.Speak);
        buttons.Tick+=delegate {
            if(create.Pressed() && GetForegroundWindow()==activeWindow) requested=true;
        };
        timer.Tick+=Poll;
        timer.Start();
    }

    // Sample all four sides of a single outline in the 4:3 game viewport.
    internal static int Detect(Func<int,int,Color> pixel) {
        int selected=-1;
        for(int i=0;i<4;i++) {
            int cx=154+i*279;
            int hits=0;
            for(int j=-3;j<=3;j++) {
                if(Red(pixel(cx+j*30,293))) hits++;
                if(Red(pixel(cx+j*30,584))) hits++;
                if(Red(pixel(cx-121,438+j*35))) hits++;
                if(Red(pixel(cx+121,438+j*35))) hits++;
            }
            if(hits<24 || Red(pixel(cx,350)) || Red(pixel(cx,520))) continue;
            if(selected!=-1) return -1;
            selected=i;
        }
        return selected;
    }
    static bool Red(Color c) { return c.R>145 && c.G<65 && c.B<65; }

    const int PauseBase=TowerBase+4, OptionsBase=PauseBase+4;
    const int OptionsNotice=OptionsBase+5, ConfigBase=OptionsNotice+1;
    const int SoundBase=ConfigBase+GameConfig.Exit+1;

    // KONTROL KONFIGURE keeps the selected icon while a red banner covers
    // the centre of the screen. Check the panel and all three white words.
    internal static bool HasOptionsNotice(Func<int,int,Color> pixel) {
        for(int x=90;x<=1060;x+=90)
            if(!FrameRed(pixel(x,306)) || !FrameRed(pixel(x,496))) return false;
        for(int i=0;i<3;i++) {
            int start=i==0?220:i==1?380:720;
            int hits=0;
            for(int x=start;x<start+150;x+=6)
                for(int y=347;y<=385;y+=5)
                    if(White(pixel(x,y))) hits++;
            if(hits<15) return false;
        }
        return true;
    }

    static int ReadOptions(Func<int,int,Color> pixel) {
        int option=Options(pixel);
        if(option==1 && HasOptionsNotice(pixel)) return OptionsNotice;
        return Offset(option,OptionsBase);
    }

    // The five options icons use a darker red frame than the main menu.
    static bool FrameRed(Color c) { return c.R>=95 && c.G<45 && c.B<45; }

    internal static int Options(Func<int,int,Color> pixel) {
        int selected=-1;
        for(int i=0;i<5;i++) {
            int center=106+230*i;
            int hits=0;
            for(int j=-3;j<=3;j++) {
                if(FrameRed(pixel(center+j*24,66))) hits++;
                if(FrameRed(pixel(center+j*24,236))) hits++;
                if(FrameRed(pixel(center-92,151+j*21))) hits++;
                if(FrameRed(pixel(center+92,151+j*21))) hits++;
            }
            if(hits<24 || (FrameRed(pixel(center,114)) && FrameRed(pixel(center,185)))) continue;
            if(selected>=0) return -1;
            selected=i;
        }
        return selected;
    }

    // Create opens Continue / Quit. Only the selected row is yellow.
    static int RowColor(Func<int,int,Color> pixel,int center,int halfWidth,int gap=0) {
        int yellow=0,white=0;
        for(int x=574-halfWidth;x<=574+halfWidth;x+=5)
            for(int y=center-18;y<=center+18;y+=5) {
                if(Math.Abs(x-574)<gap) continue;
                Color c=pixel(x,y);
                if(c.R>190 && c.G>180 && c.B<85) yellow++;
                else if(White(c)) white++;
            }
        int min=halfWidth/2;
        if(yellow>=min && white<min/3) return 1;
        if(white>=min && yellow<min/3) return 0;
        return -1;
    }

    internal static int PauseChoice(Func<int,int,Color> pixel) {
        int bottom=RowColor(pixel,510,84);
        if(bottom<0) return -1;
        // CONTINUE extends far beyond NO. Check its outer letters first.
        if(RowColor(pixel,422,178,76)==1-bottom) return bottom;
        if(RowColor(pixel,422,52)!=1-bottom || RowColor(pixel,510,62)!=bottom) return -1;
        return 2+bottom; // NO / YES
    }

    static int Offset(int choice,int basis) { return choice<0 ? -1 : basis+choice; }

    internal static Rectangle Viewport(int width,int height) {
        // In windowed mode the native menu takes 20 px out of 640 x 480.
        // Snowboy stretches the scene to fill the remaining client area.
        if(width==640 && height==460) return new Rectangle(0,0,width,height);
        int w=Math.Min(width,height*4/3), h=w*3/4;
        return new Rectangle((width-w)/2,(height-h)/2,w,h);
    }

    bool Capture(IntPtr window,Rectangle view,int top,bool caption) {
        // Read the game client directly. Desktop capture goes black with NVDA Screen Curtain.
        IntPtr source=GetDC(window);
        if(source==IntPtr.Zero) return false;
        try {
            using(var graphics=Graphics.FromImage(strip)) {
                IntPtr dest=graphics.GetHdc();
                try {
                    Func<int,int,int,int,bool> copy=(x1,y1,x2,y2)=>{
                        int x=x1*view.Width/1152,y=y1*view.Height/864;
                        return BitBlt(dest,x,y-top,x2*view.Width/1152-x,y2*view.Height/864-y,
                            source,view.X+x,view.Y+y,0x00CC0020);
                    };
                    if(last<0) return BitBlt(dest,0,0,strip.Width,strip.Height,
                        source,view.X,view.Y+top,0x00CC0020);
                    if(last>=SoundBase) return copy(56,225,1005,280) && copy(56,398,1005,450) && copy(480,715,680,770);
                    if(last>=ConfigBase) return copy(70,96,1098,554) && copy(515,618,625,670);
                    if(last>=OptionsBase) return copy(6,58,1138,245) &&
                        copy(78,300,1070,312) && copy(210,340,880,392) && copy(78,490,1070,502);
                    if(last>=PauseBase) return copy(390,398,760,536);
                    if(last>=TowerBase) return copy(310,80,765,118) && copy(100,738,1045,774);
                    if(last>=FighterBase) return copy(64,58,1092,caption?826:775);
                    return copy(24,284,1124,594);
                } finally { graphics.ReleaseHdc(dest); }
            }
        } finally { ReleaseDC(window,source); }
    }

    internal int Read() { byte[] ignored; return Read(false,out ignored); }

    internal int Read(bool caption,out byte[] mask) {
        mask=null;
        IntPtr h=GetForegroundWindow();
        int pid;
        GetWindowThreadProcessId(h,out pid);
        if(pid!=game.Id) return -1;
        activeWindow=h;
        var old=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try {
            Rectangle bounds;
            if(!GetClientRect(h,out bounds)) return -1;
            Rectangle view=Viewport(bounds.Width,bounds.Height);
            int w=view.Width,height=view.Height;
            if(w<300 || height<200) return -1;
            int top=height/18,rows=height*96/100-top;
            if(strip==null || strip.Width!=w || strip.Height!=rows) {
                if(strip!=null) strip.Dispose();
                strip=new Bitmap(w,rows);
            }
            if(!Capture(h,view,top,caption)) return -1;
            Func<int,int,Color> pixel=(x,y)=>strip.GetPixel(x*w/1152,y*height/864-top);
            if(last>=0) {
                if(last>=SoundBase) return Offset(SoundConfig.Detect(pixel),SoundBase);
                if(last>=ConfigBase) return Offset(GameConfig.Detect(pixel),ConfigBase);
                if(last>=OptionsBase) return ReadOptions(pixel);
                if(last>=PauseBase) return Offset(PauseChoice(pixel),PauseBase);
                if(last>=TowerBase) return Offset(Tower(pixel),TowerBase);
                if(last<FighterBase) return Detect(pixel);
                int fighter=FighterGrid.Detect(pixel);
                if(fighter>=0 && caption) mask=Arena.Caption(pixel);
                return Offset(fighter,FighterBase);
            }
            int mode=Detect(pixel);
            if(mode>=0) return mode;
            int option=ReadOptions(pixel);
            if(option>=0) return option;
            int config=GameConfig.Detect(pixel);
            if(config>=0) return ConfigBase+config;
            int sound=SoundConfig.Detect(pixel);
            if(sound>=0) return SoundBase+sound;
            int tower=Tower(pixel);
            if(tower>=0) return TowerBase+tower;
            int choice=PauseChoice(pixel);
            if(choice>=0) return PauseBase+choice;
            int cell=FighterGrid.Detect(pixel);
            if(cell>=0 && caption) mask=Arena.Caption(pixel);
            return cell<0?-1:FighterBase+cell;
        } finally { SetThreadDpiAwarenessContext(old); }
    }

    static async Task<string> IdentifyArena(byte[] mask) {
        if(mask==null) return null;
        try { return await Arena.Identify(mask); }
        catch(Exception ex) { Debug.WriteLine(ex); return null; }
    }

    void Poll(object sender,EventArgs args) {
        if(game.HasExited) { Dispose(); return; }
        int index;
        byte[] mask;
        try { index=Read(requested,out mask); }
        catch(System.ComponentModel.Win32Exception) { index=-1; mask=null; }

        // One fast full scan after a missing outline covers screen transitions.
        timer.Interval=index>=0 || last>=0 ? MenuInterval : NormalInterval;
        bool onFirst=(index>=ConfigBase && index<ConfigBase+GameConfig.Stride) ||
            (index>=SoundBase && index<SoundBase+SoundConfig.Stride);
        bool onExit=index==ConfigBase+GameConfig.Exit || index==SoundBase+SoundConfig.Exit;
        bool soundReady=levels.Ready(index>=SoundBase?index-SoundBase:-1,menuClock.ElapsedMilliseconds);
        if(onFirst && upFeedback==null) upFeedback=BoundaryFeedback.Load(game,Keys.Up);
        if(onExit && downFeedback==null) downFeedback=BoundaryFeedback.Load(game,Keys.Down);
        bool repeatBoundary=upFeedback!=null && upFeedback.Poll(onFirst);
        repeatBoundary|=downFeedback!=null && downFeedback.Poll(onExit);
        if(index!=last) {
            reading=null;
            requested=false;
        }
        if(index<FighterBase || index>=TowerBase) buttons.Stop();
        else if(!buttons.Enabled) {
            create.Reset();
            buttons.Start();
        }

        if(index<0) {
            if(++missing==10 || (missing==2 && last<0 && menu.InPauseMenu)) menu.Leave();
        } else {
            missing=0;
            if(index>=SoundBase) {
                if(soundReady || repeatBoundary) menu.Sound(index-SoundBase,repeatBoundary);
            } else if(index>=ConfigBase) {
                menu.Config(index-ConfigBase,repeatBoundary);
            } else if(index>=OptionsBase) {
                menu.Option(index==OptionsNotice?1:index-OptionsBase,index==OptionsNotice);
            } else if(index>=PauseBase) {
                menu.PauseChoice(index-PauseBase);
            } else if(index>=TowerBase) {
                string key="tower"+(index-TowerBase);
                menu.Observe("towers",Loc.T("towerSelect"),key,Loc.T(key));
            } else {
                if(index<FighterBase) menu.Mode(index);
                else {
                    string id=FighterGrid.Name(index-FighterBase);
                    menu.Observe("fighters",Loc.T("fighterSelect"),id,Loc.T("fighter."+id));
                    if(requested) {
                        requested=false;
                        reading=Task.Run(()=>IdentifyArena(mask));
                    }
                    if(reading!=null && reading.IsCompleted) {
                        menu.ReportArena(reading.Result);
                        reading=null;
                    }
                }
            }
        }
        last=index;
    }

    public void Dispose() {
        buttons.Dispose();
        timer.Dispose();
        reader.Dispose();
        game.Dispose();
        if(strip!=null) strip.Dispose();
    }
}
