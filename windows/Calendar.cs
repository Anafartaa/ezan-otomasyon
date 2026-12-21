using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

[DataContract]
public class CalendarData {
    [DataMember] public string id;
    [DataMember] public Dictionary<string,string[]> days;
    [DataMember] public string checkedMonth;
    public static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
    public static DateTime Now { get { return DateTime.UtcNow.AddHours(8); } }
    public static string Key(DateTime d) { return d.ToString("yyyy-MM-dd",Invariant); }
    public static readonly string[] Names={"İmsak","Güneş","Öğle","İkindi","Akşam","Yatsı"};
    public static bool Allowed(DateTime d,int i) {
        int w=(int)d.DayOfWeek;
        return w>=1 && w<=5 && (i==3 || i==4 || (i==2 && w<5));
    }
    public static CalendarData Read(byte[] bytes) {
        var settings=new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat=true, MaxItemsInObjectGraph=500000 };
        var codec=new DataContractJsonSerializer(typeof(CalendarData),settings);
        CalendarData c;
        using(var ms=new MemoryStream(bytes)) c=(CalendarData)codec.ReadObject(ms);
        if(c.id!="15534" || c.days.Count<730 || c.days.Count>40000) throw new InvalidDataException();
        var day=new DateTime(2026,1,1);
        for(int k=0;k<c.days.Count;k++,day=day.AddDays(1)) {
            string[] row;
            if(!c.days.TryGetValue(Key(day),out row)||row.Length!=6)throw new InvalidDataException();
            TimeSpan prev=TimeSpan.Zero;
            foreach(var time in row) {
                TimeSpan value;
                if(!TimeSpan.TryParseExact(time,@"hh\:mm",Invariant,out value)||value<=prev||value.TotalHours>=24)throw new InvalidDataException();
                prev=value;
            }
        }
        return c;
    }
    public DateTime End {get{return new DateTime(2026,1,1).AddDays(days.Count-1);}}
    public Slot Next(DateTime now, Func<string,bool> already) {
        for(var d=now.Date;d<=End && d<=now.Date.AddDays(7);d=d.AddDays(1)) {
            string[] row;
            if(!days.TryGetValue(Key(d),out row))return null;
            for(int i=2;i<=4;i++){
                if(!Allowed(d,i))continue;
                var slot=new Slot { Index=i, At=d+TimeSpan.ParseExact(row[i],@"hh\:mm",Invariant) };
                if(slot.At.AddSeconds(10)>now&&!already(slot.Id))return slot;
            }
        }
        return null;
    }
}
public class Slot {
    public int Index;
    public DateTime At;
    public string Id {get{return CalendarData.Key(At)+"-"+Index;}}
    public DateTime Wake {get{return At.AddMinutes(-2);}}
    public bool Due(DateTime now) {
        return CalendarData.Allowed(now,Index)&&now>=At&&now<At.AddSeconds(10);
    }
}
