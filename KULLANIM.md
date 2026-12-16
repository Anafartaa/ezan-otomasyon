# Otomatik Ezan Sistemi — Kurulum

Cami hoparlör sistemine bağlı bilgisayarda çalışan, vakit girdiğinde yüklediğiniz
imam kaydını otomatik çalan tek dosyalık uygulama.

## Kurulum (5 dakika)

1. `index.html` dosyasını bilgisayarın masaüstüne kopyalayın, çift tıklayıp tarayıcıda açın.
2. **Konum ve Vakit Ayarları** → şehir hazır olarak **Ulan Batur (Moğolistan)** gelir.
3. **Diyanet Takvimine Göre Ayarla** → caminizin takvimindeki bugünün vakitlerini yazıp
   "Farkı hesapla ve uygula" deyin. (Bir kez yapılır, kalıcıdır.)
4. **Ezan Kayıtları** → imamın ezan kaydını "Genel ezan kaydı" olarak seçin.
   İsterseniz her vakit için ayrı kayıt da yükleyebilirsiniz.
5. **SİSTEMİ BAŞLAT** butonuna basın. Yeşil "Sistem çalışıyor" yazısını görün.
6. Sayfayı tam ekran yapıp açık bırakın.

## Önemli

- Bilgisayar uyku moduna girmemeli: Windows → Ayarlar → Sistem → Güç →
  ekran ve uyku sürelerini **Asla** yapın.
- Sayfa kapatılırsa otomatik yayın durur.
- Laptop'ın ses çıkışı (kulaklık girişi) amfiye bağlı olmalı, ses seviyesi açık olmalı.
- Vakitler cihazda hesaplanır; internet kesilse bile çalışır.
- Ses dosyaları sadece bu bilgisayarda saklanır, internete yüklenmez.

## Test

- "Ses çıkış testi" → hoparlörden bip sesi gelmeli.
- "Şimdi ezan oku" → kaydı anında çalar.

## Varsayılan okuma düzeni

- Okunan vakitler: **Öğle, İkindi, Akşam**
- Okunmayan vakitler: İmsak (Sabah), Yatsı — istenirse tablodan açılabilir
- **Cuma günü öğle ezanı okunmaz** (hutbe/imam var). Bu davranış
  "Cuma günü öğle vakti" menüsünden değiştirilebilir.

## Amfiye bağlantı

Laptop'ın 3.5 mm kulaklık çıkışı → amfinin **AUX / LINE IN** girişi.
Gerekli kablo: **3.5 mm stereo erkek → 2x RCA erkek** (1,5–3 m) veya amfide
6.35 mm line girişi varsa **3.5 mm → 6.35 mm jack** kablo.
MİKROFON (MIC) girişine bağlanmaz — seviye çok yüksek gelir, ses bozulur.
Uğultu/hışırtı olursa araya **ground loop izolatörü** takılır.

## Vakitler ve doğruluk

Vakitler cihazda hesaplanır, internet gerekmez. Diyanet'in Ulan Batur
(İlçe ID 15534) için yayımladığı 32 günlük gerçek veriyle karşılaştırıldı:
İmsak, Öğle, İkindi, Akşam ve Yatsı birebir tutuyor, Güneş 1 dakika sapıyor.

Diyanet'in "temkin" payları varsayılan olarak uygulanır
(İmsak 0, Güneş −7, Öğle +5, İkindi +4, Akşam +7, Yatsı 0 dakika;
Ulan Batur'da Yatsı −6).

**Saat dilimi uyarısı:** Bilgisayarın saat dilimi Ulan Batur (UTC+8) olmalıdır.
Uyuşmazsa uygulama kırmızı uyarı gösterir.

## YouTube seçeneği

Hiç ses dosyası yüklenmemişse bir YouTube bağlantısından okuyabilir, ancak
internet ister, reklam girebilir ve video kaldırılırsa çalışmaz. Cami için
önerilen yol ezanı mp3 olarak indirip dosya olarak yüklemektir.
YouTube yalnızca masaüstüne indirilen `index.html` sürümünde çalışır.

## Bilgisayar açılınca kendi başına çalışması

Adımların tamamı uygulamanın içindeki **"⚙️ Bilgisayar Açılınca Kendi Başına
Çalışsın"** bölümünde, kopyalanabilir kısayol satırıyla birlikte yazılıdır.
Özeti:

1. `index.html` masaüstünde dursun.
2. `Windows + R` → `shell:startup` → açılan klasöre kısayol ekle.
3. Kısayol hedefi:
   `"C:\Program Files\Google\Chrome\Application\chrome.exe" --autoplay-policy=no-user-gesture-required --start-fullscreen --new-window "C:\Users\KULLANICI\Desktop\index.html"`
4. Uyku modunu kapat, dizüstüyse kapak kapanınca hiçbir şey yapmasın.
5. `netplwiz` ile parolasız açılışı aç.

`--autoplay-policy=no-user-gesture-required` bayrağı şarttır: bu bayrakla
açıldığında sayfa kimse tıklamadan yayına başlar, bayraksız açılırsa her
seferinde SİSTEMİ BAŞLAT'a basmak gerekir.
