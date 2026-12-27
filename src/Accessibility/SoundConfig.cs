using System;
using System.Drawing;

internal static class SoundConfig {
    internal const int Editing=101, Stride=202, Exit=2*Stride;

    internal sealed class LevelChanges {
        int previous=-1;
        long due;
        internal bool Ready(int choice,long now) {
            if(choice!=previous) {
                bool adjusting=choice>=0 && previous>=0 && choice/Editing==previous/Editing;
                due=adjusting?now+70:now;
                previous=choice;
            }
            return now>=due;
        }
    }

    // Read the upper edge of the track above the red tick marks.
    static int Level(Func<int,int,Color> pixel,int y) {
        int filled=0,empty=0,gold=0,blue=0;
        for(int x=798;x<=996;x+=2) {
            Color c=pixel(x,y);
            if(c.B>115 && c.R<70 && c.G<70) blue++;
            else if(c.R>180 && c.G>130 && c.B<70) gold++;
            else if(c.R>105 && c.R<195 && Math.Abs(c.R-c.B)<35) { empty++; continue; }
            else continue;
            if(empty>2) return -1;
            filled++;
        }
        if(filled+empty<94 || (blue>0 && gold>0)) return -1;
        return (gold>0?Editing:0)+filled;
    }

    internal static int Detect(Func<int,int,Color> pixel) {
        int selected=-1;
        for(int row=0;row<3;row++) {
            int y=row==0?250:row==1?423:740;
            int start=row==2?493:65,end=row==2?668:545;
            int yellow=0,white=0;
            for(int x=start;x<end;x+=6)
                for(int dy=-18;dy<=18;dy+=6) {
                    Color c=pixel(x,y+dy);
                    if(c.R<190 || c.G<180) continue;
                    if(c.B>190) white++;
                    else if(c.B<75) yellow++;
                }
            int min=row==2?25:75;
            if(yellow>=min && white<min/2) {
                if(selected>=0) return -1;
                selected=row;
            } else if(white<min) return -1;
        }
        if(selected<0) return -1;
        int effects=Level(pixel,245),music=Level(pixel,418);
        if(effects<0 || music<0) return -1;
        return selected==2?Exit:selected==0?effects:Stride+music;
    }
}
