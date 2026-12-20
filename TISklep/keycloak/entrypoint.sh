#!/usr/bin/env bash
set -euo pipefail

export KC_HTTP_PORT="${PORT:-8080}"

if [ -n "${RENDER_EXTERNAL_URL:-}" ]; then
  export KC_HOSTNAME="${RENDER_EXTERNAL_URL}"
fi

exec /opt/keycloak/bin/kc.sh start --optimized --import-realm --http-enabled=true --proxy-headers=xforwarded
