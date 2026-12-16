# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- G231210082-Ebubekir Doğan
- G231210066-Şahin Bağcı
- Ders grubu — 2/A
- GitHub deposu — https://github.com/SahinBagci/veteriner-klinik-randevu

## Proje Açıklaması

Bu proje, Web Programlama dersi kapsamında ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir. Hayvan sahipleri evcil hayvanlarını sisteme kaydeder, uygun saatlere randevu alır ve hayvanlarının aşı geçmişini takip eder. Veteriner hekimler randevuları onaylar veya reddeder ve tamamlanan muayeneler için not ekler.

Projede ayrıca uygun randevu saatlerini ve aşı takvimini sorgulamaya yönelik bir REST API ile yapay zekâ asistanlarının yetkileri dahilinde bu bilgileri sorgulamasını ve randevu oluşturmasını sağlayan bir MCP sunucusu yer alır.

## Kurulum ve Çalıştırma

**Gereksinim:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Veritabanı SQLite olduğu için ayrıca bir veritabanı sunucusu kurulmaz. MCP Inspector ile denemek için ayrıca [Node.js](https://nodejs.org) gerekir.

Proje üç yoldan açılıp çalıştırılabilir; üçünde de uygulama `http://localhost:5000` adresinde açılır.

**Terminal:**

```bash
git clone https://github.com/SahinBagci/veteriner-klinik-randevu.git
cd veteriner-klinik-randevu
dotnet run
```

**Visual Studio 2026:** `VeterinerKlinik.slnx` dosyası açılır, üstteki çalıştırma profili `http` seçiliyken F5 (hata ayıklayarak) ya da Ctrl+F5 ile başlatılır. `https` profili seçilirse ilk çalıştırmada geliştirme sertifikasına güvenilip güvenilmeyeceği sorulur. Visual Studio 2022 .NET 10'u desteklemediği için Visual Studio 2026 gerekir.

**Visual Studio Code:** Proje klasörü açılır. VS Code önerilen **C# Dev Kit** eklentisini kurmayı teklif eder. Eklenti kurulduktan sonra F5 ile "Veteriner Kliniği (http://localhost:5000)" yapılandırması derleyip başlatır ve tarayıcıyı açar. Eklenti olmadan da VS Code içindeki terminalde `dotnet run` yeterlidir.

İlk çalıştırmada proje klasöründe `veteriner.db` dosyası oluşur. Migration'lar otomatik uygulanır ve aşağıdaki başlangıç verisi eklenir:

- 3 rol
- 2 Admin hesabı
- 1 klinik (çalışma saatleriyle)
- 5 hizmet, 4 uzmanlık
- 1 veteriner
- Demo veri: 2 üye, 3 hayvan, aşı kayıtları, geçmiş ve gelecek randevular, muayene notları

Demo verideki tarihler uygulamanın ilk açıldığı güne göre hesaplanır. Böylece her zaman gecikmiş ve yaklaşan bir aşı, tamamlanmış ve onay bekleyen randevular bulunur.

| Rol | E-posta | Parola | Not |
| --- | --- | --- | --- |
| Admin | `G231210066@sakarya.edu.tr` | `sau` | |
| Admin | `G231210082@sakarya.edu.tr` | `sau` | |
| Veteriner | `veteriner@klinik.test` | `sau` | Dr. Ayşe Yılmaz |
| Üye | `ali@demo.test` | `sau` | Ali Veli: Pamuk (kedi) ve Karabaş (köpek) |
| Üye | `ayse@demo.test` | `sau` | Ayşe Kaya: Işık (kedi) |

Kayıt sayfasından açılan her hesap **Üye** rolündedir. Veteriner hesaplarını Admin, veteriner eklerken açar.

Veritabanını baştan kurmak için uygulama kapalıyken `veteriner.db`, `veteriner.db-shm` ve `veteriner.db-wal` dosyalarını silip `dotnet run` ile yeniden başlatın.

## ER Diyagramı

Veritabanı SQLite, erişim Entity Framework Core ile. Kullanıcılar ASP.NET Core Identity tablolarında tutulur (`Kullanici`, Identity'nin `AspNetUsers` tablosudur). Roller: `Admin`, `Veteriner`, `Uye`.

```mermaid
erDiagram
    Klinik ||--o{ CalismaSaati : "çalışma saatleri"
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : "çalışır"
    Kullanici |o--o| Veteriner : "hesabı"
    Kullanici ||--o{ EvcilHayvan : sahibi
    Veteriner ||--o{ VeterinerUzmanlik : ""
    Uzmanlik ||--o{ VeterinerUzmanlik : ""
    Veteriner ||--o{ VeterinerHizmet : ""
    Hizmet ||--o{ VeterinerHizmet : ""
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : ""
    Hizmet ||--o{ Randevu : ""
    Veteriner ||--o{ Randevu : ""
    Randevu ||--o| MuayeneNotu : "notu"

    Kullanici {
        string Id PK
        string Email
        string AdSoyad
        string McpAnahtari "benzersiz, boş olabilir"
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    CalismaSaati {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeOnly Baslangic
        TimeOnly Bitis
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string AdSoyad
        string Telefon
        string KullaniciId FK "benzersiz, boş olabilir"
    }
    VeterinerUzmanlik {
        int VeterinerId PK, FK
        int UzmanlikId PK, FK
    }
    VeterinerHizmet {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly Baslangic
        TimeOnly Bitis
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        DateTime Baslangic
        DateTime Bitis
        int SureDakika "hizmetten kopyalanır"
        decimal Ucret "hizmetten kopyalanır"
        RandevuDurumu Durum
        string RedNedeni
        DateTime OlusturmaTarihi
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK "benzersiz"
        string Notlar
        DateTime OlusturmaTarihi
    }
```

- `VeterinerUzmanlik` ve `VeterinerHizmet` çoka çok ara tablolarıdır: bir hekimin birden çok uzmanlığı olur ve birden çok hizmet verebilir.
- Randevunun süresi ve ücreti kayıt anında hizmetten kopyalanır; hizmetin fiyatı sonradan değişirse eski randevular etkilenmez.
- `Durum`: `Bekliyor` (oluşunca), `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`.
- Randevusu olan hayvan, hekim ve hizmet silinemez (`Restrict`). Hayvan silinirse aşı kayıtları, randevu silinirse muayene notu da silinir (`Cascade`). Hekim hesabı silinirse `Veteriner.KullaniciId` boşalır.

## Ekran Görüntüleri

### Ana sayfa

![Ana sayfa](docs/site-ana-sayfa.png)

### Hayvan sahibi (Üye)

Üye kendi hayvanlarını kaydeder. Başka bir üyenin hayvanı adres çubuğunda id değiştirilerek açılamaz; `404` döner.

![Hayvanlarım](docs/site-hayvanlarim.png)

Hayvanın detay sayfasında aşı kayıtları bir aşı karnesi olarak gösterilir. Her aşı bir satırdır: yapılan dozlar mühürle, sıradaki doz boş daireyle gösterilir ve tarihi geçmiş doz kırmızı "gecikti" damgasıyla işaretlenir. Bir kaydı düzenlemek ya da silmek için mührüne tıklanır.

![Hayvan detayı ve aşı karnesi](docs/site-asi-takvimi.png)

Randevu alırken hizmet ve tarih seçilince uygun saatler hekim hekim listelenir.

![Randevu alma](docs/site-randevu-al.png)

Seçilen saat dolu ya da hekimin müsaitliği dışındaysa, veya hizmet süresi başka bir randevuyla çakışıyorsa, randevu alınmaz ve neden gösterilir.

![Çakışma uyarısı](docs/site-cakisma-uyarisi.png)

Randevularım sayfasında randevular durumlarıyla listelenir. Bekleyen veya onaylanmış randevular iptal edilebilir. Tamamlanan randevunun muayene notu detay sayfasında okunur.

![Randevularım](docs/site-randevularim.png)

### Veteriner paneli

Veteriner yalnızca kendi randevularını görür. Bekleyen randevuyu onaylar veya nedeniyle reddeder, onaylanmış randevuyu tamamlar ve tamamlanan randevuya muayene notu yazar.

![Veteriner paneli](docs/site-veteriner-paneli.png)

### Admin paneli

Admin ana sayfasında özet sayılar ve yönetim ekranlarının bağlantıları bulunur: klinik, hizmet, uzmanlık, veteriner, kullanıcı ve randevu.

![Admin paneli](docs/site-admin-paneli.png)

Admin bütün randevuları görür. Bekleyen ve onaylanmış randevuları düzenleyebilir (düzenleme de çakışma kurallarından geçer) ve randevuları silebilir.

![Admin randevu yönetimi](docs/site-admin-randevular.png)

### Doğrulama

Formlar hem tarayıcıda (jQuery Validation) hem sunucuda (`ModelState`) doğrulanır. Ondalık sayılar Türkçe biçimde girilir (ör. `4,5`).

![Form doğrulama](docs/site-dogrulama.png)

## REST API

Bütün uçlar `/api` altındadır ve entity yerine DTO döndürür. Hata cevapları tek biçimdedir: `{"hata": "Türkçe neden"}`.

| Uç | Yetki | Açıklama | Kodlar |
| --- | --- | --- | --- |
| `GET /api/veterinerler` | Herkes | Hekimler, uzmanlıkları ve verdiği hizmetler | 200 |
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | O gün o hizmeti verebilen ve boş saati olan hekimler (LINQ ile süzülür) | 200, 400, 404 |
| `POST /api/randevular` | Üye | Randevu oluşturur ("Onay bekliyor"); kural ihlalinde nedeniyle 400 | 201, 400, 401 |
| `GET /api/randevular/{id}` | Giriş yapmış | Randevu ayrıntısı (yalnızca ilgili kişiler görür) | 200, 404, 401 |
| `GET /api/hayvanlar` | Üye | Kullanıcının kendi hayvanları | 200, 401 |
| `GET /api/hayvanlar/{id}/asilar` | Üye | Hayvanın aşı geçmişi ve yaklaşan aşılar (yalnızca sahibi) | 200, 404, 401 |
| `GET /api/raporlar/hizmet-ciro?baslangic=&bitis=` | Admin | Hizmetlere göre randevu sayısı ve ciro | 200, 400, 401, 403 |

**Kimlik doğrulama.** Tarayıcıdan giriş çereziyle, tarayıcı dışından (curl, Postman, MCP) kişisel erişim anahtarıyla çağrılır. Anahtar, giriş yaptıktan sonra **Profil** sayfasındaki "Anahtar üret" düğmesiyle alınır ve `Authorization: Bearer <anahtar>` başlığıyla gönderilir. Anahtar yoksa veya yanlışsa **401**, rol yetmiyorsa **403** döner (giriş sayfasına yönlendirme yapılmaz). Yeni anahtar üretilince eskisi geçersiz olur.

Aşağıdaki örnekler uygulamanın verdiği cevaplardır (uzun listeler kısaltıldı) (seed verisi: Dr. Ayşe Yılmaz, hekim no 1; Muayene, hizmet no 1). Örneklerdeki tarih ve id'ler boş bir veritabanında yapılan denemeden alındı; demo verinin tarihleri uygulamanın ilk açıldığı güne göre hesaplandığı için çalıştırıldığında birebir aynı olmaz.

### Uygun hekimler ve saatler

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
```

`200 OK`

```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Ayşe Yılmaz",
    "klinikAdi": "Sakarya Veteriner Kliniği",
    "uygunSaatler": ["09:00", "09:30", "10:00", "10:30", "11:00", "11:30", "12:00", "12:30",
                     "13:00", "13:30", "14:00", "14:30", "15:00", "15:30", "16:00", "16:30"]
  }
]
```

Hekim o gün müsait değilse veya bütün saatleri doluysa listede yer almaz; kimse uygun değilse `[]` döner. Dolu saatler ve hizmet süresi mesai sonunu aşan saatler listelenmez.

| İstek | Cevap |
| --- | --- |
| `?tarih=2026-12-21` (hizmetId yok) | `400` `{"hata": "hizmetId ve tarih zorunludur. Örnek: /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15"}` |
| `?hizmetId=1&tarih=2026-12-01` (geçmiş gün) | `400` `{"hata": "Geçmiş bir tarih için uygun hekim aranamaz."}` |
| `?hizmetId=99&tarih=2026-12-21` | `404` `{"hata": "Hizmet bulunamadı."}` |

### Hekim listesi

```http
GET /api/veterinerler
```

`200 OK`

```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Ayşe Yılmaz",
    "klinikId": 1,
    "klinikAdi": "Sakarya Veteriner Kliniği",
    "uzmanliklar": ["Cerrahi", "Küçük Hayvan"],
    "hizmetler": [
      { "id": 2, "ad": "Aşı", "sureDakika": 15, "ucret": 350.0 },
      { "id": 1, "ad": "Muayene", "sureDakika": 30, "ucret": 500.0 }
    ]
  }
]
```

(Kısaltıldı: hekim beş hizmetin hepsini verir.)

### Randevu oluşturma

```http
POST /api/randevular
Authorization: Bearer <anahtar>
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-21T10:00:00" }
```

`201 Created`, `Location: /api/randevular/1`

```json
{
  "id": 1,
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "sahipAdi": "Ali Veli",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "veterinerId": 1,
  "veterinerAdi": "Dr. Ayşe Yılmaz",
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:30:00",
  "sureDakika": 30,
  "ucret": 500.0,
  "durum": 0,
  "durumAdi": "Onay bekliyor",
  "redNedeni": null,
  "muayeneNotuVar": false,
  "olusturmaTarihi": "2026-12-12T13:05:14"
}
```

Kurallar MVC'deki randevu ekranıyla aynı serviste (`RandevuService`) kontrol edilir: hayvan kullanıcıya ait olmalı, hekim o hizmeti vermeli, saat hekimin müsaitliği içinde olmalı, hizmet süresi boyunca başka randevuyla çakışmamalı, başlangıç `:00` veya `:30` olmalı, geçmiş saat ve 90 günden sonrası olmamalı.

| İstek | Cevap |
| --- | --- |
| Aynı hekime aynı saatte ikinci randevu | `400` `{"hata": "Veterinerin bu saatlerle çakışan başka bir randevusu var."}` |
| `"baslangic": "2026-12-21T10:15:00"` | `400` `{"hata": "Randevular yarım saatlik dilimlerle alınır (ör. 10:00, 10:30)."}` |
| `Authorization` başlığı yok | `401` |
| `GET /api/randevular/99` | `404` `{"hata": "Randevu bulunamadı."}` |

### Hayvanın aşı takvimi

```http
GET /api/hayvanlar/1/asilar
Authorization: Bearer <anahtar>
```

`200 OK`

```json
{
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "gecmis": [
    { "id": 2, "asiAdi": "Karma", "yapildigiTarih": "2026-11-10", "sonrakiDozTarihi": "2027-01-10" },
    { "id": 1, "asiAdi": "Kuduz", "yapildigiTarih": "2025-12-01", "sonrakiDozTarihi": "2026-12-01" }
  ],
  "yaklasan": [
    { "asiAdi": "Kuduz", "tarih": "2026-12-01", "gecikti": true },
    { "asiAdi": "Karma", "tarih": "2027-01-10", "gecikti": false }
  ]
}
```

Başka bir üyenin hayvanının id'si yazılırsa, hayvanın varlığı da belli olmasın diye `404` `{"hata": "Hayvan bulunamadı."}` döner.

### Hizmet ciro raporu (Admin)

```http
GET /api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31
Authorization: Bearer <admin-anahtarı>
```

`200 OK`

```json
{
  "baslangic": "2026-12-01",
  "bitis": "2026-12-31",
  "toplamRandevu": 1,
  "toplamTamamlanan": 1,
  "toplamCiro": 500.0,
  "hizmetler": [
    { "hizmetId": 1, "hizmetAdi": "Muayene", "randevuSayisi": 1, "tamamlananSayisi": 1, "ciro": 500.0 },
    { "hizmetId": 2, "hizmetAdi": "Aşı", "randevuSayisi": 0, "tamamlananSayisi": 0, "ciro": 0 }
  ]
}
```

(Kısaltıldı: randevusu olmayan hizmetler de 0 ile listelenir.) Randevu sayısına iptal edilen ve reddedilen randevular girmez; ciro yalnızca tamamlanan randevuların kayıt anındaki ücretinden hesaplanır. İki tarih de dahildir. Üye anahtarıyla `403`, bitiş başlangıçtan önceyse `400` `{"hata": "Bitiş tarihi başlangıç tarihinden önce olamaz."}` döner.

## MCP Sunucusu

Uygulama, yapay zekâ asistanlarının ve MCP istemcilerinin (MCP Inspector, VS Code vb.) çağırabileceği bir MCP sunucusu içerir. Sunucu resmî C# SDK'sı `ModelContextProtocol.AspNetCore` ile yazıldı ve uygulamanın içinde `/mcp` adresinde çalışır (Streamable HTTP, durumsuz).

- **Yetkilendirme:** `/mcp` yalnızca Profil sayfasında üretilen anahtarla açılır (`Authorization: Bearer <anahtar>`); anahtarsız veya yanlış anahtarlı istek `401` alır. Giriş çereziyle MCP'ye bağlanılamaz.
- **Yalnızca kendi verisi:** Araçlar giriş yapan kullanıcının kimliğini anahtardan alır; hayvan ve randevu araçları yalnızca o kullanıcının hayvanlarıyla çalışır.
- **İş kuralları tek yerde:** Araçlar MVC ve REST API'nin kullandığı servisleri (`RandevuService`, `HizmetService`, `AsiService`, `EvcilHayvanService`) çağırır; kendi kuralları yoktur. Bu yüzden MCP'den alınan randevu da sitedeki kuralların hepsine uyar.

| Araç | Tür | Girdiler | Ne yapar |
| --- | --- | --- | --- |
| `hizmetler` | Okur | — | Klinik hizmetlerini süre, ücret ve veren hekimlerle listeler |
| `uygun_saatler` | Okur | `hizmet` (ad), `tarih`, `veteriner` (isteğe bağlı, hekim adı) | O gün o hizmet için hekim hekim boş saatleri ve hekim numaralarını verir |
| `asi_takvimi` | Okur | `hayvanAdi` | Kullanıcının hayvanının yaklaşan (gecikmiş olanlar dahil) ve geçmiş aşıları |
| `randevu_olustur` | **Yazar** | `hayvanAdi`, `hizmet` (ad), `veterinerId` (hekim no), `tarih`, `saat` | Randevuyu "Onay bekliyor" durumunda oluşturur |

Hizmet ve hayvan adları Türkçe büyük/küçük harf farkı gözetmeden aranır ("AŞI", "pamuk"). Tarih `2026-12-21`, `21.12.2026`, `bugün` veya `yarın` yazılabilir. Hekim numarası `uygun_saatler` sonucunda yazar; asistan önce boş saate bakıp sonra randevu oluşturur. Bir kural tutmazsa araç Türkçe nedenle hata döner ve kayıt oluşmaz.

### Örnek konuşma akışı

(REST örneklerinde olduğu gibi buradaki tarihler de denemeden alındı; demo veride farklı olur.)

Kullanıcı: *"Pamuk'un aşısı ne zaman? 21 Aralık'ta aşı için randevu alabilir miyim?"*

`asi_takvimi` `{"hayvanAdi": "pamuk"}`:

```text
Pamuk için aşı takvimi:
Yaklaşan aşılar:
- Kuduz: 01.12.2026 (11 gün gecikti)
- Karma: 10.01.2027 (29 gün sonra)
Geçmiş aşılar (en yeni üstte):
- Karma: 10.11.2026 (sonraki doz 10.01.2027)
- Kuduz: 01.12.2025 (sonraki doz 01.12.2026)
```

`uygun_saatler` `{"hizmet": "aşı", "tarih": "21.12.2026"}`:

```text
21.12.2026 Pazartesi, Aşı (15 dakika, 350 TL) için uygun saatler:
- Dr. Ayşe Yılmaz (hekim no 1): 09:00, 09:30, 10:00, 10:30, 11:00, 11:30, 12:00, 12:30, 13:00, 13:30, 14:00, 14:30, 15:00, 15:30, 16:00, 16:30
```

`randevu_olustur` `{"hayvanAdi": "Pamuk", "hizmet": "Aşı", "veterinerId": 1, "tarih": "2026-12-21", "saat": "11:30"}`:

```text
Randevu oluşturuldu (randevu no 2): Pamuk, Aşı, Dr. Ayşe Yılmaz, 21.12.2026 Pazartesi 11:30–11:45 (15 dakika, 350 TL). Durum: Onay bekliyor; veteriner veya Admin onaylayınca kesinleşir.
```

Aynı istek ikinci kez gönderilirse araç hata döner: *"Randevu oluşturulamadı: Veterinerin bu saatlerle çakışan başka bir randevusu var."*

### MCP Inspector ile bağlanma

1. Uygulamayı çalıştırın (`http://localhost:5000`), üye olarak giriş yapıp **Profil** sayfasından anahtar üretin.
2. Inspector'ı başlatın: `npx @modelcontextprotocol/inspector`
3. **Add Servers** ile bir sunucu ekleyin: **Transport** `streamable-http`, **URL** `http://localhost:5000/mcp`
4. Sunucunun **Settings → Custom Headers** bölümüne başlık adı `Authorization`, değeri `Bearer <anahtar>` girin; ardından sunucuyu bağlayın (**Connected** görünür).
5. **Tools** sekmesinde dört araç görünür; bir aracı seçip girdileri doldurarak **Execute Tool** ile çağırın.

### MCP Inspector'dan çağrı

Görüntüler demo veriyle alındı: demo üye `ali@demo.test` ile giriş yapılıp Profil sayfasından üretilen anahtarla bağlanıldı. Veri yazan `randevu_olustur` aracının girdileri (hayvan ve hizmet adı küçük harfle yazıldı, hekim numarası `uygun_saatler` sonucundan):

![MCP Inspector: randevu_olustur girdileri](docs/mcp-randevu-olustur-girdi.png)

Sonuç: randevu "Onay bekliyor" durumunda oluştu ve sitede Randevularım sayfasında da görünür.

![MCP Inspector: randevu_olustur sonucu](docs/mcp-randevu-olustur-sonuc.png)

Aynı bağlantıda `asi_takvimi` aracı (`hayvanAdi: "pamuk"`). Demo veride Pamuk'un kuduz aşısı gecikmiş, karma aşısı yaklaşıyor:

![MCP Inspector: asi_takvimi sonucu](docs/mcp-asi-takvimi.png)
