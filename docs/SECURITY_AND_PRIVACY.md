# Security and Privacy — Deen Companion

Status: **policy defined (Phase 0)**; controls are implemented in the phases
noted. Religious practice data is sensitive personal data (it can reveal
religious belief), so it is treated as special-category data by default.

## 1. Secrets management

* No secret is ever committed. `.gitignore` excludes `.env*` (except
  `.env.example`), keystores, signing keys, Firebase config files and local
  `appsettings.*.local.json`.
* Development: `dotnet user-secrets` for the API; `.env` (git-ignored) for the
  AI service; Docker env file (git-ignored) for SQL Server SA password.
* Staging/production: environment variables or a managed secret store.
* Only `.env.example` / `appsettings.json` with `REPLACE_ME` placeholders are
  committed (variables listed in plan §11).
* No API keys in mobile code or build configs. `EXPO_PUBLIC_*` variables are
  compiled into the app and readable by anyone; the mobile app only knows the
  backend base URL.
* Before each commit: `git status` review; a secret scan (e.g. `gitleaks`) is
  to be added to the Phase 14 checklist.

## 2. Authentication and sessions (Phase 2 — **implemented**, D-009, D-027–D-030)

* ASP.NET Core Identity for user store and password hashing (PBKDF2, Identity
  defaults or stronger); no plaintext passwords anywhere, including logs.
* Short-lived JWT access tokens (15 min, HS256), signed with a key from
  configuration (≥256-bit, validated at start-up; the API refuses to start with a
  placeholder). Tokens contain only `sub`, `sid`, `jti` — no email or name.
* Every authenticated request checks that the token's session (`sid`) is still
  active, so logout and token-reuse revocation are immediate (D-030).
* Opaque refresh tokens, stored **hashed**, rotated on every use; reuse of a
  revoked token revokes the whole token family.
* Logout revokes the current session's refresh token family.
* Rate limiting (10 requests / 60 s per client IP on register, login,
  refresh → 429) and lockout (5 failed logins → 15 min).
* Login failures return one generic message (no account enumeration via
  login); registration reveals existing emails with 409 (trade-off, D-029).
* No email confirmation / password reset yet (D-031).
* Client (D-028): access token in memory only; refresh token in
  `expo-secure-store` (Keychain/Keystore, this-device-only) on Android/iOS.
  Web is a development preview: refresh token in `sessionStorage`. A
  production web build would need an httpOnly cookie flow instead.

## 3. Authorization

* Every user-owned resource is filtered by the token's user id. Request
  bodies reject unknown properties, so a client-sent `userId` is refused with
  400 (D-033). Only `/users/me` routes exist for user data.
* Integration tests prove User A cannot read/modify User B's data for every
  user-owned endpoint (Phase 2: `UserProfileTests`, `AuthTests`).
* The AI service is reachable only from the backend (internal network +
  `X-Internal-Api-Key`); not exposed publicly.

## 4. Data protection

* HTTPS everywhere outside local development.
* SQL access only through EF Core / parameterised queries.
* Reflections and AI conversations are private; never used for analytics or
  model training; deletable by the user.
* Data minimisation for AI: send the question and retrieved approved content;
  do not send name, email, location or history unless required and disclosed.
* User data export and account deletion (success criterion 16).
* Local device DB contains user data; rely on OS sandboxing + device
  encryption for the MVP; evaluate SQLCipher in Phase 13 (decision pending).

## 5. Logging

Phase 2 check: API logs from test and smoke runs contained no passwords,
JWTs or refresh tokens. Auth logs record user ids and event types only.

* Structured logs with correlation/trace ids.
* Never log: passwords, tokens, refresh tokens, API keys, reflection text, AI
  prompt/answer bodies, precise coordinates.
* AIUsageLogs store counts, latency, model id and error codes, not content.

## 6. Threats to test (Phase 14 checklist seed)

Session revocation · cross-user access (IDOR) · input validation · SQL
injection · rate limiting · secret leakage in repo/logs/app bundle · prompt
injection via user input and via retrieved content · citation forgery ·
sync replay/duplication · notification permission denial.
