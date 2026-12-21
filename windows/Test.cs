using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
class Test {
    static void Expect(bool ok){if(!ok)throw new Exception("test failed");}
    public static void Main(){
        var file=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".txt");
        try{
            Expect(Preferences.Load(file)==20);
            foreach(int i in new[]{1,22,84,100,38}){
                Preferences.Save(file,i);
                Expect(Preferences.Load(file)==i);
            }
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
        var tone=Wake.Tone();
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
