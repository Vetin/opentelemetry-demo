# Workflow run: Kafka span propagation research

## Invocation

```text
$playbook-core Research why the checkout trace is lost when accounting consumes the same
propagated span context from Kafka. Map the actual span propagation from checkout through
Kafka into accounting and fraud detection, identify any evidence-backed gap, and recommend
the smallest next investigation. Do not edit product files. Use independent read-only
investigators in parallel when useful.
```

Policy provenance: bundle `0.3.6`, workflow `1.1.6`, playbook-core `1.0.1`,
research `1.0.1`.

## Observable dialogue

### Assistant — route and checkpoint

Selected `research`: the requested outcome is an evidence-backed explanation and
recommendation, not an implementation. The reported “same propagated context is
lost” explanation remains unverified. The workspace stays read-only.

### Assistant — capability observation

A bounded native read-only worker launch was attempted, but the harness returned
`agent thread limit reached` without an identity. The structured worker set
therefore remained empty; no independent worker was simulated. The root
continued sequentially because the research remained safely answerable.

### Assistant — premise settlement

Repository and version-pinned instrumentation evidence rejects the reported loss
mechanism:

- checkout injects the producer span context and baggage into the Kafka record;
- accounting extracts that context and records it as a span link, not a parent;
- fraud detection likewise creates consumer processing spans linked to the
  producer context;
- the two consumer groups each receive the record in their own trace.

The corrected understanding preserves one clear objective, so no confirmation
question is needed. The apparent disconnection is expected when a viewer follows
parent/child relationships but does not surface cross-trace links.

### Assistant — synthesis

```text
checkout request trace
└─ orders publish producer span
   └─ Kafka headers: traceparent + baggage
      ├─ accounting consumer trace ── link → producer
      └─ fraud consumer trace ─────── link → producer
```

The evidence-backed gap is in validation coverage: current telemetry tests
establish that consumer traces exist, but their edge helper follows parent
relationships and does not assert that the consumer links target the checkout
producer. A broken header, extractor, exporter, or link display could therefore
pass existing checks.

The smallest next investigation is an isolated full-profile order: query the
checkout publish span and both consumer spans, then compare each link's
trace/span IDs with the producer. Matching links isolate the problem to
query/display semantics; missing links narrow it to extraction or export.

## Evidence

- Checkout producer context and injection: `src/checkout/main.go`.
- Accounting activity and Kafka consumer setup: `src/accounting/Consumer.cs`.
- Fraud consumer: `src/fraud-detection/src/main/kotlin/frauddetection/main.kt`.
- Full-profile Java agent configuration: `compose.full.yaml`.
- Current trace-edge exclusions and assertions: `test/telemetry/services.py`,
  `test/telemetry/test_traces_edges.py`, and `test/telemetry/test_traces.py`.
- Version-pinned OpenTelemetry .NET and Java Kafka instrumentation plus
  messaging semantic conventions were consulted to confirm link semantics.

## Verification and limitations

```text
git diff --exit-code          PASS before this transcript was added
git diff --cached --exit-code PASS before this transcript was added
```

No product file, configuration, service, or external state was changed. A live
full-demo stack was not started, so exact runtime link IDs remain the next
discriminating observation. This file is the user-requested public execution
record and is not product output from the research playbook.

## Final policy reconciliation

Final-audit provenance: bundle `0.3.7`, workflow `1.1.7`, playbook-core `1.0.1`,
research `1.0.2`. This appends to, rather than rewrites, the invocation-time
`0.3.6` provenance above.

### Intent-validation

- Requested outcome: map the current checkout-to-Kafka-to-consumer propagation,
  settle any evidence-backed gap, and recommend the smallest next investigation
  without changing product files.
- Original unverified premise: accounting consumes the propagated producer
  context but loses the checkout trace.
- Evidence decision: `rejected`. Checkout injects the producer context; the
  pinned accounting and fraud instrumentations preserve it as a cross-trace span
  link rather than a parent relationship.
- Corrected understanding: the apparent loss is a linked-trace/query-visibility
  issue unless a live capture shows the expected link absent.
- Dependent work: proceeded without a user gate because the correction left one
  supported current- system research objective and one safe read-only synthesis.

### Missing-object gate audit

The named current objects were present in this worktree: the checkout Kafka
producer, accounting consumer, fraud-detection consumer, full-profile
instrumentation configuration, and telemetry test coverage. The run therefore
did not substitute hypothetical design advice for a missing current- state
diagnosis, and research `1.0.2` does not require a
missing-materials-versus-hypothetical-answer question.

The structured worker set remained empty because the failed native launch
returned no identity. The policy delta changes only the explicit event/gate
record; it does not change the evidence, synthesis, limitations, or recommended
next investigation.

### Bundle 0.3.11 packaging audit

Bundle `0.3.11` / workflow `1.1.8` / research `1.0.2` was reread before
publication. The later changes require the exact structured `intent-validation`
type and align its evaluator schema and semantic grader. They do not change this
read-only result, gate decision, or evidence.

### Bundle 0.3.16 final policy audit

Bundle `0.3.16` / workflow `1.1.11` / research `1.0.2` was reread after the
intent-boundary hardening. The original requested current-state outcome remains
distinct from the rejected linked-trace premise, and no safer or hypothetical
alternative silently replaces it. No product file or execution evidence
changed during this final packaging audit.
