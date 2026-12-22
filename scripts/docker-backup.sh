#!/usr/bin/env bash
# Backs up the site running in Docker: the database and the uploaded pictures, into backups/ (kept 14 days).
# Every night at 2 o'clock with cron:  0 2 * * * /opt/ifa/scripts/docker-backup.sh
set -euo pipefail
cd "$(dirname "$0")/.."
export COMPOSE_PROFILES=web
stamp=$(date +%Y%m%d_%H%M)
mkdir -p backups

docker compose exec -T sqlserver bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b \
  -Q "BACKUP DATABASE IFA_DB TO DISK = N'\''/var/opt/mssql/data/ifa.bak'\'' WITH INIT, CHECKSUM"'
docker compose exec -T sqlserver cat /var/opt/mssql/data/ifa.bak > "backups/ifa_$stamp.bak"
docker compose exec -T web tar czf - -C /data uploads > "backups/uploads_$stamp.tar.gz"

find backups -name '*_*.*' -mtime +14 -delete
echo "Backed up: backups/ifa_$stamp.bak, backups/uploads_$stamp.tar.gz"
