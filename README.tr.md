< [English](README.md) | Türkçe >

# Kaydetmail

[![Backend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml) [![Frontend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml) [![Lisans: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue.svg)](LICENSE)

Kaydetmail, IMAP/SMTP posta kutuları için Türkçe arayüzlü, çok hesap destekli bir posta istemcisidir. Bu monorepo, `frontend/` altındaki Flutter uygulamasını, `backend/` altındaki .NET 10 API'sini ve `docs/` altındaki ortak dokümanları bir arada tutar. Uygulama, cihazda şifreli olarak saklanan önbellek sayesinde çevrimdışı da çalışır ve bir hesabı iki şekilde bağlar: Kaydetmail sunucusu üzerinden ya da doğrudan posta sunucusuna.

## Özellikler

- Çok hesaplı gelen kutusu, birleşik gelen kutusu görünümü, standart klasörler, iç içe klasörler ve renkli etiketler.
- Okuma ve konuşma görünümü, yanıtla, tümünü yanıtla ve ilet, ek dosyalı ileti yazma, taslaklar, şablonlar ve imzalar.
- Hesap, klasör ve etiket filtreleriyle arama; önbellekteki postada yerel arama.
- Zamanlanmış gönderim, gönderimi geri alma ve teslim edildiği belirsiz bir iletiyi asla yeniden göndermeyen giden kutusu.
- Şifreli çevrimdışı önbellek sayesinde posta bağlantı olmadan da okunur.
- Yeni posta bildirimleri: sunucu hesaplarında FCM push (Android), doğrudan hesaplarda yerel bildirim.

## Hesap bağlamanın iki yolu

Sunucu modu Kaydetmail API'sine bağlanır; posta sunucuda saklanır ve IMAP/SMTP sunucunuzla eşitlenir. Doğrudan mod IMAP/SMTP sunucunuza kendisi bağlanır ve postayı cihazdaki şifreli depoda tutar. Sınırlar ve ayrıntılar: [`docs/direct-mode.md`](docs/direct-mode.md).

| | Sunucu modu | Doğrudan mod |
|---|---|---|
| Bağlandığı yer | Kaydetmail API | IMAP/SMTP sunucunuz |
| Posta nerede saklanır | sunucuda, cihazda önbellek | yalnız cihazda (şifreli SQLite) |
| Yeni posta bildirimi | FCM push (Android; iOS APNs kurulumu yok) | uygulama açıkken, ayrıca Android'de arka plan kontrolü |
| Zamanlanmış gönderim | sunucu gönderir, uygulama kapalı olsa da | cihaz: uygulama çalışırken ya da Android arka plan kontrolünde |

## Eşitleme nasıl çalışır

Sunucu modu: arka plan eşitleme klasörleri IMAP üzerinden PostgreSQL'e aktarır; uygulama bunları API üzerinden okur ve `POST /api/folders/{id}/sync` yalnızca hemen eşitleme ister. Doğrudan mod: uygulama posta sunucusuyla kendisi konuşur ve cihazdaki şifreli depoyu güncel tutar; her iki modda da kullanıcı değişikliği önce sunucuya gider, taşıma veya etiket değişikliği ise listede hemen görünür ve reddedilirse geri alınır.

```mermaid
flowchart LR
  subgraph backendMode["Sunucu modu"]
    api["Kaydetmail API"] <--> mailA[("Posta sunucusu")]
    api -->|"sunucu onayladıktan sonra"| dbA[("PostgreSQL")]
    mailA -.->|"yeni posta"| bgA["Arka plan eşitleme"]
    bgA -->|"kaydet"| dbA
    dbA --> api
    api -->|"önbellekteki posta, push"| app["Uygulama"]
  end
  subgraph directMode["Doğrudan mod"]
    syncB["Doğrudan eşitleme"] <--> mailB[("Posta sunucusu")]
    syncB -->|"sunucu onayladıktan sonra"| storeB[("Cihazdaki şifreli depo")]
    storeB -->|"önbellekteki posta"| app
  end
  app -->|"kullanıcı değişikliği"| api
  app -->|"kullanıcı değişikliği"| syncB
```

## Hızlı başlangıç

Backend ([ayrıntılar](backend/README.md)):

```bash
cd backend
cp .env.example .env        # Jwt__Key en az 32 karakter olsun
docker compose up --build
```

Flutter uygulaması ([ayrıntılar](frontend/README.md)):

```bash
cd frontend
flutter pub get
flutter run                 # ayarlardaki backend'e bağlanır
```
- Dokümanlar: [frontend](frontend/README.md) · [backend](backend/README.md) · [doğrudan mod](docs/direct-mode.md) · [doğrudan motor ADR](docs/adr/0001-direct-mail-engine.md) · [agents](AGENTS.md)
- Proje: [katkı](CONTRIBUTING.md) · [güvenlik](SECURITY.md) · [lisans](LICENSE)
