# Session and Data Protection keys

Poupa+ authenticates the PWA with the `__Host-PoupaPlus.Session` cookie. The cookie is `Secure`, `HttpOnly`, `SameSite=Strict` and contains a protected authentication ticket plus a server-side session identifier.

Set `DataProtection__KeysPath` to a durable directory that survives application restarts. Every instance serving the same deployment must mount the same protected key ring and use the same application name. The local Compose stack mounts the named volume `poupa_plus_dataprotection` at `/app/data-protection-keys`.

Production procedures must:

1. restrict key-directory access to the API runtime identity;
2. persist and back up the key ring with the same protection level as application secrets;
3. preserve old keys during normal key rotation so existing tickets can be read until expiration;
4. rotate sessions through a new login or revoke their rows in `account_sessions` when credentials are reset;
5. never copy development keys into another environment.

Deleting the key ring invalidates all outstanding cookie tickets and is an emergency invalidation action, not a routine deployment step.
