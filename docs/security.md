# MMS security design

The foundation exposes a public read-only health check and development OpenAPI. The following controls distinguish the configured host from the planned account and business features.

## Foundation review

| Scope | Implemented and checked | Outstanding |
|---|---|---|
| Endpoint access | The API permits anonymous GET health and development OpenAPI. The fallback policy challenges other requests. A test-only protected route rejected an anonymous client and a valid test ticket with 401. | Login, live session validation, role policies and ownership checks belong to subsequent increments. |
| Middleware | Exception handling and status pages wrap the pipeline. HTTPS redirection precedes authentication, authorization and the endpoint limiter. Production HSTS and the blocked OpenAPI path were checked on a non-loopback test host. | Set approved host names, HTTPS port and trusted forwarding configuration for deployment. |
| Cookies and CSRF | Both cookies use host-only scope, path /, Secure, HttpOnly and Strict. The authentication ticket expires after 30 minutes without renewal. A test-only anonymous POST without a token returned 400. | Issue and validate tokens in the future login flow. Test expiry, revocation and inactive accounts. |
| Input and output | Health accepts no business input and returns only a status or generic problem details. React renders fixed text. EF uses an existence query with no client SQL or resource identifiers. | Validate future DTOs and verify ownership on each resource operation. |
| Database | EF tooling provisions the directory and database. Runtime SQLite opens existing files in ReadWrite mode with foreign keys enabled. Health checks only query the facility. Missing directory, file or schema returns 503. Tests verify no missing database path is created. | Add constraints and transactional concurrency tests with each domain workflow. |
| Local transport | Vite binds to localhost, disables CORS and validates its HTTPS upstream using the public development certificate. The browser-facing HTTP page is for local health checks. | Use HTTPS end-to-end before introducing credentials. Verify production certificate, key storage and access permissions. |
| Rate limits | Health permits 60 requests per minute per remote IP. Request 61 returned 429. The local proxy shares its upstream address. | Configure trusted proxy handling and credential-specific limits before deployment. |

The [test evidence](testing.md) records the checks and scan results. Dependency advisories cover known package issues. Application behavior and deployment configuration require separate verification.

## Host configuration and deployment guidance

- Use HTTPS for the API, HSTS outside development and a same-origin browser path. Vite forwards `/api` to loopback HTTPS with certificate validation. No cross-origin access is needed. If deployed separately, allow only the exact trusted HTTPS origin with necessary methods and headers, and credentials only when needed. Never combine wildcard origins and credentials.
- Require authentication by default. Configure a host-only `__Host-MMS` cookie with Secure, HttpOnly, SameSite=Strict, path /, 30-minute absolute expiry and no sliding renewal. API challenges return 401 and forbidden requests 403. Until account validation exists, reject any presented principal.
- Validate antiforgery tokens on unsafe controller methods, including future login and logout. Use a secure, HttpOnly, strict cookie and the `X-CSRF-TOKEN` header. Add a same-origin token retrieval flow with authentication. Keep GET operations read-only.
- Limit health requests per client IP. Apply a separate, tighter policy to credential attempts when login is introduced, using IP and account limits with generic responses. Trust forwarding headers only from configured proxies.
- Return centralized problem details without stack traces or database strings. Keep sensitive request values out of logs. Return generic 503 for failed readiness. Disable caching for health, disallow MIME sniffing and use restricted host names.
- Keep configuration free of credentials. Use local .NET user secrets for development if needed and a deployment secret store for production. Restrict database and data-protection key permissions to the service account, protect keys at rest, and keep backups outside version control.

## Planned authentication and authorization for v0.2.0

SD01 and CD02 require transient server-side sessions. Use a random opaque identifier with a server-side ticket store, expiry and revocation. Rotate on login, remove on logout, and invalidate all affected sessions on deactivation, role or password change. A restart may invalidate all sessions. Check the current active account and role on every protected request. Reject missing, expired, revoked or inactive sessions. Do not rely on cookie expiry alone.

Use ASP.NET Core Identity's `PasswordHasher<User>` for salted adaptive hashes, verify with its API and upgrade hashes on successful login when indicated. Store only the result in `USERS.password_hash`. The ERD has one account table with one role per user. Full Identity stores introduce additional tables and relationships, so use the hasher independently. No registration or default passwords.

Apply explicit role policies and check resource ownership in services and queries. Scope technician requests by submitter and work orders by assignee using the authenticated user ID. Return only permitted maintenance summaries. Verify BR-02, BR-03, BR-05, BR-06 and BR-12 with positive and negative tests, including attempts to substitute another record ID.

## Planned business writes and browser output

Use typed DTOs with explicit writable fields, length, range and enum validation, and business checks for state, ownership and references. Render untrusted text through React's escaping and avoid raw HTML. Use parameterized EF Core LINQ queries and allowlisted sorting. Never concatenate user input into SQL.

Enforce foreign keys, unique keys, source exclusivity and valid quantities, costs and timestamps as tables are introduced. Use atomic transactions for order creation and schedule advancement, completion and stock deductions, and sensor readings with alerts. Check expected status and stock on update, handle conflicts and roll back failed writes. Verify duplicate submissions and concurrent operations with SQLite integration tests.
