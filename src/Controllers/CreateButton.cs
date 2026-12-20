// Read the physical button from the device profile without changing game bindings.
internal sealed class CreateButton {
    readonly int[] masks=new int[16];
    bool? previous;
    int scans;

    internal static int Mask(string id) {
        for(int bit=0;bit<32;bit++)
            if(ControllerProfiles.Current.ButtonKey(id,bit+1)=="create") return 1<<bit;
        return 0;
    }

    internal bool Update(bool down) {
        bool pressed=previous==false && down;
        previous=down;
        return pressed;
    }

    internal void Reset() {
        previous=null;
        scans=0;
        Pressed();
    }

    internal bool Pressed() {
        bool refresh=scans++%50==0, down=false;
        for(int i=0;i<masks.Length;i++) {
            if(!refresh && masks[i]==0) continue;
            int[] data=InputTest.Read(i);
            if(data==null) { masks[i]=0; continue; }
            if(refresh) masks[i]=Mask(InputTest.Identity(i));
            down|=(data[8]&masks[i])!=0;
        }
        return Update(down);
    }
}
