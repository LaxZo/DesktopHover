using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;

namespace DesktopHover
{
    internal static partial class DocumentPreviewWorker
    {
        internal static string PdfText(string path,CancellationToken cancel)
        {
            int code;
            var bytes = ReadListing(typeof(DocumentPreviewWorker).Assembly.Location,
                "--pdf-text " + QuoteArgument(path),cancel,out code);
            return code == 0 ? Encoding.UTF8.GetString(bytes) : "";
        }

        [ComImport,Guid("89BCB740-6119-101A-BCB7-00DD010655AF"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFilter
        {
            [PreserveSig] int Init(uint flags,uint count,IntPtr attributes,out uint result);
            [PreserveSig] int GetChunk(IntPtr chunk);
            [PreserveSig] int GetText(ref uint length,IntPtr buffer);
        }
        [DllImport("query.dll", ExactSpelling=true, CharSet = CharSet.Unicode)]
        private static extern int LoadIFilter(string file, IntPtr outer, out IFilter filter);

        [ComImport,Guid("B824B49D-22AC-4161-AC8A-9916E8FA3F7F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithStream
        {
            void Initialize(System.Runtime.InteropServices.ComTypes.IStream stream, uint mode);
        }
        [ComImport,Guid("00000109-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPersistStream
        {
            void GetClassID(out Guid id);
            [PreserveSig] int IsDirty();
            void Load(System.Runtime.InteropServices.ComTypes.IStream stream);
        }

        [DllImport("shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
        private static extern void SHCreateStreamOnFileEx(string path,uint mode,uint attrs,bool create,IntPtr template,
            out System.Runtime.InteropServices.ComTypes.IStream stream);

        // PDF filters are native extensions. Keep their lifetime, memory and
        // output bounded by the same child process supervisor as archive listings.
        private static int PdfTextWorker(string path)
        {
            IFilter filter = null;
            System.Runtime.InteropServices.ComTypes.IStream stream = null;
            IntPtr chunk = Marshal.AllocCoTaskMem(128), buffer = Marshal.AllocCoTaskMem(8192);
            try
            {
                if (!IsLocalFile(path) || !Path.GetExtension(path).Equals(".pdf",StringComparison.OrdinalIgnoreCase)) return 1;
                uint flags;
                int statusCode=LoadIFilter(path, IntPtr.Zero, out filter);
                if (statusCode < 0)
                {
                    // The inbox Windows PDF filter accepts a stream on systems
                    // where the legacy file-based loader returns E_NOINTERFACE.
                    var native = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("6C337B26-3E38-4F98-813B-FBA18BAB64F5")));
                    filter = (IFilter)native;
                    SHCreateStreamOnFileEx(path,0x40,0,false,IntPtr.Zero,out stream);
                    if (native is IInitializeWithStream) ((IInitializeWithStream)native).Initialize(stream,0);
                    else ((IPersistStream)native).Load(stream);
                }
                statusCode=filter.Init(1|2|4|8|16,0,IntPtr.Zero,out flags);
                if (statusCode < 0) return statusCode;
                var text = new StringBuilder();
                for (int i=0; i<20000 && text.Length < 1000000 && filter.GetChunk(chunk) == 0; i++)
                {
                    if ((Marshal.ReadInt32(chunk,8) & 1) == 0) continue;
                    if (Marshal.ReadInt32(chunk,4) > 0) text.AppendLine();
                    while (text.Length < 1000000)
                    {
                        uint length = 4096;
                        int status = filter.GetText(ref length,buffer);
                        if (status < 0 || length == 0 || length > 4096) break;
                        text.Append(Marshal.PtrToStringUni(buffer,(int)length));
                        if (status != 0) break;
                    }
                }
                var bytes = Encoding.UTF8.GetBytes(text.ToString().Replace('\0',' '));
                using (var output = Console.OpenStandardOutput()) output.Write(bytes,0,bytes.Length);
                return 0;
            }
            catch (Exception) { return 1; }
            finally
            {
                if (filter != null) Marshal.ReleaseComObject(filter);
                if (stream != null) Marshal.ReleaseComObject(stream);
                Marshal.FreeCoTaskMem(chunk); Marshal.FreeCoTaskMem(buffer);
            }
        }
    }
}
