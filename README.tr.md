< [English](README.md) | Türkçe >

# Kaydetmail

[![Backend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml)
[![Frontend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml)
[![Lisans: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue.svg)](LICENSE)

Kaydetmail, IMAP/SMTP posta kutuları için Türkçe arayüzlü, çok hesap destekli bir posta istemcisidir. Bu monorepo, `frontend/` altındaki Flutter uygulamasını, `backend/` altındaki .NET 10 API'sini ve `docs/` altındaki ortak dokümanları bir arada tutar. Uygulama, cihazda şifreli olarak saklanan önbellek sayesinde çevrimdışı da çalışır ve bir hesabı iki şekilde bağlar: Kaydetmail sunucusu üzerinden ya da doğrudan posta sunucusuna.

## Özellikler

- Çok hesaplı gelen kutusu, birleşik gelen kutusu görünümü, standart klasörler, iç içe özel klasörler ve renkli etiketler.
- Okuma ve konuşma görünümü; yanıtla, tümünü yanıtla ve ilet; ek dosyalı ileti yazma, taslaklar, şablonlar, hazır metinler ve birden çok imza.
- Hesap, klasör ve etiket filtreleriyle arama; önbellekteki postada yerel arama.
- Zamanlanmış gönderim, gönderimi geri alma ve teslim edildiği belirsiz bir iletiyi asla yeniden göndermeyen giden kutusu.
- Şifreli çevrimdışı önbellek: bağlantı olmadan posta okunur, bekleyen değişiklikler sonra eşitlenir.
- Yeni posta bildirimleri: Android'de sunucu hesapları için FCM push (iOS APNs kurulumu henüz yok), doğrudan hesaplarda yerel bildirim.
- Sunucu hesaplarında cihaz oturumlarını listeleme ve uzaktan kapatma.
- Android, iOS ve Linux masaüstü derlemeleri (bkz. [`frontend/README.md`](frontend/README.md)).

## Hesap bağlamanın iki yolu

Hesabın bağlanma şekli hesap eklenirken seçilir ve sonradan değişmez. Değiştirmek için hesabı silip yeniden eklemek gerekir.

| | Sunucu modu | Doğrudan mod |
|---|---|---|
| Bağlandığı yer | Kaydetmail API | kendi IMAP/SMTP sunucularınız |
| Posta nerede saklanır | sunucuda, cihazda önbellek | yalnız cihazda (şifreli SQLite) |
| Yeni posta bildirimi | sunucudan FCM push (Android; iOS APNs kurulumu yok) | uygulama açıkken, ayrıca Android'de arka plan kontrolü |
| Zamanlanmış gönderim | sunucu gönderir, uygulama kapalı olsa da | bu cihaz: uygulama çalışırken ya da Android arka plan kontrolünde |
| Sabitleme, etiket, kişi, şablon, imza | sunucuda tutulur, hesapla birlikte taşınır | yalnız bu cihazda |
| Cihaz oturumları | listelenir ve iptal edilebilir | yok |

Bilinen sınırlar:

- Sunucu hesaplarında iOS push (APNs) henüz kurulmadı. Bkz. [`frontend/README.md`](frontend/README.md).
- Doğrudan hesaplarda iOS için henüz arka plan kontrolü yok; yeni posta yalnızca uygulama açıkken fark edilir.
- Doğrudan modda iOS'ta zamanlanmış gönderim, uygulama yeniden açılana kadar bekler; Android'de düzenli arka plan kontrolünde gönderilir.
- Doğrudan modda Gmail ve Outlook.com, IMAP/SMTP için uygulama şifresi ister. XOAUTH2 henüz desteklenmiyor.
- S/MIME doğrulaması yalnızca sunucu modunda vardır: doğrudan modda imza doğrulanamaz olarak gösterilir. OpenPGP doğrulama ve şifre çözme desteklenmez.
- Doğrudan modda ASCII dışı metin için IMAP araması yapılamaz; bu aramalar cihazda çalışır.

Katmanlar, ayrıntılar ve test düzeni için: [`docs/direct-mode.md`](docs/direct-mode.md) ve [`docs/adr/0001-direct-mail-engine.md`](docs/adr/0001-direct-mail-engine.md).

## Eşitleme nasıl çalışır

Aşağıdaki şema iki modu birlikte gösterir. Sunucu modunda arka plan eşitleme, her hesabın klasörlerini IMAP üzerinden PostgreSQL'e aktarır ve uygulama bu kopyayı API üzerinden okur. `POST /api/folders/{id}/sync` yalnızca hemen eşitleme ister. Doğrudan modda uygulama posta sunucusuyla kendisi konuşur ve cihazdaki şifreli depoyu güncel tutar. Her iki modda da kullanıcı değişikliği önce posta sunucusuna gider, yerel kopya ancak sunucu kabul ettikten sonra güncellenir; yine de taşıma veya etiket değişikliği listede hemen görünür ve sunucu reddederse geri alınır.

```mermaid
flowchart LR
  app["Uygulama"]
  subgraph backendMode["Sunucu modu"]
    api["Kaydetmail API"]
    mailA[("Posta sunucusu")]
    dbA[("PostgreSQL")]
    bgA["Arka plan eşitleme"]
    api <-->|"IMAP / SMTP"| mailA
    api -->|"sunucu onayladıktan sonra"| dbA
    mailA -.->|"yeni posta"| bgA
    bgA -->|"kaydet"| dbA
    dbA -->|"önbellekteki posta"| api
    api -->|"push"| app
  end
  subgraph directMode["Doğrudan mod"]
    syncB["Doğrudan eşitleme"]
    mailB[("Posta sunucusu")]
    storeB[("Cihazdaki şifreli depo")]
    syncB <-->|"IMAP / SMTP"| mailB
    syncB -->|"sunucu onayladıktan sonra"| storeB
    storeB -->|"önbellekteki posta"| app
  end
  app -->|"kullanıcı değişikliği"| api
  app -->|"kullanıcı değişikliği"| syncB
```

## Hızlı başlangıç

Backend (PostgreSQL, GreenMail, migration'lar ve 8080 portundaki API):

```bash
cd backend
cp .env.example .env        # Jwt__Key en az 32 karakter olsun
docker compose up --build
```

Docker kullanmadan: [`backend/docs/tr/development.md`](backend/docs/tr/development.md).

Flutter uygulaması:

```bash
cd frontend
flutter pub get
flutter run                 # ayarlardaki backend'e bağlanır
```

Android emülatöründen yerelde çalışan API'ye bağlanmak için adresi backend'in kullandığı porta göre değiştirin (Compose yığınında `8080`):

```bash
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:8080
```

Linux masaüstü derlemesi ve gereken sistem paketleri [`frontend/README.md`](frontend/README.md) içinde anlatılır.

## Dokümanlar

- [`frontend/README.md`](frontend/README.md): uygulama özellikleri, mimari, push, Linux masaüstü, testler.
- [`backend/README.md`](backend/README.md): API hızlı başlangıcı ve mimari, API referansı, kimlik doğrulama, yapılandırma ile üretim dokümanlarına bağlantılar.
- [`docs/direct-mode.md`](docs/direct-mode.md): doğrudan hesap modu, çalışan ve çalışmayan kısımlar.
- [`docs/adr/0001-direct-mail-engine.md`](docs/adr/0001-direct-mail-engine.md): doğrudan posta motorunun neden bu şekilde kurulduğu.
- [`AGENTS.md`](AGENTS.md): geliştirme komutları ve repo kuralları.

## Katkı, güvenlik ve lisans

Katkı için: [`CONTRIBUTING.md`](CONTRIBUTING.md) dosyasını okuyup `main` dalına pull request açın. Güvenlik açıklarını [`SECURITY.md`](SECURITY.md) içinde anlatıldığı gibi özel olarak bildirin, herkese açık issue açmayın. Proje GNU AGPL-3.0 ile lisanslanmıştır, bkz. [`LICENSE`](LICENSE).
