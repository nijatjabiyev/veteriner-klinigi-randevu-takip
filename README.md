# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci numarası: B201210557
- Adı soyadı: Nijat Jabiyev
- Ders grubu: 1.Öğretim B Grubu
- GitHub bağlantısı: https://github.com/nijatjabiyev/veteriner-klinigi-randevu-takip

Bu uygulamada hayvan sahibi, klinikte sunulan bir hizmeti seçerek uygun veteriner hekimden randevu alır. Hekim muayene notunu kaydettiğinde hayvan sahibi bu nota randevu detayından ulaşır. Aşı kayıtlarında uygulama tarihi ve sonraki doz tarihi birlikte tutulur.

[Kurulum](#kurulum) · [Veri modeli](#veri-modeli) · [REST API](#rest-api) · [MCP](#mcp)

## Kullanıcı rolleri

| Rol | Yapabildiği işlemler |
| --- | --- |
| Üye | Kendi hayvanlarını ve aşı kayıtlarını yönetir. Randevu alır, bekleyen randevusunu düzenler, uygun durumdaki randevusunu iptal eder. İptal edilen veya reddedilen kayıtları silebilir. |
| Veteriner | Kendisine atanan randevuları inceler, onaylar veya reddeder. Başlangıç zamanı gelen onaylı randevuya muayene notu girerek işlemi tamamlar. |
| Admin | Hizmetleri, ücretleri, hekimleri, klinik saatlerini ve hekim müsaitliklerini yönetir. Tüm randevuları görüntüler ve bekleyen talepleri karara bağlar. |

## Kurulum

Proje C# ve ASP.NET Core MVC (.NET 10) ile geliştirildi. Veri erişiminde EF Core Code First, SQLite ve LINQ, kullanıcı yönetiminde ASP.NET Core Identity kullanılıyor. Arayüz Bootstrap 5, HTML, CSS, JavaScript ve jQuery ile hazırlandı.

Git ve .NET 10 SDK kurulu bir bilgisayarda PowerShell ile başlayın.

```powershell
git clone https://github.com/nijatjabiyev/veteriner-klinigi-randevu-takip.git
Set-Location .\veteriner-klinigi-randevu-takip\VeterinerKlinigi.Web
dotnet restore
dotnet build
```

EF Core komut satırı aracı kurulu değilse bir kez yükleyin.

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
```

İlk çalıştırmadan önce geliştirme ortamını seçin ve veritabanını oluşturun. Parola sorulduğunda ders yönergesindeki yönetici parolasını girin. Bu değer yerel User Secrets içinde tutulur. Mevcut yönetici hesabının parolası bu ayarla değişmez.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update
dotnet user-secrets set "Admin:Email" "b201210557@sakarya.edu.tr"
$parola = Read-Host "Yönetici parolası" -AsSecureString
dotnet user-secrets set "Admin:Password" ([System.Net.NetworkCredential]::new("", $parola).Password)
Remove-Variable parola
dotnet run
```

Tarayıcıda terminalin gösterdiği adresi açın. Örneklerde [localhost:5076](http://localhost:5076) kullanıldı. Yeni veritabanında ekran görüntülerindeki örnek kayıtlar hazır gelmez.

1. Üye ve veteriner için ayrı hesaplar oluşturun. Kayıt sonrası hesap doğrulama adımını tamamlayın.
2. Admin olarak **Yönetim paneli** üzerinden hizmet ve klinik çalışma saatlerini ekleyin. Hekimi ilgili kullanıcı hesabına bağlayın, vereceği hizmetleri seçin ve müsaitlik tanımlayın.
3. Üye hesabında **Hayvanlarım** üzerinden bir hayvan ekleyin. **Randevu al** sayfasında hekimin çalıştığı gelecek bir tarihi seçin.

## Randevu akışı

RandevuService, klinik çalışma saatleriyle hekim müsaitliğinin kesiştiği aralıkta 15 dakika arayla başlangıç saatleri sunar. Hizmetin tamamı bu aralığa sığmalıdır. Örneğin müsaitliği 12.00’de sona eren bir hekim için 30 dakikalık muayenenin son başlangıcı 11.30’dur.

![Pamuk için hizmet, hekim ve saat seçimi](docs/randevu.webp)

Kayıt sırasında servis hayvanın sahibini ve uygunluğu yeniden kontrol eder. Aynı hekimin veya aynı hayvanın çakışan randevuları engellenir. Reddedilmiş ve iptal edilmiş kayıtlar saati kapatmaz. Yeni randevu **Bekliyor** durumuyla kaydedilir.

## Veri modeli

Diyagram uygulama tablolarını ve ilgili Identity ilişkilerini gösterir. Okunabilirlik için bazı alanlar ve Identity yardımcı tabloları gösterilmedi.

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : alir
    AspNetRoles ||--o{ AspNetUserRoles : tanimlar
    AspNetUsers ||--o{ EvcilHayvanlar : sahiplenir
    AspNetUsers ||--o| Veterinerler : hesap
    EvcilHayvanlar ||--o{ AsiKayitlari : gecmis
    EvcilHayvanlar ||--o{ Randevular : hasta
    Veterinerler ||--o{ Randevular : hekim
    Hizmetler ||--o{ Randevular : hizmet
    Veterinerler ||--o{ VeterinerMusaitlikleri : takvim
    Veterinerler ||--o{ HizmetVeteriner : verir
    Hizmetler ||--o{ HizmetVeteriner : kapsar
    AspNetUsers {
        string Id PK
        string Email
    }
    EvcilHayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
    }
    AsiKayitlari {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Veterinerler {
        int Id PK
        string KullaniciId FK,UK
        string AdSoyad
        string UzmanlikAlanlari
    }
    HizmetVeteriner {
        int HizmetlerId PK,FK
        int VeterinerlerId PK,FK
    }
    Hizmetler {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Randevular {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
    KlinikCalismaSaatleri {
        int Id PK
        int Gun
        time AcilisSaati
        time KapanisSaati
    }
    VeterinerMusaitlikleri {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
```

Tek klinik için ortak çalışma saatleri gün bazında tutulur. Servis, bu saatlerle hekimin takvimini haftanın gününe göre eşleştirir. HizmetVeteriner ara tablosu bir hekimin birden çok hizmet verebilmesini ve aynı hizmeti birden çok hekimin sunabilmesini sağlar. Randevuya süre ve ücret ayrıca kaydedildiği için tarifeyi değiştirmek eski kaydın ücretini değiştirmez.

## REST API

Üye oturumuyla çalışan randevu formu aşağıdaki iki GET isteğini kullanır. LINQ sorgusu seçilen hizmeti veren hekimleri filtreler. Yanıtlarda VeterinerDto ve UygunSaatDto kullanılır.

**Hizmet veren hekimleri listeleme**

```http
GET /api/veterinerler?hizmetId=1
```

```json
[{"id":1,"adSoyad":"Deniz Kaya","uzmanlikAlanlari":"Küçük hayvan hekimliği"}]
```

**Randevu kaydından önce uygun saatleri sorgulama**

```http
GET /api/veterinerler/uygun-saatler?veterinerId=1&hizmetId=1&tarih=2026-12-21
```

```json
{
  "veterinerId": 1,
  "hizmetId": 1,
  "tarih": "2026-12-21",
  "saatler": ["09:00","09:15","09:30","09:45","10:00","10:15","10:30","10:45","11:00","11:15","11:30"]
}
```

Başarılı sorgu 200, geçersiz hizmet numarası 400, oturumsuz istek 401 ve bulunamayan hizmet 404 döndürür. Düzenleme sırasında isteğe bağlı `mevcutRandevuId` yalnızca üyeye ait, henüz başlamamış ve bekleyen bir randevu için kullanılabilir.

## MCP

Sunucu `/mcp` adresinde Streamable HTTP üzerinden çalışır. Üye rolü gerekir. Testlerde tarayıcıdaki oturumu kullanan bir JavaScript MCP istemcisiyle sırasıyla `initialize`, `notifications/initialized`, `tools/list` ve `tools/call` çağrıları yapıldı. Oturumsuz POST isteği giriş sayfasına yönlendirildi (HTTP 302).

| Araç | Girdiler | Sonuç |
| --- | --- | --- |
| `veterinerleri_listele` | hizmetId | Hizmeti sunan hekimler |
| `uygun_saatler` | veterinerId, hizmetId, tarih | Seçilen güne uygun başlangıç saatleri |
| `asi_takvimi` | hayvanAdi | Üyenin aynı adlı hayvanlarının aşı kayıtları ve sonraki doz tarihleri |
| `randevu_olustur` | evcilHayvanId, veterinerId, hizmetId, tarih, saat | Bekleyen randevu veya işlemin neden yapılamadığı |

MVC, REST ve MCP randevu işlemlerinde RandevuService kullanır. AsiService aşı kayıtlarını oturumdaki üyenin kimliğine göre filtreler. Hayvan sahibi kimliği araç parametresi olarak alınmaz.

### İstemci üzerinden okuma

Pamuk için yapılan sorguda 10 Aralık 2026 tarihli aşı ve 10 Ocak 2027 tarihli sonraki doz görüntülendi.

![MCP istemcisinde veteriner, uygun saat ve aşı sorgularının sonuçları](docs/mcp-okuma.webp)

### Randevu oluşturma ve çakışma testi

Aşağıdaki örnek test veritabanındaki kimlikleri kullanır. Tekrar denemek için mevcut kayıtlara ait kimlikler ve uygun bir gelecek tarih seçilmelidir.

```json
{
  "jsonrpc": "2.0",
  "id": 6,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "evcilHayvanId": 1, "veterinerId": 1, "hizmetId": 1,
      "tarih": "2026-12-21", "saat": "09:00:00"
    }
  }
}
```

![İstemcide 09.00 randevusunun oluşturulması](docs/mcp-kayit.webp)

İlk muayene 09.30’a kadar sürdüğü için 09.15 talebi reddedildi. İstemcideki HTTP 200 çağrının işlendiğini gösterir. İşlemin sonucu araç yanıtındaki mesajda yer alır.

![09.15 talebine verilen çakışma yanıtı](docs/mcp-cakisma.webp)

**Randevularım** ekranında 21 Aralık için yalnızca 09.00 kaydı görünüyor.

![Bekliyor durumundaki 30 dakikalık muayene](docs/liste.webp)
