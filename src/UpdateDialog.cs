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
    internal UpdateDialog(string notes) : base(Loc.T("updateAvailable")) {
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

    internal static async Task<string> Notes(Bitmap screen,bool progress=false) {
#if WINDOWS_OCR
        try {
            string language=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            var engine=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language(language))
                ?? OcrEngine.TryCreateFromUserProfileLanguages();
            if(engine!=null) {
                int w=progress?1040:900,h=progress?Math.Min(1800,screen.Height*w/screen.Width):340;
                byte[] data;
                if(progress) {
                    data=new byte[w*h];
                    for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
                        var c=screen.GetPixel(x*screen.Width/w,y*screen.Height/h);
                        data[y*w+x]=(byte)(255-Math.Max(c.R,c.G));
                    }
                } else data=NotesPixels(screen,w,h);
                using(var bitmap=SoftwareBitmap.CreateCopyFromBuffer(data.AsBuffer(),BitmapPixelFormat.Gray8,w,h)) {
                    var result=await engine.RecognizeAsync(bitmap);
                    var lines=new System.Collections.Generic.List<string>();
                    foreach(var line in result.Lines) {
                        string text=Clean(line.Text,lines.Count==0);
                        if(!String.IsNullOrWhiteSpace(text)) lines.Add(text);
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
