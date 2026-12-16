#!/bin/sh
set -eu

SQLCMD="/opt/mssql-tools18/bin/sqlcmd"
DB_NAME="${MSSQL_DB_NAME:-fitness-home}"
APP_USER="${MSSQL_APP_USER:-fitnesshome_app}"

escape_lit() { printf '%s' "$1" | sed "s/'/''/g"; }
escape_id()  { printf '%s' "$1" | sed "s/]/]]/g"; }

DB_LIT="$(escape_lit "$DB_NAME")"
DB_ID="$(escape_id "$DB_NAME")"
USER_LIT="$(escape_lit "$APP_USER")"
USER_ID="$(escape_id "$APP_USER")"
PASS_LIT="$(escape_lit "$MSSQL_APP_PASSWORD")"

export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"

"$SQLCMD" -S "${MSSQL_HOST:-sqlserver}" -U sa -C -b <<SQL
IF DB_ID(N'${DB_LIT}') IS NULL
BEGIN
    CREATE DATABASE [${DB_ID}];
END;
GO
ALTER DATABASE [${DB_ID}] SET RECOVERY SIMPLE;
GO
IF SUSER_ID(N'${USER_LIT}') IS NULL
BEGIN
    CREATE LOGIN [${USER_ID}] WITH PASSWORD = N'${PASS_LIT}', CHECK_POLICY = ON, DEFAULT_DATABASE = [${DB_ID}];
END
ELSE
BEGIN
    ALTER LOGIN [${USER_ID}] WITH PASSWORD = N'${PASS_LIT}', CHECK_POLICY = ON;
END;
GO
USE [${DB_ID}];
IF DATABASE_PRINCIPAL_ID(N'${USER_LIT}') IS NULL
BEGIN
    CREATE USER [${USER_ID}] FOR LOGIN [${USER_ID}];
END;
IF IS_ROLEMEMBER(N'db_owner', N'${USER_LIT}') <> 1
BEGIN
    ALTER ROLE [db_owner] ADD MEMBER [${USER_ID}];
END;
GO
SQL

echo "Database [${DB_NAME}] and login [${APP_USER}] are ready."
