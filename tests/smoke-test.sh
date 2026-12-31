#!/usr/bin/env bash
# Checks the system started by "docker compose up" from the outside, through the gateway. Needs curl and jq
set -euo pipefail

GATEWAY=${GATEWAY:-http://localhost:5000}
KEYBOARD=0197a000-0000-7000-8000-000000000001
MONITOR=0197a000-0000-7000-8000-000000000003
PASSWORD=smoke-test-password
RUN_ID=$(date +%s)

fail() {
  echo "FAIL: $1" >&2
  exit 1
}

# http_status <token or empty> <method> <path>
http_status() {
  curl -s -o /dev/null -w '%{http_code}' -X "$2" "$GATEWAY$3" ${1:+-H "Authorization: Bearer $1"}
}

# post_json <path> <body>
post_json() {
  curl -fsS -X POST "$GATEWAY$1" -H 'Content-Type: application/json' -d "$2"
}

login() {
  post_json /api/auth/login "{\"email\":\"$1\",\"password\":\"$2\"}" | jq -r .accessToken
}

# get <token> <path>
get() {
  curl -fsS "$GATEWAY$2" -H "Authorization: Bearer $1"
}

create_order() {
  curl -fsS -X POST "$GATEWAY/api/orders" -H "Authorization: Bearer $customer" -H 'Content-Type: application/json' \
    -d "{\"items\":[{\"productId\":\"$1\",\"quantity\":$2}]}" | jq -r .id
}

order_status() {
  get "$customer" "/api/orders/$1" | jq -r .status
}

payment_status() {
  get "$customer" "/api/payments/$1" | jq -r .status
}

stock() {
  get "$admin" /api/stock | jq -r ".[] | select(.productId == \"$1\") | .availableQuantity"
}

# wait_for <expected value> <command> <arguments>
wait_for() {
  local expected=$1 actual=""
  shift
  for _ in $(seq 60); do
    actual=$("$@" || true)
    if [ "$actual" = "$expected" ]; then
      echo "ok: $1 = $expected"
      return
    fi
    sleep 1
  done
  fail "$1 is '$actual', expected '$expected'"
}

echo "--- Services are ready, a request without a token is rejected"
# The login attempts are limited, so the readiness of the Identity service is checked by its documentation
wait_for 200 http_status "" GET /openapi/identity.json
wait_for 200 http_status "" GET /api/products
wait_for 401 http_status "" GET /api/orders
wait_for 401 http_status "" GET /api/stock
wait_for 401 http_status "" GET "/api/payments/$KEYBOARD"

echo "--- Users have different rights"
for name in customer stranger; do
  post_json /api/auth/register "{\"email\":\"$name-$RUN_ID@example.com\",\"password\":\"$PASSWORD\"}"
done
customer=$(login "customer-$RUN_ID@example.com" "$PASSWORD")
stranger=$(login "stranger-$RUN_ID@example.com" "$PASSWORD")
admin=$(login "${ADMIN_EMAIL:-admin@example.com}" "${ADMIN_PASSWORD:-admin-demo-password}")
wait_for 403 http_status "$customer" GET /api/stock

keyboards=$(stock "$KEYBOARD")
monitors=$(stock "$MONITOR")

echo "--- Order is reserved, paid and confirmed"
confirmed=$(create_order "$KEYBOARD" 2)
wait_for Confirmed order_status "$confirmed"
wait_for Succeeded payment_status "$confirmed"
wait_for $((keyboards - 2)) stock "$KEYBOARD"

echo "--- Nobody else sees the order, and the customer cannot ship it"
wait_for 404 http_status "$stranger" GET "/api/orders/$confirmed"
wait_for 404 http_status "$stranger" GET "/api/payments/$confirmed"
wait_for 404 http_status "$stranger" POST "/api/orders/$confirmed/cancel"
wait_for 403 http_status "$customer" POST "/api/orders/$confirmed/ship"

echo "--- Payment is declined, the stock is returned"
declined=$(create_order "$MONITOR" 5)
wait_for Cancelled order_status "$declined"
wait_for Declined payment_status "$declined"
wait_for "$monitors" stock "$MONITOR"

echo "--- Confirmed order is cancelled, the money and the stock are returned"
wait_for 200 http_status "$customer" POST "/api/orders/$confirmed/cancel"
wait_for Refunded payment_status "$confirmed"
wait_for "$keyboards" stock "$KEYBOARD"

echo "--- Order created while RabbitMQ and Redis are down is confirmed after their return"
docker compose stop rabbitmq redis
wait_for 200 http_status "" GET /api/products
delayed=$(create_order "$KEYBOARD" 1)
sleep 3
wait_for Pending order_status "$delayed"
docker compose start rabbitmq redis
wait_for Confirmed order_status "$delayed"

echo "--- Too many login attempts are rejected"
for _ in $(seq 25); do
  last=$(http_status "" POST /api/auth/login)
done
[ "$last" = 429 ] || fail "the last login attempt returned $last, expected 429"

echo "Smoke test passed"
