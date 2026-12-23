# Staff passwords are stored as BCrypt hash strings

`staff_accounts.password_hash` holds one BCrypt string (BCrypt.Net-Next, work factor 12) that carries its own salt and cost, replacing the PBKDF2-SHA256 `password_hash`, `password_salt` and `iterations` columns. We take a third-party dependency, despite preferring minimal ones, to store a single self-describing value.

Hashing uses `EnhancedHashPassword` (SHA-384 pre-hash), because plain BCrypt ignores everything after 72 bytes, about 36 Arabic letters. These hashes can only be checked with `EnhancedVerify`, not by a plain BCrypt verifier.

PBKDF2 hashes cannot be converted, so the migration deletes staff accounts instead of keeping two formats and rehashing at sign-in. It aborts on a database whose business history references staff.
