using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace DesktopHover
{
    internal static class BlenderThumbnail
    {
        internal static Bitmap Read(string path)
        {
            using (var file = new BinaryReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
            {
                string header = Encoding.ASCII.GetString(file.ReadBytes(12));
                if (header.Length != 12 || !header.StartsWith("BLENDER") || header[8] != 'v') throw new InvalidDataException();
                for (int i = 0; i < 12; i++)
                {
                    string name = Encoding.ASCII.GetString(file.ReadBytes(4));
                    int bytes = file.ReadInt32();
                    if (bytes < 0 || bytes > 32 * 1024 * 1024) break;
                    file.BaseStream.Seek(header[7] == '-' ? 16 : 12, SeekOrigin.Current);
                    if (name != "TEST") { file.BaseStream.Seek(bytes, SeekOrigin.Current); continue; }
                    int w = file.ReadInt32(), h = file.ReadInt32();
                    if (w < 1 || h < 1 || w > 2048 || h > 2048 || bytes != 8 + w * h * 4) break;
                    byte[] pixels = file.ReadBytes(bytes - 8);
                    if (pixels.Length != bytes - 8) break;
                    for (int j = 0; j < pixels.Length; j += 4)
                    {
                        byte r = pixels[j]; pixels[j] = pixels[j+2]; pixels[j+2] = r;
                    }
                    var result = new Bitmap(w,h,PixelFormat.Format32bppArgb);
                    var data = result.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,result.PixelFormat);
                    try { for (int y=0; y<h; y++) Marshal.Copy(pixels, (h-y-1)*w*4, data.Scan0 + y*data.Stride, w*4); }
                    finally { result.UnlockBits(data); }
                    return result;
                }
                throw new InvalidDataException("No embedded Blender thumbnail.");
            }
        }
    }
}
