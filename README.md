# Gençay Pansiyon

Pansiyonun müşteri, oda, konaklama, gider ve mesaj işlemleri için **ASP.NET Core 10 Razor Pages** uygulaması. Yeni web çözümü `Pansiyon.Web.sln` dosyasıdır. Eski WinForms kaynakları `pansiyonv3/` ve `pansiyonv3.sln` altında tarihsel referans olarak korunmuştur; yeni geliştirme web uygulamasında yapılır.

## Çalıştırma

Gereksinim: **.NET 10 SDK**. Bu çalışma ortamında SDK `.tools/dotnet/` altına yerel olarak kurulmuştur ve Git'e dahil edilmez.

```powershell
# Depo kökünden; varsa yerel SDK'yı otomatik kullanır:
./scripts/start.ps1
```

Sisteme .NET 10 SDK kuruluysa alternatif:

```powershell
dotnet restore Pansiyon.Web.sln
dotnet run --project Pansiyon.Web
```

Tarayıcıda [http://localhost:5080](http://localhost:5080) adresini açın. İlk kullanımda en az 12 karakterli bir parolayla yönetici hesabınızı oluşturun. Varsayılan kullanıcı adı veya parola yoktur. Kurulum tamamlandıktan sonra kurulum ekranı kapanır. İlk kurulumu yerelde tamamladıktan sonra uygulamayı dış erişime açın.

## Özellikler ve iş kuralları

- Türkçe, mobil ekranlara uyumlu yönetim paneli; bugünün giriş/çıkışları ve doluluk özeti.
- Müşteri ve konaklama oluşturma, arama, düzenleme, çıkış ve iptal işlemleri.
- 101–109 numaralı odalar ilk migration ile oluşturulur. Ücret her konaklama için ayrı belirlenir; başlangıç değeri 1.500 TL'dir.
- Müsaitlik tarih aralığına göre hesaplanır. Çıkış günü gece sayısına dahil edilmez; aynı gün çıkış ve yeni giriş mümkündür.
- Oda seçimi veri yazmaz. Misafir ve konaklama aynı transaction içinde kaydedilir. SQLite yazma kilidi müsaitlik kontrolünden önce alınır; ayrı istekler ve ayrı süreçler aynı odayı çakışan tarihlerde kaydedemez.
- Güncelleme sırasında sürüm kontrolü yapılır; başka bir isteğin değiştirdiği kayıt sessizce ezilmez. Oda değişikliği önceki odayı otomatik serbest bırakır.
- Çıkış geçmiş kaydı korur ve odayı serbest bırakır. Erken çıkışta tutar kullanılan gecelere göre güncellenir; aynı gün çıkışta en az bir gece ücretlendirilir. İleri tarihli rezervasyon için önce iptal kullanılır.
- İptal edilen konaklamalar geçmişte kalır, mali toplamlara dahil edilmez.
- Gıda, içecek, atıştırmalık, elektrik, su, internet, maaş ve diğer giderler tarih ve tutarla kaydedilir. Eski stok ekranı parasal gider takibi olarak karşılanır; ürün adedi/depo envanteri bu kapsamda değildir.
- Mali rapor çıkış tarihi aralığındaki konaklama tutarlarını ve gider tarihindeki harcamaları karşılaştırır. **Tahsilat, kasa bakiyesi veya muhasebe defteri değildir.** Gelecek çıkışlı aktif kayıtlar da seçilen dönemdeyse tutara dahil edilir.
- Para hesabı `decimal` ile yapılır; en fazla iki ondalık basamak kabul edilir. Formlarda Türkçe sayı biçimi kullanın: `1500,50`.
- Tarihler Türkiye saat diliminden hesaplanır. Mesaj zamanları UTC saklanır, Türkiye saatiyle gösterilir.

## Veri ve güvenlik

Yeni uygulama kurulum kolaylığı için **EF Core + SQLite** kullanır; SQL Server kurulumu gerektirmez. Veritabanı `Pansiyon.Web/App_Data/pansiyon.db` dosyasında, migration dosyaları kaynak kontrolünde tutulur. Açılışta migration'lar uygulanır. Büyük kurulumlarda migration'ları yayın adımında ayrıca uygulayacak bir işletim düzeni tercih edin.

Eski `GencayPansiyon` SQL Server veritabanına bağlanılmaz ve mevcut veriler değiştirilmez. **Eski veriler otomatik aktarılmamıştır.** Gerçek veri aktarımı öncesinde eski veritabanı şeması ve yedeği incelenmelidir: `MusteriEkle` konaklama/misafir kayıtlarına, `Oda101`–`Oda109` tabloları oda ilişkilerine, `Stoklar` ve `Faturalar` giderlere, `Mesajlar` mesajlara eşlenir. Eski oda tablolarındaki müşteri bağlantıları ve aktif/geçmiş konaklama ayrımı doğrulanmadan aktarım yapmak doluluk ve gelir toplamlarını bozabilir.

EF Core sorguları parametrelidir. Parolalar ASP.NET Core Identity PasswordHasher ile tuzlanmış olarak saklanır. Girişte beş hatalı deneme hesabı 15 dakika kilitler; kimlik doğrulama formlarına IP başına dakikada 10 gönderim sınırı uygulanır. Kayıt işlemleri anti-forgery token ile korunur. Mesajlar HTML olarak çalıştırılmaz. Kimlik numarası liste ekranlarına konulmaz. Oturum sekiz saat sürer; çıkış POST isteğiyle yapılır.

Cookie anahtarları `App_Data/keys/` altında kalıcıdır ve Windows'ta DPAPI ile mevcut işletim sistemi kullanıcısına bağlı şifrelenir. Yayında servis hesabını sabit tutun. Linux'ta bu dizinin erişimini yalnızca servis hesabına verin ve uygun anahtar şifreleme sağlayıcısını yapılandırın. Veritabanı ve anahtarlar Git'e dahil edilmez, `wwwroot` dışında kalır.

Bağlantı ve anahtar dizini ortam değişkenleriyle değiştirilebilir:

```powershell
$env:ConnectionStrings__Pansiyon = 'Data Source=C:/PansiyonData/pansiyon.db;Default Timeout=30'
$env:DataProtection__KeyDirectory = 'C:/PansiyonData/keys'
```

Özel veri dizinini önceden oluşturun. Yedekleme sırasında uygulamayı durdurun; veritabanını, varsa SQLite `-wal` / `-shm` dosyalarını ve anahtar dizinini güvenli şekilde yedekleyin. Windows DPAPI anahtarlarının başka hesaba/makineye taşınması ayrıca planlanmalıdır. Yeni yayın öncesinde yedekten dönüşü doğrulayın.

## Kontroller

```powershell
dotnet build Pansiyon.Web.sln
dotnet run --project Pansiyon.Tests
python scripts/smoke_test.py
```

Yerel SDK kullanılıyorsa `dotnet` yerine `./.tools/dotnet/dotnet.exe` yazın; `DOTNET_ROOT`, `DOTNET_CLI_HOME` ve `NUGET_PACKAGES` değerlerini `scripts/start.ps1` ile aynı şekilde ayarlayın. Python 3 yalnızca HTTP test betiği için gereklidir.

`Pansiyon.Tests` harici test çerçevesi gerektirmeyen bir entegrasyon test çalıştırıcısıdır; başarısızlıkta sıfırdan farklı çıkış kodu üretir. Gerçek, geçici SQLite veritabanında migration, kayıt bütünlüğü, çakışan/eşzamanlı kayıtlar, oda değişimi, sürüm kontrolü, erken çıkış, iptal, para hassasiyeti ve parola hash'ini kontrol eder.

HTTP betiği uygulamayı geçici veritabanı ve anahtar diziniyle başlatır; ilk kurulum, oturum, yetki, CSRF, Türkçe ondalık girişi, oda çakışması, gider ve HTML kaçışını kontrol eder. Test verileri gerçek uygulama veritabanına yazılmaz. `--preview` seçeneği test örneğini Enter'a basılana kadar açık tutar.

## Yayına hazırlık

```powershell
dotnet publish Pansiyon.Web/Pansiyon.Web.csproj -c Release -o artifacts/publish
```

HTTPS yapılandırılmış IIS, reverse proxy veya Kestrel üzerinde çalıştırın. Production ortamında HTTPS yönlendirmesi/HSTS aktiftir. `AllowedHosts` değerini kendi alan adınızla değiştirin; geliştirme HTTP profiliyle dış erişime açmayın. Reverse proxy arkasında yalnızca güvenilir proxy adresleri için forwarded headers yapılandırın. Veri/anahtar dizinlerini yayın klasörünün dışında kalıcı depolamaya yönlendirin. Uygulama tek yönetici hesabı ve küçük pansiyon kullanımı için hazırlanmıştır; rol yönetimi, ödeme/tahsilat ve otomatik SQL Server aktarımı içermez.

## Yapı

- `Pansiyon.Web/Pages`: Razor Pages ekranları ve form işleyicileri.
- `Pansiyon.Web/Services`: konaklama iş kuralları, doğrulama ve Türkiye tarih hesabı.
- `Pansiyon.Web/Data`: ilişkili veri modeli ve EF Core context.
- `Pansiyon.Web/Migrations`: sürümlü SQLite şeması.
- `Pansiyon.Tests`: kalıcı veri ve eşzamanlılık entegrasyon kontrolleri.
- `scripts`: yerel başlatma ve HTTP kontrolleri.
- `pansiyonv3/`: eski .NET Framework 4.8 WinForms uygulaması; yeni uygulamanın bir parçası değildir ve eski güvenlik sorunlarını içerir.

.NET 10 seçimi: [Microsoft .NET destek politikası](https://dotnet.microsoft.com/en-us/platform/support/policy).
