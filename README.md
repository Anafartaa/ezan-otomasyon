# Mescit • Ulan Batur

[Siteyi aç](https://anafartaa.github.io/ezan-otomasyon/) · [Windows 10 ve 11 için Mescit 2.7 paketini indir](https://anafartaa.github.io/ezan-otomasyon/Mescit-Windows.zip?v=2.7) · [Kullanım kılavuzu](KULLANIM.md)

| Gün | Otomatik yayın |
|---|---|
| Pazartesi – Perşembe | Öğle, ikindi, akşam |
| Cuma | İkindi ve akşam |
| Cumartesi ve pazar | Yok |

Ulan Batur için [Diyanet'in yıllık ve aylık tabloları](https://namazvakitleri.diyanet.gov.tr/tr-TR/15534/ulan-bator-namaz-vakitleri) kullanılır. Takvim UTC+8 saatine göre çalışır. GitHub Actions, scripts/update_calendar.py ile her gün veriyi kontrol eder. Kontroller başarısız olursa mevcut takvim korunur. Uygulama internete bağlanabildiğinde yeni takvimi alır. Kayıtlı günler biterse yayın durur.

Windows sürümü, varsayılan ses çıkışını etkin olduğu sürece yayın dışında sessize alır. Otomasyon açıkken Windows sesiyle programın ses çubuğu çift yönlü eşitlenir. Son seviye kaydedilir. Test ve ezan sırasında çıkış sinyalini canlı izleyebilirsiniz. Otomasyon çalışırken bilgisayar uyanık bekler. İsteğe bağlı uyku desteği bilgisayarın donanımı ve güç planına bağlıdır. Web sürümünde bilgisayar uyanık kalmalıdır. İki sürümün yayınını birlikte açmayın.

## Kilit ekranı

Oturum açıkken “Kilit testi · 15 sn” seçeneği Windows’u kilitler ve bilgisayarı uyutmadan iki bip dener. Testten önce amfiyi ayırıp kulaklık takın. Kilidi açmadan 20 saniye bekleyin. Kilitli kullanımda program açık kalmalıdır. Bilgisayar yeniden başlarsa önce oturum açın.

## Test laptopunun sesini geri açma

Amfiyi ayırıp eski sürümü kapatın. Mescit 2.7 içinde otomasyonu başlatmadan **Sesi aç · %20** düğmesini kullanın. **Ayarları geri al** ise bu sürümle kaydedilmiş önceki Windows ses ayarını geri yükler.

## Derleme

Windows kodu .NET Framework 4.8 için C# ile yazıldı. Depodaki MP3, WAV biçimine dönüştürülüp takvimle beraber programa gömülür. Windows üzerinde FFmpeg ve .NET Framework derleyicisi ile depo kökünde çalıştırılabilecek PowerShell komutları aşağıdadır.

```powershell
ffmpeg -v error -i ezan.mp3 -ac 1 -ar 24000 -codec:a pcm_s16le -map_metadata -1 -y ezan.wav
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /codepage:65001 /target:winexe /optimize+ /out:Mescit.exe /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /r:System.Drawing.dll /r:System.Runtime.Serialization.dll /resource:ezan.wav,ezan.wav /resource:ulan-batur.json,calendar.json .\windows\Calendar.cs .\windows\Devices.cs .\windows\Settings.cs .\windows\Mescit.cs
& $csc /out:Test.exe /r:System.Runtime.Serialization.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll .\windows\Calendar.cs .\windows\Settings.cs .\windows\Test.cs
.\Test.exe
```
