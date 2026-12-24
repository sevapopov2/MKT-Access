using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

// One scan per monitor. All coordinates below are in the normalized OCR image.
internal sealed class ProgressScan {
    internal const int Width=1040;
    int height,top,bottom,scans;
    int left,right,row,lastPercent;
    bool moving,missedLabel;

    // Same nearest-neighbour and inverted max(R,G) as the original progress OCR.
    // Read native rows in bulk instead of calling GetPixel for every output pixel.
    internal static byte[] Pixels(Bitmap image,int h) {
        var data=new byte[Width*h];
        var line=new byte[image.Width*4];
        var bits=image.LockBits(new Rectangle(0,0,image.Width,image.Height),
            ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try {
            int previous=-1;
            for(int y=0;y<h;y++) {
                int sy=y*image.Height/h;
                if(sy==previous) {
                    Buffer.BlockCopy(data,(y-1)*Width,data,y*Width,Width);
                    continue;
                }
                previous=sy;
                Marshal.Copy(IntPtr.Add(bits.Scan0,sy*bits.Stride),line,0,line.Length);
                for(int x=0;x<Width;x++) {
                    int i=4*(x*image.Width/Width);
                    data[y*Width+x]=(byte)(255-Math.Max(line[i+1],line[i+2]));
                }
            }
        } finally { image.UnlockBits(bits); }
        return data;
    }

    internal void Reset() {
        top=bottom=scans=left=right=row=lastPercent=0;
        moving=missedLabel=false;
    }

    // Look for two adjacent, uniform runs inside a bordered horizontal track.
    // Require agreement across multiple rows and an advancing edge on a later frame.
    static int Run(byte[] data,int offset,int x) {
        int value=data[offset+x];
        while(x<Width && Math.Abs(data[offset+x]-value)<=10) x++;
        return x;
    }
    internal int? Bar(byte[] data,int from,int to,int? reported) {
        int l=0,r=0,y0=0,p=0;
        for(int y=from+1;y<to-4;y+=3) {
            int offset=y*Width;
            for(int a=0,b=0;a<Width;a=b) {
                b=Run(data,offset,a);
                if(a<20 || a>Width/4 || b-a<5 || b>=Width-25 ||
                   data[offset+a]>125 || data[offset+b]-data[offset+a]<65) continue;
                int end=Run(data,offset,b);
                if(end-b<5 || end>Width-20 || end-a<Width/2 ||
                   Math.Abs(a+end-Width)>40 ||
                   Math.Abs(data[offset+a-1]-data[offset+a])<=10 ||
                   Math.Abs(data[offset+end]-data[offset+b])<20) continue;
                bool stable=true;
                for(int k=1;k<=4 && stable;k++)
                    for(int x=a-1;x<=end;x++)
                        if(Math.Abs(data[offset+x]-data[offset+k*Width+x])>12) { stable=false; break; }
                if(!stable) continue;
                int value=100*(b-a)/(end-a);
                if(value<1 || value>=100) continue;
                if(l!=0 && (l!=a || r!=end || p!=value || y-y0>64)) {
                    moving=false;
                    left=0;
                    return null;
                }
                if(l==0) { l=a; r=end; p=value; y0=y; }
            }
        }
        if(l==0 || (reported.HasValue && Math.Abs(reported.Value-p)>2)) {
            moving=false;
            left=0;
            return null;
        }
        if(l!=left || r!=right || Math.Abs(row-y0)>3 || p<lastPercent) moving=false;
        else if(p>lastPercent) moving=true;
        left=l; right=r; row=y0; lastPercent=p;
        return moving ? (int?)p : null;
    }

    internal async Task<UpdateStatus> Read(Bitmap image) {
        int h=Math.Min(1800,image.Height*Width/image.Width);
        if(h!=height) { Reset(); height=h; }
        var pixels=Pixels(image,h);
        // Reacquire the status on a miss or periodically in case the layout changes.
        bool crop=bottom>top && ++scans%8!=0;
        int from=crop?top:0,to=crop?bottom:h;
        byte[] region=pixels;
        if(crop) {
            region=new byte[(to-from)*Width];
            Buffer.BlockCopy(pixels,from*Width,region,0,region.Length);
        }
        int anchor=-1;
        string text=await UpdateDialog.ProgressText(region,to-from,y=>anchor=from+y);
        var status=UpdateStatus.Parse(text);
        return Observe(pixels,h,status,anchor);
    }

    internal UpdateStatus Observe(byte[] pixels,int h,UpdateStatus status,int anchor) {
        if(status==null || anchor<0 || status.Phase!="downloading") {
            // Retry the full window after one unreadable label. Keep the edge
            // for comparison, but never announce a bar without a download label.
            if(status==null && !missedLabel && left!=0) {
                missedLabel=true;
                top=bottom=0;
                return null;
            }
            Reset();
            return status;
        }
        missedLabel=false;
        top=Math.Max(0,anchor-140);
        bottom=Math.Min(h,anchor+170);
        int? fill=Bar(pixels,top,bottom,status.Percent);
        if(!status.Percent.HasValue && fill.HasValue)
            return new UpdateStatus("downloading",fill);
        return status;
    }
}
