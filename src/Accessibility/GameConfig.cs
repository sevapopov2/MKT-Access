using System;
using System.Drawing;

internal static class GameConfig {
    // The focused label is yellow. The right-aligned value also turns
    // yellow when the game accepts changes rather than row navigation.
    internal const int Stride=32,Editing=16;
    internal const int Exit=8*Stride;
    internal const int On=1,Off=2,Medium=3,Unknown=4,Hard=5,VeryHard=6,Easy=7,VeryEasy=8,Auto=9;

    // Snowboy 1.0.10 displays these English labels even with a Russian launcher.
    static readonly string[] rows={"DIFFICULTY","BLOOD","TIMER","AGGRESSOR","KOMBOS P1","KOMBOS P2",
        "VERSUS SCREEN","BUY IN SCREEN","EXIT"};
    internal static string RowName(int row) { return rows[row]; }

    internal static string ValueText(int row,int value) {
        switch(value) {
            case On: return row==2?"ENABLED":"ON";
            case Off: return row==2?"DISABLED":"OFF";
            case Auto: return "AUTO";
            case VeryEasy: return "VERY EASY";
            case Easy: return "EASY";
            case Medium: return "MEDIUM";
            case Hard: return "HARD";
            case VeryHard: return "VERY HARD";
            default: return Loc.T("configValue"+Unknown);
        }
    }

    static bool White(Color c) { return c.R>195 && c.G>195 && c.B>195; }

    internal static int Detect(Func<int,int,Color> pixel) {
        int selected=-1;
        for(int i=0;i<=8;i++) {
            int y=i==8?644:124+(i*288+2)/5;
            int left=i==8?528:81;
            int white=0,yellow=0;
            for(int x=left;x<left+86;x+=5)
                for(int dy=-12;dy<=12;dy+=4) {
                    Color c=pixel(x,y+dy);
                    if(White(c)) white++;
                    else if(c.R>185 && c.G>175 && c.B<85) yellow++;
                }
            if(yellow>=22 && white<10) {
                if(selected>=0) return -1;
                selected=i;
            } else if(white<22 || yellow>=10) return -1;
        }
        if(selected<0) return -1;
        if(selected==8) return selected*Stride;
        int center=124+(selected*288+2)/5;
        int start=-1,end=-1,bright=0,gold=0;
        for(int x=780;x<=1092;x+=2) {
            int hits=0;
            for(int y=center-12;y<=center+12;y+=4) {
                Color c=pixel(x,y);
                if(White(c)) { hits++; bright++; }
                else if(c.R>185 && c.G>175 && c.B<85) { hits++; gold++; }
            }
            if(hits<2) continue;
            if(start<0) start=x;
            end=x;
        }
        if(end<1076 || end>1088 || Math.Min(bright,gold)>10) return -1;
        int value=Unknown;
        if(selected==0) {
            if(Math.Abs(start-924)<=5) value=Medium;
            bool very=Math.Abs(start-870)<=5;
            if(very || Math.Abs(start-990)<=5) {
                // EASY and HARD share the same width. Y has a single
                // central stem below its fork; D has two outside strokes.
                int middle=0,sides=0;
                for(int y=125;y<=129;y+=2) {
                    if(pixel(1074,y).G>175) middle++;
                    if(pixel(1067,y).G>175) sides++;
                    if(pixel(1082,y).G>175) sides++;
                }
                if(middle>=2 && sides<=1) value=very?VeryEasy:Easy;
                if(middle<=1 && sides>=4) value=very?VeryHard:Hard;
            }
        } else if(selected==2) {
            // DISABLED and ENABLED are only seven pixels apart. Check the
            // vertical stroke of D or E, avoiding their horizontal strokes.
            int d=0,e=0;
            foreach(int y in new[]{234,235,236,244,245,246}) {
                if(pixel(909,y).G>175) d++;
                if(pixel(917,y).G>175) e++;
            }
            if(Math.Abs(start-914)<=4 && e>=4 && d<=1) value=On;
            if(Math.Abs(start-907)<=4 && d>=4 && e<=1) value=Off;
        } else {
            if(Math.Abs(start-1032)<=5) value=On;
            if(Math.Abs(start-1010)<=5) value=Off;
            if((selected==4 || selected==5) && Math.Abs(start-986)<=5) value=Auto;
        }
        return selected*Stride+value+(gold>bright?Editing:0);
    }
}
