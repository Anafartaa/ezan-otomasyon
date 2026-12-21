# Mescit • Ulan Batur

[Siteyi aç](https://anafartaa.github.io/ezan-otomasyon/) · [Windows 11 paketini indir](https://anafartaa.github.io/ezan-otomasyon/Mescit-Windows.zip) · [Kullanım kılavuzu](KULLANIM.md)

| Gün | Otomatik yayın |
|---|---|
| Pazartesi – Perşembe | Öğle, ikindi, akşam |
| Cuma | İkindi ve akşam |
| Cumartesi ve pazar | Yok |

Ulan Batur için [Diyanet'in yıllık ve aylık tabloları](https://namazvakitleri.diyanet.gov.tr/tr-TR/15534/ulan-bator-namaz-vakitleri) kullanılır. Takvim UTC+8 saatine göre çalışır. GitHub Actions, scripts/update_calendar.py ile her gün veriyi kontrol eder. Kontroller başarısız olursa mevcut takvim korunur. Uygulama internete bağlanabildiğinde yeni takvimi alır. Kayıtlı günler biterse yayın durur.

Windows sürümü, varsayılan ses çıkışını etkin olduğu sürece yayın dışında sessize alır. Uyku desteği bilgisayarın donanımı ve güç planına bağlıdır. Web sürümünde bilgisayar uyanık kalmalıdır. İki sürümün yayınını birlikte açmayın.

## Derleme

Windows kodu .NET Framework 4.8 için C# ile yazıldı. Depodaki MP3, WAV biçimine dönüştürülüp takvimle beraber programa gömülür. Windows üzerinde FFmpeg ve .NET Framework derleyicisi ile depo kökünde çalıştırılabilecek PowerShell komutları aşağıdadır.

```powershell
ffmpeg -v error -i ezan.mp3 -ac 1 -ar 24000 -codec:a pcm_s16le -map_metadata -1 -y ezan.wav
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /target:winexe /optimize+ /out:Mescit.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Runtime.Serialization.dll /resource:ezan.wav,ezan.wav /resource:ulan-batur.json,calendar.json windows/Calendar.cs windows/Devices.cs windows/Mescit.cs
& $csc /out:Test.exe /r:System.Runtime.Serialization.dll windows/Calendar.cs windows/Test.cs
.\Test.exe
```
