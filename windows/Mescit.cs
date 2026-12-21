using System;
using System.IO;
using System.Net;
using System.Threading;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Globalization;
using System.Threading.Tasks;

class Mescit : Form {
    static readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MescitUB");
    static string FileIn(string name){return Path.Combine(dir,name);}
    static byte[] Resource(string name){
        using(var st=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(var m=new MemoryStream()){st.CopyTo(m);return m.ToArray();}
    }
    static readonly CultureInfo turkish=CultureInfo.GetCultureInfo("tr-TR");
    static readonly Color green=Color.FromArgb(8,107,92),ink=Color.FromArgb(22,54,52);
    readonly System.Windows.Forms.Timer pulse=new System.Windows.Forms.Timer{Interval=250};
    Label clock,summary,info,status,events,volumeText;
    Button start,sleep,trial,settings,audible;
    bool soundRequested,testing;
    Button immediate,lockButton;
    bool lockTest,locked,registered,lockKnown,wakeInputOk;
    string LockState {get{return !lockKnown?"kilit durumu bilinmiyor":locked?"ekran kilitli":"ekran açık";}}
    PcmClip recording;
    MediaStream stream;
    DateTime lastPulse, testStart;
    string testFile;
    float maximumPeak;
    bool mutedDuringPlayback,displayHeld;
    SoundCheck soundCheck;
    string warmFile;
    DateTime warmFor;
    bool warmOpen;
    bool CanTestNow(){
        return active&&volume.Value>0&&!testing&&!asleep&&playing==null&&toneAt==DateTime.MinValue&&probe==DateTime.MinValue&&next!=null&&next.At>CalendarData.Now.AddSeconds(45);
    }
    void TestWhileLocked(){
        if(!CanTestNow()||next.At<=CalendarData.Now.AddSeconds(75))return;
        string prompt="Amfiyi ayırın ve kulaklık takın. Windows şimdi ekranı kilitleyecek. Oturumu açmak için PIN veya parolanızı bildiğinizden emin olun.\n\nBilgisayar uyumadan 15 saniye sonra iki bip denenecek. 20 saniye bekleyip kilidi açın. Devam edilsin mi?";
        if(MessageBox.Show(this,prompt,"Kilit testi",MessageBoxButtons.YesNo,MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        if(!CanTestNow()||next.At<=CalendarData.Now.AddSeconds(75))return;
        if(!registered)registered=Native.WTSRegisterSessionNotification(Handle,0);
        if(!registered||!Native.LockWorkStation()){
            Log("Windows kilit testini başlatamadı. Otomasyon uyanık bekliyor.");return;
        }
        cycling=false;lockTest=true;toneAt=CalendarData.Now.AddSeconds(15);
        Log("Kilit testi başladı. Uyku kullanılmıyor. İki bip için 15 saniye bekleyin.");
    }
    void ImmediateTest(){
        if(!CanTestNow())return;
        if(MessageBox.Show("Şimdi iki kısa bip duyulacak. Amfiyi ayırıp kulaklık takın. Devam edilsin mi?","Ses testi",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        if(CanTestNow()){
            cycling=false; soundCheck=null; toneAt=CalendarData.Now;
            Log("Uyanıkken ses kontrolü başlıyor.");
        }
    }
    DateTime toneAt=DateTime.MinValue;
    TrackBar volume;
    Label meterText;
    Panel meterFill;
    bool readingVolume;
    readonly System.Windows.Forms.Timer monitor=new System.Windows.Forms.Timer{Interval=80};
    IntPtr timer;
    CalendarData calendar;
    Slot next,playing;
    Output output;
    bool active,mediaOpen,armed,holding,cycling,updating,inTick,passed;
    DateTime wakeAt=DateTime.MinValue,probe=DateTime.MinValue,checkAt=DateTime.MinValue,lastCheck=DateTime.MinValue;
    uint input;
    string wav;
    int length;
    DateTime suspendedFor=DateTime.MinValue, retryAudioUntil=DateTime.MinValue;
    bool asleep,waitingForAudio;
    bool hasWakeTask;
    Label power;
    DateTime checkPower=DateTime.MinValue;
    int policy=-1;
    static string VolumeFile {get{return FileIn("ses.txt");}}
    void ShowLevel(){
        volumeText.Text=(active?"Windows sesi":"Kayıtlı ses")+"   %"+volume.Value;
        volumeText.ForeColor=volume.Value==0?Color.Firebrick:ink;
    }
    void StoreLevel(){
        try{Preferences.Save(VolumeFile,volume.Value);}
        catch(Exception){Log("Ses seviyesi kaydedilemedi. Klasör izinlerini kontrol edin.");}
    }
    void ReadLevel(int level){
        if(volume.Value==level)return;
        readingVolume=true;
        try{volume.Value=level;}finally{readingVolume=false;}
        ShowLevel();StoreLevel();
    }
    void SetVolume(){
        if(readingVolume)return;
        ShowLevel();
        if(active&&!asleep&&!waitingForAudio){
            try{
                int actual=VolumeSync.Update(output,playing==null&&!testing,volume.Value);
                if(actual!=volume.Value){ReadLevel(actual);return;}
            }catch(Exception e){Stop("Ses seviyesi uygulanamadı. "+e.Message);return;}
        }
        StoreLevel();
    }
    void ShowMeter(string text,int db=-60){
        meterText.Text=text;
        meterFill.Width=(meterFill.Parent.ClientSize.Width*(db+60))/60;
    }
    void MonitorAudio(){
        if(!active||asleep||waitingForAudio||inTick)return;
        try{
            bool idle=playing==null&&!testing;
            ReadLevel(VolumeSync.Update(output,idle));
            if(idle){
                ShowMeter(volume.Value==0?"%0 • Yayın sessiz":"Çıkış sessizde");
                return;
            }
            float peak=output.Peak();
            bool muted=output.Muted||volume.Value==0;
            if(muted)mutedDuringPlayback=true;
            else maximumPeak=Math.Max(maximumPeak,peak);
            if(muted)ShowMeter("Çıkış sessizde");
            else if(peak<0)ShowMeter("Ölçüm yok");
            else if(peak==0)ShowMeter("Sinyal yok");
            else{
                int db=VolumeSync.Decibels(peak);
                ShowMeter("Sinyal   "+(db==-60?"≤ ":"")+db+" dBFS",db);
            }
        }catch(Exception e){
            if(playing==null&&!testing&&CalendarData.Now<retryAudioUntil){waitingForAudio=true;return;}
            Stop("Windows sesi okunamadı. "+e.Message);
        }
    }
    void CheckPower(){
        policy=Wake.Policy();
        settings.Text=(policy==0||policy==2)?"Uyandırmayı aç":"Güç ayarları";
        checkPower=DateTime.UtcNow.AddSeconds(5);
        power.Text=!Native.AC?"Uyku testi için laptopu prize takın.":
            policy==0||policy==2?"Uyandırma kapalı veya yalnızca önemli olaylara izin var.":
            policy==1?"Prize takılı · Uyandırma zamanlayıcıları açık":"Uyandırma izni okunamadı. Sessiz testi kullanın.";
    }
    Label TextAt(string text,int x,int y,int w,int h,int size,bool bold=false){
        var l=new Label{Text=text,ForeColor=ink,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft};
        l.SetBounds(x,y,w,h);Controls.Add(l);return l;
    }
    Button AddButton(string title,int x,int w,EventHandler fn){
        var b=new Button{Text=title,BackColor=green,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold)};
        b.FlatAppearance.BorderSize=0;b.SetBounds(x,350,w,44);b.Click+=fn;Controls.Add(b);return b;
    }
    public Mescit(){
        Directory.CreateDirectory(dir);
        Text="Mescit 2.7  •  Ulan Batur  •  Windows 10 / 11";BackColor=Color.FromArgb(241,247,245);
        Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        ClientSize=new Size(670,616);StartPosition=FormStartPosition.CenterScreen;
        TextAt("ULAN BATUR    /    MESCİT",24,16,310,34,12,true).ForeColor=green;
        clock=TextAt("",325,16,330,34,12,true);clock.TextAlign=ContentAlignment.MiddleRight;
        summary=TextAt("",24,58,622,58,16,true);summary.BackColor=green;summary.ForeColor=Color.White;
        status=TextAt("",24,119,624,44,11,true);
        TextAt("Pazartesi – Perşembe     Öğle, ikindi ve akşam\nCuma                                 Yalnızca ikindi ve akşam\nCumartesi ve Pazar         Yayın yok",24,167,462,86,11);
        lockButton=AddButton("Kilit testi · 15 sn",496,150,(s,e)=>TestWhileLocked());
        lockButton.Top=196;lockButton.Enabled=false;
        info=TextAt("",24,251,624,30,10);
        int savedLevel=Preferences.Load(VolumeFile);
        volumeText=TextAt("",24,282,180,32,11,true);
        volume=new TrackBar{Minimum=0,Maximum=100,Value=savedLevel,TickStyle=TickStyle.None,AutoSize=false};
        volume.SetBounds(208,284,430,30);volume.ValueChanged+=(s,e)=>SetVolume();Controls.Add(volume);
        ShowLevel();
        meterText=TextAt("Eşitleme kapalı",24,313,180,26,10);
        var meter=new Panel{BackColor=Color.FromArgb(213,229,225)};
        meter.SetBounds(220,321,406,10);Controls.Add(meter);
        meterFill=new Panel{BackColor=green};meterFill.SetBounds(0,0,0,10);meter.Controls.Add(meterFill);
        monitor.Tick+=(s,e)=>MonitorAudio();
        start=AddButton("Başlat ve sessize al",24,178,(s,e)=>{if(active)Stop("Durduruldu. Ses kapalı kaldı. Amfiyi ayırdıktan sonra Ayarları geri al’ı seçebilirsiniz.");else StartSystem();});
        sleep=AddButton("Uykuya geç",210,120,(s,e)=>EnterSleep(false));
        trial=AddButton("Sessiz test · 1 dk",338,150,(s,e)=>EnterSleep(true));
        audible=AddButton("Sesli test · 1 dk",496,150,(s,e)=>EnterSleep(true,true));
        sleep.Enabled=audible.Enabled=trial.Enabled=false;
        power=TextAt("",24,404,462,47,10,true);
        settings=AddButton("Güç ayarları",495,151,(s,e)=>{
            CheckPower();
            if(policy==0||policy==2){
                string prompt="Etkin güç planında yalnızca prize takılıyken uyandırma zamanlayıcıları açılsın mı? Bu kalıcı ayar diğer uygulamaların da bilgisayarı uyandırmasına izin verir. Pil ayarına dokunulmaz. Önceki ayar: "+(policy==0?"Devre dışı":"Yalnızca önemli zamanlayıcılar")+".";
                if(MessageBox.Show(prompt,"Windows güç ayarı",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                try{
                    if(Wake.EnablePluggedInTimers(dir)){CheckPower();Log("Uyandırma izni açıldı. Sessiz uyku testi ile kontrol edin.");return;}
                }catch{}
                Log("Windows ayarın değişmesine izin vermedi. Güç Seçenekleri’ni kontrol edin.");
            }
            try{System.Diagnostics.Process.Start(Path.Combine(Environment.SystemDirectory,"control.exe"),"powercfg.cpl,,3");}
            catch{Log("Denetim Masası üzerinden Güç Seçenekleri’ni açın.");}
        });
        settings.Top=405;
        immediate=AddButton("Şimdi ses dene",24,178,(s,e)=>ImmediateTest());
        immediate.Top=463;immediate.Enabled=false;
        var history=AddButton("Geçmişi aç",210,120,(s,e)=>{
            try{
                var path=FileIn("gecmis.txt");
                if(File.Exists(path))System.Diagnostics.Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+path+"\"");
                else Log("Henüz geçmiş yok.");
            }catch{Log("Geçmiş dosyası açılamadı.");}
        });
        history.Top=463;
        var restore=AddButton("Ayarları geri al",338,150,(s,e)=>RestoreSettings(false));
        restore.Top=463;
        var unmute=AddButton("Sesi aç · %20",496,150,(s,e)=>RestoreSettings(true));
        unmute.Top=463;unmute.BackColor=Color.FromArgb(34,83,110);
        events=TextAt("Testten sonra ses gelmiyorsa amfiyi ayırın ve Sesi aç · %20 düğmesini seçin.",24,518,622,82,10);
        events.BackColor=Color.White;events.Padding=new Padding(10,0,10,0);
        wav=FileIn("ezan-"+Guid.NewGuid().ToString("N")+".wav");
        recording=new PcmClip(Resource("ezan.wav"));
        File.WriteAllBytes(wav,recording.Bytes);
        length=recording.Milliseconds;
        if(length<1000||length>600000)throw new InvalidDataException("Kayıt süresi geçersiz.");
        calendar=CalendarData.Read(Resource("calendar.json"));
        try{
            var saved=CalendarData.Read(File.ReadAllBytes(FileIn("vakitler.json")));
            if(saved.End>=calendar.End)calendar=saved;
        }catch{}
        timer=Native.CreateWaitableTimer(IntPtr.Zero,false,null);
        CheckPower();
        Shown+=(s,e)=>{registered=Native.WTSRegisterSessionNotification(Handle,0);};
        FormClosing+=(s,e)=>{if(registered)Native.WTSUnRegisterSessionNotification(Handle);pulse.Stop();Stop("Kapatıldı.");if(timer!=IntPtr.Zero)Native.CloseHandle(timer);try{File.Delete(wav);}catch{}};
        pulse.Tick+=(s,e)=>Tick();pulse.Start();
    }
    void Log(string text){
        string line=CalendarData.Now.ToString("dd.MM HH:mm:ss")+"   "+text;
        events.Text=line;
        try{File.AppendAllText(FileIn("gecmis.txt"),line+Environment.NewLine);}catch{}
    }
    async void Sync(){
        if(updating)return;
        updating=true;checkAt=DateTime.UtcNow.AddHours(6);
        try{
            byte[] bytes=await Task.Run(()=>{
                var q=(HttpWebRequest)WebRequest.Create("https://raw.githubusercontent.com/Anafartaa/ezan-otomasyon/main/ulan-batur.json");
                q.Timeout=15000;q.ReadWriteTimeout=15000;q.AllowAutoRedirect=false;
                using(var r=q.GetResponse())using(var st=r.GetResponseStream())using(var m=new MemoryStream()){
                    byte[] buf=new byte[8192];int n;
                    while((n=st.Read(buf,0,buf.Length))>0){m.Write(buf,0,n);if(m.Length>4000000)throw new InvalidDataException();}
                    return m.ToArray();
                }
            });
            var incoming=CalendarData.Read(bytes);
            if(incoming.End<calendar.End)throw new InvalidDataException();
            File.WriteAllBytes(FileIn("vakitler.tmp"),bytes);
            if(File.Exists(FileIn("vakitler.json")))File.Replace(FileIn("vakitler.tmp"),FileIn("vakitler.json"),null);
            else File.Move(FileIn("vakitler.tmp"),FileIn("vakitler.json"));
            calendar=incoming;lastCheck=CalendarData.Now;
        }catch{checkAt=DateTime.UtcNow.AddHours(1);lastCheck=DateTime.MinValue;}
        finally{updating=false;}
    }
    void Hold(bool on,bool display=false){
        if(holding==on&&displayHeld==display)return;
        uint request=0x80000000u|(on?1u:0u)|(display?2u:0u);
        if(Native.SetThreadExecutionState(request)==0&&on)throw new Exception("Windows uyanık tutulamadı.");
        holding=on;displayHeld=display;
    }
    void RestoreSettings(bool quick){
        // Stop all scheduled and live activity before offering to unmute.
        Stop("Otomasyon kapalı. Windows sesini açmadan önce amfiyi ayırın.");
        string result;
        try{
            string id;
            using(var outputNow=new Output())id=outputNow.Id;
            SoundBackup saved=quick?null:SoundBackup.Read(dir,id);
            var target=saved??new SoundBackup(id,20,false);
            string note=(!quick&&saved==null)?"Bu çıkışın eski ayarı kayıtlı değil.\n":"";
            string state=target.Muted?"sessizde":"açık";
            string prompt="Otomasyon durdu. Önce amfi/AUX kablosunu çıkarın ve diğer sesli uygulamaları kapatın.\n\n"+note+
                "Windows ses düzeyi %"+target.Level+" olsun ve çıkış "+(target.Muted?"sessize alınsın mı?":"açılsın mı?");
            if(MessageBox.Show(this,prompt,quick?"Sesi aç":"Ayarları geri al",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            using(var current=new Output()){
                int level=target.Apply(current.Id,current);
                result="Windows sesi %"+level+" • "+state+". Otomasyon kapalı.";
                if(target.Muted||level==0)result+=" Ses için Sesi aç · %20’yi seçin.";
            }
            if(saved!=null)try{saved.Forget(dir);}catch{result+=" Yedek dosyası silinemedi.";}
        }catch(Exception e){
            result="Ses ayarlanamadı. "+e.Message+" Windows Ayarlar → Sistem → Ses bölümünü kontrol edin.";
        }
        Log(result);
        if(quick)return;
        try{
            string path;
            int old=Wake.SavedPolicy(dir,out path);
            if(old<0||Wake.Policy()!=1)return;
            string powerPrompt="Mescit’in bu güç planında açtığı prize takılı uyandırma izni de geri alınsın mı?\nÖnceki seçim: "+
                (old==0?"Devre dışı":"Yalnızca önemli zamanlayıcılar")+".";
            if(MessageBox.Show(this,powerPrompt,"Güç ayarı",MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            bool ok=Wake.RestorePolicy(dir,path,old);
            CheckPower();Log(result+(ok?" Uyandırma ayarı geri alındı.":" Güç ayarını Windows’tan kontrol edin."));
        }catch{Log(result+" Güç ayarını Windows’tan kontrol edin.");}
    }
    void StartSystem(){
        try{
            if(!calendar.days.ContainsKey(CalendarData.Key(CalendarData.Now)))throw new Exception("Bugünün Diyanet takvimi yok.");
            var original=new Output(true);
            try{new SoundBackup(original.Id,original.Level,original.Muted).Save(dir);}
            catch{original.Dispose();throw;}
            output=original;ReadLevel(VolumeSync.Update(output,true,volume.Value));
            active=true;passed=false;Hold(true);ShowLevel();monitor.Start();start.Text="Yayını durdur";start.BackColor=Color.Firebrick;
            Log("Otomasyon açık. Varsayılan çıkış sessize alındı.");Tick();
        }catch(Exception e){Stop("Başlatılamadı. "+e.Message);}
    }
    void MuteOtherOutput(Output other){
        try{
            if(!other.Muted)new SoundBackup(other.Id,other.Level,false).Save(dir);
        }finally{other.Mute(true);}
    }
    void RefreshOutput(){
        // An endpoint may survive resume with the same ID but an invalid meter.
        var replacement=new Output(true);
        try{
            if(replacement.Id!=output.Id){
                MuteOtherOutput(replacement);
                throw new InvalidOperationException("Ses çıkışı değişti. AUX bağlantısını kontrol edin.");
            }
            // Restore the last level only after the original output has returned.
            ReadLevel(VolumeSync.Update(replacement,true,waitingForAudio?(int?)volume.Value:null));
        }catch{replacement.Dispose();throw;}
        output.Dispose();output=replacement;
        waitingForAudio=false;
    }
    void EndWarmup(){
        if(warmOpen)try{Native.Media("close hazirlik");}catch{}
        warmOpen=false;
        if(warmFile!=null){try{File.Delete(warmFile);}catch{} warmFile=null;}
    }
    void Warmup(DateTime target,DateTime now){
        // Feed only digital silence to the driver while Windows remains muted.
        if(now>=target.AddMilliseconds(-400)){EndWarmup();return;}
        if(warmFor==target||now<target.AddSeconds(-2.5))return;
        EndWarmup();
        warmFor=target;
        RefreshOutput();
        warmFile=FileIn("hazirlik-"+Guid.NewGuid().ToString("N")+".wav");
        try{
            File.WriteAllBytes(warmFile,Wake.Silence());
            Native.Media("open \""+warmFile+"\" type waveaudio alias hazirlik");
            warmOpen=true;
            Native.Media("play hazirlik from 0");
            Log("Ses sürücüsü sessiz veriyle hazırlanıyor.");
        }catch(Exception e){EndWarmup();Log("Ses hazırlığı yapılamadı. "+e.Message);}
    }
    void Quiet(){
        EndWarmup();
        if(output!=null)try{output.Mute(true);}catch{try{using(var device=new Output()){if(device.Id!=output.Id)MuteOtherOutput(device);else device.Mute(true);}}catch{}}
        if(stream!=null){stream.Close();stream=null;}
        if(mediaOpen)try{Native.Media("close ezan");}catch{}
        mediaOpen=false;playing=null;testing=false;
        if(testFile!=null){try{File.Delete(testFile);}catch{} testFile=null;}
    }
    void Stop(string message){
        monitor.Stop();lockButton.Enabled=lockTest=immediate.Enabled=false;soundCheck=null;active=false;ShowLevel();ShowMeter("Eşitleme kapalı");cycling=false;probe=toneAt=DateTime.MinValue;soundRequested=false;
        Quiet();if(output!=null){output.Dispose();output=null;}
        Wake.Remove();asleep=false;waitingForAudio=false;retryAudioUntil=DateTime.MinValue;
        if(timer!=IntPtr.Zero)Native.CancelWaitableTimer(timer);armed=false;wakeAt=DateTime.MinValue;Hold(false);
        start.Text="Başlat ve sessize al";start.BackColor=green;
        sleep.Enabled=audible.Enabled=trial.Enabled=false;volume.Enabled=true;Log(message);
    }
    void PrepareAudio(PcmClip clip){
        try{
            stream=new MediaStream(clip,output.Id);
            stream.WaitReady();
        }catch(Exception e){
            if(stream!=null){stream.Close();stream=null;}
            // A fallback is safe only before the first sample has been played.
            Log("WASAPI başlatılamadı ("+e.HResult.ToString("X8")+"). Windows WAV oynatıcısı deneniyor.");
            string path=wav;
            if(clip!=recording){
                testFile=FileIn("test-"+Guid.NewGuid().ToString("N")+".wav");
                File.WriteAllBytes(testFile,clip.Bytes);path=testFile;
            }
            Native.Media("open \""+path+"\" type waveaudio alias ezan");
            mediaOpen=true;
            Native.Media("set ezan time format milliseconds");
        }
        using(var current=new Output()){
            if(current.Id!=output.Id)throw new InvalidOperationException("Ses çıkışı değişti. AUX bağlantısını kontrol edin.");
        }
    }
    void StartAudio(){
        maximumPeak=-1;mutedDuringPlayback=false;
        output.Mute(false);
        if(stream!=null)stream.Play();
        else if(testing)Native.Media("play ezan from 0");
        else Native.Media("play ezan from 0 notify",Handle);
        Log((stream!=null?"WASAPI medya":"Windows WAV")+" • "+LockState+" • Windows sesi %"+volume.Value);
    }
    bool AudioEnded(){
        if(stream==null)return Native.Media("status ezan mode")=="stopped";
        if(!stream.Done)return false;
        if(stream.Failure!=null)throw new InvalidOperationException("Windows ses akışı kesildi ("+stream.Failure.HResult.ToString("X8")+").");
        return true;
    }
    bool WasPlayed(string id){return File.Exists(FileIn(id+".played"));}
    void Play(Slot s){
        EndWarmup();RefreshOutput();
        if(!s.Due(CalendarData.Now)||WasPlayed(s.Id)){Quiet();return;}
        if(volume.Value==0){
            Quiet();cycling=passed=false;
            using(File.Create(FileIn(s.Id+".played"))){}
            Log("Ses %0 olduğu için bu vakit sessiz geçildi.");return;
        }
        PrepareAudio(recording);
        if(!s.Due(CalendarData.Now)){Quiet();Log("Vakit geçti. Geç yayın yapılmadı.");return;}
        playing=s;StartAudio();
        using(File.Create(FileIn(s.Id+".played"))){}
        Log(CalendarData.Names[s.Index]+" ezanı başladı. Windows sesi %"+volume.Value);
    }
    void Finish(){
        Quiet();volume.Enabled=true;Hold(true);
        if(!Wake.Signal(maximumPeak)||mutedDuringPlayback)cycling=passed=false;
        Log("Yayın bitti. "+Wake.SignalResult(maximumPeak)+" Çıkış sessizde."+
            (!passed?" Uyanık bekleme açık.":""));
        if(cycling)checkAt=DateTime.UtcNow;
    }
    void SetWake(DateTime when){
        if(when==wakeAt)return;
        if(timer!=IntPtr.Zero)Native.CancelWaitableTimer(timer);
        wakeAt=when;
        armed=timer!=IntPtr.Zero&&when>CalendarData.Now&&Native.Arm(timer,when);
    }
    void AwakeOnly(string reason){
        Wake.Remove();
        if(timer!=IntPtr.Zero)Native.CancelWaitableTimer(timer);
        asleep=cycling=passed=false;
        probe=toneAt=wakeAt=DateTime.MinValue;soundRequested=false;armed=false;
        Hold(true);Log(reason+" Uyanık bekleme açık.");
    }
    void Suspend(){
        CheckPower();
        if(!Native.AC||policy==0||policy==2){
            AwakeOnly("Güç ayarlarında prize takılı uyandırmayı etkinleştirin.");return;
        }
        hasWakeTask=false;
        try{Wake.Register(wakeAt);hasWakeTask=true;}
        catch(Exception e){Log("Yedek Windows görevi oluşturulamadı. "+e.Message);}
        if(!armed&&!hasWakeTask){AwakeOnly("Uyandırıcı kurulamadı.");return;}
        if(wakeAt<=CalendarData.Now.AddSeconds(15)){AwakeOnly("Vakit çok yakın.");return;}
        Log((probe!=DateTime.MinValue?(soundRequested?"Sesli test":"Sessiz test"):"Uyku")+" • "+wakeAt.ToString("dd.MM HH:mm:ss")+
            " • "+(armed?"Windows zamanlayıcısı ":"")+(hasWakeTask?"Görev Zamanlayıcı":""));
        suspendedFor=wakeAt;lastPulse=CalendarData.Now;asleep=true;Hold(false);
        try{
            if(!Application.SetSuspendState(PowerState.Suspend,false,false)){
                AwakeOnly("Windows uyku isteğini kabul etmedi.");return;
            }
        }finally{if(active)Hold(true,soundCheck!=null);}
    }
    void PlayTest(){
        toneAt=DateTime.MinValue;
        EndWarmup();RefreshOutput();
        if(volume.Value==0){
            soundCheck=null;lockTest=false;passed=false;volume.Enabled=true;Hold(true);
            Log("Ses %0. Test için sesi yükseltin.");return;
        }
        PrepareAudio(new PcmClip(Wake.Tone()));
        testing=true;testStart=CalendarData.Now;
        Log((lockTest?"Kilit testi":"Ses testi")+" • İki bip"+(soundCheck==null?"":" • Deneme "+soundCheck.Attempt));
        StartAudio();
    }
    void FinishTest(){
        Quiet();
        Log("Test bitti. "+Wake.SignalResult(maximumPeak)+" Tepe "+maximumPeak.ToString("0.000000",CultureInfo.InvariantCulture)+
            (mutedDuringPlayback?" • Test sırasında ses kapandı.":"")+" Çıkış sessizde.");
        if(lockTest){
            lockTest=false;
            bool measured=locked&&!mutedDuringPlayback&&Wake.Signal(maximumPeak);
            Log(measured?"Kilitliyken sinyal ölçüldü. İki bipi duyduysanız Win + L ile kilitli bırakabilirsiniz.":
                "Kilitliyken ses doğrulanamadı. Geçmişi açın.");
            if(!measured)passed=false;
        }else if(soundCheck!=null){
            bool unchanged=wakeInputOk&&SameInput();
            if(!mutedDuringPlayback&&soundCheck.Retry(CalendarData.Now,unchanged,maximumPeak)){
                toneAt=soundCheck.Due;
                Log("Sinyal yok. 15 saniye sonra iki bip bir kez daha denenecek.");
                return;
            }
            passed=soundCheck.Passed(unchanged,maximumPeak,mutedDuringPlayback);
            soundCheck=null;Hold(true);
            Log(passed?"Uyandı ve sinyal ölçüldü. İki bipi duyduysanız Uykuya geç’i seçin.":
                (unchanged?"Uyanma var, ses doğrulanamadı.":"Test sırasında klavye veya fare kullanıldı.")+" Uyanık bekleme açık.");
        }else if(!Wake.Signal(maximumPeak)||mutedDuringPlayback)passed=false;
        volume.Enabled=true;
    }
    void EnterSleep(bool test,bool sound=false){
        if(!active||testing||asleep||toneAt!=DateTime.MinValue||playing!=null||!Native.AC||next==null||(!test&&!passed))return;
        string text=test?"Laptop 1 dakika sonra uyanacak şekilde ayarlanır. Test boyunca bilgisayara dokunmayın. Bu testte ses çalmaz.":"Kilit ekranında iki bipi gerçekten duydunuz mu? Duymadıysanız Hayır’ı seçin. Evet ile laptop her yayından 2 dakika önce uyanıp yayın bitince yeniden uyuyacak. Önce çalışmalarınızı kaydedin.";
        if(sound)text="Amfiyi ayırıp kulaklık takın. Laptop 1 dakika sonra uyanacak. 15 saniye sonra iki bip denenecek. Sinyal yoksa bir kez daha denenecek. Uyandıktan sonra 45 saniye Enter’a basmayın ve fareye dokunmayın.";
        if(MessageBox.Show(text+"\nWindows’a tek kullanımlık uyandırma görevi de eklenecek. Devam edilsin mi?","Mescit",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        try{
            var now=CalendarData.Now;
            if(!active||((sound||!test)&&volume.Value==0)||next==null||next.Wake<=now.AddMinutes(test?2:0.5)||playing!=null||!Native.AC)return;
            soundRequested=test&&sound;
            if(test){passed=false;probe=Wake.TestTarget(now);soundCheck=null;}
            wakeAt=DateTime.MinValue;SetWake(test?probe:next.Wake);
            input=Native.Input();cycling=!test;Suspend();
        }catch(Exception e){AwakeOnly(e.Message);}
    }
    bool SameInput(){
        try{return Native.Input()==input;}catch{return false;}
    }
    void Resume(){
        if(!asleep&&soundCheck!=null)return;
        Hold(true);
        var now=CalendarData.Now;
        retryAudioUntil=now.AddSeconds(35);waitingForAudio=true;
        if(!asleep)return;
        asleep=false;
        Wake.Remove();
        if(timer!=IntPtr.Zero)Native.CancelWaitableTimer(timer);
        var elapsed=(now-suspendedFor).TotalSeconds;
        bool ok=Wake.OnTime(now,suspendedFor)&&SameInput();
        if(probe!=DateTime.MinValue){
            passed=false;
            wakeInputOk=ok;
            if(soundRequested&&Wake.CanTrySound(now,suspendedFor,ok,locked)){
                Hold(true,true);
                soundCheck=new SoundCheck(now);toneAt=soundCheck.Due;volume.Enabled=false;
                Log("Uyandı. 15 saniye sonra iki bip denenecek. Klavye ve fareye dokunmayın.");
            }else Log(ok?"Zamanında uyandı. Otomatik uyku için sesli testi de yapın.":
                "Otomatik uyanma doğrulanamadı. Bilgisayar uyanık bekleyecek.");
            soundRequested=false;probe=DateTime.MinValue;cycling=false;
        }else{
            cycling=passed&&elapsed>=-5&&elapsed<120;
            if(!cycling)passed=false;
            try{input=Native.Input();}catch{cycling=false;}
            Log(cycling?"Zamanında uyandı. Vakit bekleniyor.":"Uyanma plan dışı. Uyanık bekleme açık.");
        }
        wakeAt=DateTime.MinValue;checkAt=DateTime.UtcNow;armed=false;
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg==0x2B1&&(m.WParam.ToInt32()==7||m.WParam.ToInt32()==8)){
            lockKnown=true;locked=m.WParam.ToInt32()==7;
            if(active){
                if(locked)Log("Windows ekranı kilitlendi. Otomasyon açık.");
                else{
                    string lastEvent=events.Text;
                    Log("Windows kilidi açıldı.");
                    events.Text=lastEvent;
                }
                if(!locked&&lockTest&&playing==null){
                    lockTest=false;toneAt=DateTime.MinValue;Quiet();
                    Log("Kilit erken açıldı. Kilit testi iptal edildi.");
                }
            }
        }
        if(!active)return;
        try{
            if(m.Msg==0x3B9&&playing!=null&&stream==null){if(m.WParam.ToInt32()==1)Finish();else Stop("Windows ses yayını kesildi. Ses aygıtını kontrol edin.");}
            if(m.Msg==0x218 && m.WParam.ToInt32()==4){
                lockTest=false;toneAt=DateTime.MinValue;soundCheck=null;Quiet();volume.Enabled=true;
            }
            if(m.Msg==0x218 && (m.WParam.ToInt32()==18||(m.WParam.ToInt32()==7&&asleep)))Resume();
        }catch(Exception e){Stop(e.Message);}
    }
    void Tick(){
        if(inTick)return;
        inTick=true;
        try{
            DateTime now=CalendarData.Now;
            if(DateTime.UtcNow>=checkPower)CheckPower();
            if(DateTime.UtcNow>=checkAt&&playing==null)Sync();
            clock.Text=now.ToString("dd MMMM dddd  HH:mm:ss",turkish);
            info.Text="Diyanet   •   "+calendar.End.ToString("dd.MM.yyyy")+" tarihine kadar   •   "+(updating?"Güncelleniyor":lastCheck==DateTime.MinValue?"Kayıtlı takvim":"Son kontrol "+lastCheck.ToString("dd.MM HH:mm"));
            if(active&&playing==null&&next!=null&&now>=next.At.AddSeconds(10)&&!WasPlayed(next.Id)){
                Log(CalendarData.Names[next.Index]+" vakti geçti. Zamanında başlatılamadı • "+LockState);
            }
            next=calendar.Next(now,WasPlayed);
            Slot show=playing??next;
            summary.Text=show==null?"   Yeni Diyanet takvimi gerekli":"   "+(playing!=null?"Yayında":"Sıradaki")+"   •   "+show.At.ToString("dd MMM ddd",turkish)+"   "+CalendarData.Names[show.Index]+"   "+show.At.ToString("HH:mm");
            status.Text=!active?"Otomasyon kapalı":playing!=null?"Yayında":testing?"İki bip çalınıyor":asleep?"Uyanma planı  •  "+suspendedFor.ToString("dd.MM HH:mm:ss"):
                "Sessizde   •   Bilgisayar uyanık, ekran kapanabilir";
            if(!active)return;
            if(volume.Value==0)status.Text="Ses %0   •   Ezan duyulmaz. Ses düzeyini yükseltin.";
            immediate.Enabled=CanTestNow();
            lockButton.Enabled=immediate.Enabled&&next.At>now.AddSeconds(75);
            TimeSpan gap=now-lastPulse;lastPulse=now;
            if(asleep&&Wake.ShouldResume(now,suspendedFor,armed&&timer!=IntPtr.Zero&&Native.WaitForSingleObject(timer,0)==0,gap)){
                Log("Uyandırma saati geldi. Windows ses çıkışı kontrol ediliyor.");
                Resume();
            }
            if(asleep){
                if(now>=suspendedFor.AddSeconds(45))AwakeOnly("Zamanında uyanma doğrulanamadı.");
                else return;
            }
            try{
                using(var current=new Output()){
                    if(current.Id!=output.Id){
                        MuteOtherOutput(current);
                        if(playing==null&&!testing&&now<retryAudioUntil){waitingForAudio=true;return;}
                        Stop("Ses çıkışı değişti. AUX bağlantısını kontrol edip yeniden başlatın.");return;
                    }
                    if(playing==null&&!testing)current.Mute(true);
                }
                if(waitingForAudio){
                    RefreshOutput();
                }
            }catch{
                if(playing==null&&!testing&&now<retryAudioUntil){waitingForAudio=true;return;}
                throw;
            }
            if(testing){
                sleep.Enabled=audible.Enabled=trial.Enabled=false;
                if((now-testStart).TotalSeconds>4||AudioEnded())FinishTest();
                return;
            }
            if(toneAt!=DateTime.MinValue){
                sleep.Enabled=audible.Enabled=trial.Enabled=false;
                if(lockTest&&now>=toneAt&&(!locked||now>toneAt.AddSeconds(3))){
                    lockTest=false;toneAt=DateTime.MinValue;EndWarmup();
                    Log("Kilit zamanında doğrulanamadı. Ses çalınmadı.");return;
                }
                if((soundCheck!=null&&(now>soundCheck.Deadline||(!locked&&!SameInput())))||now>toneAt.AddSeconds(30)||next==null||next.At<=now.AddSeconds(45)){
                    lockTest=false;
                    toneAt=DateTime.MinValue;soundCheck=null;passed=false;EndWarmup();Hold(true);volume.Enabled=true;
                    Log("Ses testi kullanıcı etkinliği veya gecikme nedeniyle iptal edildi.");
                }else{
                    if(soundCheck!=null||lockTest)Warmup(toneAt,now);
                    if(now>=toneAt){
                        PlayTest();
                    }
                    return;
                }
            }
            if(cycling&&(!SameInput()||!Native.AC)){cycling=false;Log("Kullanıcı etkinliği veya pil kullanımı nedeniyle uyanık bekleme açık.");}
            if(playing!=null){
                sleep.Enabled=audible.Enabled=trial.Enabled=false;
                if(!CalendarData.Allowed(now,playing.Index)||now<playing.At||now>playing.At.AddMilliseconds(length+11000)||AudioEnded())Finish();
                return;
            }
            if(next==null){Stop("Takvimde yeni yayın yok. Takvimi yenileyin.");return;}
            if(probe!=DateTime.MinValue){
                sleep.Enabled=audible.Enabled=trial.Enabled=false;
                if(now>probe.AddSeconds(10)){probe=DateTime.MinValue;Log("Uyanma testi doğrulanamadı.");}
                else return;
            }
            if(cycling)SetWake(next.Wake);
            bool preparing=next.At<=now.AddSeconds(15);
            Hold(true,preparing);
            if(preparing)Warmup(next.At,now);
            else EndWarmup();
            bool ready=Native.AC&&next.Wake>now.AddSeconds(30)&&policy!=0&&policy!=2;
            sleep.Enabled=ready&&passed&&volume.Value>0;
            trial.Enabled=ready&&next.Wake>now.AddMinutes(2);
            audible.Enabled=trial.Enabled&&volume.Value>0;
            if(next.Due(now)){Play(next);return;}
            if(cycling&&sleep.Enabled&&!updating&&SameInput()){
                Log("Sıradaki yayın için uykuya geçiliyor.");Suspend();
            }
        }catch(Exception e){Stop("Otomasyon durdu. "+e.Message);}
        finally{inTick=false;}
    }
    [STAThread] static void Main(string[] args){
        if(args.Length==1&&args[0]=="--uyandir"){
            // Running a WakeToRun task wakes the OS. Only the existing UI may play sound.
            Native.SetThreadExecutionState(1u);
            return;
        }
        bool first;
        using(var mutex=new Mutex(true,"Local\\UlanBaturMescitApp",out first)){
            if(!first){MessageBox.Show("Mescit zaten açık.");return;}
            try{
                ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Mescit());
            }catch(Exception e){MessageBox.Show(e.Message,"Mescit");}
        }
    }
}
