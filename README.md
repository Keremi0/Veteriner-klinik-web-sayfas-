# Klinik Sakarya – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci:** Kerem Mert Yıldızbayrak  
**Numara:** B241200051  
**Ders:** Web Programlama (2026–2027 Güz Dönemi)  
**Ders: Gurubu** A
**GitHub:** [Proje deposu](https://github.com/Keremi0/Veteriner-klinik-web-sayfas-)

## Proje Hakkında

Klinik Sakarya; klinik, veteriner, evcil hayvan, aşı, muayene ve randevu işlemlerini tek bir web uygulamasında yönetmek için geliştirilmiştir. Admin, Veteriner ve Member olmak üzere üç kullanıcı rolü bulunmaktadır.

![Klinik Sakarya ana sayfası](docs/screenshots/home.webp)

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- SQL Server, Entity Framework Core (Code First) ve LINQ
- ASP.NET Core Identity
- HTML, CSS, JavaScript, Bootstrap ve Razor Views
- REST API, Model Context Protocol (MCP)
- Git ve GitHub

## Sistem Özellikleri ve Kullanıcı Panelleri

### Admin Paneli

Klinik, çalışma saatleri, hizmet, veteriner, hayvan sahibi, evcil hayvan, aşı ve randevu yönetimini gerçekleştirir. REST API test ekranı da yönetici panelinden açılır.

![Admin paneli](docs/screenshots/admin-panel.webp)
![Admin yönetim modülleri](docs/screenshots/admin-yonetim.webp)

### Veteriner Paneli

Veterinerler hizmetlerini, müsaitliklerini ve yetkili oldukları hastaları görüntüleyebilir; randevuları onaylayabilir veya reddedebilir, muayene notları ve aşı kayıtları oluşturabilir.

![Veteriner paneli](docs/screenshots/veteriner-panel.webp)
![Veteriner yönetim alanları](docs/screenshots/veteriner-yonetim.webp)

### Üye Paneli

Hayvan sahipleri profil ve evcil hayvan kayıtlarını yönetebilir; uygun randevu saatlerini seçebilir, aşı ve muayene geçmişini takip edebilir ve MCP istemcisini kullanabilir.

![Üye paneli](docs/screenshots/uye-panel.webp)
![Üye yönetim alanları](docs/screenshots/uye-yonetim.webp)

## Uygulama Mimarisi ve Veritabanı

Uygulama MVC mimarisiyle hazırlanmıştır. Model, View, Controller, ViewModel ve servis katmanları ayrıdır. Randevu, aşı ve hasta yetkisi gibi iş kuralları servislerde yönetilir; veriler EF Core ile SQL Server üzerinde saklanır.

### ER Diyagramı

- Klinikler; hizmetler, çalışma saatleri ve veterinerlerle bire-çok ilişkilidir.
- Veterinerler ve hizmetler, `VeterinerHizmetleri` bağlantı tablosuyla çoktan çoğa ilişkilidir.
- Hayvan sahipleri birden fazla evcil hayvana; evcil hayvanlar birden fazla aşı kaydı ve randevuya sahip olabilir.
- Randevular klinik, hizmet, veteriner ve evcil hayvan bilgileriyle ilişkilidir.
- `AspNetUsers` kullanıcı hesaplarını, `VeterinerHastalari` ise manuel hasta erişim yetkilerini tutar.

![SQL Server ER diyagramı](docs/screenshots/er-diyagrami.webp)

## Randevu ve Aşı Takip Sistemi

Randevu saatleri klinik çalışma saatleri, veteriner müsaitliği ve hizmet süresine göre 15 dakikalık seçeneklerle hesaplanır. Çakışan randevular elenir ve kayıt anında tekrar kontrol edilir. Randevular Bekliyor, Onaylandı, Reddedildi, İptal Edildi veya Tamamlandı durumlarında takip edilir.

Aşı takip sistemi sonraki doz tarihini değerlendirerek aşıları planlanmamış, güncel, yaklaşan (1–7 gün), bugün, gecikmiş veya tamamlanmış olarak sınıflandırır.

## REST API

Admin panelinde randevular klinik, veteriner ve durum bilgilerine göre filtrelenebilir. API, LINQ sorguları ve DTO/projeksiyonlar aracılığıyla JSON veri sunar.

| Metot | Endpoint | İşlev |
| --- | --- | --- |
| GET | `/api/admin/randevular` | Randevuları listeler. |
| GET | `/api/admin/randevular/{id}` | Randevu detayını sorgular. |
| GET | `/api/klinik/asi-takvimi` | Aşı takvimini sorgular. |
| GET | `/api/klinik/uygun-saatler` | Uygun randevu saatlerini sorgular. |
| POST | `/api/klinik/randevu-olustur` | Randevu oluşturur. |

**Gerçek istek:** `GET /api/admin/randevular/2`  
**Sonuç:** 200 OK – 86 ms – 1 kayıt

```json
{
  "randevuId": 2,
  "evcilHayvanId": 2,
  "klinikId": 1,
  "veterinerId": 1,
  "hizmetId": 4,
  "hizmetAdi": "Çürük Tedavi",
  "baslangicTarihi": "2026-12-21T15:15:00",
  "bitisTarihi": "2026-12-21T16:15:00",
  "sureDakika": 60,
  "ucret": 1000,
  "durum": "IptalEdildi"
}
```

![REST API isteği ve JSON cevabı](docs/screenshots/rest-api.webp)

## MCP Entegrasyonu

Üye panelinden erişilen MCP web istemcisi, Streamable HTTP yöntemiyle `/mcp` adresine bağlanmak ve araçları kullanmak için tasarlanmıştır.

| Araç | Görevi |
| --- | --- |
| `asi_takvimi` | Evcil hayvanın aşı kayıtlarını sorgular. |
| `uygun_saatler` | Uygun randevu saatlerini sorgular. |
| `randevu_olustur` | Kullanıcı onayıyla randevu oluşturur. |

**Bağlantı testi:** `tools/list` — HTTP 200 — 389 ms — 3 araç bulundu.

![MCP sunucu bağlantısı](docs/screenshots/mcp-baglanti.webp)
![MCP araç listesi ve JSON şeması](docs/screenshots/mcp-arac-listesi.webp)

Örnek araç çağrısı: `{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"asi_takvimi","arguments":{"hayvanId":1}}}`

## Güvenlik

- ASP.NET Core Identity ile üyelik ve üç rol üzerinden yetkilendirme.
- Kullanıcıların kendi kayıtlarına ve veterinerlerin yetkili hastalarına erişmesi.
- Aktif/pasif hesap kontrolü, form doğrulama ve antiforgery koruması.
- Randevu çakışma kontrolü ve veritabanı bütünlük kısıtları.

## Kurulum

.NET 10 SDK ve SQL Server gereklidir. Projeyi klonlayıp veritabanı bağlantısını kendi SQL Server ortamınıza göre yapılandırın.

```bash
git clone https://github.com/Keremi0/Veteriner-klinik-web-sayfas-
cd Veteriner-klinik-web-sayfas-/webproglamlamaproje
dotnet restore
dotnet ef database update
dotnet run
```

Bağlantı dizesi ve parolalar GitHub'da paylaşılmamalıdır.

## Sonuç ve Testler

Veteriner, hayvan sahibi, evcil hayvan ve aşı yönetimi geliştirme sırasında test edilmiştir. Ekran görüntüleri üç kullanıcı panelini, SSMS ER diyagramını, REST API detay sorgusunu ve MCP araç keşfini belgelemektedir. Diğer API durum kodları ve ayrı MCP araç çağrılarının sonuçları bu görüntülerde doğrulanmamıştır.
