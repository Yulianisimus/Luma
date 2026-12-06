using System.Runtime.InteropServices;
using System.Text;

namespace Luma;

public sealed class MpvEngine : IDisposable
{
    private IntPtr _handle;
    private const int MpvFormatFlag = 3;
    private const int MpvFormatDouble = 5;

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr mpv_create();

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_initialize(IntPtr ctx);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern void mpv_terminate_destroy(IntPtr ctx);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_command(IntPtr ctx, IntPtr[] args);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_set_option_string(IntPtr ctx, byte[] name, byte[] data);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_set_property(IntPtr ctx, byte[] name, int format, ref double data);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_set_property(IntPtr ctx, byte[] name, int format, ref int data);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_get_property(IntPtr ctx, byte[] name, int format, out double data);

    [DllImport("libmpv-2.dll", CallingConvention = CallingConvention.Cdecl)]
    private static extern int mpv_get_property(IntPtr ctx, byte[] name, int format, out int data);

    public MpvEngine(IntPtr windowHandle)
    {
        _handle = mpv_create();
        if (_handle == IntPtr.Zero)
            throw new InvalidOperationException("Не вдалося створити екземпляр libmpv.");

        SetOption("wid", windowHandle.ToInt64().ToString());
        SetOption("hwdec", "auto-safe");
        SetOption("vo", "gpu");
        SetOption("keep-open", "yes");
        SetOption("image-display-duration", "inf");
        SetOption("volume-max", "500");
        SetOption("hr-seek", "yes");
        SetOption("osc", "no");
        SetOption("input-default-bindings", "no");
        SetOption("input-vo-keyboard", "no");

        if (mpv_initialize(_handle) < 0)
            throw new InvalidOperationException("Помилка ініціалізації libmpv.");
    }

    private static byte[] ToUtf8(string s) => Encoding.UTF8.GetBytes(s + "\0");

    public void SetOption(string name, string value)
    {
        if (_handle == IntPtr.Zero) return;
        mpv_set_option_string(_handle, ToUtf8(name), ToUtf8(value));
    }

    public void Command(params string[] args)
    {
        if (_handle == IntPtr.Zero) return;
        var ptrs = new IntPtr[args.Length + 1];
        try
        {
            for (int i = 0; i < args.Length; i++)
                ptrs[i] = Marshal.StringToCoTaskMemUTF8(args[i]);
            ptrs[args.Length] = IntPtr.Zero;
            mpv_command(_handle, ptrs);
        }
        finally
        {
            for (int i = 0; i < args.Length; i++)
                if (ptrs[i] != IntPtr.Zero) Marshal.FreeCoTaskMem(ptrs[i]);
        }
    }

    public void LoadFile(string path)
    {
        Command("loadfile", path, "replace");
        IsPaused = false;
    }

    public void ResyncAudioVideo()
    {
        if (_handle == IntPtr.Zero) return;
        Command("seek", "0", "relative+exact");
    }

    public void FrameStep() => Command("frame-step", "1", "mute");
    public void FrameBackStep() => Command("frame-back-step");

public bool LoopEnabled
{
    set
    {
        if (_handle == IntPtr.Zero) return;
        SetOption("loop-file", value ? "inf" : "no");
    }
}

public bool IsPaused
    {
        get
        {
            if (_handle == IntPtr.Zero) return true;
            mpv_get_property(_handle, ToUtf8("pause"), MpvFormatFlag, out int val);
            return val != 0;
        }
        set
        {
            if (_handle == IntPtr.Zero) return;
            int val = value ? 1 : 0;
            mpv_set_property(_handle, ToUtf8("pause"), MpvFormatFlag, ref val);
        }
    }

    public bool IsMuted
    {
        get
        {
            if (_handle == IntPtr.Zero) return false;
            mpv_get_property(_handle, ToUtf8("mute"), MpvFormatFlag, out int val);
            return val != 0;
        }
        set
        {
            if (_handle == IntPtr.Zero) return;
            int val = value ? 1 : 0;
            mpv_set_property(_handle, ToUtf8("mute"), MpvFormatFlag, ref val);
        }
    }

    public void TogglePause() => IsPaused = !IsPaused;
    public void ToggleMute() => IsMuted = !IsMuted;

    public double Speed
    {
        get
        {
            if (_handle == IntPtr.Zero) return 1.0;
            mpv_get_property(_handle, ToUtf8("speed"), MpvFormatDouble, out double val);
            return val > 0 ? val : 1.0;
        }
        set
        {
            if (_handle == IntPtr.Zero) return;
            double clamped = Math.Clamp(value, 0.1, 32.0);
            mpv_set_property(_handle, ToUtf8("speed"), MpvFormatDouble, ref clamped);
        }
    }

    public double Volume
    {
        get
        {
            if (_handle == IntPtr.Zero) return 100;
            mpv_get_property(_handle, ToUtf8("volume"), MpvFormatDouble, out double val);
            return val;
        }
        set
        {
            if (_handle == IntPtr.Zero) return;
            double clamped = Math.Clamp(value, 0, 500);
            mpv_set_property(_handle, ToUtf8("volume"), MpvFormatDouble, ref clamped);
        }
    }

    public double Position
    {
        get
        {
            if (_handle == IntPtr.Zero) return 0;
            mpv_get_property(_handle, ToUtf8("time-pos"), MpvFormatDouble, out double val);
            return val;
        }
        set
        {
            if (_handle == IntPtr.Zero) return;
            double pos = Math.Max(0, value);
            mpv_set_property(_handle, ToUtf8("time-pos"), MpvFormatDouble, ref pos);
        }
    }

    public double Duration
    {
        get
        {
            if (_handle == IntPtr.Zero) return 0;
            mpv_get_property(_handle, ToUtf8("duration"), MpvFormatDouble, out double val);
            return val;
        }
    }

    public void SeekRelative(double seconds) =>
        Command("seek", seconds.ToString(System.Globalization.CultureInfo.InvariantCulture), "relative");

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
        {
            mpv_terminate_destroy(_handle);
            _handle = IntPtr.Zero;
        }
    }
}




