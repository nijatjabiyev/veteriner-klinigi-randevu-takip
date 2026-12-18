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

### İsteğe bağlı örnek kayıtlar

Geliştirme ortamında boş bir veritabanını sunuma hazırlamak için migration işleminden sonra aşağıdaki komutu proje klasöründe çalıştırın. Uygulama açıksa önce durdurun. Yerel deneme hesapları için büyük harf, küçük harf, rakam ve özel karakter içeren ayrı bir parola seçin. Parolayı GitHub’a eklemeyin.

```powershell
& {
    $parola = Read-Host "Örnek hesapların parolası" -AsSecureString
    $env:OrnekParola = [System.Net.NetworkCredential]::new("", $parola).Password
    try {
        dotnet run -- --OrnekVeri=true
    } finally {
        Remove-Item Env:OrnekParola -ErrorAction SilentlyContinue
    }
}
```

| Hesap | Örnek kullanım |
| --- | --- |
| `demo.uye1@example.com` ile `demo.uye6@example.com` arası | Her üyede iki hayvan bulunur. İlk üye Boncuk ve Max’in aşılarını ve randevularını görebilir. |
| `demo.hekim1@example.com` ile `demo.hekim5@example.com` arası | İlk hekim Elif Demir’dir. Her hekim kendi randevularını yönetir. |

Boş klinikte 10 hizmet, haftanın 7 günü için mesai ve 35 hekim müsaitliği tanımlanır. 12 hayvanın 24 aşı kaydı ve 24 randevusu vardır. Randevu tarihleri ilk yükleme gününe göre belirlenir. Sekiz tamamlanan muayenenin notu vardır.

Yükleyici mevcut kayıtları silmez. Aynı isimdeki hizmetleri ve kayıtlı mesai saatlerini kullanır, eksik günleri ekler. Örnek hesap adreslerinden biri kullanımda ise ekleme yapılmaz. Normal başlatma için sonraki çalıştırmalarda `dotnet run` yeterlidir. Örnek kullanıcılar ve kayıtlar seçilen veritabanında kalır.

## Randevu akışı

RandevuService, klinik çalışma saatleriyle hekim müsaitliğinin kesiştiği aralıkta 15 dakika arayla başlangıç saatleri sunar. Hizmetin tamamı bu aralığa sığmalıdır. Örneğin müsaitliği 12.00’de sona eren bir hekim için 30 dakikalık muayenenin son başlangıcı 11.30’dur.

![Pamuk için hizmet, hekim ve saat seçimi](docs/randevu.webp)

Kayıt sırasında servis hayvanın sahibini ve uygunluğu yeniden kontrol eder. Aynı hekimin veya aynı hayvanın çakışan randevuları engellenir. Reddedilmiş ve iptal edilmiş kayıtlar saati kapatmaz. Yeni randevu **Bekliyor** durumuyla kaydedilir.

## Klinik ve hasta takibi

Aşağıdaki ekranlar farklı test kayıtlarından alınmıştır. Görselleri tam boyutta incelemek için üzerlerine tıklayabilirsiniz.

### Yönetim paneli

Admin, klinik çalışma saatlerini ve hekimlerin müsait olduğu zamanları ayrı ayrı tanımlar. Hizmet süresi ve ücretini **Hizmetler** bölümünden düzenler.

![Randevu, hizmet, hekim ve çalışma saati yönetimine açılan beş kart](docs/yonetim-paneli.webp)

### Klinik randevuları

Yönetici tüm hekimlerin randevularını aynı listede görür. Bekleyen yedi talep tarih sırasıyla listenin başında yer alır.

![Yedi bekleyen randevunun hekimleri, hizmetleri, saatleri ve ücretleri](docs/admin-randevulari.webp)

<details>
<summary>Tamamlanan, onaylanan ve reddedilen randevuları göster</summary>

![Klinik listesinin devamında farklı hayvanların randevu durumları](docs/randevu-gecmisi.webp)

</details>

### Veteriner hekimler ve hizmetler

Yönetici her hekimin uzmanlık alanını ve bağlı olduğu kullanıcı hesabını görebilir. Hizmet listesinden randevu sürelerini ve ücretleri düzenleyebilir.

<details>
<summary>Altı hekimin uzmanlık alanlarını ve örnek hesaplarını göster</summary>

![Veteriner hekimler ve hesapları](docs/veterinerler.webp)

</details>

<details>
<summary>On hizmetin sürelerini ve ücretlerini göster</summary>

![Muayeneden beslenme danışmanlığına kadar klinik hizmetleri](docs/hizmetler.webp)

</details>

### Veterinerin randevuları

Veteriner, kendisine atanan randevuların saatlerini ve durumlarını aynı tabloda görür. Elif Demir’in altı randevusundan ikisi onay bekliyor. Bunlar Boncuk’un aşı ve Mia’nın muayene randevuları.

![Elif Demir’in Boncuk, Mia ve Atlas için aldığı randevular](docs/hekim-randevulari.webp)

### Evcil hayvan ve aşı geçmişi

Üye, **Hayvanlarım** sayfasından hayvanın detayına girerek aşı geçmişini takip eder. Boncuk’un karma aşısı için sonraki doz tarihi 23 Aralık 2026, kuduz aşısı için 12 Nisan 2027 olarak kayıtlıdır.

![Boncuk’un bilgileri ile kuduz ve karma aşılarının uygulama ve sonraki doz tarihleri](docs/asi-gecmisi.webp)

### Tamamlanan muayenenin notu

Üye, **Randevularım → Detay** bölümünde tamamlanan muayenenin notunu okuyabilir. Elif Demir, Boncuk’un 6 Aralık 2026 tarihli muayenesine şu notu ekledi.

> Genel kontrol yapıldı. Aşı takvimi gözden geçirildi.

![Boncuk’un 10.00–10.30 arasındaki tamamlanan muayenesi ve Elif Demir’in notu](docs/muayene-notu.webp)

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

MVC, REST ve MCP randevu işlemlerinde RandevuService kullanır. MVC hayvan detayında kimlikle, MCP ise adla arama yapar. Her ikisi de AsiService üzerinden yalnızca oturumdaki üyenin hayvanlarına ait aşı kayıtlarını getirir. Hayvan sahibi kimliği araç parametresi olarak alınmaz.

### MCP testini tekrarlama

1. Kurulumdaki örnek kayıtları oluşturduysanız **demo.uye1@example.com** hesabıyla ve kurulumda seçtiğiniz parolayla giriş yapın. Kendi üye hesabınızla deniyorsanız kodda Boncuk yerine aşı kaydı olan hayvanınızın adını yazın.
2. Uygulamanın **Hayvanlarım** sayfasında F12 ile geliştirici araçlarını açın. Aşağıdaki kodu inceleyip Konsol sekmesinde çalıştırın. İstekler açık üye oturumunu kullanır ve kayıtları değiştirmez.
3. Konsolda dört araç adını ve Boncuk için iki aşı kaydını görmelisiniz. Sonraki doz tarihlerini **Hayvanlarım → Boncuk → Detay** ekranıyla karşılaştırın. Aşağıdaki Pamuk görselleri ayrı bir test oturumuna aittir.

<details>
<summary>Tarayıcıda çalışan JavaScript MCP istemcisi</summary>

```javascript
(async () => {
  const headers = {
    "Content-Type": "application/json",
    Accept: "application/json, text/event-stream"
  };
  async function istek(method, params, id) {
    const r = await fetch("/mcp", {
      method: "POST", headers, credentials: "same-origin", redirect: "manual",
      body: JSON.stringify({ jsonrpc: "2.0", id, method, params })
    });
    if (r.type === "opaqueredirect") throw Error("Üye hesabıyla giriş yapın.");
    if (!r.ok) throw Error("HTTP " + r.status);
    if (id === undefined) return;
    const sid = r.headers.get("Mcp-Session-Id");
    if (sid) headers["Mcp-Session-Id"] = sid;
    let mesaj;
    if (r.headers.get("Content-Type")?.includes("text/event-stream")) {
      const reader = r.body.pipeThrough(new TextDecoderStream()).getReader();
      let metin = "";
      try {
        while (!mesaj) {
          const { value, done } = await reader.read();
          if (done) throw Error("MCP yanıtı eksik.");
          const olaylar = (metin + value).split(/\r?\n\r?\n/);
          metin = olaylar.pop();
          for (const olay of olaylar) {
            const veri = olay.split(/\r?\n/).filter(x => x.startsWith("data:"))
              .map(x => x.slice(5)).join("\n").trim();
            if (!veri) continue;
            const m = JSON.parse(veri);
            if (m.id === id) { mesaj = m; break; }
          }
        }
      } finally { await reader.cancel(); }
    } else mesaj = await r.json();
    if (mesaj.error) throw Error(mesaj.error.message);
    return mesaj.result;
  }
  const bilgi = await istek("initialize", {
    protocolVersion: "2025-06-18", capabilities: {},
    clientInfo: { name: "KlinikTest", version: "1.0" }
  }, 1);
  headers["MCP-Protocol-Version"] = bilgi.protocolVersion;
  await istek("notifications/initialized", {});
  console.table((await istek("tools/list", {}, 2)).tools.map(t => t.name));
  const sonuc = await istek("tools/call", {
    name: "asi_takvimi", arguments: { hayvanAdi: "Boncuk" }
  }, 3);
  console.log(sonuc.content[0].text);
})();
```

</details>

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
