using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EcoFlowWidget {
    static class LayeredSurface {
        [StructLayout(LayoutKind.Sequential)] struct Point32 { public int X,Y; public Point32(int x,int y) { X=x; Y=y; } }
        [StructLayout(LayoutKind.Sequential)] struct Size32 { public int W,H; public Size32(int w,int h) { W=w; H=h; } }
        [StructLayout(LayoutKind.Sequential)] struct Blend { public byte Op,Flags,Alpha,Format; }
        [StructLayout(LayoutKind.Sequential)] struct BitmapHeader {
            public uint Size; public int Width,Height; public ushort Planes,BitCount;
            public uint Compression,SizeImage; public int XPels,YPels; public uint ColorsUsed,ColorsImportant;
        }
        [StructLayout(LayoutKind.Sequential)] struct BitmapInfo { public BitmapHeader Header; public uint Colors; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Point32 pos,ref Size32 size,IntPtr src,ref Point32 origin,uint color,ref Blend blend,uint flags);
        public static void Show(IntPtr hwnd, Point location, Bitmap image) {
            IntPtr screen=GetDC(IntPtr.Zero), dc=IntPtr.Zero, dib=IntPtr.Zero, old=IntPtr.Zero;
            try {
                dc=CreateCompatibleDC(screen);
                var info=new BitmapInfo();
                info.Header.Size=(uint)Marshal.SizeOf(typeof(BitmapHeader));
                info.Header.Width=image.Width; info.Header.Height=-image.Height;
                info.Header.Planes=1; info.Header.BitCount=32;
                IntPtr bits;
                dib=CreateDIBSection(screen,ref info,0,out bits,IntPtr.Zero,0);
                if (dib == IntPtr.Zero || dc == IntPtr.Zero || bits == IntPtr.Zero) return;
                old=SelectObject(dc,dib);
                var data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                try {
                    byte[] row=new byte[image.Width*4];
                    for (int y=0; y<image.Height; y++) {
                        Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                        Marshal.Copy(row,0,IntPtr.Add(bits,y*row.Length),row.Length);
                    }
                } finally { image.UnlockBits(data); }
                var pos=new Point32(location.X,location.Y); var size=new Size32(image.Width,image.Height);
                var origin=new Point32(0,0); var blend=new Blend { Op=0, Flags=0, Alpha=255, Format=1 };
                UpdateLayeredWindow(hwnd,screen,ref pos,ref size,dc,ref origin,0,ref blend,2);
            } finally {
                if (old != IntPtr.Zero && dc != IntPtr.Zero) SelectObject(dc,old);
                if (dib != IntPtr.Zero) DeleteObject(dib);
                if (dc != IntPtr.Zero) DeleteDC(dc);
                if (screen != IntPtr.Zero) ReleaseDC(IntPtr.Zero,screen);
            }
        }
    }
}
