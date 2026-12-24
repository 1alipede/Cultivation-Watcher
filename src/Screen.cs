using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

[ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICaptureItemInterop
{
    IntPtr CreateForWindow(IntPtr window, [In] ref Guid iid);
    IntPtr CreateForMonitor(IntPtr monitor, [In] ref Guid iid);
}

/// <summary>Takes pictures of one window, also when other windows cover it. Never sends keys or clicks, and reads nothing but the picture.</summary>
public class GameWindow : IDisposable
{
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr software, uint flags, IntPtr levels, uint count, uint sdk, out IntPtr device, IntPtr level, IntPtr context);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr device);

    readonly string process;
    IntPtr window;
    IDirect3DDevice device;
    Direct3D11CaptureFramePool pool;
    GraphicsCaptureSession session;
    Windows.Graphics.SizeInt32 size;

    public GameWindow(string process) { this.process = process; }

    static IDirect3DDevice MakeDevice()
    {
        IntPtr d3d, dxgi, made;
        int bad = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out d3d, IntPtr.Zero, IntPtr.Zero);
        // 5: drawing by the processor, for a PC without a usable graphics card.
        if (bad < 0) bad = D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out d3d, IntPtr.Zero, IntPtr.Zero);
        Marshal.ThrowExceptionForHR(bad);
        try
        {
            Guid iid = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d3d, ref iid, out dxgi));
            try
            {
                Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out made));
                try { return (IDirect3DDevice)Marshal.GetObjectForIUnknown(made); }
                finally { Marshal.Release(made); }
            }
            finally { Marshal.Release(dxgi); }
        }
        finally { Marshal.Release(d3d); }
    }

    void Open(IntPtr h)
    {
        Close();
        if (device == null) device = MakeDevice();
        ICaptureItemInterop maker = (ICaptureItemInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(GraphicsCaptureItem));
        Guid iid = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
        IntPtr p = maker.CreateForWindow(h, ref iid);
        GraphicsCaptureItem item;
        try { item = (GraphicsCaptureItem)Marshal.GetObjectForIUnknown(p); } finally { Marshal.Release(p); }
        size = item.Size;
        pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 1, size);
        session = pool.CreateCaptureSession(item);
        try { session.IsCursorCaptureEnabled = false; } catch (Exception) { }
        // Without the yellow frame around the game, where Windows allows it.
        try { session.IsBorderRequired = false; } catch (Exception) { }
        session.StartCapture();
        window = h;
    }

    void Close()
    {
        if (session != null) session.Dispose();
        if (pool != null) pool.Dispose();
        session = null; pool = null; window = IntPtr.Zero;
    }
    /// <summary>Also lets go of the graphics device, which stops working when the driver restarts. The next look makes a new one.</summary>
    public void Dispose()
    {
        try { Close(); }
        catch (Exception) { session = null; pool = null; window = IntPtr.Zero; }
        device = null;
    }

    /// <summary>The window of the game, or zero.</summary>
    public static IntPtr Find(string process)
    {
        IntPtr h = IntPtr.Zero;
        foreach (Process p in Process.GetProcessesByName(process))
            using (p) if (h == IntPtr.Zero && p.MainWindowHandle != IntPtr.Zero) h = p.MainWindowHandle;
        return h;
    }

    /// <summary>A new picture, or null when the game is closed or minimized.</summary>
    public Bitmap Take(out View problem)
    {
        problem = View.Closed;
        IntPtr h = Find(process);
        if (h == IntPtr.Zero) { Close(); return null; }
        problem = View.Minimized;
        if (IsIconic(h)) { Close(); return null; }
        if (h != window) Open(h);
        Direct3D11CaptureFrame frame;
        // What waited here is from the last look.
        while ((frame = pool.TryGetNextFrame()) != null) frame.Dispose();
        for (int n = 0; n < 100 && (frame = pool.TryGetNextFrame()) == null; n++) Thread.Sleep(20);
        if (frame == null) { Close(); problem = View.NoGain; return null; }
        using (frame)
        {
            if (frame.ContentSize.Width != size.Width || frame.ContentSize.Height != size.Height)
            {
                size = frame.ContentSize;
                pool.Recreate(device, DirectXPixelFormat.B8G8R8A8UIntNormalized, 1, size);
            }
            using (SoftwareBitmap soft = Reader.Wait(SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface, BitmapAlphaMode.Ignore)))
                return Reader.ToBitmap(soft);
        }
    }
}

/// <summary>Reads text from a picture with the reader that Windows brings along. Nothing leaves this PC.</summary>
public class Reader
{
    readonly OcrEngine engine;
    public Reader()
    {
        engine = OcrEngine.TryCreateFromUserProfileLanguages() ?? OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
        if (engine == null) throw new Exception("Windows has no text reader. Add English under Settings > Time & language > Language.");
    }

    public static T Wait<T>(IAsyncOperation<T> work)
    {
        for (int n = 0; work.Status == AsyncStatus.Started; n++)
        {
            if (n > 1000) { work.Cancel(); throw new TimeoutException("Windows took too long."); }
            Thread.Sleep(5);
        }
        if (work.Status == AsyncStatus.Error) throw work.ErrorCode;
        return work.GetResults();
    }

    public static Bitmap ToBitmap(SoftwareBitmap soft)
    {
        byte[] bytes = new byte[4 * soft.PixelWidth * soft.PixelHeight];
        Windows.Storage.Streams.Buffer data = new Windows.Storage.Streams.Buffer((uint)bytes.Length);
        soft.CopyToBuffer(data);
        using (DataReader from = DataReader.FromBuffer(data)) from.ReadBytes(bytes);
        Bitmap b = new Bitmap(soft.PixelWidth, soft.PixelHeight, PixelFormat.Format32bppRgb);
        BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat);
        Marshal.Copy(bytes, 0, d.Scan0, bytes.Length);
        b.UnlockBits(d);
        return b;
    }

    public List<string> Lines(Bitmap b)
    {
        byte[] bytes = new byte[4 * b.Width * b.Height];
        BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        Marshal.Copy(d.Scan0, bytes, 0, bytes.Length);
        b.UnlockBits(d);
        IBuffer data;
        using (DataWriter to = new DataWriter()) { to.WriteBytes(bytes); data = to.DetachBuffer(); }
        using (SoftwareBitmap soft = SoftwareBitmap.CreateCopyFromBuffer(data, BitmapPixelFormat.Bgra8, b.Width, b.Height, BitmapAlphaMode.Ignore))
            return Wait(engine.RecognizeAsync(soft)).Lines.Select(l => l.Text).ToList();
    }

    /// <summary>One way to prepare a picture for reading: how much larger, and which colors stay.</summary>
    class Way
    {
        public double Scale; public ColorMatrix Look;
        /// <summary>Dark letters on white, from how much red, green and blue there is, each 0 to 1.</summary>
        public static ColorMatrix Ink(float r, float g, float b, float start)
        {
            return new ColorMatrix(new[] { new[] { -r, -r, -r, 0, 0 }, new[] { -g, -g, -g, 0, 0 }, new[] { -b, -b, -b, 0, 0 },
                new[] { 0f, 0, 0, 1, 0 }, new[] { start, start, start, 0, 1 } });
        }
    }
    /// <summary>The last way that worked comes first. Physique letters are orange, so red without blue shows them best. Qi letters are light blue.</summary>
    readonly List<Way> ways = new List<Way> {
        new Way { Scale = 1 }, new Way { Scale = 2, Look = Way.Ink(2.2f, 0, -1.3f, 1.1f) }, new Way { Scale = 2, Look = Way.Ink(2.2f, 0, -2.2f, 1) },
        new Way { Scale = 2 }, new Way { Scale = 2, Look = Way.Ink(0, .75f, .75f, 1.43f) }, new Way { Scale = 3, Look = Way.Ink(2.2f, 0, -1.3f, 1.1f) },
        // For tiny letters, when the camera is far away.
        new Way { Scale = 5, Look = Way.Ink(3.5f, 0, -3.5f, 1) }, new Way { Scale = 4, Look = Way.Ink(2.2f, 0, -1.3f, 1.1f) }, new Way { Scale = 3 } };

    static Bitmap Cut(Bitmap from, Rectangle part, double scale, ColorMatrix colors)
    {
        Bitmap b = new Bitmap(Math.Max(1, (int)(part.Width * scale)), Math.Max(1, (int)(part.Height * scale)), PixelFormat.Format32bppRgb);
        using (Graphics g = Graphics.FromImage(b))
        using (ImageAttributes look = new ImageAttributes())
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (colors != null) look.SetColorMatrix(colors);
            g.DrawImage(from, new Rectangle(0, 0, b.Width, b.Height), part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel, look);
        }
        return b;
    }

    /// <summary>The line with a gain above the character, or null. Reads the picture in several ways, because each one misses some.</summary>
    public string FindGain(Bitmap game)
    {
        // The gains float above the character, higher or lower with the camera.
        Rectangle part = new Rectangle((int)(game.Width * .41), (int)(game.Height * .07), (int)(game.Width * .19), (int)(game.Height * .42));
        // A smaller window has smaller letters.
        double fit = Math.Min(2, Math.Max(1, 1000.0 / game.Height));
        foreach (Way way in ways)
        {
            List<string> found;
            using (Bitmap b = Cut(game, part, way.Scale * fit, way.Look)) found = Lines(b).Where(Popups.IsGain).ToList();
            if (found.Count == 0) continue;
            ways.Remove(way); ways.Insert(0, way);
            return found.FirstOrDefault(l => Popups.Exact(l, null) != null) ?? found.FirstOrDefault(l => Popups.Exact(l, "Qi") != null) ?? found[0];
        }
        return null;
    }

    public bool IsDisconnected(Bitmap game) { return Popups.IsDisconnected(string.Join(" ", Lines(game))); }
}
