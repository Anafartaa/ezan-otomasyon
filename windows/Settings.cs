using System;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Preferences {
    public static int Load(string path){
        try{
            int level;
            if(int.TryParse(File.ReadAllText(path),out level)&&level>=0&&level<=100)return level;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return 20;
    }
    public static void Save(string path,int level){
        if(level<0||level>100)throw new ArgumentOutOfRangeException("level");
        var temp=path+".tmp";
        File.WriteAllText(temp,level.ToString(CultureInfo.InvariantCulture));
        if(File.Exists(path))File.Replace(temp,path,null);
        else File.Move(temp,path);
    }
}

interface IVolume {
    int Level {get;set;}
    void Mute(bool on);
}

// Keep a separate backup for each Windows endpoint. A second start while
// still muted must not replace the original settings with the automation's.
sealed class SoundBackup {
    readonly string id;
    public readonly int Level;
    public readonly bool Muted;
    public SoundBackup(string endpoint,int level,bool muted){
        if(string.IsNullOrEmpty(endpoint)||level<0||level>100)throw new InvalidDataException("Geçersiz ses ayarı.");
        id=endpoint;Level=level;Muted=muted;
    }
    static string FileName(string directory,string endpoint){
        var key=Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(endpoint)).Replace('/','_').Replace('+','-');
        return Path.Combine(directory,"ses-once-"+key+".txt");
    }
    public static SoundBackup Read(string directory,string endpoint){
        var path=FileName(directory,endpoint);
        if(!File.Exists(path))return null;
        var lines=File.ReadAllLines(path);
        int level;bool muted;
        if(lines.Length!=3||lines[0]!=endpoint||!int.TryParse(lines[1],out level)||level<0||level>100||!bool.TryParse(lines[2],out muted))
            throw new InvalidDataException("Ses yedeği okunamadı. Sesi aç düğmesini kullanın.");
        return new SoundBackup(endpoint,level,muted);
    }
    public void Save(string directory){
        var path=FileName(directory,id);
        if(Muted&&Read(directory,id)!=null)return;
        File.WriteAllLines(path+".tmp",new[]{id,Level.ToString(CultureInfo.InvariantCulture),Muted.ToString()});
        if(File.Exists(path))File.Replace(path+".tmp",path,null);
        else File.Move(path+".tmp",path);
    }
    public void Forget(string directory){File.Delete(FileName(directory,id));}
    public int Apply(string current,IVolume device){
        if(current!=id)throw new InvalidOperationException("Ses çıkışı değişti. Windows çıkışını seçip tekrar deneyin.");
        int actual=VolumeSync.Update(device,true,Level);
        if(!Muted&&Math.Abs(actual-Level)>1)throw new InvalidOperationException("Ses düzeyi doğrulanamadı. Çıkış sessizde bırakıldı.");
        device.Mute(Muted);
        return actual;
    }
}

static class VolumeSync {
    public static int Percent(float scalar){
        if(float.IsNaN(scalar)||scalar<0||scalar>1)throw new InvalidDataException("Windows ses düzeyi geçersiz.");
        return (int)Math.Round(scalar*100f,MidpointRounding.AwayFromZero);
    }
    // Only startup, resume and moving the slider write a value. Ordinary polls
    // read back the actual level, including any rounding by the audio driver.
    public static int Update(IVolume device,bool silent,int? requested=null){
        if(silent)device.Mute(true);
        if(requested.HasValue)device.Level=requested.Value;
        if(silent&&requested.HasValue)device.Mute(true);
        return device.Level;
    }
    public static int Decibels(float peak){
        if(peak<=0)return -60;
        return Math.Max(-60,Math.Min(0,(int)Math.Round(20*Math.Log10(peak))));
    }
}

static class Wake {
    static Guid sleepGroup=new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
    static Guid rtcWake=new Guid("bd3b718a-0680-4d9d-8ab2-e1d2b4ac806d");
    [DllImport("powrprof.dll")]static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr scheme);
    [DllImport("powrprof.dll")]static extern uint PowerReadACValueIndex(IntPtr root,IntPtr scheme,ref Guid group,ref Guid setting,out uint index);
    [DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr memory);
    public static int Policy(){
        IntPtr scheme=IntPtr.Zero;
        try{
            uint v;
            if(PowerGetActiveScheme(IntPtr.Zero,out scheme)!=0||scheme==IntPtr.Zero)return -1;
            if(PowerReadACValueIndex(IntPtr.Zero,scheme,ref sleepGroup,ref rtcWake,out v)!=0)return -1;
            return (int)v;
        }catch(EntryPointNotFoundException){return -1;}
        finally{if(scheme!=IntPtr.Zero)LocalFree(scheme);}
    }
    [DllImport("powrprof.dll")]static extern uint PowerWriteACValueIndex(IntPtr root,IntPtr scheme,ref Guid group,ref Guid setting,uint index);
    [DllImport("powrprof.dll")]static extern uint PowerSetActiveScheme(IntPtr root,IntPtr scheme);
    static string PolicyFile(string directory,IntPtr scheme){
        Guid id=(Guid)Marshal.PtrToStructure(scheme,typeof(Guid));
        return Path.Combine(directory,"uyandirma-once-"+id.ToString("D")+".txt");
    }
    public static int SavedPolicy(string directory,out string path){
        path=null;
        IntPtr scheme=IntPtr.Zero;
        try{
            if(PowerGetActiveScheme(IntPtr.Zero,out scheme)!=0||scheme==IntPtr.Zero)return -1;
            path=PolicyFile(directory,scheme);
            int value;
            if(File.Exists(path)&&int.TryParse(File.ReadAllText(path),out value)&&(value==0||value==2))return value;
            return -1;
        }finally{if(scheme!=IntPtr.Zero)LocalFree(scheme);}
    }
    public static bool RestorePolicy(string directory,string expectedPath,int expectedValue){
        IntPtr scheme=IntPtr.Zero;
        try{
            if(PowerGetActiveScheme(IntPtr.Zero,out scheme)!=0||scheme==IntPtr.Zero)return false;
            string path=PolicyFile(directory,scheme);
            uint current;
            if(path!=expectedPath||!File.Exists(path)||File.ReadAllText(path)!=expectedValue.ToString(CultureInfo.InvariantCulture)
                ||(expectedValue!=0&&expectedValue!=2))return false;
            if(PowerReadACValueIndex(IntPtr.Zero,scheme,ref sleepGroup,ref rtcWake,out current)!=0||current!=1)return false;
            if(PowerWriteACValueIndex(IntPtr.Zero,scheme,ref sleepGroup,ref rtcWake,(uint)expectedValue)!=0)return false;
            if(PowerSetActiveScheme(IntPtr.Zero,scheme)!=0||Policy()!=expectedValue)return false;
            File.Delete(path);return true;
        }finally{if(scheme!=IntPtr.Zero)LocalFree(scheme);}
    }
    public static bool EnablePluggedInTimers(string directory){
        IntPtr scheme=IntPtr.Zero;
        try{
            if(PowerGetActiveScheme(IntPtr.Zero,out scheme)!=0||scheme==IntPtr.Zero)return false;
            uint oldValue;
            if(PowerReadACValueIndex(IntPtr.Zero,scheme,ref sleepGroup,ref rtcWake,out oldValue)!=0)return false;
            if(oldValue==1)return true;
            if(oldValue!=0&&oldValue!=2)return false;
            var path=PolicyFile(directory,scheme);
            File.WriteAllText(path,oldValue.ToString(CultureInfo.InvariantCulture));
            if(PowerWriteACValueIndex(IntPtr.Zero,scheme,ref sleepGroup,ref rtcWake,1)!=0){File.Delete(path);return false;}
            if(PowerSetActiveScheme(IntPtr.Zero,scheme)==0&&Policy()==1)return true;
            PowerWriteACValueIndex(IntPtr.Zero,scheme,ref sleepGroup,ref rtcWake,oldValue);
            PowerSetActiveScheme(IntPtr.Zero,scheme);
            if(Policy()==oldValue)File.Delete(path);
            return false;
        }finally{if(scheme!=IntPtr.Zero)LocalFree(scheme);}
    }
    public static byte[] Tone(){
        const int rate=24000, samples=rate*2;
        using(var stream=new MemoryStream())
        using(var writer=new BinaryWriter(stream)){
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36+samples*2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);writer.Write((short)1);writer.Write((short)1);
            writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples*2);
            for(int i=0;i<samples;i++){
                double t=(i%rate)/(double)rate-0.15;
                double wave=t>0&&t<0.55?Math.Pow(Math.Sin(Math.PI*t/0.55),2)*Math.Sin(2*Math.PI*560*t):0;
                writer.Write((short)(wave*7000));
            }
            writer.Flush();return stream.ToArray();
        }
    }
    public static byte[] Silence(){
        byte[] data=Tone();
        Array.Clear(data,44,data.Length-44);
        return data;
    }
    public static bool Signal(float peak){return peak>0.00001f;}
    public static DateTime TestTarget(DateTime now){return now.AddSeconds(60);}
    public static string Stamp(DateTime ulaan){
        return ulaan.AddHours(-8).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'",CultureInfo.InvariantCulture);
    }
    public static bool ShouldResume(DateTime now, DateTime target, bool signaled, TimeSpan gap){
        return now>=target && (signaled || gap.TotalSeconds>=8);
    }
    public static string SignalResult(float peak){
        if(peak<0)return "Windows çıkış ölçeri okunamadı.";
        return Signal(peak)?"Windows çıkışında ses sinyali görüldü.":"Ses sinyali görülmedi. Windows ses karıştırıcısını ve çıkışı kontrol edin.";
    }
    public static bool CanTrySound(DateTime actual,DateTime target,bool idle,bool locked){
        // Lock transitions can change last-input timestamps. Testing sound while
        // locked is allowed, but does not qualify a manual wake for auto-sleep.
        return OnTime(actual,target)&&(idle||locked);
    }
    public static bool OnTime(DateTime actual, DateTime expected){
        double seconds=(actual-expected).TotalSeconds;
        return seconds>=-4&&seconds<=45;
    }
    // Only used when the user explicitly requests sleep. No elevated login or stored credentials.
    static string name;
    static dynamic Folder(){
        dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
        service.Connect();
        return service.GetFolder(@"\");
    }
    public static void Remove(){
        if(name==null)return;
        try{Folder().DeleteTask(name,0);}catch{}
        name=null;
    }
    public static void Register(DateTime when){
        Remove();
        dynamic svc=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
        svc.Connect();
        dynamic def=svc.NewTask(0);
        def.RegistrationInfo.Description="Mescit • Tek seferlik sessiz uyandırma. Ses çalmaz.";
        def.Settings.WakeToRun=true;
        def.Settings.StartWhenAvailable=false;
        def.Settings.DisallowStartIfOnBatteries=true;
        def.Settings.ExecutionTimeLimit="PT1M";
        def.Settings.DeleteExpiredTaskAfter="PT1H";
        def.Principal.LogonType=3;
        def.Principal.RunLevel=0;
        dynamic trigger=def.Triggers.Create(1);
        trigger.StartBoundary=Stamp(when);
        trigger.EndBoundary=Stamp(when.AddMinutes(5));
        trigger.Enabled=true;
        dynamic action=def.Actions.Create(0);
        action.Path=Application.ExecutablePath;
        action.Arguments="--uyandir";
        string id="MescitUB-"+Guid.NewGuid().ToString("N");
        dynamic folder=svc.GetFolder(@"\");
        folder.RegisterTaskDefinition(id,def,2,null,null,3,null);
        name=id;
    }
}

// Keep a wake test separate from ordinary playback. Only a failed test can be repeated.
class SoundCheck {
    public int Attempt {get; private set;}
    public DateTime Due {get; private set;}
    public DateTime Deadline {get; private set;}
    public SoundCheck(DateTime resumed){
        Deadline=resumed.AddSeconds(40);
        Attempt=1;Due=resumed.AddSeconds(15);
    }
    public bool Retry(DateTime now,bool inputUnchanged,float peak){
        if(!inputUnchanged||Attempt!=1||peak!=0||now.AddSeconds(15)>Deadline)return false;
        Attempt++;Due=now.AddSeconds(15);return true;
    }
    public bool Passed(bool inputUnchanged,float peak,bool muted){
        return inputUnchanged&&!muted&&Wake.Signal(peak);
    }
}

// Both the embedded recording and the two test tones are 24 kHz PCM16 mono.
// Skip optional RIFF chunks (in particular FFmpeg's LIST metadata).
sealed class PcmClip {
    public readonly byte[] Bytes;
    public readonly int Offset,Frames;
    public int Milliseconds {get{return Frames/24;}}
    public PcmClip(byte[] data){
        Bytes=data;
        if(data.Length<44||BitConverter.ToUInt32(data,0)!=0x46464952||BitConverter.ToUInt32(data,8)!=0x45564157)
            throw new InvalidDataException("WAV başlığı geçersiz.");
        bool format=false;
        for(int i=12;i<=data.Length-8;){
            uint chunk=BitConverter.ToUInt32(data,i);
            int size=BitConverter.ToInt32(data,i+4);
            i+=8;
            if(size<0||size>data.Length-i)break;
            if(chunk==0x20746d66&&size>=16){
                format=BitConverter.ToInt16(data,i)==1&&BitConverter.ToInt16(data,i+2)==1
                    &&BitConverter.ToInt32(data,i+4)==24000&&BitConverter.ToInt16(data,i+12)==2
                    &&BitConverter.ToInt16(data,i+14)==16;
            }
            if(chunk==0x61746164&&format&&size>0&&size%2==0){
                Offset=i;Frames=size/2;return;
            }
            i+=size+(size&1);
        }
        throw new InvalidDataException("24 kHz PCM ses verisi okunamadı.");
    }
    public int ToWrite(int written,int capacity,int queued){
        if(written<0||written>Frames||queued<0||queued>capacity||capacity<=0)
            throw new InvalidDataException("Ses tamponu geçersiz.");
        return Math.Min(Frames-written,capacity-queued);
    }
}
