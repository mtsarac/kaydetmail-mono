< [English](README.md) | Türkçe >

# Kaydetmail

[![Backend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml)
[![Frontend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml)
[![Lisans: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue.svg)](LICENSE)

Kaydetmail, IMAP/SMTP posta kutuları için Türkçe arayüzlü, çok hesap destekli bir posta istemcisidir. Bu monorepo, `frontend/` altındaki Flutter uygulamasını, `backend/` altındaki .NET 10 API'sini ve `docs/` altındaki ortak dokümanları bir arada tutar. Uygulama, cihazda şifreli olarak saklanan önbellek sayesinde çevrimdışı da çalışır ve bir hesabı iki şekilde bağlar: Kaydetmail sunucusu üzerinden ya da doğrudan posta sunucusuna.

## Özellikler

- Çok hesaplı gelen kutusu, birleşik gelen kutusu görünümü, standart klasörler, iç içe özel klasörler ve renkli etiketler.
- Okuma ve konuşma görünümü; yanıtla, tümünü yanıtla ve ilet; ekli ileti yazma, taslaklar, şablonlar, hazır metinler ve birden çok imza.
- Hesap, klasör ve etiket filtreleriyle arama; önbellekteki postada yerel arama.
- Zamanlanmış gönderim, gönderimi geri alma ve teslim durumu belirsiz bir iletiyi asla yeniden göndermeyen giden kutusu.
- Şifreli çevrimdışı önbellek: bağlantı olmadan posta okunur, bekleyen değişiklikler sonra eşitlenir.
- Yeni posta bildirimleri: sunucu hesaplarında FCM push, doğrudan hesaplarda yerel bildirim.
- Sunucu hesaplarında cihaz oturumlarını listeleme ve uzaktan iptal etme.
- Android, iOS ve Linux masaüstü derlemeleri (bkz. `frontend/README.md`).

## Hesap bağlamanın iki yolu

Hesabın bağlanma şekli hesap eklenirken seçilir ve sonradan değişmez. Değiştirmek için hesabı silip yeniden eklemek gerekir.

| | Sunucu modu | Doğrudan mod |
|---|---|---|
| Konuştuğu yer | Kaydetmail API | kendi IMAP/SMTP sunucularınız |
| Posta nerede saklanır | sunucuda, cihazda önbellek | yalnız cihazda (şifreli SQLite) |
| Yeni posta bildirimi | sunucudan FCM push | uygulama açıkken, ayrıca Android arka plan kontrolü |
| Zamanlanmış gönderim | sunucu saati, uygulama kapalıyken de gönderilir | bu cihaz: uygulama çalışırken ya da Android arka plan kontrolünde |
| Sabitleme, etiket, kişi, şablon, imza | sunucuda, hesapla birlikte taşınır | yalnız bu cihazda |
| Cihaz oturumları | listelenir ve iptal edilebilir | yok |

Bilinen sınırlar:

- Doğrudan hesaplarda iOS için henüz arka plan kontrolü yok; yeni posta yalnızca uygulama açıkken fark edilir.
- Doğrudan modda iOS'ta zamanlanmış gönderim, uygulama yeniden açılana kadar bekler; Android'de düzenli arka plan kontrolünde gönderilir.
- Doğrudan modda Gmail ve Outlook.com, IMAP/SMTP için uygulama şifresi ister. XOAUTH2 uygulanmadı.
- İmzalı ve şifreli biçimler algılanıp gösterilir. S/MIME imzaları özgün MIME üzerinden doğrulanabilir; OpenPGP doğrulama ve şifre çözme desteklenmez.
- Doğrudan modda ASCII dışı metin için IMAP araması yapılamaz; bu aramalar cihazda çalışır.

Katmanlar, ayrıntılar ve test düzeni için: [`docs/direct-mode.md`](docs/direct-mode.md) ve [`docs/adr/0001-direct-mail-engine.md`](docs/adr/0001-direct-mail-engine.md).

## Eşitleme nasıl çalışır

Her iki mod için tek şema. Sunucu modunda uygulama API'ye sorar; API klasör eşitlemesini kuyruğa alır ve posta sunucusuyla konuşur. Doğrudan modda uygulama posta sunucusuyla kendisi konuşur ve yerel depoyu güncel tutar.

```mermaid
flowchart LR
  subgraph backendMode["Backend mode"]
    appA["Flutter app"] -->|"POST /api/folders/{id}/sync"| api["Kaydetmail API"]
    api --> coordinator["SyncCoordinator"]
    coordinator --> executor["NewMailSyncExecutor"]
    executor --> folderSync["MailFolderSyncService"]
    folderSync <--> mailA[("Mail server (IMAP/SMTP)")]
    folderSync --> db[("PostgreSQL")]
    db -->|"cached mail"| api
    executor --> notifier["NewMailNotifier"]
    notifier --> push["FCM push"]
    push --> appA
    scheduler["MailSyncService / ImapIdleWatcher"] --> coordinator
  end
  subgraph directMode["Direct mode"]
    appB["Flutter app"] --> repository["MailRepository"]
    repository --> gateway["DirectMailGateway"]
    gateway --> engine["SyncEngine"]
    engine <--> mailB[("Mail server (IMAP/SMTP)")]
    engine --> store[("Encrypted SQLite")]
    background["Android WorkManager"] --> gateway
  end
```

## Hızlı başlangıç

Backend (PostgreSQL, GreenMail, migration'lar ve 8080 portunda API):

```bash
cd backend
cp .env.example .env        # Jwt__Key en az 32 karakter olsun
docker compose up --build
```

Docker kullanmadan: `backend/docs/tr/development.md`.

Flutter uygulaması:

```bash
cd frontend
flutter pub get
flutter run                 # yapılandırılmış backend'e karşı
```

Android emülatöründe yerelde çalışan API'ye bağlanmak için, backend'in kullandığı portla adresi değiştirin (Compose yığınında `8080`):

```bash
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:8080
```

Linux masaüstü derlemesi ve gereken sistem paketleri `frontend/README.md` içinde anlatılır.

## Dokümanlar

- [`frontend/README.md`](frontend/README.md): uygulama özellikleri, mimari, push, Linux masaüstü, testler.
- [`backend/README.md`](backend/README.md): API hızlı başlangıcı ve mimari, API referansı, kimlik doğrulama, yapılandırma ile üretim dokümanlarına bağlantılar.
- [`docs/direct-mode.md`](docs/direct-mode.md): doğrudan hesap modu, çalışan ve çalışmayan kısımlar.
- [`docs/adr/0001-direct-mail-engine.md`](docs/adr/0001-direct-mail-engine.md): doğrudan posta motorunun neden bu şekilde kurulduğu.
- [`AGENTS.md`](AGENTS.md): geliştirme komutları ve repo kuralları.

## Katkı, güvenlik ve lisans

Katkılar açıktır: [`CONTRIBUTING.md`](CONTRIBUTING.md) dosyasını okuyup `main` dalına pull request açın. Güvenlik açıklarını [`SECURITY.md`](SECURITY.md) içinde anlatıldığı gibi gizli olarak bildirin, herkese açık issue açmayın. Proje GNU AGPL-3.0 ile lisanslanmıştır, bkz. [`LICENSE`](LICENSE).
