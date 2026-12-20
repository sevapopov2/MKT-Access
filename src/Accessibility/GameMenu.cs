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
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point point);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    const int NormalInterval=100, PauseInterval=20;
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

    const int PauseBase=TowerBase+4;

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
            Point origin=Point.Empty;
            if(!GetClientRect(h,out bounds) || !ClientToScreen(h,ref origin)) return -1;
            int w=Math.Min(bounds.Width,bounds.Height*4/3), height=w*3/4;
            if(w<300) return -1;
            int top=height/18,rows=height*96/100-top;
            if(strip==null || strip.Width!=w) {
                if(strip!=null) strip.Dispose();
                strip=new Bitmap(w,rows);
            }
            // While navigating Continue / Quit, copy just the two rows.
            bool pauseOnly=last>=PauseBase;
            var area=pauseOnly ? Rectangle.FromLTRB(390*w/1152,398*height/864-top,
                760*w/1152,536*height/864-top) : new Rectangle(Point.Empty,strip.Size);
            using(var graphics=Graphics.FromImage(strip))
                graphics.CopyFromScreen(origin.X+(bounds.Width-w)/2+area.X,origin.Y+(bounds.Height-height)/2+top+area.Y,
                    area.X,area.Y,area.Size);
            Func<int,int,Color> pixel=(x,y)=>strip.GetPixel(x*w/1152,y*height/864-top);
            if(pauseOnly) {
                int row=PauseChoice(pixel);
                return row<0 ? -1 : PauseBase+row;
            }
            int mode=Detect(pixel);
            if(mode>=0) return mode;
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

        timer.Interval=index>=PauseBase ? PauseInterval : NormalInterval;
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
            if(index>=PauseBase) {
                menu.PauseChoice(index-PauseBase);
            } else if(index>=TowerBase) {
                string key="tower"+(index-TowerBase);
                menu.Observe("towers",Loc.T("towerSelect"),key,Loc.T(key));
            } else if(index==last) {
                if(index<FighterBase) menu.Observe("main",Loc.T("gameMain"),"mode"+index,
                    Loc.T("gamePosition",Loc.T("gameMode"+index),index+1,4));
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
