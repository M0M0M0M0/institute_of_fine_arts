#!/usr/bin/env bash
# Puts a backup of docker-backup.sh back. REPLACES the current data of the site.
# Usage: scripts/docker-restore.sh 20261222_0200
set -euo pipefail
cd "$(dirname "$0")/.."
export COMPOSE_PROFILES=web
stamp=${1:?Usage: docker-restore.sh yyyyMMdd_HHmm}
test -s "backups/ifa_$stamp.bak" && test -s "backups/uploads_$stamp.tar.gz"

docker compose stop web
docker compose exec -T sqlserver bash -c 'cat > /var/opt/mssql/data/ifa.bak' < "backups/ifa_$stamp.bak"
docker compose exec -T sqlserver bash -c '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b \
  -Q "RESTORE DATABASE IFA_DB FROM DISK = N'\''/var/opt/mssql/data/ifa.bak'\'' WITH REPLACE, CHECKSUM"'
docker compose start web
docker compose exec -T web sh -c 'rm -rf /data/uploads/* && tar xzf - -C /data' < "backups/uploads_$stamp.tar.gz"
echo "Restored backup $stamp"
