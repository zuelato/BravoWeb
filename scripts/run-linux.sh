#!/bin/sh
# Temporary host run. Listens on port 8088 so it does not take 80/443.
set -eu
cd "$(dirname "$0")"

if [ ! -x ./BravoWeb ]; then
    chmod +x ./BravoWeb 2>/dev/null || true
fi

export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Production}"
export ASPNETCORE_URLS="${ASPNETCORE_URLS:-http://0.0.0.0:8088}"
export DatabaseProvider="${DatabaseProvider:-PostgreSQL}"

if [ -z "${ConnectionStrings__DefaultConnection:-}" ] && grep -q 'Password=CHANGE_ME' appsettings.json 2>/dev/null; then
    echo "Set the Postgres password in appsettings.json, or export ConnectionStrings__DefaultConnection, then run again." >&2
    exit 1
fi

exec ./BravoWeb
