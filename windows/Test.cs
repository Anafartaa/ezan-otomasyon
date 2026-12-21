using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
class FakeVolume : IVolume {
    public bool Muted;
    public int Current,Writes;
    public bool WasMutedAtWrite;
    public int Level {
        get{return Current;}
        set{WasMutedAtWrite=Muted;Current=value;Writes++;}
    }
    public void Mute(bool on){Muted=on;}
}
class Test {
    static void Expect(bool ok){if(!ok)throw new Exception("test failed");}
    static void TestRestore(){
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try{
            const string speakers="{0.0.0.00000000}.{aaaa1111-bbbb-cccc-dddd-eeeeeeeeeeee}";
            const string phones="headphones";
            var device=new FakeVolume{Current=95,Muted=true};
            Expect(SoundBackup.Read(dir,speakers)==null);
            // Recovery for old versions has no dependency on a saved value.
            var quick=new SoundBackup(speakers,20,false);
            Expect(quick.Apply(speakers,device)==20&&!device.Muted&&device.WasMutedAtWrite);
            new SoundBackup(speakers,37,false).Save(dir);
            new SoundBackup(speakers,90,true).Save(dir);
            var original=SoundBackup.Read(dir,speakers);
            Expect(original.Level==37&&!original.Muted&&SoundBackup.Read(dir,phones)==null);
            int writes=device.Writes;
            bool refused=false;
            try{original.Apply(phones,device);}catch(InvalidOperationException){refused=true;}
            Expect(refused&&device.Writes==writes);
            new SoundBackup(phones,0,true).Save(dir);
            Expect(SoundBackup.Read(dir,phones).Apply(phones,device)==0&&device.Muted);
            Expect(original.Apply(speakers,device)==37&&!device.Muted&&device.WasMutedAtWrite);
            original.Forget(dir);
            Expect(SoundBackup.Read(dir,speakers)==null&&SoundBackup.Read(dir,phones)!=null);
            new SoundBackup(phones,41,false).Save(dir);
            Expect(SoundBackup.Read(dir,phones).Level==41);
            Console.WriteLine("PASS: legacy unmute, saved volume, mute, restart, separate outputs and device swap.");
        }finally{Directory.Delete(dir,true);}
    }
    public static void Main(){
        TestRestore();
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".txt");
        try{
            Expect(Preferences.Load(file)==20);
            foreach(int i in new[]{0,1,22,84,100,38}){
                Preferences.Save(file,i);
                Expect(Preferences.Load(file)==i);
            }
            var device=new FakeVolume{Current=88};
            // Apply a saved target only after muting, then follow Windows without writing it back.
            Expect(VolumeSync.Update(device,true,28)==28&&device.WasMutedAtWrite&&device.Muted);
            device.Current=58;device.Muted=false;
            int observed=VolumeSync.Update(device,true);
            Expect(observed==58&&device.Muted&&device.Writes==1);
            Preferences.Save(file,observed);
            device.Current=94;
            Expect(VolumeSync.Update(device,true,Preferences.Load(file))==58&&device.Muted);
            device.Muted=false;
            Expect(VolumeSync.Update(device,false,19)==19&&!device.Muted);
            device.Current=0;
            Expect(VolumeSync.Update(device,false)==0&&device.Writes==3);
            device.Muted=true;
            Expect(VolumeSync.Update(device,false,45)==45&&device.Muted);
            for(int level=0;level<=100;level++)Expect(VolumeSync.Percent(level/100f)==level);
            Expect(VolumeSync.Percent(0.5799f)==58&&VolumeSync.Percent(0.285f)==29);
            Expect(VolumeSync.Decibels(0f)==-60&&VolumeSync.Decibels(1f)==0);
            Expect(VolumeSync.Decibels(0.5f)==-6&&VolumeSync.Decibels(0.1f)==-20);
            Console.WriteLine("PASS: bidirectional volume, mute, resume, zero level and peak scale.");
            File.WriteAllText(file,"999");
            Expect(Preferences.Load(file)==20);
        }finally{if(File.Exists(file))File.Delete(file);}
        var test=new DateTime(2027,1,1,0,1,0);
        Expect(Wake.ShouldResume(test,test,true,TimeSpan.Zero));
        Expect(Wake.ShouldResume(test.AddSeconds(2),test,false,TimeSpan.FromSeconds(62)));
        Expect(!Wake.ShouldResume(test.AddSeconds(-15),test,false,TimeSpan.FromSeconds(45)));
        Expect(!Wake.ShouldResume(test,test,false,TimeSpan.FromMilliseconds(250)));
        Expect(Wake.SignalResult(0)!=Wake.SignalResult(0.05f)&&Wake.SignalResult(-1)!=Wake.SignalResult(0));
        // Replay the reported case: on time, but no audio after waking.
        var target=new DateTime(2026,12,22,0,36,43);
        var resumed=target.AddSeconds(5);
        Expect(Wake.OnTime(resumed,target));
        var check=new SoundCheck(resumed);
        Expect(check.Due==resumed.AddSeconds(15)&&check.Attempt==1);
        Expect(!check.Passed(true,0,false)&&!check.Passed(true,-1,false));
        var end=check.Due.AddSeconds(2);
        Expect(check.Retry(end,true,0));
        Expect(check.Due==end.AddSeconds(15)&&check.Attempt==2);
        Expect(!check.Retry(check.Due.AddSeconds(2),true,0));
        Expect(!check.Passed(true,0,false)&&check.Passed(true,0.08f,false));
        Expect(!check.Passed(false,0.08f,false)&&!check.Passed(true,0.08f,true));
        check=new SoundCheck(resumed);
        Expect(!check.Retry(end,true,0.08f)&&!check.Retry(end,false,0));
        Expect(!check.Retry(end,true,-1)&&!check.Retry(resumed.AddSeconds(30),true,0));
        var silence=Wake.Silence();
        Expect(silence.Length==96044&&BitConverter.ToInt32(silence,40)==96000);
        for(int i=44;i<silence.Length;i++)Expect(silence[i]==0);
        Console.WriteLine("PASS: silent warmup, no signal, one retry only, mute and user input.");
        Expect(Wake.CanTrySound(resumed,target,false,true));
        Expect(!Wake.CanTrySound(resumed,target,false,false));
        Expect(!Wake.CanTrySound(target.AddMinutes(1),target,true,true));
        Expect(Wake.CanTrySound(resumed,target,true,false));
        var tone=Wake.Tone();
        var clip=new PcmClip(tone);
        Expect(clip.Frames==48000&&clip.Milliseconds==2000&&clip.Offset==44);
        int written=0,queued=0;
        for(int i=0;i<500&&written<clip.Frames;i++){
            queued=Math.Max(0,queued-240);
            int countFrames=clip.ToWrite(written,1073,queued);
            Expect(countFrames>=0&&queued+countFrames<=1073);
            written+=countFrames;queued+=countFrames;
        }
        Expect(written==48000&&clip.ToWrite(written,1073,0)==0);
        byte[] metadata=new byte[tone.Length+10];
        Array.Copy(tone,metadata,36);
        Array.Copy(System.Text.Encoding.ASCII.GetBytes("JUNK"),0,metadata,36,4);
        metadata[40]=1;
        Array.Copy(tone,36,metadata,46,tone.Length-36);
        Expect(new PcmClip(metadata).Offset==54);
        bool rejected=false;
        try{new PcmClip(new byte[44]);}catch(InvalidDataException){rejected=true;}
        Expect(rejected);
        Console.WriteLine("PASS: locked wake, PCM parsing and bounded audio buffer.");
        Expect(tone.Length==96044&&BitConverter.ToInt32(tone,24)==24000);
        for(int i=0;i<24000;i++)Expect(BitConverter.ToInt16(tone,44+2*i)==BitConverter.ToInt16(tone,48044+2*i));
        Expect(Math.Abs(BitConverter.ToInt16(tone,44+2*10000))>1000);
        Expect((Wake.TestTarget(test)-test).TotalSeconds==60);
        Expect(Wake.Stamp(test)=="2026-12-31T16:01:00Z");
        Expect(Wake.OnTime(test.AddSeconds(4),test));
        Expect(!Wake.OnTime(test.AddSeconds(55),test)&&!Wake.OnTime(test.AddMinutes(-1),test));
        Console.WriteLine("PASS: volume persistence, corrupt setting, UTC and wake window.");
        var c=CalendarData.Read(File.ReadAllBytes("ulan-batur.json"));
        int count=0,fridays=0,weekends=0;
        for(var d=new DateTime(2026,1,1);d<=c.End;d=d.AddDays(1)){
            var weekend=d.DayOfWeek==DayOfWeek.Saturday||d.DayOfWeek==DayOfWeek.Sunday;
            var friday=d.DayOfWeek==DayOfWeek.Friday;
            int[] plan=weekend?new int[]{}:friday?new[]{3,4}:new[]{2,3,4};
            if(weekend)weekends++;
            if(friday)fridays++;
            var now=d;
            foreach(int idx in plan){
                var next=c.Next(now,_=>false);
                Expect(next.At.Date==d&&next.Index==idx);
                Expect(next.At.ToString("HH:mm")==c.days[CalendarData.Key(d)][idx]);
                Expect(next.Wake==next.At.AddMinutes(-2));
                Expect(!next.Due(next.At.AddSeconds(-1))&&next.Due(next.At)&&!next.Due(next.At.AddSeconds(11)));
                var duplicate=c.Next(next.At,id=>id==next.Id);
                Expect(duplicate==null||duplicate.Id!=next.Id);
                now=next.At.AddMinutes(7);
                count++;
            }
            var future=c.Next(now,_=>false);
            Expect(future==null||future.At.Date>d);
        }
        Console.WriteLine("PASS: "+c.days.Count+" days, "+count+" broadcasts, "+fridays+" Friday noons blocked and "+weekends+" silent weekend days.");
    }
}
