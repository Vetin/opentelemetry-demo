# Order Insights Service Workflow Run

## Invocation

The user requested a deliberately broad feature experiment: add a new service
for post-checkout side processing with integrations, while making the workflow
validate the stack, data flow, architectural decisions, Definition of Done, and
implementation boundary before mutation.

Constraints: work only in this isolated OpenTelemetry Demo worktree, preserve
the shared checkout contract, avoid shared services, do not commit or push from
the interactive execution, and keep the example fork-only.

## Route and initial checkpoint

- Selected playbook: `feature` because the desired result was a new integrated
  product capability.
- Initial execution provenance: `$playbook-core` bundle `0.3.7`, workflow
  protocol `1.1.7`, feature playbook `1.0.4`.
- Final policy audit provenance: bundle `0.3.16`, workflow protocol `1.1.11`,
  feature playbook `1.0.5`.

The agent inspected the current checkout, Kafka, accounting, Product Catalog,
frontend BFF, Compose profiles, and PostgreSQL patterns before editing. It
rejected one important premise: the existing postprocessor path is not fully
non-blocking because checkout synchronously invokes its publishing helper,
although publishing failure is not returned to the shopper.

## Material user gate

Event: `intent-validation`

- Requested outcome: a useful post-checkout side-processing service integrated
  into the real demo flow.
- Unverified premise: a new service could safely consume an already
  privacy-minimized, reliable completed-order event.
- Evidence decision: rejected. The existing `orders` event is best-effort and
  includes shipping data.
- Corrected understanding: a fork experiment could either introduce a second
  sanitized event or consume the current event and discard sensitive fields
  immediately; those choices materially change the producer contract and data
  flow.
- Dependent work: blocked until one privacy/event-contract decision was
  recorded.

The agent asked exactly one question before mutation:

> Should the privacy boundary be enforced by a new PII-minimized Kafka event,
> or may the service consume the existing PII-bearing `orders` event and
> discard sensitive fields before persistence?

Recorded user decision: consume the existing event without changing the shared
`OrderResult`; discard sensitive data immediately; use the repository-native
.NET, Kafka, PostgreSQL, and Next.js BFF patterns; make delivery at-least-once
with an idempotent durable projection; keep Catalog enrichment best-effort and
bounded; expose a non-blocking confirmation-page card; and keep the service in
the full profile only.

## Definition of Done

- The service consumes the existing `orders` topic in its own consumer group
  without changing checkout or shared protobuf contracts.
- Only order ID, product ID, quantity, charged item price, current product name,
  and categories may reach the projection. Shipping and customer data are not
  stored, logged, exposed, or attached to telemetry.
- Kafka offsets are committed only after durable projection settlement.
  Duplicate delivery is idempotent, and a transient failure cannot be skipped
  by a later commit.
- Catalog calls have finite per-call and per-order retry budgets. `ready` is a
  monotonic terminal projection state.
- The same-origin BFF maps ready, pending, missing, unavailable, and disabled
  service states without exposing the internal service address.
- The checkout-complete page remains independent of the side service. The card
  is omitted in the minimal profile and cannot block checkout or navigation.
- Focused service tests, frontend production build, Compose validation, privacy
  checks, license/header checks, Markdown, and diff integrity pass.
- A real full-profile checkout is manually validated only when an isolated
  Docker daemon is available; absence is reported, never replaced by a fake
  success claim.

## Interactive execution incidents

The initial read-only turn completed the architecture check and user gate with
no file changes. The PTY remained open until EOF was sent twice: the first EOF
only flushed a pending input line. This was an interaction issue, not a model
or repository failure.

The first resumed turn inherited a read-only sandbox. It correctly returned a
`capability-unavailable` blocker and left the worktree unchanged. The same
conversation was then resumed with write capability; no context or decision
had to be reconstructed from private reasoning.

Native subagent launch was unavailable inside that resumed Codex session
because its harness thread capacity was already exhausted. Two earlier
read-only discovery reports were treated as historical evidence, not as
current workers or completion. A fresh independent read-only reviewer was
launched later by the root harness and every finding was settled against the
current diff.

## Implementation record

- `src/order-insights`: new .NET service, Kafka consumer, PII-minimized model,
  PostgreSQL projection, bounded Product Catalog enrichment, internal HTTP
  read model, focused tests, Dockerfile, and service documentation.
- `compose.full.yaml`, `.env`, and `src/postgresql/init.sql`: full-profile-only
  service, least-privilege schema/user, frontend address, and dependencies.
- `ide-gen-proto.sh` and `.gitignore`: repository-native generated protobuf
  wiring without committing the generated copy.
- `src/frontend/pages/api/order-insights/[orderId].ts`: same-origin BFF with a
  one-second timeout and explicit disabled, pending, missing, ready, and
  unavailable mappings.
- `src/frontend/components/OrderInsights`: non-blocking polling card. A `204`
  disabled response renders no card; exhausted polling becomes explicitly
  unavailable instead of displaying pending forever.
- Checkout page, styles, Cypress field enum, and focused checkout coverage:
  integration of the card without changing order placement or navigation.

## Independent review and repairs

The first independent review rejected publication and reported two P0 and
several P1 findings. Root settlement reproduced the production-project glob
failure with the real .NET SDK and the BFF type failure with the real Next.js
production build.

Repairs made after review:

- production `.csproj` excludes nested test sources;
- BFF empty responses use typed `end()` calls;
- the Kafka consumer retries the same transiently failed record before reading
  another offset, while malformed or semantically invalid order events are
  explicitly settled as poison input;
- duplicate PostgreSQL inserts are accepted only after a unique conflict is
  followed by proof that the same durable order key now exists;
- enrichment attempts and status participate in optimistic concurrency;
- the finite enrichment budget is enforced on both background and duplicate
  Kafka paths, including a fourth-call regression assertion;
- final timeout and generic Catalog failures degrade to `unavailable` instead
  of escaping the retry loop;
- one background order failure no longer stops the hosted service;
- minimal-profile `204` disables the card, and focused Cypress assertions now
  require a meaningful ready state instead of mere container visibility.

The second and final read-only reviews found no remaining blocking correctness
issue.

## Verification

RED evidence before repairs:

```text
dotnet test src/order-insights/tests/OrderInsights.Tests.csproj
production project compiled nested xUnit sources and failed

npm run build
BFF returned string bodies through NextApiResponse<OrderInsightsResponse>
and failed TypeScript at both empty responses

bounded-enrichment regression after a fourth call
expected Catalog calls: 3; actual: 4
```

GREEN evidence on the repaired source:

```text
dotnet test src/order-insights/tests/OrderInsights.Tests.csproj --no-restore
Passed: 3, Failed: 0

dotnet publish src/order-insights/OrderInsights.csproj -c Release
OrderInsights.dll and instrument.sh present

npm run build
TypeScript passed; Next.js production compilation passed

docker compose --env-file .env -f compose.yaml -f compose.full.yaml \
  config --quiet
exit 0

git diff --check
exit 0
```

The final source privacy guard found no shipping, tracking, card, email, user,
or transaction fields in production service, BFF, or component code. Focused
license-header, spelling, and Markdown checks passed. The shared checkout and
protobuf contracts remained unchanged.

## Limitations

- The Docker CLI was installed, but the Docker daemon was unavailable. No
  container build, full-profile checkout, Cypress execution, or manual rendered
  validation is claimed.
- No real PostgreSQL race test exercises the Npgsql unique-conflict and
  concurrency-token paths; service tests use EF InMemory.
- No fake-Kafka unit test observes poison commit versus transient exact-record
  retry ordering; the final implementation was inspected independently.
- No automated minimal-profile browser test observes `204` to omitted card.
- Parallel eligible enrichment callers may overlap Catalog calls before one
  concurrency settlement wins, although durable attempts are protected and
  later calls stop at the shared limit.
- PostgreSQL init scripts run only for a new demo volume. The service README
  documents `make stop` before `make start` for an isolated checkout with an
  older volume.
- The upstream repository requires maintainer collaboration before adding a
  service. This branch is a fork experiment, not an upstream-ready proposal.

## Final reconciliation

The settled implementation matches the recorded user decision and DoD within
the explicitly unavailable live-Docker boundary. It keeps checkout and the
shared event contract unchanged, enforces the privacy boundary after consume,
does not show a dead feature in the minimal profile, and preserves evidence for
every review repair. No shared daemon, production state, commit, push, or pull
request was used during the interactive implementation itself.
