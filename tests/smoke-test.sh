#!/usr/bin/env bash
# Checks the system started by "docker compose up" from the outside. Needs curl and jq
set -euo pipefail

ORDERS=http://localhost:5100
INVENTORY=http://localhost:5200
PAYMENTS=http://localhost:5300
KEYBOARD=0197a000-0000-7000-8000-000000000001
MONITOR=0197a000-0000-7000-8000-000000000003

fail() {
  echo "FAIL: $1" >&2
  exit 1
}

wait_until_ready() {
  for _ in $(seq 60); do
    if curl -fs "$1/health/ready" > /dev/null; then
      return
    fi
    sleep 1
  done
  fail "$1 is not ready"
}

create_order() {
  curl -fsS -X POST "$ORDERS/api/orders" -H 'Content-Type: application/json' \
    -d "{\"customerId\":\"0197a000-0000-7000-8000-0000000000aa\",\"items\":[{\"productId\":\"$1\",\"quantity\":$2}]}" \
    | jq -r .id
}

order_status() {
  curl -fsS "$ORDERS/api/orders/$1" | jq -r .status
}

payment_status() {
  curl -fsS "$PAYMENTS/api/payments/$1" | jq -r .status
}

stock() {
  curl -fsS "$INVENTORY/api/stock" | jq -r ".[] | select(.productId == \"$1\") | .availableQuantity"
}

# wait_for <expected value> <command> <arguments>
wait_for() {
  local expected=$1 actual=""
  shift
  for _ in $(seq 60); do
    actual=$("$@" || true)
    if [ "$actual" = "$expected" ]; then
      echo "ok: $* = $expected"
      return
    fi
    sleep 1
  done
  fail "$* is '$actual', expected '$expected'"
}

for service in "$ORDERS" "$INVENTORY" "$PAYMENTS"; do
  wait_until_ready "$service"
done

keyboards=$(stock "$KEYBOARD")
monitors=$(stock "$MONITOR")

echo "--- Order is reserved, paid and confirmed"
confirmed=$(create_order "$KEYBOARD" 2)
wait_for Confirmed order_status "$confirmed"
wait_for Succeeded payment_status "$confirmed"
wait_for $((keyboards - 2)) stock "$KEYBOARD"

echo "--- Payment is declined, the stock is returned"
declined=$(create_order "$MONITOR" 5)
wait_for Cancelled order_status "$declined"
wait_for Declined payment_status "$declined"
wait_for "$monitors" stock "$MONITOR"

echo "--- Confirmed order is cancelled, the money and the stock are returned"
curl -fsS -X POST "$ORDERS/api/orders/$confirmed/cancel" > /dev/null
wait_for Cancelled order_status "$confirmed"
wait_for Refunded payment_status "$confirmed"
wait_for "$keyboards" stock "$KEYBOARD"

echo "--- Order created while RabbitMQ is down is confirmed after its return"
docker compose stop rabbitmq
delayed=$(create_order "$KEYBOARD" 1)
sleep 3
wait_for Pending order_status "$delayed"
docker compose start rabbitmq
wait_for Confirmed order_status "$delayed"

echo "Smoke test passed"
