using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
public static class ClaudiaIcon {
    static Bitmap Render(int n) {
        int scale = n < 64 ? 8 : 4;
        int px = n * scale;
        using (var canvas = new Bitmap(px, px))
        using (var g = Graphics.FromImage(canvas))
        using (var tile = new GraphicsPath())
        using (var bg = new LinearGradientBrush(new Rectangle(0,0,px,px), Color.FromArgb(80,40,85), Color.FromArgb(28,19,48), 58f))
        using (var accent = new LinearGradientBrush(new Rectangle(0,0,px,px), Color.FromArgb(255,192,125), Color.FromArgb(255,92,155), 45f)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float d = px * .45f;
            tile.AddArc(0,0,d,d,180,90);
            tile.AddArc(px-d,0,d,d,270,90);
            tile.AddArc(px-d,px-d,d,d,0,90);
            tile.AddArc(0,px-d,d,d,90,90);
            tile.CloseFigure();
            g.FillPath(bg,tile);
            using (var pen = new Pen(accent,px*(n<=24?.108f:.095f))) {
                pen.StartCap = pen.EndCap = LineCap.Round;
                int gap = n<=24 ? 23 : 20;
                for(int i=0;i<2;i++)
                    g.DrawArc(pen,.189f*px,.189f*px,.622f*px,.622f*px,180*i+gap,180-2*gap);
                g.DrawLine(pen,.393f*px,.5f*px,.607f*px,.5f*px);
            }
            var icon = new Bitmap(n,n);
            using(var output = Graphics.FromImage(icon)) {
                output.InterpolationMode=InterpolationMode.HighQualityBicubic;
                output.PixelOffsetMode=PixelOffsetMode.HighQuality;
                output.DrawImage(canvas,0,0,n,n);
            }
            return icon;
        }
    }
    public static void Main(string[] args) { string folder=args[0];
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        using(var stream=File.Create(Path.Combine(folder,"Claudia.ico")))
        using(var w=new BinaryWriter(stream)) {
            w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);
            long offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++) {
                int n=sizes[i];
                stream.Position=offset;
                using(var bmp=Render(n)) {
                    if(n==256) {
                        bmp.Save(Path.Combine(folder,"Claudia.png"),ImageFormat.Png);
                        w.Write(File.ReadAllBytes(Path.Combine(folder,"Claudia.png")));
                    } else {
                        w.Write(40);w.Write(n);w.Write(n*2);w.Write((ushort)1);w.Write((ushort)32);
                        w.Write(0);w.Write(n*n*4);w.Write(new byte[16]);
                        for(int y=n-1;y>=0;y--)for(int x=0;x<n;x++)w.Write(bmp.GetPixel(x,y).ToArgb());
                        w.Write(new byte[((n+31)/32)*4*n]);
                    }
                }
                long end=stream.Position;
                stream.Position=6+16*i;
                w.Write((byte)n);w.Write((byte)n);w.Write((ushort)0);
                w.Write((ushort)1);w.Write((ushort)32);
                w.Write((int)(end-offset));w.Write((int)offset);
                offset=end;
            }
        }
    }
}

