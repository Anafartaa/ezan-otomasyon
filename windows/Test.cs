using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
class Test {
    static void Expect(bool ok){if(!ok)throw new Exception("test failed");}
    public static void Main(){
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
