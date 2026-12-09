# NutriLens — Incremental Roadmap

> Current status (9 December 2026): solution backbone reported started; Iteration 1 source exploration and design challenges 1–3 completed in discussion; resume at Challenge 4. No milestone is marked complete without confirmation from the repository. This is a sequence of deliverables, not a date commitment.

## Working method

Target approximately 8 hours per week (2 hours × 4 days), with optional weekend time. Each iteration should leave a runnable, testable increment. Inspect real data early, implement only the required pieces, review, measure and refactor. Use small Git commits and update the architectural decision record as the design evolves.

## Current checkpoint — resume here

Iteration 0: developer reports solution/projects and direct references created. OpenAPI, startup endpoint, build/run and initial Git commit are not confirmed; no repository access. Do not require code submission to proceed; developer requests review when desired.

Iteration 1 research/design status (not implementation milestones):

- [x] Inspect foods.json, nutrients.json, food-groups.json, sources.json and langual.json snapshots; findings and sample relationships documented in ARCHITECTURE.md §8.1.
- [x] Challenge 1: full external data ingestion, independent curated Food/Variant catalog, explicit mappings with candidate assistance and approval.
- [x] Challenge 2: own flat FoodCategory; exactly one category per Food, not per variant.
- [x] Challenge 3: global dynamic option groups/values (not flags), typed IDs/behavior enums, exact variant resolution, unavailable relevant combinations disabled with message; no further design debate until implementation/testing. Meal Builder UX agreed.
- [x] Numeric direction: decimal amounts; canonical unit per nutrient; import normalization; original values retained; rounding/display policy at presentation.
- [ ] **Challenge 4 — NEXT: DataProvider vs DataSource.** Determine provider identity vs source/method provenance, ownership, relationships and what a nutrient amount references. Ask the developer to propose the design first.
- [ ] Challenge 5: finalize missing/zero storage; positive-only sparse amounts only if completeness remains recoverable. UI shows available estimated subtotal and missing-data warning, no fabricated values.
- [ ] Challenge 6: FoodPortion ownership and reference quantities/edible part.
- [ ] Challenge 7: external identity, safe reruns, revisions and synchronization, conflict resolution.
- [ ] Verify dataset license/access/attribution/reuse and reference semantics; confirm initial source and supported nutrient scope.

Next chat: **NutriLens — Iteration 1: Data Modeling & Import Decisions**. Use these three documents as source of truth. No restart of brainstorming. Challenge-first, one decision at a time, then Iteration 2. Code review only when requested. No requirement to build dynamic options or Meal Builder now.

## Next: foundation and the first end-to-end slice

- [ ] **Iteration 0 — Solution backbone:** ASP.NET Core Minimal API on .NET 11, FoodCatalog Domain/Application/Infrastructure class libraries, correct project references and basic startup. OpenAPI; no Identity or container requirement yet.
- [ ] **Iteration 1 — Source exploration:** inspect Norwegian API food, nutrient, group and source responses; verify access/reuse conditions and identify missing-value conventions, units, reference quantities and IDs. Compare alternatives only if necessary. Outcome: chosen starting source and documented sample payloads, not an entire importer.
- [ ] **Iteration 2 — Nutrient vertical slice:** agree on minimal `Nutrient` invariants, create the EF Core mapping and SQL Server migration, add one create and one read operation with repository/UoW only as needed. Outcome: create a nutrient and retrieve it through HTTP. Include domain and persistence checks appropriate to this slice.
- [ ] **Iteration 3 — First real import:** fetch a small subset of source data, map/validate it and persist it locally; introduce Refit and resilience as needed. Outcome: a rerunnable import that populates real nutrients and handles duplicate source identity safely. Start small to prove the pipeline; full original provider data ingestion is the eventual agreed catalog design, not a requirement for the first import increment.
- [ ] **Iteration 4 — Food and variants:** add Food aggregate, variants and dynamic composition with reference quantities; persist and retrieve a handful of real foods. Outcome: distinct variant IDs under one Food ID and known/unknown nutrient handling. Add own flat categories and a minimal global option-group/value model, curated mappings and exact variant resolution; test invalid/duplicate/unavailable combinations. Grow in sub-slices rather than implementing a generic rules engine.
- [ ] **Iteration 5 — Nutrition Calculator:** add portions and unit-aware intake calculation with tests. Outcome: select a food variant and quantity and return its estimated nutrient content. Normalize canonical units at import and test aggregation of the same nutrient across selected foods, preserving completeness and rounding only for display.
- [ ] **Iteration 6 — Catalog sync and reads:** background synchronization, bounded batch transactions, failures/checkpoints, provenance and versioning; paged/searchable projection queries. Outcome: the local catalog serves reads independently of upstream availability. Measure before adding caching.

## Subsequent functional releases

- [ ] **User Profiles & Identity:** ASP.NET Core Identity, roles, authorization, ownership validation and relevant preferences; no public write access before appropriate controls.
- [ ] **Requirements & encyclopedia:** source-backed European reference values, nutrient explanations and safety limits.
- [ ] **Nutrition Tracking & History:** eFood-style Meal Builder (food search, primary options, optional modifiers, disabled unavailable combinations with explanations, additional independent foods with quantities), consumption logging with stable historical composition, daily and weekly views; add monthly views later.
- [ ] **Assessment & Recommendations:** evaluate recorded intake and completeness; propose foods based on user preferences, restrictions and nutrient targets; explain results.
- [ ] **Web MVP:** low-friction onboarding, food cards, quick logging, dashboard and recommendation-first experience; accessible, responsive UI. Public deployment only after security/privacy and operational readiness checks.
- [ ] **Production readiness:** Docker, CI/CD, deployment configuration, monitoring, backups, load tests, resilience and user data isolation. Introduce these earlier when a working increment benefits from them.

## Future product backlog (not initial dependencies)

- [ ] **Low-effort UX:** saved meals, one-click logging, repeat previous meal, favourite foods, optional custom amounts, visual portions, click/scroll selection; test usability rather than assuming it.
- [ ] **Supplement tracking:** curated products or verified label data, dose and frequency; account for upper limits and known interaction cautions. User-specific supplement records are distinct from the curated food catalog.
- [ ] **Nutrient encyclopedia:** functions, food sources, plain-language explanations, storage and relevant combinations; evidence and provenance.
- [ ] **Symptom Explorer:** educational symptom–nutrient associations, contextual dietary information and appropriate prompts to seek care; no diagnosis or promised symptom fixes. Evidence, regulatory and privacy review before release.
- [ ] **Food suggestions:** substitutions, complete-my-meal, available ingredients, variety, seasonal options, budget, nutrient density, explanations and incomplete-log mode.
- [ ] **Meal planning:** constraints for macros and micronutrients, dietary preferences and budget; consider deterministic optimization (e.g. OR-Tools) when justified; shopping list later.
- [ ] **Barcode and label integration:** Open Food Facts or other reviewed providers; handle missing micronutrients, licensing and user confirmation.
- [ ] **Optional AI:** food/portion estimates from photos, label OCR, voice logging, visible ripeness or spoilage cues; no food-safety guarantee or AI-based nutrient calculation.
- [ ] **Advanced profiles:** athlete and dietitian workflows, amino acid/fatty acid detail, optional lab records and wearable integrations, subject to professional/evidence/privacy review.

## Future engineering backlog (introduce by need)

- [ ] HTTP resilience with Refit, IHttpClientFactory, bounded retry, timeout and circuit breaker; verify rate limits and safe retries.
- [ ] SQL retry and idempotent imports; compare Identity vs HiLo only if measured; strongly typed IDs for food/variant/options when their slice is implemented.
- [ ] Refactor shared validation and result handling as real common rules emerge; evaluate MediatR/pipeline behaviors only if valuable.
- [ ] Improve module contracts and boundary tests; in-process events first when useful.
- [ ] Durable processing with database-backed jobs or transactional outbox; RabbitMQ and inbox/idempotent consumers when needed. No broker solely to make a monolith event-driven.
- [ ] Measure query performance, allocations, concurrency, indexes and cache invalidation; consider Redis or derived read models only with evidence.
- [ ] Docker, CI/CD, OpenTelemetry, load tests, backups, secure configuration, real web hosting and release readiness. Determine hosting cost, SQL edition and product sustainability. Microservices are optional, not a required outcome.

## Immediate work checklist

- [ ] Finish the four remaining challenges in the current checkpoint, one at a time; confirm source reuse/access and reference semantics.
- [ ] Confirm the actual solution starts, OpenAPI works, and initial Git commit exists when developer is ready; no code review required unless requested.
- [ ] Define minimal Nutrient aggregate and invariants, internal identity/code and canonical unit; choose exact initial nutrient scope. Use minimal Result/Error and EF Fluent mapping.
- [ ] Implement first small Minimal API slice with a narrow repository, shared scoped context/UoW, and typed read projection. Map HTTP request/response separately from domain.
- [ ] Test, commit and iterate before building more infrastructure. Review code when requested.

The initial sequence is a proposed order and may be reordered to inspect APIs before schema design. User-facing tracking and recommendations are later product milestones, not requirements for the first release. No dates are promised.

## Definition of done for an iteration

- The intended behavior is demonstrable end to end (or a verifiable research deliverable for source exploration).
- Relevant domain rules, error paths and persistence behavior have appropriate checks.
- Dependency boundaries remain intact; no unnecessary abstractions or premature optimizations.
- Documentation reflects actual status, assumptions, limitations and any new decisions.
- Changes are committed in small, understandable units.

## Next design review

1. Resume at Challenge 4: distinguish the external dataset provider from source/method metadata for individual values. Ask for the developer's proposal; do not preempt with complete code.
2. Close challenges 5–7 and source verification. Record decisions before moving on.
3. Define the smallest valid Nutrient aggregate and invariants; decide narrow write/read contracts and verify a single scoped DbContext is shared by repository and UoW.
4. Review the first vertical slice before growing the domain or adding other modules.

Testing details, module boundaries, hosting and the exact schedule are intentionally open. Update this roadmap after each completed iteration.
