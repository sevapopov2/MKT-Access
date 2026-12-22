using System;
using System.Drawing;
using System.Threading.Tasks;
#if WINDOWS_OCR
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
#endif

internal static class Arena {
    internal static readonly string[] Names={
        "Subway","Street","Jade's Desert","The Bank","Soul Chamber","The Bridge",
        "Kahn's Tower","Bell Tower","Kombat Temple","The Graveyard","The Pit 3",
        "River Kombat","Scorpion's Lair","Kahn's Kave","Rooftop","Scislac Busorez",
        "The Armory","Kahn's Arena","Wasteland","Living Forest","The Portal",
        "Kombat Tomb","The Tower","The Dead Pool","The Pit II","The Courtyard",
        "Goro's Lair","The Pit","Pit Bottom"
    };

    // Coordinates in Snowboy's 1152 x 864 viewport. Only sample the yellow caption.
    internal static byte[] Caption(Func<int,int,Color> pixel) {
        byte[] mask=new byte[960*56];
        int ink=0;
        for(int y=0;y<56;y++)
            for(int x=0;x<960;x++) {
                Color c=pixel(96+x,765+y);
                bool yellow=c.R>185 && c.G>160 && c.B<105;
                if(yellow) ink++;
                mask[y*960+x]=yellow?(byte)0:(byte)255;
            }
        return ink>2000?mask:null;
    }

    static string Key(string text) {
        // Snowboy's block A can be read as R, including in "KOMBRT".
        return System.Text.RegularExpressions.Regex.Replace(text.ToUpperInvariant(),"[^A-Z0-9]","")
            .Replace('R','A').Replace('1','I');
    }

    internal static string Match(string text) {
        if(String.IsNullOrEmpty(text)) return null;
        string key=Key(text);
        foreach(string name in Names)
            if(key=="KOMBATZONE"+Key(name)) return name;
        return null;
    }

    // At HD scale each I is a narrow, nearly full-height stroke. OCR can
    // silently drop both, turning THE PIT II into another valid arena.
    internal static bool HasRomanTwo(byte[] mask) {
        int x=959;
        for(int stroke=0;stroke<2;stroke++) {
            int gap=0;
            while(x>=0 && Ink(mask,x)<5) { x--; gap++; }
            if(stroke==1 && (gap<1 || gap>7)) return false;
            int end=x;
            while(x>=0 && Ink(mask,x)>=5) x--;
            if(end-x<4 || end-x>10 || Ink(mask,(end+x+1)/2)<23) return false;
        }
        return true;
    }

    static int Ink(byte[] mask,int x) {
        int count=0;
        for(int i=x;i<mask.Length;i+=960) if(mask[i]==0) count++;
        return count;
    }

    static byte[] Thin(byte[] mask,int radius) {
        var result=(byte[])mask.Clone();
        for(int i=960*radius;i<mask.Length-960*radius;i++) {
            if(mask[i]!=0) continue;
            for(int j=1;j<=radius;j++)
                if(mask[i-j]+mask[i+j]+mask[i-960*j]+mask[i+960*j]>0) result[i]=255;
        }
        return result;
    }

#if WINDOWS_OCR
    static OcrEngine engine;
    internal static async Task<string> Identify(byte[] mask) {
        foreach(int radius in new[]{1,0,2}) {
            string text=await Recognize(radius==0?mask:Thin(mask,radius));
            if(text==null) return null;
            string name=Match(text);
            if(name==null) continue;
            if(name=="The Pit" && HasRomanTwo(mask)) return "The Pit II";
            if(name=="The Pit II" && !HasRomanTwo(mask)) continue;
            return name;
        }
        return null;
    }
    internal static async Task<string> Recognize(byte[] mask) {
        if(engine==null) foreach(var language in OcrEngine.AvailableRecognizerLanguages) {
            if(!language.LanguageTag.StartsWith("en",StringComparison.OrdinalIgnoreCase)) continue;
            engine=OcrEngine.TryCreateFromLanguage(language);
            if(engine!=null) break;
        }
        if(engine==null) return null;
        using(var image=SoftwareBitmap.CreateCopyFromBuffer(mask.AsBuffer(),BitmapPixelFormat.Gray8,960,56)) {
            var result=await engine.RecognizeAsync(image);
            return result.Text;
        }
    }
#else
    internal static Task<string> Identify(byte[] mask) {
        return Task.FromResult<string>(null);
    }
#endif
}
