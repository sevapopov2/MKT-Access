using System;
using System.Drawing;

// Snowboy 1.0.2 HD. Keep empty cells so a row change preserves its column.
internal static class FighterGrid {
    static readonly string[,] cells={
        {"mystery","noob","baraka","cyrax","sonya","raiden","rain","shang"},
        {"kitana","kano","scorpion","johnny","humanSmoke","reptile","jax","mileena"},
        {null,"sektor","liu","jade","sheeva","kungLao","smoke",null},
        {null,"nightwolf","sindel","ermac","subZero","stryker","kabal",null},
        {null,null,null,"classicLao","classicJax",null,null,null}
    };

    internal static string Name(int cell) { return cells[cell/8,cell%8]; }

    static bool Green(Color c) {
        return c.G>=95 && c.R<45 && c.B<45;
    }

    internal static int Detect(Func<int,int,Color> pixel) {
        int selected=-1;
        for(int cell=0;cell<cells.Length;cell++) {
            if(Name(cell)==null) continue;
            int x=137+126*(cell%8), y=134+141*(cell/8);
            int hits=0;
            for(int j=-3;j<=3;j++) {
                if(Green(pixel(x-65,y+j*17))) hits++;
                if(Green(pixel(x+65,y+j*17))) hits++;
                if(Green(pixel(x+j*16,y-70))) hits++;
                if(Green(pixel(x+j*16,y+70))) hits++;
                if(hits<(j+4)*4-4) break;
            }
            if(hits<24) continue;
            if(selected!=-1) return -1;
            selected=cell;
        }
        return selected;
    }
}
