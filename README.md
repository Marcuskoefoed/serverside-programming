# SecureFileTransfer

ASP.NET Core solution for the **Serverside Programmering III** cryptography week (øvelse 1–3).

## Projects

| Project | Role | URL (dev) |
|---------|------|-----------|
| **SecureFileTransfer** | Fil upload/download app (Identity, admin upload, integrity) | https://localhost:7256 |
| **FilOverfoersel** | Fil overførsel app (RSA hybrid + AES-GCM hybrid encryption) | https://localhost:7091 |

## Features

### Øvelse 1 – Identity & Hashing
- **Identity** with SQL Server (users) and **SQLite** (file metadata) — separate databases
- **Registration**: username (max 10 chars), email hashed with **PBKDF2** (salt + pepper + 150k iterations, SHA-256)
- **Password + mandatory 2FA** (authenticator QR) on registration and login
- **Hashing API** at `/api/hashing` — SHA-2, HMAC, PBKDF2, bcrypt
- **Admin** (`admin` / `Admin123!`) uploads files to users via dropdown (admin excluded)
- Files in `Files/<username>/` with **HMAC-SHA256** integrity hash (random key per file, not hard-coded)
- Download shows **"No contamination detected"** or **"Contaminated"**, then deletes file + metadata

### Øvelse 2 – RSA hybrid encryption
- **FilOverfoersel** encrypts files: AES-CBC + RSA-OAEP-SHA256 key wrap
- **SecureFileTransfer** exposes `GET /api/crypto/public-key` and `POST /api/crypto/receive-rsa`
- Decrypted file stored in **admin** folder with normal integrity metadata

### Øvelse 3 – AES-GCM hybrid encryption
- Alternative method in FilOverfoersel: **AES-GCM** (built-in auth tag) + RSA-OAEP key wrap
- Endpoint: `POST /api/crypto/receive-aes-gcm`
- Response: **No contamination detected** / **Contaminated** (GCM authentication)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- **SQL Server** for Identity (LocalDB, Docker, or Express)
- Environment variable **`HASHING_PEPPER`** (or `appsettings.json`)

```powershell
$env:HASHING_PEPPER = "your-secret-pepper-here"
```

### Database setup

**Option A — LocalDB** (default in `appsettings.Development.json`):

Install via Visual Studio Installer → *SQL Server Express LocalDB*.

**Option B — Docker SQL Server**:

```powershell
docker compose up -d
dotnet run --project SecureFileTransfer
```

Uses SA password `YourStrong!Passw0rd` from `docker-compose.yml` and `appsettings.json` connection string.

## Run both apps

Terminal 1:

```powershell
cd SecureFileTransfer
$env:HASHING_PEPPER = "demo-pepper"
dotnet run --launch-profile https
```

Terminal 2:

```powershell
cd FilOverfoersel
dotnet run --launch-profile https
```

Open:
- SecureFileTransfer: https://localhost:7256
- FilOverfoersel: https://localhost:7091

## Default accounts

| Role  | Username | Password    | 2FA              |
|-------|----------|-------------|------------------|
| Admin | `admin`  | `Admin123!` | Not required     |

Register new users via **Register** — 2FA setup is required during registration.

## Cryptography choices

| Data | Method | Why |
|------|--------|-----|
| Email | PBKDF2 + salt + pepper | Slow password-style hashing for sensitive data |
| File integrity | HMAC-SHA256 | Keyed hash detects tampering |
| File transfer (RSA) | AES-CBC + RSA-OAEP-SHA256 | Hybrid: fast symmetric + secure key exchange |
| File transfer (GCM) | AES-GCM + RSA-OAEP-SHA256 | Encryption + authentication in one mode |
| RSA private key at rest | ASP.NET Data Protection | Encrypts key file on disk |

## API examples

```http
GET /api/crypto/public-key

POST /api/crypto/receive-rsa
(multipart form: file)

POST /api/crypto/receive-aes-gcm
(multipart form: file)

POST /api/hashing/pbkdf2
{ "input": "email@example.com", "iterations": 150000 }
```

## Tests

```powershell
dotnet test
```
