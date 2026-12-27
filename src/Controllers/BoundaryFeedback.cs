using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Observe the outward direction only while its boundary row is focused.
internal sealed class BoundaryFeedback {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    readonly HashSet<int> keys=new HashSet<int>();
    int buttons,hats;
    bool armed;

    internal BoundaryFeedback(byte[] bindings,Keys direction) {
        keys.Add((int)direction);
        if(bindings==null) { hats=direction==Keys.Up?1:1<<4; return; }
        foreach(var input in Bindings.DirectionInputs(bindings,direction)) {
            long code=input.Item2;
            if(input.Item1==1 && code<256) keys.Add((int)code);
            if(input.Item1!=3) continue;
            if(code<32) buttons|=1<<(int)code;
            if(code>=1000 && code<=1003) hats|=1<<((int)(code-1000)*2);
        }
    }

    internal static BoundaryFeedback Load(System.Diagnostics.Process game,Keys direction) {
        try {
            string directory=Path.GetDirectoryName(game.MainModule.FileName);
            return new BoundaryFeedback(File.ReadAllBytes(Path.Combine(directory,"controls.cfg")),direction);
        }
        catch(System.ComponentModel.Win32Exception) {}
        catch(InvalidOperationException) {}
        catch(IOException) {}
        catch(InvalidDataException) {}
        catch(UnauthorizedAccessException) {}
        return new BoundaryFeedback(null,direction);
    }

    internal bool PadDown(int mask,int angle) {
        int pov=angle&65535;
        return (buttons&mask)!=0 || (pov<36000 && (hats & (1<<(((pov+2250)/4500)%8)))!=0);
    }

    internal bool Down() {
        foreach(int key in keys) if(GetAsyncKeyState(key)<0) return true;
        if((buttons|hats)!=0) for(int i=0;i<16;i++) {
            var pad=InputTest.Read(i);
            if(pad!=null && PadDown(pad[8],pad[10])) return true;
        }
        return false;
    }

    internal bool Update(bool focused,bool pressed) {
        bool repeat=focused && armed && pressed;
        armed=focused && !pressed;
        return repeat;
    }

    internal bool Poll(bool focused) { return Update(focused,focused && Down()); }
}
