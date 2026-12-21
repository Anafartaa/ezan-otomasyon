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
    [DllImport("wtsapi32.dll")]public static extern bool WTSRegisterSessionNotification(IntPtr window,int flags);
    [DllImport("wtsapi32.dll")]public static extern bool WTSUnRegisterSessionNotification(IntPtr window);
    [DllImport("user32.dll")]public static extern bool LockWorkStation();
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

[StructLayout(LayoutKind.Sequential,Pack=2)]
struct PcmFormat {
    public ushort Type,Channels;
    public uint Rate,BytesPerSecond;
    public ushort BlockAlign,Bits,Extra;
}
[StructLayout(LayoutKind.Sequential)]
struct AudioProperties {
    public uint Size,Offload,Category,Options;
}
[ComImport,Guid("726778CD-F60A-4EDA-82DE-E47610CD78AA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface AudioClient2 {
    void Initialize(int mode,uint flags,long duration,long period,ref PcmFormat format,IntPtr session);
    void GetBufferSize(out int frames);
    void GetStreamLatency(out long latency);
    void GetCurrentPadding(out int frames);
    void IsFormatSupported(int mode,IntPtr format,IntPtr closest);
    void GetMixFormat(out IntPtr format);
    void GetDevicePeriod(out long normal,out long minimum);
    void Start();
    void Stop();
    void Reset();
    void SetEventHandle(IntPtr handle);
    void GetService(ref Guid id,[MarshalAs(UnmanagedType.IUnknown)]out object service);
    void IsOffloadCapable(int category,out int capable);
    void SetClientProperties(ref AudioProperties properties);
}
[ComImport,Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface AudioRender {
    void GetBuffer(int frames,out IntPtr data);
    void ReleaseBuffer(int frames,uint flags);
}

// Keep all Core Audio objects on one worker in the signed-in session.
// Filling the buffer does not require a visible window or a WM_TIMER message.
sealed class MediaStream {
    readonly System.Threading.ManualResetEventSlim prepared=new System.Threading.ManualResetEventSlim(false);
    readonly System.Threading.ManualResetEventSlim start=new System.Threading.ManualResetEventSlim(false);
    readonly System.Threading.ManualResetEventSlim cancel=new System.Threading.ManualResetEventSlim(false);
    readonly System.Threading.Thread thread;
    readonly PcmClip clip;
    readonly string endpoint;
    public volatile bool Done;
    public volatile Exception Failure;
    public MediaStream(PcmClip source,string id){
        clip=source;endpoint=id;
        thread=new System.Threading.Thread(Run){IsBackground=true,Name="Mescit WASAPI"};
        thread.SetApartmentState(System.Threading.ApartmentState.STA);
        thread.Start();
    }
    public void WaitReady(){
        if(!prepared.Wait(2000))throw new TimeoutException("Ses sürücüsü yanıt vermedi.");
        if(Failure!=null)throw Failure;
    }
    public void Play(){start.Set();}
    public void Close(){
        cancel.Set();start.Set();thread.Join(500);
    }
    void Run(){
        Enumerator enumerator=null;
        Device device=null;
        AudioClient2 client=null;
        AudioRender render=null;
        bool running=false;
        try{
            enumerator=(Enumerator)new AudioEnumerator();
            enumerator.GetDefaultAudioEndpoint(0,0,out device);
            string current;device.GetId(out current);
            if(current!=endpoint)throw new InvalidOperationException("Çıkış değişti.");
            object obj;
            Guid iid=typeof(AudioClient2).GUID;
            device.Activate(ref iid,23,IntPtr.Zero,out obj);
            client=(AudioClient2)obj;
            // AudioCategory_Media, shared mode, Windows sample-rate conversion.
            var props=new AudioProperties{Size=(uint)Marshal.SizeOf(typeof(AudioProperties)),Category=11};
            client.SetClientProperties(ref props);
            var fmt=new PcmFormat{Type=1,Channels=1,Rate=24000,BytesPerSecond=48000,BlockAlign=2,Bits=16};
            client.Initialize(0,0x88000000u,5000000L,0,ref fmt,IntPtr.Zero);
            int capacity;client.GetBufferSize(out capacity);
            iid=typeof(AudioRender).GUID;
            client.GetService(ref iid,out obj);
            render=(AudioRender)obj;
            int written=0,queued=0;
            while(!cancel.IsSet){
                int count=clip.ToWrite(written,capacity,queued);
                if(count>0){
                    IntPtr buffer;render.GetBuffer(count,out buffer);
                    Marshal.Copy(clip.Bytes,clip.Offset+written*2,buffer,count*2);
                    render.ReleaseBuffer(count,0);
                    written+=count;
                }else if(written==clip.Frames&&queued==0)break;
                if(!running){
                    prepared.Set();
                    if(!start.Wait(5000)||cancel.IsSet)return;
                    client.Start();running=true;
                }
                if(cancel.Wait(10))break;
                client.GetCurrentPadding(out queued);
            }
        }catch(Exception e){Failure=e;}
        finally{
            if(running)try{client.Stop();}catch{}
            if(render!=null)Marshal.ReleaseComObject(render);
            if(client!=null)Marshal.ReleaseComObject(client);
            if(device!=null)Marshal.ReleaseComObject(device);
            if(enumerator!=null)Marshal.ReleaseComObject(enumerator);
            Done=true;prepared.Set();
        }
    }
}
