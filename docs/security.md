# Security review (#55)

Checked on 2026-12-03. Status: **done** = in place and verified, **setup** = in place in the code,
needs configuration on the server or the machine, **accepted** = known risk, left on purpose,
**open** = still to do.

| # | Risk | Mitigation | Status | How it was checked |
|---|------|------------|--------|--------------------|
| 1 | Secrets in the repository | `.env` is in `.gitignore`, only `.env.example` with placeholders is tracked | done | `git ls-files`, search of the git history |
| 2 | SQL injection | All values go through `NpgsqlCommand.Parameters`; the only interpolation inserts the constant `BaseSelect`; `%`, `_` are escaped in name search | done | search of all SQL strings in `CoreMeld.DAL` |
| 3 | Invalid input reaches the engine or the DB | `BuildRequestValidator` and `ValidateCommonFilters` in addition to UI checks (#74) | done | unit tests |
| 4 | A client changes or deletes data | Role `coremeld_app`: `SELECT` on the catalog, `INSERT` on `app_logs` only (`Scripts/Security/001_app_role.sql`) | setup | on PostgreSQL 17 `UPDATE`, `DELETE`, `DROP`, `CREATE TABLE`, reading logs were all denied; generation, search and replacement worked |
| 5 | Connection string is stored in plain text on the client | The role in row 4 limits what a leaked password can do: read the catalog, add log rows | accepted | a desktop client cannot hide its password from the machine owner; a server API would remove it |
| 6 | Traffic to a remote DB is intercepted | Add `SSL Mode=VerifyFull` (or at least `Require`) to the connection string | setup | not enforced by the code; a local DB does not need it |
| 7 | A client overloads the DB | Connection limit 20 and statement timeout 15 s on the role | accepted | stops runaway queries, not a deliberate attack |
| 8 | A client floods the log table | Column length limits | accepted | no row count limit; old rows have to be deleted by the DB owner |
| 9 | A crash shows technical details or loses the error | Global handlers, short messages for the user, details only in the log (#52) | done | unit tests, offline and online delivery on PostgreSQL |
| 10 | Passwords or personal data in logs | Passwords and the user profile path are removed; installation id is random | done | unit tests, delivered row checked |
| 11 | A link from the parsed site runs a local file | Only `http` / `https` links reach the UI | done | unit tests |
| 12 | Vulnerable NuGet packages | `dotnet list package --vulnerable --include-transitive` | done | no findings on 2026-12-03 |
| 13 | `nameContains` in the typed repository filters treats `%` and `_` as wildcards | Not an injection (the value is a parameter); the UI does not use this filter | open | code review |
| 14 | Parser credentials with write access | Keep them only where the parser runs, never in the client | open | the parser is not written yet (#76) |

## Setting up the restricted role

**Requires PostgreSQL 15 or newer.** On older versions every role may create tables in the
`public` schema, so `coremeld_app` would not be read-only. There, additionally run
`REVOKE CREATE ON SCHEMA public FROM PUBLIC;` as the database owner.

1. Run all migrations, then `src/CoreMeld.DAL/Scripts/Security/001_app_role.sql` as the database owner.
2. Set the password: `ALTER ROLE coremeld_app PASSWORD '<strong password>';`
3. Put `Username=coremeld_app` and that password into `src/.env`.
4. Run migrations and seeds only with the owner account.

After adding a new catalog table, add it to the `GRANT SELECT` list and run the script again.
