using System;
using System.Drawing;
using System.Runtime.InteropServices;

// Snowboy 1.0.2 draws the selector itself. Coordinates are client-relative.
internal sealed class SnowboyReady {
    IntPtr previous;
    int samples;

    internal bool Observe(IntPtr window,bool ready) {
        if(!ready || window==IntPtr.Zero || previous!=window) samples=0;
        previous=window;
        return ready && window!=IntPtr.Zero && ++samples>=3;
    }

    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dest,int x,int y,int w,int h,
        IntPtr source,int sx,int sy,int op);

    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Rectangle bounds);

    internal static bool Read(IntPtr window,out bool connected) {
        connected=false;
        // BitBlt reads physical pixels. Restore the launcher's logical coordinates
        // before posting mouse messages to the DPI-virtualized selector.
        IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try {
            Rectangle bounds;
            return GetClientRect(window,out bounds) && bounds.Width>=400 && bounds.Height>=360 &&
                Capture(window,bounds.Width,bounds.Height,out connected);
        } finally { if(previous!=IntPtr.Zero) SetThreadDpiAwarenessContext(previous); }
    }

    internal static bool UpdateSize(int width,int height) {
        return width>=400 && Math.Abs(height*520.0/width-654)<=3;
    }

    internal static bool UpdateLayout(Func<int,int,Color> pixel) {
        // Wide highlighted update button, then the right-hand Offline button.
        int edges=0,install=0,offline=0;
        for(int x=38;x<482;x+=4) {
            for(int y=289;y<=292;y++) {
                Color c=pixel(x,y);
                if(c.R>120 && c.G>65 && c.R>c.B+55) { edges++; break; }
            }
        }
        for(int y=302;y<318;y++)
            for(int x=180;x<340;x++) {
                Color c=pixel(x,y);
                if(c.R>170 && c.G>140) install++;
            }
        for(int y=364;y<382;y++)
            for(int x=310;x<450;x++) {
                Color c=pixel(x,y);
                if(c.R>165 && c.G>135) offline++;
            }
        return edges>=85 && install>80 && offline>80;
    }

    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int GetClassName(IntPtr window,System.Text.StringBuilder name,int size);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);

    internal static Bitmap ProgressScreen(IntPtr window) {
        var name=new System.Text.StringBuilder(128);
        GetClassName(window,name,name.Capacity);
        if(name.ToString()!="MktLaunchSelectorWnd" || IsIconic(window)) return null;
        IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try {
            Rectangle bounds;
            if(!GetClientRect(window,out bounds) || bounds.Width<400 || bounds.Height<200 ||
               bounds.Width>2400 || bounds.Height>3200) return null;
            var screen=new Bitmap(bounds.Width,bounds.Height);
            if(Copy(window,screen,0)) return screen;
            screen.Dispose();
            return null;
        } finally { if(previous!=IntPtr.Zero) SetThreadDpiAwarenessContext(previous); }
    }

    internal static Bitmap UpdateScreen(IntPtr window) {
        IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try {
            Rectangle bounds;
            if(!GetClientRect(window,out bounds) || !UpdateSize(bounds.Width,bounds.Height)) return null;
            var screen=new Bitmap(bounds.Width,bounds.Height);
            if(Copy(window,screen,0) && UpdateLayout((x,y)=>screen.GetPixel(
                (2*x+1)*screen.Width/1040,(2*y+1)*screen.Height/1308))) return screen;
            screen.Dispose();
            return null;
        } finally { if(previous!=IntPtr.Zero) SetThreadDpiAwarenessContext(previous); }
    }

    static bool Capture(IntPtr window,int width,int height,out bool connected) {
        connected=false;
        int top=100*height/486;
        using(var strip=new Bitmap(width,100*height/486)) {
            if(!Copy(window,strip,top)) return false;
            Func<int,int,Color> pixel=(x,y)=>strip.GetPixel((2*x+1)*width/1040,(2*y+1)*height/972-top);
            connected=Bright(pixel,70,210)>80;
            return Ready(pixel);
        }
    }

    static bool Copy(IntPtr window,Bitmap strip,int top) {
        IntPtr dc=GetDC(window);
        if(dc==IntPtr.Zero) return false;
        try {
            using(var graphics=Graphics.FromImage(strip)) {
                IntPtr target=graphics.GetHdc();
                try {
                    if(!BitBlt(target,0,0,strip.Width,strip.Height,dc,0,top,0x00CC0020)) return false;
                } finally { graphics.ReleaseHdc(target); }
            }
        } finally { ReleaseDC(window,dc); }
        return true;
    }

    internal static bool Ready(Func<int,int,Color> pixel) {
        // Moving yellow segment, then the two adjacent Log / Retry outlines.
        for(int y=127;y<=130;y++)
            for(int x=40;x<480;x+=4) {
                Color c=pixel(x,y);
                if(c.R>180 && c.G>140 && c.B<115 && c.R>c.B+80) return false;
            }
        return Bright(pixel,310,450)>80 && (Bright(pixel,70,210)>80 ||
            (Outline(pixel,330,375) && Outline(pixel,390,480)));
    }

    static bool Outline(Func<int,int,Color> pixel,int left,int right) {
        for(int y=105;y<=109;y++) {
            int gold=0;
            for(int x=left;x<right;x++) {
                Color c=pixel(x,y);
                if(c.R>95 && c.G>65 && c.R>c.B+45) gold++;
            }
            if(gold*4>=(right-left)*3) return true;
        }
        return false;
    }

    static int Bright(Func<int,int,Color> pixel,int left,int right) {
        int count=0;
        for(int y=172;y<194;y++)
            for(int x=left;x<right;x++) {
                Color c=pixel(x,y);
                if(c.R>165 && c.G>135) count++;
            }
        return count;
    }
}
