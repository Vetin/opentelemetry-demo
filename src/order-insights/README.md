# Order Insights Service

This fork-only service consumes the existing `orders` Kafka topic in the full
demo profile. It creates an idempotent PostgreSQL projection from the order ID,
product IDs, quantities, and charged item prices, then enriches it with the
Product Catalog's current product names and categories.

The source `OrderResult` includes customer and shipping data. This service
discards those fields immediately and never persists, logs, exposes, or adds
them to telemetry. It is intentionally not an authoritative order ledger:
Kafka delivery is at-least-once and checkout may complete even when the source
event is unavailable.

The internal `GET /order-insights/{orderId}` endpoint returns `200` when
enrichment is ready, `202` while it is pending, `503` while Catalog enrichment
is unavailable, and `404` before the projection exists. The frontend calls it
only through its same-origin BFF route after the confirmation page renders.

Run the fork's full profile with `make start`. This service is not included in
the minimal profile, where the frontend omits the card. PostgreSQL initialization
scripts only run for a new volume; for an isolated demo checkout that predates
this service, run `make stop` before `make start` to remove and recreate that
demo's volumes. The upstream repository asks contributors to collaborate with
maintainers before adding services; this fork demonstration deliberately remains
local and must not be submitted upstream without that collaboration.
