using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class AudioEnumerator {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Enumerator {
    void EnumAudioEndpoints(int flow, int mask, out IntPtr list);
    void GetDefaultAudioEndpoint(int flow,int role,out Device d);
}
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device {
    void Activate(ref Guid id,int context,IntPtr options,[MarshalAs(UnmanagedType.IUnknown)] out object result);
    void OpenPropertyStore(int access,out IntPtr props);
    void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
}
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint {
    void Register(IntPtr p);
    void Unregister(IntPtr p);
    void ChannelCount(out uint count);
    void SetLevel(float db,IntPtr context);
    void SetScalar(float level,IntPtr context);
    void GetLevel(out float db);
    void GetScalar(out float level);
    void SetChannelLevel(uint ch,float db,IntPtr context);
    void SetChannelScalar(uint ch,float level,IntPtr context);
    void GetChannelLevel(uint ch,out float db);
    void GetChannelScalar(uint ch,out float level);
    void SetMute([MarshalAs(UnmanagedType.Bool)]bool value,IntPtr context);
    void GetMute([MarshalAs(UnmanagedType.Bool)]out bool muted);
}
[ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface OutputMeter {
    void GetPeakValue(out float peak);
}
class Output : IDisposable, IVolume {
    OutputMeter meter;
    public float Peak(){
        if(meter==null)return -1;
        try{float value;meter.GetPeakValue(out value);return value;}catch(COMException){return -1;}
    }
    public string Id;
    Endpoint volume;
    public Output(bool measure=false){
        var enumerator=(Enumerator)new AudioEnumerator();
        Device d=null;
        try {
            enumerator.GetDefaultAudioEndpoint(0,0,out d);
            d.GetId(out Id);
            Guid g=typeof(Endpoint).GUID;
            object o; d.Activate(ref g,23,IntPtr.Zero,out o); volume=(Endpoint)o;
            if(measure)try{
                g=typeof(OutputMeter).GUID;
                d.Activate(ref g,23,IntPtr.Zero,out o);meter=(OutputMeter)o;
            }catch(COMException){}
        } finally {
            if(d!=null)Marshal.ReleaseComObject(d);
            Marshal.ReleaseComObject(enumerator);
        }
    }
    public bool Muted {get{bool muted;volume.GetMute(out muted);return muted;}}
    public void Mute(bool on){
        bool muted;volume.GetMute(out muted);
        if(muted!=on)volume.SetMute(on,IntPtr.Zero);
        volume.GetMute(out muted);
        if(muted!=on)throw new InvalidOperationException("Windows ses ayarı uygulanamadı.");
    }
    public int Level {
        get{float scalar;volume.GetScalar(out scalar);return VolumeSync.Percent(scalar);}
        set{
            if(value<0||value>100)throw new ArgumentOutOfRangeException("value");
            volume.SetScalar(value/100f,IntPtr.Zero);
        }
    }
    public void Dispose(){if(meter!=null)Marshal.ReleaseComObject(meter);meter=null;if(volume!=null)Marshal.ReleaseComObject(volume);volume=null;}
}
static class Native {
    [DllImport("kernel32.dll",SetLastError=true,CharSet=CharSet.Unicode)]
    public static extern IntPtr CreateWaitableTimer(IntPtr attr,bool manual,string name);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool SetWaitableTimer(IntPtr timer,ref long when,int period,IntPtr call,IntPtr arg,bool resume);
    [DllImport("kernel32.dll")]public static extern uint WaitForSingleObject(IntPtr handle,uint milliseconds);
    [DllImport("kernel32.dll")]public static extern bool CancelWaitableTimer(IntPtr timer);
    [DllImport("kernel32.dll")]public static extern bool CloseHandle(IntPtr timer);
    [DllImport("kernel32.dll")]public static extern uint SetThreadExecutionState(uint state);
    [DllImport("kernel32.dll")]static extern void SetLastError(uint error);
    [DllImport("winmm.dll",CharSet=CharSet.Unicode)]
    static extern uint mciSendString(string command,StringBuilder result,int size,IntPtr callback);
    [StructLayout(LayoutKind.Sequential)]struct LastInput { public uint Size,Tick; }
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref LastInput info);
    public static uint Input(){
        var input=new LastInput{Size=8};
        if(!GetLastInputInfo(ref input))throw new InvalidOperationException("Kullanıcı etkinliği okunamadı.");
        return input.Tick;
    }
    public static bool Arm(IntPtr timer,DateTime ulaanTime){
        long when=DateTime.SpecifyKind(ulaanTime.AddHours(-8),DateTimeKind.Utc).ToFileTimeUtc();
        SetLastError(0);
        bool ok=SetWaitableTimer(timer,ref when,0,IntPtr.Zero,IntPtr.Zero,true);
        int error=Marshal.GetLastWin32Error();
        return ok&&error!=50;
    }
    public static bool AC {get{return SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online;}}
    public static string Media(string cmd,IntPtr callback=default(IntPtr)){
        var sb=new StringBuilder(128);
        uint err=mciSendString(cmd,sb,sb.Capacity,callback);
        if(err!=0)throw new InvalidOperationException("Ses aygıtı veya kayıt hatası ("+err+").");
        return sb.ToString();
    }
}
