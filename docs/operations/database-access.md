# Database access and credential rotation

The Poupa+ API and migration runner must use different PostgreSQL roles:

- The migration role owns schema objects and runs the explicit `migrate` command.
- The runtime role receives only `USAGE`, table DML, and sequence usage. It cannot create or alter schema objects.

No production username, password, host, or connection string has a built-in default. Supply all values through the deployment secret manager.

## Bootstrap

1. As a database administrator, create a login role for migrations and a separate login role for the runtime. Neither name nor password is prescribed by the application.
2. Grant the migration role ownership/DDL rights for the application database and schema. Do not grant `SUPERUSER` to either application role.
3. Configure these secrets for the one-shot migration process:
   - `ConnectionStrings__Migrations`: migration-role connection string.
   - `ConnectionStrings__Postgres`: runtime-role connection string used for separation validation.
   - `Database__RuntimeRoleName`: exact PostgreSQL runtime role name.
4. Run `dotnet PoupaPlus.Api.dll migrate` before starting the API.
5. Start the API with only `ConnectionStrings__Postgres`; do not expose the migration connection string to the runtime container.

The local Docker Compose stack includes a `db-bootstrap` one-shot service. It creates or rotates the development runtime role from required environment values; the migration runner then applies the least-privilege grants.

## Rotation

1. Generate a new secret in the deployment secret manager.
2. As a database administrator, run `ALTER ROLE <runtime-role> PASSWORD '<new-secret>'` using safely quoted identifiers and values.
3. Update `ConnectionStrings__Postgres` and restart runtime instances gradually.
4. Verify readiness and a normal DML operation.
5. Revoke or expire the previous credential according to the database provider's rotation mechanism.

Migration-role rotation follows the same process but updates only the one-shot migration secret. Never place either connection string in logs, images, repository files, or command history.
