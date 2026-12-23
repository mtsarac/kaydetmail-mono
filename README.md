< English | [Türkçe](README.tr.md) >

# Kaydetmail

[![Backend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml) [![Frontend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml) [![License: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue.svg)](LICENSE)

Kaydetmail is a Turkish-language, multi-account mail client for IMAP/SMTP mailboxes. This monorepo holds the Flutter app in `frontend/`, the .NET 10 API in `backend/`, and shared documentation in `docs/`. The app works offline from an encrypted on-device cache and can connect an account in two ways: through the Kaydetmail backend or directly to the mail server.

## Features

- Multi-account inbox, a unified inbox view, standard folders, nested folders and colored labels.
- Reading and threading, reply, reply-all and forward, compose with attachments, drafts, templates and signatures.
- Search with account, folder and label filters, plus local search over cached mail.
- Scheduled send, undo send and an outbox that never resends a message whose delivery is uncertain.
- Encrypted offline cache, so mail is readable without a connection.
- New-mail notifications: FCM push for backend accounts (Android), local notifications for direct accounts.

## Two ways to connect an account

Backend mode talks to the Kaydetmail API, which stores mail and syncs it with your IMAP/SMTP server. Direct mode talks to your IMAP/SMTP server itself and keeps mail in an encrypted store on the device. Limits and details: [`docs/direct-mode.md`](docs/direct-mode.md).

| | Backend mode | Direct mode |
|---|---|---|
| Talks to | Kaydetmail API | your IMAP/SMTP server |
| Mail is stored | on the backend, cached on the device | on the device only (encrypted SQLite) |
| New-mail alerts | FCM push (Android; iOS APNs setup missing) | while the app runs, plus an Android background check |
| Scheduled send | backend sends, the app can be closed | the device: while the app runs, or during the Android background check |

## How sync works

Backend mode: background sync pulls folders over IMAP into PostgreSQL; the app reads them through the API, and `POST /api/folders/{id}/sync` only requests an immediate sync. Direct mode: the app talks to the mail server itself and keeps the encrypted on-device store in step; in both modes a user change reaches the server first, while a move or label change shows at once and is restored if refused.

```mermaid
flowchart LR
  subgraph backendMode["Backend mode"]
    api["Kaydetmail API"] <--> mailA[("Mail server")]
    api -->|"after success"| dbA[("PostgreSQL")]
    mailA -.->|"new mail"| bgA["Background sync"]
    bgA -->|"store"| dbA
    dbA --> api
    api -->|"cached mail, push"| app["App"]
  end
  subgraph directMode["Direct mode"]
    syncB["Direct sync"] <--> mailB[("Mail server")]
    syncB -->|"after success"| storeB[("Encrypted on-device store")]
    storeB -->|"cached mail"| app
  end
  app -->|"user change"| api
  app -->|"user change"| syncB
```

## Quick start

Backend ([details](backend/README.md)):

```bash
cd backend
cp .env.example .env        # set Jwt__Key to 32+ characters
docker compose up --build
```

Flutter app ([details](frontend/README.md)):

```bash
cd frontend
flutter pub get
flutter run                 # connects to the backend in settings
```
- Docs: [frontend](frontend/README.md) · [backend](backend/README.md) · [direct mode](docs/direct-mode.md) · [direct engine ADR](docs/adr/0001-direct-mail-engine.md) · [agents](AGENTS.md)
- Project: [contributing](CONTRIBUTING.md) · [security](SECURITY.md) · [license](LICENSE)
