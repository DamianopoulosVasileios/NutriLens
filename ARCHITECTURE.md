# NutriLens — Architecture

**Status:** living design document; initial implementation phase. Decisions describe intended architecture, not completed features. Update this document when a decision changes.

## 1. Principles and decisions

| Area | Decision / status |
|---|---|
| Runtime and host | .NET 11 / C#, ASP.NET Core Minimal APIs — agreed |
| Overall style | Modular monolith, backend-first, inside-out — agreed |
| Domain | DDD, rich framework-independent domain models where behavior warrants it — agreed |
| Dependencies | Clean Architecture direction; separate Domain, Application and Infrastructure projects per module — agreed |
| Features | Lightweight vertical slices; split files only when useful — agreed |
| CQRS | Separate command/query use cases; same database initially — agreed |
| Persistence | EF Core / SQL Server — agreed |
| Writes | Small aggregate-specific repository contracts and minimal Unit of Work abstraction — agreed direction |
| Reads | Dedicated read contracts and direct typed DTO projections — agreed direction |
| Dispatch | Direct calls initially; no MediatR requirement |
| Error handling | Small Result / Error model for expected failures; exceptions for unexpected failures — agreed |
| IDs | `long` / SQL Server `bigint IDENTITY` for initial catalog entities — agreed |
| Validation | Domain invariants, use-case validation, input validation and database integrity; share rules by composition — agreed |
| Integration | Refit and HTTP resilience when external calls are introduced — planned |
| Module communication | Synchronous initially through narrow contracts; events later as justified |
| Identity | ASP.NET Core Identity and authorization in a later iteration |
| Deployment | Docker, real hosting, CI/CD later; hosting provider undecided |

## 2. Initial solution and dependency graph

```text
NutriLens/
  src/
    NutriLens.Api/
    Modules/
      FoodCatalog/
        NutriLens.FoodCatalog.Domain/
        NutriLens.FoodCatalog.Application/
        NutriLens.FoodCatalog.Infrastructure/
  tests/                         # add projects as needed
```

```mermaid
flowchart TD
  API[ASP.NET Core API / Composition Root] --> APP[FoodCatalog.Application]
  API --> INF[FoodCatalog.Infrastructure]
  INF --> APP
  INF --> DOM[FoodCatalog.Domain]
  APP --> DOM
```

Arrows indicate direct compile-time references. Domain has no references to other application projects. Application owns use cases and persistence/query contracts. Infrastructure implements them and maps domain objects using EF Core. API composes registrations and maps HTTP contracts. No direct API-to-Domain reference is required; avoid using transitive access to expose domain entities in HTTP contracts.

Each module owns its data and behavior. Use one DbContext per module as additional modules emerge; a shared physical SQL Server database with separate schemas is the initial direction. Do not create all modules or projects in advance. Exact future bounded contexts remain to be designed.

## 3. First bounded context — Food Catalog

The strategic core domain of the product is personalized nutrition intelligence. Food Catalog is its first enabling context, not necessarily its ultimate competitive differentiator.

- `Nutrient`: candidate aggregate root; stable identity/code, name, category, canonical measurement unit.
- `Food`: aggregate root grouping food identity and its variants.
- `FoodVariant`: entity with its own ID and variant-specific composition (raw, grilled, boiled, etc.). Variants share the parent Food ID.
- `NutritionalComposition`: candidate value object representing nutrient amounts against a food reference quantity.
- `NutrientAmount`, `FoodQuantity`, `FoodPortion`: candidate value objects. Separate nutrient units (g, mg, µg, energy units, etc.) from food quantity units and portions.
- Dynamic nutrient collection keyed by Nutrient ID; no fixed property for every vitamin. Dictionary is a domain design candidate, not a commitment to a specific EF mapping.

Detailed domain invariants, equality, constructors, storage representation and EF mappings will be determined after inspecting real source data. Start with plain long IDs; strongly typed IDs are a possible later refactoring. A reference quantity may be flexible; normalizing composition to 100 g edible portion (or 100 ml where appropriate) is a candidate approach. Convert volume to mass only with valid food-specific information. Missing data is not zero; known zero must remain distinguishable. Keep nutrient semantics and measurement units consistent.

### Catalog model: illustrative, not final schema

```mermaid
classDiagram
  Food "1" *-- "0..*" FoodVariant
  FoodVariant "1" *-- "1" NutritionalComposition
  FoodVariant "1" *-- "0..*" FoodPortion
  NutritionalComposition "1" *-- "1" FoodQuantity : reference quantity
  NutritionalComposition "1" *-- "0..*" NutrientAmount
  NutrientAmount ..> Nutrient : reference by ID in collection
```

A raw and a grilled chicken breast share a Food ID and have distinct variant IDs. Nutrient amounts have their own units; a composition reference such as 100 g refers to the food, not to the nutrient. For compatible units, intake = reference nutrient amount × consumed food quantity / reference food quantity. A portion resolves to a food-specific quantity; it is not the reference quantity. The collection representation and optionality of variants/composition are candidates to validate against source data. Nutrient reference targets are a separate concept from food composition.

Potential Nutrient fields: Id, stable Code, Name, optional Description, Category, canonical unit and active status where needed. A change to canonical unit must not silently corrupt existing values. A code is a candidate business key. Prefer deactivation over deletion when historical records depend on the catalog. No fixed nutrient properties on Food.

## 4. Write path and transaction boundaries

```mermaid
flowchart LR
  HTTP[Minimal API endpoint] --> C[Command / Handler]
  C --> D[Domain behavior]
  C --> R[Aggregate repository]
  C --> U[IUnitOfWork]
  R --> DB[Same scoped DbContext]
  U --> DB
  DB --> SQL[(SQL Server)]
```

Start with only the contracts required by the first use case. Repository methods such as `Add` and `GetByIdAsync` do not independently commit. `IUnitOfWork` exposes `SaveChangesAsync` only. EF Core's DbContext already implements change tracking and unit-of-work behavior; do not build a replacement. Both contracts use the same scoped context. Do not introduce generic repositories, base classes, specifications or a separate transaction framework prematurely.

Choose atomicity based on business consistency, not latency. A food and the composition required for a valid aggregate should persist together. An import may contain many independent foods; commit per appropriate batch or aggregate, not necessarily the entire dataset. A failed batch must not undo previously committed batches. The exact batch size and error policy are open.

A single SaveChanges is transactional by default with the relational provider. Multiple SaveChanges require an explicit transaction only when they must commit together. For SQL Server transient failures use EF Core execution strategies when needed; replay an explicitly grouped transaction as one retryable unit. Do not retry validation/constraint errors blindly. Address ambiguous commits and idempotency before replaying operations with side effects. External HTTP calls, email or message publication are not rolled back by a database transaction.

### Minimal contracts (illustrative)

```csharp
public interface INutrientRepository
{
    void Add(Nutrient nutrient);
    Task<Nutrient?> GetByIdAsync(long id, CancellationToken ct);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct);
}
```

Application owns these contracts; Infrastructure implements them. A tracked aggregate is changed through its domain methods, not a generic Update call. Register the concrete FoodCatalogDbContext through AddDbContext and resolve IUnitOfWork to that same scoped context (the context can implement the interface directly). A module-specific UoW must never accidentally commit changes from an unrelated context. The handler controls the persistence boundary. Use GetById only where a use case needs it; it does not belong to IUnitOfWork. Keep write repositories narrow and add methods only as required.

A database rollback does not automatically undo in-memory domain changes. After an unsuccessful unit of work, handle the failed context carefully; prefer a fresh scope/context for retry when required. Do not treat optimistic concurrency tokens as idempotency keys.

## 5. Read path — incremental CQRS

```mermaid
flowchart LR
  HTTP[Minimal API endpoint] --> Q[Query / Handler]
  Q --> P[Query-specific contract]
  P --> EF[EF Core filter / sort / paginate / project]
  EF --> SQL[(Same SQL Server)]
  EF --> DTO[Typed read result]
  DTO --> OUT[HTTP response]
```

Use projections (`Select`) to retrieve only required fields. Do not materialize aggregates for simple list/search reads. Prefer named read DTOs/records rather than returning anonymous objects, `dynamic`, `IQueryable` or HTTP `IResult` through Application contracts. `IResult` belongs to the API boundary. Pure scalar DTO projections do not track entities; `AsNoTracking` is useful when reading entity instances. Keep ordering deterministic for pagination and cap page sizes. Use one database initially, no separate read store or CQRS framework required.

Read contracts may be query-specific (e.g. `IFoodQueries` or `ISearchFoodsQuery`) and grow only with actual use cases. A read DTO can also be the HTTP response shape when deliberately treated as a stable public contract; otherwise map to a separate response. Avoid duplicate models without a distinct responsibility.

## 6. Models and mapping

Separate the public HTTP contract from domain entities. External provider DTOs remain separate. Application commands/queries and responses exist where useful; avoid mechanically duplicating identical shapes in every project. Persist rich domain entities directly using EF Core Fluent API initially if practical. Introduce separate persistence models only when there is a concrete mismatch or coupling problem. No EF-specific attributes, DbContext, lazy-loading dependencies or persistence APIs inside the Domain. Mapping implementation can start as explicit C# code.

## 7. Vertical slices, validation and error handling

A feature owns its use-case orchestration. Keep command/query, handler and related input/output types together in one file initially when readable. Group by business concept and feature, not by a global Services/Handlers/Validators folder. Map endpoints in small feature-specific methods/classes, not an ever-growing Program.cs. API remains the composition root; Application and Infrastructure can expose registration extensions when useful. No custom reflection-based discovery, base handlers, universal validation interfaces or mediator pipeline before a demonstrated need.

Share rules that represent the same business concept; do not unify coincidentally similar code. Compose simple shared functions or value objects rather than introducing inheritance or swappable interfaces by default. If a use case diverges, keep its specific rules inside its slice. Refactor after the duplication and reason for sharing are understood.

| Layer | Responsibility | Example |
|---|---|---|
| API | HTTP shape, binding, transport validation | Invalid JSON or malformed identifier |
| Application | Use-case prerequisites and orchestration | Nutrient not found; friendly duplicate-code check; authorization policy |
| Domain | Always-valid state and legal transitions | Nonempty name, nonnegative amount, positive reference quantity, distinct variants |
| Infrastructure / database | Durable integrity and concurrency enforcement | Unique constraints, foreign keys, check constraints, rowversion where justified |

A pre-insert uniqueness check alone is not safe against concurrent inserts. Enforce uniqueness at the database and translate only the known constraint failure into a conflict. Avoid duplicating all business rules in every layer; defense at distinct boundaries may intentionally overlap.

### Hybrid Result and exception strategy

- Expected failures (invalid input/domain state, not found, duplicate business key, disallowed operation) use a small typed Result/Error model in `FoodCatalog.Domain/Common` initially, usable by Application. Use a factory or method result where appropriate; do not mutate an entity into an invalid state on failure.
- Unexpected failures (database/network faults, programming errors) remain exceptions, not fake business results. Catch locally only to handle or translate a specific known error. Preserve cancellation semantics; do not treat cancellation as an ordinary business error.
- Map outcomes at the API boundary to typed HTTP results / ProblemDetails (e.g. validation 400, not found 404, conflict 409). Use centralized ASP.NET Core exception handling for unexpected request failures, with safe client messages and logging. Background workers need their own error boundary; HTTP exception middleware does not handle background jobs.
- Keep Result types free of HTTP, EF and provider dependencies. No generalized Result library or Shared Kernel project until multiple modules actually need shared behavior.

### Identity strategy (initial catalog)

Plain `long` with SQL Server `bigint IDENTITY` is the initial choice. EF Core normally obtains generated values during the INSERT execution (e.g. OUTPUT INSERTED), not via a separate application round trip solely to retrieve a single generated key. A newly created entity may have the default key until persistence; EF can use temporary keys internally. Database-generated keys are not gapless, and a primary/unique constraint is necessary for uniqueness. Parent-child graphs may require dependent execution steps. Future experiments: HiLo/sequence allocation, strongly typed IDs (type safety independent of generation strategy), and ID strategy for high-volume or distributed entities. Never treat a local primary key as an external provider identity. Public API authorization cannot rely on non-guessable IDs.

## 8. Data import and synchronization

```mermaid
flowchart TD
  SOURCE[One scientific source initially] --> FETCH[Background import / Refit]
  FETCH --> MAP[External DTO mapping / validation / normalization]
  MAP --> WRITE[Idempotent local writes]
  WRITE --> SQL[(Local curated catalog)]
  SQL --> API[User-facing API]
  SQL -. optional read cache .-> CACHE[Cache]
  CACHE -. cache hit .-> API
```

The local SQL Server catalog is the source for user-facing requests. No live external provider call in the user request path. Background synchronization may be eventually consistent. Start with one source and inspect actual API schemas, data completeness and licenses. Source identity, external IDs, revision/version, provenance, update time and import state should remain traceable. Consider unique constraints on source + external ID and explicit domain mappings. Use bounded batches, checkpoints or equivalent progress tracking and safe reruns when necessary. Avoid silently mixing incompatible sources or overwriting historical intake. On failure retain the last usable published data where possible. Exact synchronization interval, staging/publishing strategy, and record-level recovery policy remain open.

### Source ownership and idempotency

Start with one source, preferably the Norwegian Food Composition Table candidate (inspect before committing). USDA is an alternative; EFSA reference values are a different dataset purpose; Open Food Facts is a later packaged-food/barcode candidate. User does not select competing data providers. Imported source models are mapped into the NutriLens curated catalog through an anti-corruption layer. No provider DTOs in Domain. Check exact commercial reuse, attribution, image and redistribution terms before adoption.

An external identity is distinct from the SQL Server identity. A candidate unique key is `(Source, ExternalId)` scoped to the appropriate source record/entity type, if the provider guarantees that ID is stable and unique in that scope. External IDs need not be numeric. Validate the real source semantics first. If a source record maps to a variant rather than a parent Food, preserve that relationship. This was the final architecture challenge; the exact key/mapping is not finalized. Do not assume names or food descriptions are reliable unique identities.

Retry safe, idempotent imports by record/batch; a failed individual food should not roll back all thousands of other foods. Consider separate failed-record handling, revisions, checksums or checkpoints only as needed. A successful commit with a lost response must not create duplicates on retry. `rowversion` helps optimistic concurrency, not duplicate prevention. Do not retry permanent validation errors. The choice of staging and publication strategy must preserve usable catalog data during partial failures.

## 9. Nutrition and history

Food consumption records should preserve the composition/version used at logging time; later catalog updates must not silently rewrite past intake. Explicit recalculation is a separate operation. Store snapshots or immutable references to historical revisions (choice open). Distinguish recorded intake from actual body stores and clinical deficiency. Reference values and upper limits must be source-backed and profile-appropriate; do not use upper limits as intake targets. Unknown nutrient values may be omitted from individual UI rows, but completeness must be represented in calculations and recommendations. Avoid falsely precise coverage scores.

Calculate on demand initially if inexpensive. If measurements justify it, maintain derived daily/weekly summaries on intake changes; decide synchronous or asynchronous update and freshness indicators when the feature exists. Recommendations are deterministic initially, using dietary needs, known intake, preferences and restrictions. Missing records must not be interpreted as verified deficiency.

## 10. Concurrency, reliability and security

- Scoped DbContext and user context; never execute concurrent EF operations on the same context. Singleton calculators must be thread-safe throughout their dependency graph and must not retain mutable per-user state.
- Background workers create appropriate DI scopes for processing. Avoid overlapping imports or duplicate processing when multiple workers run.
- Authorization and ownership validation, not DI scope alone, protect user data. Add integration tests for isolation before public user features. Keep initial unauthenticated writes private.
- Catalog caching first if measurements justify it. User-specific caches require scoped keys and invalidation/expiry. No global mutable user data.
- Add timeouts, bounded retries and circuit breakers for relevant external dependencies; do not retry permanent failures. Use cancellation tokens and observable error handling.
- Add indexes, query measurements, load testing, logs, metrics and tracing incrementally. No claimed concurrency capacity before testing.
- Handle privacy, health-related data, retention and regulatory obligations before public release.

## 11. Future evolution (not initial dependencies)

Internal synchronous module contracts first. Do not access another module's DbContext or internal entities directly; an in-process interface can preserve boundaries without HTTP or messaging. Feature cards in the product overview are capabilities, not automatically separate bounded contexts or csproj files. Split modules when business language, ownership, consistency requirements and independent evolution justify it. Nutrition Calculator may initially be a pure domain operation within the catalog/engine rather than a standalone deployable service. The precise future module map is open.

 In-process events, background queues, transactional outbox, inbox/idempotent consumers and RabbitMQ are candidates when durable processing or decoupling is required. A durable DB-backed worker may suffice without a broker. Microservices are not a goal in themselves. Redis, Docker, CI/CD, OpenTelemetry and real hosting are later incremental additions as appropriate.

## 12. Open decisions

First provider and data shape; exact catalog scope and nutrient list; module boundaries beyond Food Catalog; external identity constraints and variant mappings; detailed EF mapping; history versioning; read contract granularity; import schedule and recovery; testing approach; MediatR; UI framework; public API versioning; production SQL edition and hosting cost/security; source and product licenses.

## 13. Collaboration and decision process

Challenge-first mentoring: developer proposes solutions, explains trade-offs, receives review and hints; direct recommendations when requested. Make the smallest working solution, test, measure, refactor and extend. Keep this document and Git history current. No implementation status is inferred from a design discussion.

## 14. Operational and product guardrails

Keep API request latency independent of upstream data freshness; eventual catalog synchronization is acceptable, but user-specific writes must be reliable and the UI should reflect its own recent actions. Prefer recomputation on actual changes or cheap on-demand queries over a blanket five-minute timer until measured. Separate read and write paths without separate stores initially. Add Redis only after considering local cache, invalidation and multi-instance needs. Avoid keeping EF entities or mutable per-user state in singletons. Scope background work per operation/batch and ensure thread-safe dependencies. Consider cancellation, retry jitter, timeouts, circuit breaking, rate limits and secrets management at appropriate boundaries. A local development SQL Server is not a production hosting decision; verify edition licensing, backups, networking and security before public deployment.

Nutrient assessment must preserve completeness/uncertainty; hidden missing nutrient rows must not imply zero or a proven deficiency. Symptoms, reference targets and dietary intake do not establish clinical status. No diagnostic probabilities, medical treatment recommendations or guaranteed symptom relief. Review evidence, regulatory positioning and privacy for symptom/lab features. AI should be optional and require confirmation where appropriate. Images cannot prove food safety. No user-created authoritative food records initially.

## 15. Handover — where to resume

The brainstorming and initial architecture review are complete enough to begin implementation. The developer has chosen Minimal APIs, SQL Server, separate projects, simple CQRS, narrow repositories, minimal Unit of Work, hybrid Result/exception handling and plain database-generated long IDs. No repository contents have been inspected at this checkpoint, so do not assume projects, packages or features are already implemented. Confirm actual state first.

Next conversation: **NutriLens — Architecture & Foundation** or **NutriLens — Scientific APIs & Data Import**. Begin with the current solution/project references and a small source-data exploration; do not generate a complete application or repeat all architecture questions. Ask the developer to propose the next step and review their reasoning. The outstanding challenge is external identity/idempotency: a repeated import of the same upstream record must not create another local food; discuss the source-scoped business key and the mapping to FoodVariant after inspecting actual JSON. Then design the smallest Nutrient model and first working API/database slice.

Candidate Norwegian API endpoints to inspect (not a fresh verification of availability or terms):

- `https://www.matvaretabellen.no/api/en/foods.json`
- `https://www.matvaretabellen.no/api/en/nutrients.json`
- `https://www.matvaretabellen.no/api/en/food-groups.json`
- `https://www.matvaretabellen.no/api/en/sources.json`
- `https://www.matvaretabellen.no/api/langual.json`

Keep these three documents as the source of truth; update them after decisions and verified milestones. For mentorship, ask what the developer would do, challenge assumptions, discuss trade-offs, offer hints when stuck, and provide direct recommendations when requested. Avoid unsolicited complete implementations.

## References for implementation

- [EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [EF Core connection resiliency](https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency)
- [EF Core efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying)
