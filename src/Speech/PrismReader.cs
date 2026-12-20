using System;
using System.Windows.Forms;

sealed class PrismReader : IDisposable {
    internal string LastError { get; private set; }
    System.Diagnostics.Process reader;
    System.IO.StreamWriter speech;
    internal bool Queue(string line) { return Speak(Prism.QueuePrefix+line); }
    internal bool Speak(string line) {
        try {
            if(reader==null || reader.HasExited) {
                Dispose();
                reader=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    Application.ExecutablePath,"--repeat-reader") {
                    UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true
                });
                speech=new System.IO.StreamWriter(reader.StandardInput.BaseStream,new System.Text.UTF8Encoding(false));
                speech.AutoFlush=true;
            }
            speech.WriteLine(line); return true;
        } catch(Exception ex) {
            LastError=ex.Message;
            Dispose();
            return false;
        }
    }
    public void Dispose() {
        if(speech!=null) {
            try { speech.Dispose(); } catch(System.IO.IOException) {}
            speech=null;
        }
        if(reader!=null) { reader.Dispose(); reader=null; }
    }
}
