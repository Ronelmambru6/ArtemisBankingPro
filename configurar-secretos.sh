#!/usr/bin/env bash
# Guarda los secretos FUERA del repositorio (dotnet user-secrets).
# Ejecutar desde la raíz del repo. Cada integrante lo corre en su máquina con sus propios valores.
set -euo pipefail

# ---- Cambia estos valores ----
DB_CONNECTION='Server=localhost,1433;Database=ArtemisBankingProDb;User Id=sa;Password=Artemis#2026Dev;TrustServerCertificate=True;'
JWT_KEY="$(openssl rand -base64 48 2>/dev/null || echo 'CAMBIA-ESTA-CLAVE-POR-UNA-DE-AL-MENOS-32-CARACTERES')"
MAIL_FROM="ronelmambruf@gmail.com"
MAIL_HOST="smtp.gmail.com"
MAIL_PORT="587"
MAIL_USER="ronelmambruf@gmail.com"
MAIL_PASS="thxchmbwgptieqkx"
# ------------------------------

for app in WebApp WebApi; do
  proj="src/Presentation/ArtemisBankingPro.$app"
  dotnet user-secrets init --project "$proj" >/dev/null
  dotnet user-secrets set "ConnectionStrings:DefaultConnection"  "$DB_CONNECTION" --project "$proj"
  dotnet user-secrets set "ConnectionStrings:IdentityConnection" "$DB_CONNECTION" --project "$proj"
  dotnet user-secrets set "JwtSettings:Key"        "$JWT_KEY"   --project "$proj"
  dotnet user-secrets set "MailSettings:EmailFrom" "$MAIL_FROM" --project "$proj"
  dotnet user-secrets set "MailSettings:SmtpHost"  "$MAIL_HOST" --project "$proj"
  dotnet user-secrets set "MailSettings:SmtpPort"  "$MAIL_PORT" --project "$proj"
  dotnet user-secrets set "MailSettings:SmtpUser"  "$MAIL_USER" --project "$proj"
  dotnet user-secrets set "MailSettings:SmtpPass"  "$MAIL_PASS" --project "$proj"
done
echo "Secretos configurados. Verifica con: dotnet user-secrets list --project src/Presentation/ArtemisBankingPro.WebApp"
