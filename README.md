< English | [Türkçe](README.tr.md) >

# Kaydetmail

[![Backend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/backend-ci.yml)
[![Frontend CI](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml/badge.svg)](https://github.com/mtsarac/kaydetmail-mono/actions/workflows/frontend-ci.yml)
[![License: AGPL-3.0](https://img.shields.io/badge/license-AGPL--3.0-blue.svg)](LICENSE)

Kaydetmail is a Turkish-language, multi-account mail client for IMAP/SMTP mailboxes. This monorepo holds the Flutter app in `frontend/`, the .NET 10 API in `backend/`, and shared documentation in `docs/`. The app works offline from an encrypted on-device cache and can connect an account in two ways: through the Kaydetmail backend or directly to the mail server.

## Features

- Multi-account inbox, a unified inbox view, standard folders, custom nested folders and colored labels.
- Reading and threading, reply, reply-all and forward, compose with attachments, drafts, templates, snippets and multiple signatures.
- Search with account, folder and label filters, plus local search over cached mail.
- Scheduled send, undo send and an outbox that never resends a message whose delivery is uncertain.
- Encrypted offline cache: mail is readable without a connection, and queued changes reconcile later.
- New-mail notifications: FCM push for backend accounts on Android (iOS APNs setup is still missing), local notifications for direct accounts.
- Device session list with remote revocation for backend accounts.
- Android, iOS and Linux desktop builds (see [`frontend/README.md`](frontend/README.md)).

## Two ways to connect an account

The mode is chosen when an account is added and does not change afterwards. Removing and re-adding the account is the only way to switch.

| | Backend mode | Direct mode |
|---|---|---|
| Talks to | the Kaydetmail API | your own IMAP/SMTP servers |
| Mail is stored | on the backend, cached on the device | on the device only (encrypted SQLite) |
| New-mail alerts | FCM push from the backend (Android; iOS APNs setup missing) | while the app runs, plus an Android background check |
| Scheduled send | backend clock, fires with the app closed | this device: while the app runs, or during the Android background check |
| Pins, labels, contacts, templates, signatures | on the backend, follow the account | on this device only |
| Device sessions | listed and revocable | none |

Known limits:

- iOS push for backend accounts is not set up yet (APNs). See [`frontend/README.md`](frontend/README.md).
- iOS has no background check for direct accounts yet, so new mail is only noticed while the app runs.
- In direct mode, scheduled send on iOS waits until the app is opened again; on Android it runs during the periodic background check.
- In direct mode, Gmail and Outlook.com need an app password for IMAP/SMTP. XOAUTH2 is not implemented.
- S/MIME verification is available in backend mode only: in direct mode a signature is reported as unverifiable. OpenPGP verification and decryption are not supported.
- In direct mode, IMAP search for non-ASCII text is not available, so those searches run on the device.

Details, layers and test setup: [`docs/direct-mode.md`](docs/direct-mode.md) and [`docs/adr/0001-direct-mail-engine.md`](docs/adr/0001-direct-mail-engine.md).

## How sync works

One diagram for both modes. In backend mode, background sync pulls each account's folders over IMAP into PostgreSQL, and the app reads that copy through the API. `POST /api/folders/{id}/sync` only requests an immediate sync. In direct mode, the app talks to the mail server itself and keeps the encrypted on-device store in step. In both modes a user change reaches the mail server first, and the local copy is updated only after the server accepts it; a move or label change still appears in the list at once and is restored if the server refuses it.

```mermaid
flowchart LR
  app["App"]
  subgraph backendMode["Backend mode"]
    api["Kaydetmail API"]
    mailA[("Mail server")]
    dbA[("PostgreSQL")]
    bgA["Background sync"]
    api <-->|"IMAP / SMTP"| mailA
    api -->|"after success"| dbA
    mailA -.->|"new mail"| bgA
    bgA -->|"store"| dbA
    dbA -->|"cached mail"| api
    api -->|"push"| app
  end
  subgraph directMode["Direct mode"]
    syncB["Direct sync"]
    mailB[("Mail server")]
    storeB[("Encrypted on-device store")]
    syncB <-->|"IMAP / SMTP"| mailB
    syncB -->|"after success"| storeB
    storeB -->|"cached mail"| app
  end
  app -->|"user change"| api
  app -->|"user change"| syncB
```

## Quick start

Backend (PostgreSQL, GreenMail, migrations and the API on port 8080):

```bash
cd backend
cp .env.example .env        # set Jwt__Key to 32+ characters
docker compose up --build
```

Without Docker, see [`backend/docs/en/development.md`](backend/docs/en/development.md).

Flutter app:

```bash
cd frontend
flutter pub get
flutter run                 # connects to the backend in settings
```

For the Android emulator talking to a locally running API, override the address with the port your backend uses (`8080` with the Compose stack):

```bash
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:8080
```

The Linux desktop build and its system packages are described in [`frontend/README.md`](frontend/README.md).

## Documentation

- [`frontend/README.md`](frontend/README.md): app features, architecture, push, Linux desktop, testing.
- [`backend/README.md`](backend/README.md): API quick start and links to architecture, API reference, authentication, configuration and production docs.
- [`docs/direct-mode.md`](docs/direct-mode.md): direct account mode, what works and what does not.
- [`docs/adr/0001-direct-mail-engine.md`](docs/adr/0001-direct-mail-engine.md): why the direct mail engine is built the way it is.
- [`AGENTS.md`](AGENTS.md): development commands and repository conventions.

## Contributing, security and license

Contributions are welcome: read [`CONTRIBUTING.md`](CONTRIBUTING.md) and open a pull request against `main`. Report vulnerabilities privately as described in [`SECURITY.md`](SECURITY.md), never in a public issue. The project is licensed under the GNU AGPL-3.0, see [`LICENSE`](LICENSE).
