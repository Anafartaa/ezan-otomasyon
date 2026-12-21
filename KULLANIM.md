# Mescit 2.7 • Ulan Batur • Windows 10 ve 11

Bu program yalnızca Ulan Batur için çalışır. Pazartesi–perşembe öğle, ikindi, akşam, cuma yalnızca ikindi ve akşam okunur. Cuma öğlesi, cumartesi, pazar, sabah ve yatsı için yayın yapılmaz. Güneşte de ses verilmez. Takvimin son günü ana ekranda gösterilir.

## Testten sonra bilgisayarın sesi gelmiyorsa

1. Amfi/AUX kablosunu ayırın. Diğer sesli uygulamaları ve açık olan eski Mescit sürümünü kapatın. Windows’ta Ayarlar → Sistem → Ses altında laptopun hoparlörlerini seçin.
2. Mescit 2.7’yı açın. Otomasyonu başlatmadan **Sesi aç · %20** düğmesine basıp onaylayın. Bu düğme yayını, ses eşitlemeyi ve bekleyen uyku testini durdurur. Seçili Windows çıkışını %20’ye ayarlayıp sessizden çıkarır. Mescit’te kayıtlı ezan düzeyini değiştirmez.
3. Windows’un kendi ses testini deneyin. Ses gelmezse Windows ses karıştırıcısını ve seçili çıkışı kontrol edin. Program amfiyi, sürücüleri ve diğer uygulamaların kendi ses ayarlarını değiştirmez.

**Ayarları geri al** seçili çıkışın otomasyon öncesindeki düzeyini ve sessiz durumunu geri yükler. Önce amfiyi ayırın ve ekrandaki düzeyi kontrol edin. Başlangıçta ses kapalıysa geri yüklenince yine kapalı olur. Bu durumda **Sesi aç · %20** düğmesini kullanabilirsiniz. Eski sürümlerde yedek olmadığı için onayınızla %20 önerilir. İki düğme de önce otomasyonu durdurur. Onayı iptal ederseniz otomasyon kapalı kalır.

2.6 ile Mescit’in açtığı prize takılı uyandırma izni için aynı güç planında ayrıca geri alma onayı istenir. Eski sürümlerin değiştirdiği güç ayarları için yedek yoktur. Normal durdurma ve kapatma işlemi, amfiye başka ses gitmemesi için otomasyonun yönettiği çıkışı sessizde bırakır.

## İlk kurulum

1. Eski Mescit programını kapatın. Windows 10 veya 11 ve .NET Framework 4.8 ya da üstünü kullanın. Yeni ZIP paketinde Tümünü ayıkla'yı seçin. Mescit.exe dosyasını çalıştırın. Program imzasızdır. Windows engellerse güvenlik ayarlarını kapatmayın. Kodu veya kaynağı kontrol edin. Normal kullanım için yönetici izni gerekmez. Bilgisayarın güç ayarlarını değiştirme izni ayrı olabilir.
2. Bilgisayarı prize bağlayın. Saati otomatik eşitleyin. Windows oturumu açık kalsın. Ekran kilitlenebilir. İlk denemede kapağı açık tutun. Bilgisayarı kapatmayın, oturumu kapatmayın ve hazırda bekletmeyin.
3. İlk ses kontrolünde amfiyi kapalı tutun veya önce kulaklık kullanın. Laptopun kulaklık çıkışını yalnızca amfinin AUX / LINE IN girişine bağlayın. Hoparlör kablosuna veya diyafon hattına doğrudan bağlamayın. Windows Ayarlar → Sistem → Ses bölümünden varsayılan çıkış olarak kablolu çıkışı seçin. Çıkış aygıtını değiştirecekseniz önce otomasyonu durdurun.
4. Windows bildirim seslerini ve sistem seslerini kapatın. Diğer sesli uygulamaları ve web yayınını kapatın. Yayın sırasında sistem sesi açık olduğundan başka uygulamaların sesi de amfiye gidebilir. Program fiziksel amfiyi kapatmaz. Amfinin sesini önce en düşük seviyeye alın.
5. “Kayıtlı ses” çubuğunu düşük bir seviyeye getirin. İlk ayar %20’dir. “Başlat ve sessize al” düğmesine basınca Mescit önce varsayılan Windows çıkışını sessize alır ve kayıtlı seviyeyi uygular. Otomasyon durunca eşitleme sona erer ve çıkış sessizde kalır. Program dışında sesi açmadan önce amfiyi ayırın.
6. Bilgisayar uyanık kalacaksa başka bir şey yapmanız gerekmez. Ekran kendi süresi dolunca kapanabilir. Uyku kullanmak istiyorsanız aşağıdaki testi yapın.

## Windows sesi ve sinyal göstergesi

- Otomasyon açıkken “Windows sesi” çubuğu ile bilgisayarın varsayılan çıkış düzeyi birlikte değişir. Mescit’teki çubuğu hareket ettirin veya Windows ses tuşlarını kullanın. Mescit son yüzdeyi kaydeder ve uyanınca aynı çıkışa uygular. Otomasyon kapalıyken yalnızca kayıtlı ayarı düzenlersiniz.
- “Çıkış sessizde” yazarken de ses düzeyi ayarlanabilir. Windows ses tuşları bazı bilgisayarlarda sesi kısa süreliğine açabilir. Mescit yayın ve test dışında yeniden sessize alır. Amfi bağlıyken ayar için uygulamadaki çubuğu tercih edin.
- **%0 seçilirse o vakitte ezan çalmaz.** Bu değer de kaydedilir. Sesli testi ve otomatik uykuyu kullanmak için sesi yükseltin.
- Test ve ezan sırasında alttaki yeşil çubuk Windows çıkışının anlık dijital sinyalini gösterir. dBFS ölçeğinde 0 en yüksek değerdir. Bu ölçüm seçilen ses yüzdesinden ayrıdır. Odanın ses şiddetini ve AUX kablosunun diğer ucunu ölçmez.

## Ses çıkışını kontrol etme

Başlat ve sessize al seçildikten sonra önce “Şimdi ses dene” ile kulaklıkta iki bip duymayı bekleyin. Testi kısık sesle ve amfiyi ayırarak başlatın. Bu deneme bilgisayarı uyutmaz. Bir sonraki vakte 45 saniyeden az kalmışsa deneme kapalıdır.

Ses gelmezse “Geçmişi aç” düğmesine basın. Windows çıkış ölçeri yalnızca bilgisayarın ses çıkışındaki sinyali ölçer. Amfi veya kulaklığa ses ulaştığını doğrulayamaz. Windows’ta yanlış çıkış seçiliyse ya da Mescit uygulaması ses karıştırıcısında sessizdeyse ses gelmeyebilir. Çıkışı değiştirmeden önce otomasyonu durdurun, kulaklık çıkışını seçin, ardından yeniden başlatın.

Uyanıkken ses alıyorsanız aşağıdaki sesli uyku testini yapın. Uykudan sonra ses alamazsanız “Uykuya geç” seçeneğini kullanmayın. Bilgisayarı fişte ve kapağı açık tutarak yalnızca ekranın kapanmasına izin verin.

## Ekran kilitliyken kullanım

Windows’a giriş yapın, Mescit’i açın ve “Başlat ve sessize al” düğmesine basın. Otomasyon açıkken Windows + L ile ekranı kilitleyebilirsiniz. Bilgisayarı fişte ve kapağı açık bırakın. Kilidi açık tutmak veya ezan vaktinde Enter’a basmak gerekmez. Yeniden başlatma ve oturumu kapatma uygulamayı sonlandırır. Açılış sonrası ilk giriş ekranında program çalışmaz.

1. Amfiyi ayırın. Kulaklıkla “Şimdi ses dene” seçeneğini deneyin. İki bipi duyacağınız düşük bir ses seviyesi seçin.
2. Windows PIN’inizi veya parolanızı bildiğinizden emin olup “Kilit testi · 15 sn” düğmesine basın. Onay verirseniz Windows ekranı kilitler. Bilgisayar uyumaz. 15 saniye sonra kilit doğrulanırsa iki kısa bip denenir. 20 saniye boyunca kilidi açmayın. Bu testte ezan çalmaz.
3. Kilidi açıp “Geçmişi aç” bölümüne bakın. Kayıt, ekran kilidini, oynatıcıyı ve Windows’ta ölçülen sinyali gösterir. Ses doğrudan seçili Windows çıkışına WASAPI ile gönderilir. Aygıt hazırlığı başarısız olursa oynatma başlamadan önce Windows WAV oynatıcısı denenir.
4. Kilit testi geçip uyku testi başarısız olursa “Uykuya geç” düğmesini kullanmayın. Otomasyonu açık bırakıp yalnızca Windows + L ile kilitleyin. Kilit testi tek başına otomatik uykuyu etkinleştirmez. Otomatik uyku için ayrıca aşağıdaki sesli uyku testini yapın.

## İsteğe bağlı uyku testi

- “Uyandırmayı aç” görünüyorsa etkin güç planı zamanlayıcıları kısıtlıyordur. Düğmeyi seçip onaylarsanız yalnızca prize takılı kullanım için uyandırma izni açılır. Bu kalıcı ayar başka programlar için de geçerlidir. Geri almak için Güç Seçenekleri'nde önceki değeri seçin.
- “Sessiz test · 1 dk” yalnızca uyanmayı kontrol eder. Otomatik uyku için “Sesli test · 1 dk” gerekir. Önce çalışmalarınızı kaydedin, amfiyi ayırın ve kulaklık takın. “Şimdi ses dene” ile duyduğunuz düşük ses seviyesini değiştirmeden sesli uyku testini başlatın.
- Uyanma 60 saniye sonrasına ayarlanır. Uyanınca **45 saniye boyunca Enter’a basmayın, klavye ve fareye dokunmayın**. Program ekranın açık kalmasını ister. Windows kilidini kaldırmaz. Ses sürücüsünü sessiz veriyle hazırlar. Uyanmadan yaklaşık 15 saniye sonra iki kısa bip çalar. Sinyal sıfırsa süre yeterliyse 15 saniye sonra aynı düzeyde bir kez daha dener. Gerçek ezan tekrarlanmaz.
- Yalnızca uyanma ve ses sinyali doğrulanırsa “Uykuya geç” açılır. Kulaklıkta iki bipi gerçekten duyduysanız onaylayın. Ses gelmezse “Geçmişi aç” ile sonucu kontrol edin. “Uyanık bekleme” durumunda bilgisayar prize takılı ve kapağı açık kalsın. Yalnızca ekranı kapatın.
- Her uyku isteğinde Windows zamanlayıcısına ek olarak tek seferlik bir Görev Zamanlayıcı görevi kurulmaya çalışılır. Görev yalnızca uyandırma içindir. Program uyanınca görevi kaldırır. Mevcut Windows oturumunu ve uygulamayı açık bırakın. Testler ezan saatlerini değiştirmez. Vakit yakınsa test seçeneği geçici olarak kapanır.

7. “Uykuya geç” düğmesini seçin. Laptop uyur. Her yayından iki dakika önce uyanması için Windows’a zamanlayıcı kurulur. Program ezan vaktini bekler, yerel kaydı çalar, sesi kapatır ve bir sonraki vakti ayarlayıp tekrar uyku ister. Fare veya klavye kullanırsanız, amfi çıkışı değişirse veya fiş çekilirse yeniden uyutma iptal edilebilir. Durumu ekrandan kontrol edin.
8. İlk gerçek yayını ve tekrar uykuya geçişi yerinde gözlemleyin. Windows güncellemesi, yeniden başlatma veya programın kapatılmasından sonra Mescit.exe dosyasını yeniden açıp otomasyonu başlatın. Aynı gün aynı vakti ikinci defa çalmaz. 10 saniyeden fazla geciken vakitler sonradan okunmaz.

## Uyanmazsa

Denetim Masası → Güç Seçenekleri → Plan ayarlarını değiştir → Gelişmiş güç ayarlarını değiştir → Uyku → Uyandırma zamanlayıcılarına izin ver → Prize takılı → Etkinleştir. Bazı Windows 10 ve 11 cihazlarında bu seçenek bulunmaz. Windows güç planı, Modern Standby veya donanım kısıtları otomatik uyanmayı engelleyebilir. Yeniden test edin. Test başarısızsa bilgisayarı gerekirse elle uyandırın. Laptopu prize takılı ve uyanık bırakın. “Başlat ve sessize al” etkin olduğu sürece program Windows’tan uyanık kalmasını ister. Yalnızca ekranın kapanmasına izin verin. Kapağı kapatmayın ve Başlat menüsünden uykuya geçirmeyin. Gerekirse Ayarlar → Güç bölümünde prize takılıyken uyku süresini “Hiçbir zaman” yapın.

Sorun sürerse Win+R ile %LOCALAPPDATA%\MescitUB klasörünü açın. gecmis.txt içinde testin planlanan saati ve sonucu yer alır. ses.txt yalnızca kaydedilen ses seviyesini içerir.

## Kayıt ve takvim

Windows sürümüne bu deponun ezan.mp3 kaydı gömülüdür. Tarayıcıda seçilen kişisel kayıt Windows uygulamasına aktarılmaz. Yeni Diyanet takvimi bağlantı varsa açılışta, uyanınca ve program açıkken yaklaşık altı saatte bir kontrol edilir. Çevrimdışıyken son geçerli takvim kullanılır. Program günlükleri ve yerel takvim %LOCALAPPDATA%\MescitUB klasöründe tutulur.

Web sayfasını tek başına kullanırsanız Windows uyandırma veya ses kapatma denetimi yapılamaz. Web otomasyonunu ve Windows uygulamasını aynı anda kullanmayın.
