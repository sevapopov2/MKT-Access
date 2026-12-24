using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Threading.Tasks;
#if WINDOWS_OCR
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using System.Runtime.InteropServices.WindowsRuntime;
#endif

internal sealed class UpdateConfirmation : AccessWindow {
    internal UpdateConfirmation() : base(Loc.T("updateConfirm")) {
        AccessibleRole=AccessibleRole.Dialog;
        AccessibleName=Text;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=MaximizeBox=false;
        Add(Loc.T("updateNo"),delegate { DialogResult=DialogResult.Cancel; });
        Add(Loc.T("updateYes"),delegate { DialogResult=DialogResult.Yes; });
        ActiveControl=panel.Controls[0];
        CancelButton=(Button)ActiveControl;
    }
}

internal sealed class UpdateDialog : AccessWindow {
    internal UpdateDialog(string notes,string alternative=null) : base(Loc.T("updateAvailable")) {
        AccessibleRole=AccessibleRole.Dialog;
        AccessibleName=Text;
        // NVDA 2026.3 synthesizes a dialog description from child controls
        // for both empty and whitespace-only descriptions. Keep the notes
        // on the focused editor alone, with a silent zero-width space here.
        AccessibleDescription="\u200B";
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MinimizeBox=false;
        MaximizeBox=false;
        var text=new TextBox {
            Multiline=true, ReadOnly=true, ScrollBars=ScrollBars.Vertical,
            AccessibleName=Loc.T("updateNotes"), Text=notes,
            Dock=DockStyle.Top, Height=Font.Height*9, TabIndex=0
        };
        panel.Controls.Add(text);
        if(!String.IsNullOrWhiteSpace(alternative) && alternative!=notes) {
            bool alternate=false;
            Add(Loc.T("alternateNotes"),(sender,args)=>{
                alternate=!alternate;
                var button=(Button)sender;
                button.Text=button.AccessibleName=Loc.T(alternate?"originalNotes":"alternateNotes");
                text.AccessibleName=Loc.T(alternate?"alternativeLabel":"updateNotes");
                text.Text=alternate?alternative:notes;
                text.Select(0,0);
                text.ScrollToCaret();
                text.Focus();
            });
        }
        AddChoice("updateOffline",DialogResult.Ignore);
        AddChoice("settings",DialogResult.Retry);
        Add(Loc.T("testProgress"),(sender,args)=>WithNotesHidden((Control)sender,delegate {
            using(var demo=new UpdateProgress(IntPtr.Zero)) demo.ShowDialog(this);
        }));
        AddChoice("updateInstall",DialogResult.OK);
        InstallButton=(Button)panel.Controls[panel.Controls.Count-1];
        AddChoice("updateCancel",DialogResult.Cancel);
        CancelButton=(Button)panel.Controls[panel.Controls.Count-1];
        ActiveControl=text;
        text.Select(0,0);
    }

    internal readonly Button InstallButton;

    // A native modal can disable its owner without disabling the child
    // HWNDs. Hide the entire notes panel before Windows announces the modal.
    bool modal;
    void WithNotesHidden(Control origin,Action show) {
        modal=true;
        panel.Visible=false;
        try { show(); }
        finally {
            modal=false;
            if(!IsDisposed && !Disposing) {
                panel.Visible=Enabled;
                if(Enabled) origin.Focus();
            }
        }
    }

    protected override void OnEnabledChanged(EventArgs e) {
        if(panel!=null && !panel.IsDisposed) panel.Visible=Enabled && !modal;
        base.OnEnabledChanged(e);
    }

    void AddChoice(string key,DialogResult result) {
        Add(Loc.T(key),delegate { DialogResult=result; });
    }

    internal static string Clean(string line,bool first=false) {
        if(first) line=Regex.Replace(line,@"(?i)^\s*что\s+нового\s*:\s*","");
        // Windows OCR sometimes reads the diamond bullet as Cyrillic Ф.
        line=Regex.Replace(line,@"^\s*Ф\s+(?=Настройки\s+управления\s*:)","");
        return CleanCommon(NormalizeGameTerms(line));
    }

    // Keep game-specific substitutions out of progress and version parsing.
    static string NormalizeGameTerms(string line) {
        line=Regex.Replace(line,@"\b[МM][КK]([23З])\b",m=>m.Groups[1].Value=="2"?"MK2":"MK3");
        line=Regex.Replace(line,@"\(Р([12])\)","(P$1)");
        return line;
    }

    static string CleanCommon(string line) {
        return Regex.Replace(line,@"\bv[0-9OoОо]+(?:\.[0-9OoОо]+){2,}\b",
            m=>m.Value.Replace('O','0').Replace('o','0').Replace('О','0').Replace('о','0')).Replace("Shift, Ctd","Shift, Ctrl").Replace(" МЬ"," МБ").Replace("кяавиши","клавиши");
    }

    // Smooth the small antialiased letters before OCR. Snowboy draws
    // bullet diamonds in a separate gutter below the version line.
    internal static byte[] NotesPixels(Bitmap screen,int width,int height) {
        byte[] data=new byte[width*height];
        using(var scaled=new Bitmap(width,height)) {
            using(var g=Graphics.FromImage(scaled)) {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                var source=new RectangleF(35f*screen.Width/520,105f*screen.Height/654,
                    450f*screen.Width/520,170f*screen.Height/654);
                g.DrawImage(screen,new Rectangle(0,0,width,height),source,GraphicsUnit.Pixel);
            }
            for(int y=0;y<height;y++) for(int x=0;x<width;x++) {
                bool gutter=y>=height/5 && x<width*20/450;
                data[y*width+x]=gutter?(byte)255:(byte)(255-scaled.GetPixel(x,y).G);
            }
        }
        return data;
    }

    // Only borrow a Latin fighter name from the same location. Never copy
    // the English engine's guesses about the surrounding Russian sentence.
    static readonly Regex Fighter=new Regex(
        @"^(?:Kung Lao|Liu Kang|Johnny Cage|Noob Saibot|Shang Tsung|Shao Kahn|Sub-Zero|Jax|Kitana|Mileena|Jade|Sonya|Kano|Scorpion|Reptile|Smoke|Sektor|Cyrax|Rain|Ermac|Sindel|Sheeva|Stryker|Kabal|Nightwolf|Baraka|Raiden|Goro|Kintaro|Motaro|Chameleon|Khameleon)$",
        RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    internal static string MergeName(string original,string latin) {
        if(original.Length>1 && latin.Length>1 && original.EndsWith(")") && latin.EndsWith(")"))
            return MergeName(original.Substring(0,original.Length-1),latin.Substring(0,latin.Length-1))+")";
        if(!Fighter.IsMatch(latin) || !Regex.IsMatch(original,@"[А-Яа-яЁё]") ||
           Regex.IsMatch(original,@"[\d:()]") || Math.Abs(original.Length-latin.Length)>2) return original;
        return latin;
    }

    // Find isolated short rows below the heading. OCR can drop a whole
    // wrapped line when it contains only one or two characters.
    internal static System.Collections.Generic.IEnumerable<Rectangle> ShortRows(byte[] data,int w,int h) {
        int top=-1,left=w,right=-1;
        for(int y=h/5;y<=h;y++) {
            bool ink=false;
            if(y<h) for(int x=0;x<w;x++) {
                if(data[y*w+x]>=145) continue;
                ink=true;
                left=Math.Min(left,x);
                right=Math.Max(right,x);
            }
            if(ink) {
                if(top<0) top=y;
            } else if(top>=0) {
                if(y-top>=h/36 && y-top<=h/10 && right-left<w/6)
                    yield return Rectangle.FromLTRB(left,top,right+1,y);
                top=-1; left=w; right=-1;
            }
        }
    }

#if WINDOWS_OCR
    static async Task<string> ReadShortRow(OcrEngine engine,byte[] data,int w,Rectangle row) {
        // Supply context on both sides for the word detector. Only accept
        // words whose bounding boxes are inside the original image strip.
        int x0=78, width=row.Width+368, height=56;
        var pixels=new byte[width*height];
        using(var canvas=new Bitmap(width,height))
        using(var g=Graphics.FromImage(canvas))
        using(var font=new Font("Segoe UI",24,GraphicsUnit.Pixel)) {
            g.Clear(Color.White);
            g.DrawString("Test",font,Brushes.Black,10,12);
            g.DrawString("Test",font,Brushes.Black,x0+row.Width+8,12);
            for(int y=0;y<height;y++) for(int x=0;x<width;x++)
                pixels[y*width+x]=canvas.GetPixel(x,y).G;
        }
        for(int y=0;y<row.Height;y++)
            Array.Copy(data,(row.Y+y)*w+row.X,pixels,((height-row.Height)/2+y)*width+x0,row.Width);
        using(var bitmap=SoftwareBitmap.CreateCopyFromBuffer(pixels.AsBuffer(),BitmapPixelFormat.Gray8,width,height)) {
            var result=await engine.RecognizeAsync(bitmap);
            var words=new System.Collections.Generic.List<string>();
            foreach(var line in result.Lines) foreach(var word in line.Words) {
                var box=word.BoundingRect;
                if(box.Left>=x0-3 && box.Right<=x0+row.Width+3) words.Add(word.Text);
            }
            return Regex.Replace(String.Join(" ",words),@"^[РP]\s*([12])$","P$1");
        }
    }

    static async Task RestoreRows(OcrEngine engine,OcrResult result,byte[] data,int w,int h,
        System.Collections.Generic.List<string> lines) {
        int added=0;
        foreach(var row in ShortRows(data,w,h)) {
            int before=0;
            bool covered=false;
            foreach(var line in result.Lines) {
                if(line.Words.Count==0) continue;
                var box=line.Words[0].BoundingRect;
                if(box.Bottom<=row.Top) before++;
                else if(box.Top<row.Bottom) { covered=true; break; }
            }
            if(covered) continue;
            string text=await ReadShortRow(engine,data,w,row);
            if(text.Length>0) {
                lines.Insert(Math.Min(before+added,lines.Count),text);
                added++;
            }
        }
    }

    static string MixedLine(OcrLine line,OcrResult english) {
        string text=line.Text;
        int cursor=0;
        for(int i=0;i<line.Words.Count;i++) {
            var word=line.Words[i];
            int start=text.IndexOf(word.Text,cursor,StringComparison.Ordinal);
            if(start<0) break;
            cursor=start+word.Text.Length;
            foreach(var enLine in english.Lines) {
                for(int j=0;j<enLine.Words.Count;j++) {
                    var en=enLine.Words[j];
                    var a=word.BoundingRect;
                    var b=en.BoundingRect;
                    if(Math.Abs(a.X-b.X)>6 || Math.Abs(a.Y-b.Y)>8) continue;
                    for(int n=2;n>=1;n--) {
                        if(i+n>line.Words.Count || j+n>enLine.Words.Count) continue;
                        var tail=line.Words[i+n-1];
                        var end=tail.BoundingRect;
                        var enEnd=enLine.Words[j+n-1].BoundingRect;
                        if(Math.Abs(end.Right-enEnd.Right)>7) continue;
                        string latin=en.Text+(n==2?" "+enLine.Words[j+1].Text:"");
                        int pos=n==1?start:text.IndexOf(tail.Text,cursor,StringComparison.Ordinal);
                        if(pos<0) continue;
                        int length=pos+tail.Text.Length-start;
                        string original=text.Substring(start,length);
                        string name=MergeName(original,latin);
                        if(name==original) continue;
                        text=text.Remove(start,length).Insert(start,name);
                        cursor=start+name.Length;
                        i+=n-1;
                        goto NextWord;
                    }
                }
            }
            NextWord: ;
        }
        return text;
    }
#endif

    internal static Task<string> ProgressText(byte[] pixels,int height,Action<int> anchor) {
        return Recognize(null,false,pixels,height,anchor);
    }

    internal static Task<string> Notes(Bitmap screen,bool progress=false,bool alternate=false) {
        if(!progress) return Recognize(screen,alternate,null,0,null);
        int h=Math.Min(1800,screen.Height*ProgressScan.Width/screen.Width);
        return ProgressText(ProgressScan.Pixels(screen,h),h,null);
    }

    static async Task<string> Recognize(Bitmap screen,bool alternate,byte[] pixels,int height,Action<int> anchor) {
#if WINDOWS_OCR
        try {
            string language=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            var engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(language))
                ?? OcrEngine.TryCreateFromUserProfileLanguages();
            if(engine!=null) {
                bool progress=pixels!=null;
                int w=progress?ProgressScan.Width:(alternate?1350:900);
                int h=progress?height:(alternate?510:340);
                byte[] data=pixels??NotesPixels(screen,w,h);
                using(var bitmap=SoftwareBitmap.CreateCopyFromBuffer(data.AsBuffer(),BitmapPixelFormat.Gray8,w,h)) {
                    var result=await engine.RecognizeAsync(bitmap);
                    OcrResult english=null;
                    if(!progress && !alternate && language!="en") {
                        try {
                            var en=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en"));
                            if(en!=null) english=await en.RecognizeAsync(bitmap);
                        } catch(Exception e) { System.Diagnostics.Debug.WriteLine(e); }
                    }
                    var lines=new System.Collections.Generic.List<string>();
                    foreach(var line in result.Lines) {
                        string text=alternate?line.Text:progress?CleanCommon(line.Text):
                            Clean(english==null?line.Text:MixedLine(line,english),lines.Count==0);
                        if(anchor!=null && line.Words.Count>0 && UpdateStatus.DownloadLine(text.Trim()))
                            anchor((int)line.Words[0].BoundingRect.Y);
                        if(!String.IsNullOrWhiteSpace(text)) lines.Add(text);
                    }
                    if(!progress && !alternate) {
                        try { await RestoreRows(engine,result,data,w,h,lines); }
                        catch(Exception e) { System.Diagnostics.Debug.WriteLine(e); }
                    }
                    if(lines.Count>0) return String.Join(Environment.NewLine,lines);
                }
            }
        } catch(Exception e) { System.Diagnostics.Debug.WriteLine(e); }
#else
        await Task.FromResult(false);
#endif
        return Loc.T("updateUnreadable");
    }
}
