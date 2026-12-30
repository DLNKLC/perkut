![49 inçlik bir ekranın ortasında bir oyun, solda bir sohbet, sağda bir tarayıcı. Oynarken yanlar kararıyor, bir tuşu basılı tutunca aydınlanıyor.](docs/images/demo-en.gif)

# Perkut

[English](README.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Lëtzebuergesch](README.lb.md) | [Português](README.pt.md) | **Türkçe** | [Русский](README.ru.md)

PC'de oynayanlar için küçük bir Windows uygulaması. İki iş yapar:

- **PC'ni tarar** ve her parçanın daha ne verebileceğini gösterir,
- geniş ekranda **oyununu istediğin boyuta getirir**, uygulamaların da yanında durur.

Ücretsiz, Windows 10 ve 11, yaklaşık 400 KB, dokuz dil, hesap yok.

**[Perkut Lite'ı indir](../../releases/latest/download/Perkut-Setup.exe)** ya da önce [demoyu tarayıcında dene](https://dlnklc.github.io/perkut/tr/).

## Nereden çıktı

49 inçlik bir ekranım var ve basit bir şey istiyordum: ortada Counter-Strike, solda Discord, sağda tarayıcı. Windows bunu kendi başına yapamıyor, ben de bunun için bir uygulama yaptım.

Sonra çatışmanın ortasında yanların parlaklığı beni rahatsız etti: onları karartmayı öğrendi. Sonra oyundan çıkmadan mesaj okumak istedim: bunun için bir tuşu oldu.

Ve sonra zor soru geldi: Tanımadığın bir PC nasıl ayarlanır? Benim ayarlarım senin ayarların değil. Bu yüzden burada mucize hilelerden oluşan bir liste yok. Perkut, PC'nin her parçasını o parçanın yapabildiğiyle karşılaştırır ve aradaki farkı gösterir.

## Tarama

![Örnek bir PC'nin taraması, iyileştirilecek noktalar etkisine göre sıralı](docs/images/scan-tr.webp)

Her nokta için bir çubuk. Ne kadar genişse oyunda o kadar önemli. Ne kadar yüksekse parça o kadar iyi kullanılıyor.

Yıllarca gözden kaçabilecek şeyleri arar:

- 60'ta kalmış 165 Hz'lik bir ekran
- ekran kartı yerine anakarta takılı ekran kablosu
- parasını verdiğin hızdan yavaş çalışan bellek ya da tek bellek modülü
- yuvası yüzünden dört hatta kalan bir ekran kartı
- hemen yanında SSD varken sabit diskte duran oyun
- oyunu yanlış grafik yongasında açan bir dizüstü

Her noktanın nedeni, adımları ve varsa doğru Windows sayfasını açan bir düğmesi var. Tarama yalnızca okur: hiçbir şeyi değiştirmez, sonuç da PC'nde kalır.

<details>
<summary>Baktığı her şey</summary>

| Parça | Noktalar |
|---|---|
| Ekran | Yenileme hızı, doğru karta takılı olması, G-SYNC veya FreeSync |
| Ekran kartı | Sürücünün yaşı, yuva, Resizable BAR, donanım zamanlaması, NVIDIA güç modu, dizüstünde Windows'un seçtiği yonga |
| İşlemci | Güç modu, en yüksek hız, yavaşlamalar |
| Bellek | Miktar, hız, çift kanal, disk belleği dosyası |
| Diskler | Windows ve oyunların SSD'de olması, boş yer, sağlık |
| Ağ | Kablo veya Wi-Fi, kablonun hızı, modemin yanıtı |
| Windows | Oyun Modu, penceredeki oyunlar, sürekli kayıt, yapışkan tuşlar, son yeniden başlatma, öneriler |
| Açık programlar | Oynamadan önce boş işlemci ve bellek, başlangıç programları |

</details>

**Resim olarak kopyala**, sonucu istediğin yere yapıştırabileceğin bir resme çevirir: bir foruma, Discord'a ya da sorun bildirmek için buraya.

## Geniş ekranda oyunun

![Bir oyunun sayfası, ekran ölçekli çizilmiş: solda Discord, ortada oyun, sağda bir tarayıcı](docs/images/jeu-tr.webp)

Bir boyut seç ya da ekranının çiziminde oyunun kenarlarını sürükle. Her yana ne istediğini söyle. Oyun açılınca her şey yerine geçer, ama yalnızca zaten açık olan uygulamalar.

Counter-Strike 2, League of Legends ve Valorant kendiliğinden ayarlanır. Diğer oyunlarda Perkut, seçeneklerde ne seçeceğini söyler, sonra pencereyi yerleştirir. Nişan alırken fare pencereden dışarı kayamaz. Menülerde serbesttir, böylece yandaki uygulamalara tıklayabilirsin. Tam ekran kalması gereken bir oyun, kenarlıksız olarak öyle kalabilir: o zaman uygulamaların bir tuşla ya da Alt+Tab ile üstüne gelir.

Ayrıca haftalık oyun süresi, mola hatırlatması, Wallpaper Engine'i durdurma ve OLED ekranları koruyan bir karartma var. Ve ona kendi resmini verirsen, uygulama onun renklerini alır.

## Perkut Pro, hazırlanıyor

![Bir oyun raporunun önizlemesi: beş takılma internetten, biri PC'den, biri oyundan](docs/images/bilan-tr.webp)

Pro üzerinde hâlâ çalışıyorum, yani şimdilik indirecek bir şey yok. Getirecekleri:

- Taramanın bulduklarını düzeltmek için bir tık, her şeyi eski haline getirmek için bir tık daha.
- Her takılmanın nereden geldiği: PC, modem, internet ya da oyunun kendisi, saatiyle birlikte.
- Oyunun üstünde değil, yanında duran bir gösterge paneli: saniyedeki kare sayısı, sıcaklık, bellek, ağ.
- Arka planda çalışan programlar sen oynarken yavaşlar, sonra eski haline döner.
- Disk temizliği; artık açmadığın oyunlar ve kapladıkları yer de dahil.

Kodu herkese açık olmayacak. Bitince satmayı düşünüyorum. Lite, koduyla birlikte ücretsiz kalacak. Pro'nun ne zaman hazır olduğunu öğrenmek istersen bu depoyu “Watch” ile takip et.

## Yapmayacakları

- Sana saniyede şu kadar kare diye söz vermek.
- Virüsten korumanı, güvenlik duvarını ya da Windows güncellemelerini kapatmanı söylemek.
- Sürücü kurmak, oyununa takılmak, belleğini okumak ya da senin yerine tuş ve tık göndermek. Riot oyunlarının ya da bir hile önleme yazılımının programlarını açmaz bile. Yine de neyi kabul edeceklerine yalnızca Valve, Riot ve diğerleri karar verir: onların adına söz veremem. Riot, Perkut'u incelemedi.
- Seni izlemek. Hesap yok, reklam yok, takip yok.

Asla yönetici hakkı istemez.

## Kurulum

1. **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** dosyasını indir ve aç.
2. Uygulama imzalı olmadığı için Windows “bilgisayarınızı korudu” diyecek. Sertifika parayla, bu proje ise para kazandırmıyor. **Ek bilgi**'ye, sonra **Yine de çalıştır**'a tıkla. Önce kontrol etmek istersen GitHub her dosyanın SHA-256 değerini [sürüm sayfasında](../../releases/latest) gösterir: `Get-FileHash Perkut-Setup.exe` ile karşılaştır
3. **PC'mi tara**'ya tıkla ve en üstteki noktalardan başla.

Kaldırmak için Windows'taki yüklü uygulamalar listesini kullan.

## Ne denendi, ne denenmedi

Windows 11'li, 49 inç ekranlı kendi PC'm. Bir de daha eski bir sürümün, 1.1'in, kurulduğu, kullanıldığı ve kaldırıldığı yepyeni bir Windows.

Dizüstüler, AMD ve Intel kartlar ve diğer ekranlar yalnızca simülasyonda kontrol edildi. Sürprizleri orada bekliyorum. Tarama senin PC'nde yanılırsa bana söyle: bu proje için yapabileceğin en faydalı şey bu. Uygulamada **Ayarlar > Bildir**, mesajı PC'nin bilgileriyle hazırlar. Sen okursun, sonra buradan gönderirsin. İstersen Türkçe olarak [kendin de yazabilirsin](../../issues/new/choose).

<details>
<summary><b>PC'ne ne yazar, nasıl geri alınır</b></summary>

| Ayar | Nerede | Geri dönmek için |
|---|---|---|
| Counter-Strike 2 boyutu | Steam başlatma seçenekleri, seninkilere dokunmadan: `-sw -w 2560 -h 1440 -x 1280 -y 0` | Yanında `localconfig.vdf` dosyasının bir kopyası durur |
| League of Legends boyutu | `game.cfg` içinde `Width`, `Height` ve `WindowMode` | Başka bir boyut seç |
| Valorant boyutu | `GameUserSettings.ini` içindeki ekran satırları | Başka bir boyut seç. Yanında dosyanın bir kopyası durur |
| Windows ile başlama | Hesabının başlangıç uygulamaları | Uygulamadaki düğme |

Oyununun ve uygulamalarının pencereleri yalnızca taşınır, fare yalnızca sen oynarken oyunda tutulur, karanlık yanlar da öne konmuş siyah pencerelerdir. Geri alınacak bir şey yok.

Tarama modemine ping atar. Uygulama günde bir kez GitHub'a daha yeni bir sürüm olup olmadığını sorar. PC'nden kendiliğinden çıkan tek şey budur: bir bildirim yalnızca tarayıcını açar ve sen orada gönderene kadar hiçbir şey gitmez. Ayarlar ve günlük `%APPDATA%\Perkut` klasöründe.

</details>

## Kod

C# ve Windows Forms, hiçbir kütüphane yok. Windows ile gelen derleyiciyle derlenir: [CONTRIBUTING](.github/CONTRIBUTING.md) (İngilizce). Adlar ve yorumlar Fransızca.

Her dilin metinleri [langues](langues) klasöründe, dil başına sade bir dosya. Çeviriler yapay zekâ ile yapıldı: Bir cümle kulağa yanlış geliyorsa orada düzelt ya da [bana söyle](../../issues/new/choose).

Uygulamayı bir yapay zekânın yardımıyla yapıyorum ve her şeyi kendi PC'mde deniyorum. Kod açık; bana inanmak yerine ne yaptığını okuyabilirsin.

## Lisans

Lite, [GPL 3](LICENSE) altında: Kodu okuyabilir, değiştirebilir ve paylaşabilirsin, yeter ki senin sürümün de aynı lisansla açık kalsın. Perkut adı ve logosu saklıdır. Sitenin yazı tiplerinin [kendi lisansı](docs/polices) var.

Perkut bağımsız bir projedir; Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD ya da adı geçen diğer markalarla bağlantısı yoktur. Adları sahiplerine aittir.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
