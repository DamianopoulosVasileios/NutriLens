# NutriLens — Architecture

**Status (9 December 2026):** living design document; solution backbone reported, source exploration in progress. Decisions describe intended architecture, not completed features. Update this document when a decision changes.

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
| IDs | `long` / SQL Server `bigint IDENTITY` underlying IDs; strongly typed ID wrappers for food/variant/options agreed direction; exact EF mapping later |
| Catalog | Full external ingestion, independent curated domain catalog — agreed |
| Food categories | Own flat categories; exactly one category per Food — agreed |
| Variant options | Global dynamic option groups/values with typed IDs and behavior enums; no flags — agreed |
| Numeric amounts | C# `decimal`, per-nutrient canonical units, normalization at import, presentation-only rounding — agreed |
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

Detailed domain invariants, equality, constructors, storage representation and EF mappings will be determined in their respective slices. Start the Nutrient slice with a minimal long-based identity. Strongly typed IDs for Food, FoodVariant and option identities are an agreed direction when those features are implemented; underlying database IDs remain long. A reference quantity may be flexible; normalizing composition to 100 g edible portion (or 100 ml where appropriate) is a candidate approach. Convert volume to mass only with valid food-specific information. Missing data is not zero; known zero must remain distinguishable. Keep nutrient semantics and measurement units consistent.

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

Different curated preparations of the same food share a Food ID and have distinct variant IDs. Raw chicken is not offered for direct consumption in the MVP; raw source data can remain in external storage. Nutrient amounts use the canonical unit of their Nutrient; a composition reference such as 100 g refers to the food, not to the nutrient. For compatible units, intake = reference nutrient amount × consumed food quantity / reference food quantity. A portion resolves to a food-specific quantity; it is not the reference quantity. The collection representation and optionality of variants/composition are candidates to validate against source data. Nutrient reference targets are a separate concept from food composition.

Potential Nutrient fields: Id, stable Code, Name, optional Description, Category, canonical unit and active status where needed. A change to canonical unit must not silently corrupt existing values. A code is a candidate business key. Prefer deactivation over deletion when historical records depend on the catalog. No fixed nutrient properties on Food.

### 3.1 Curated food identity and options — agreed direction

`FoodCategory` is our own flat classification; one required category per Food, no ParentId and no category FK on FoodVariant. A cooking method does not change the category. Tags and separate preservation attributes are not MVP requirements. Food is the parent identity; there is no separate FoodParent class. The FoodVariant owns a specific nutritional composition and a distinct ID. A single-variant food uses the same structure.

The catalog exposes only selected useful variants of single foods. Raw/cooked, with/without skin, or fat content are differences in variant composition, not additive nutrition. Separate cuts can require different Foods or option values if supported; exact catalog choices remain curation decisions. Do not manufacture combinations or present generic cooking possibilities without a mapped variant.

Use shared, global `FoodOptionGroup` and `FoodOptionValue` definitions, not per-food duplicated definitions or `[Flags]`. Cooking is a group like Skin or FatContent, not a redundant standalone CookingMethod entity. The following is the conceptual model, not an implemented schema:

| Model | Responsibility / illustrative fields |
|---|---|
| FoodCategory | Id, Code, Name |
| Food | Id, Code, Name, CategoryId, Variants |
| FoodVariant | Id, FoodId, composition, option associations; active/published status as needed |
| FoodOptionGroup | Id, stable Code, Name, presentation/section and order metadata (exact placement open) |
| FoodOptionValue | Id, GroupId, stable Code, short display label |
| FoodVariantOption | Association of VariantId and OptionValueId; one value per applicable group initially |

Use strongly typed ID wrappers for Food/Variant/OptionGroup/OptionValue and typed behavior enums such as SingleSelect/Checkbox and Primary/Additional. Database-configurable descriptive options are not C# `dynamic`: they are typed records. Do not build a generic EAV/rules engine. New descriptive choices within existing behavior can be added as data; new behaviors may require code. UI-specific metadata placement/localization can evolve separately from domain rules.

Example (internal IDs illustrative): group Cooking contains Boiled=1, Roasted=2, Fried=3; group Skin contains WithSkin=4 and WithoutSkin=5. Chicken variants: 101=[1,5], 102=[2,5], 103=[2,4]. No [1,4] variant unless supported by reliable composition. A checkbox's unchecked state maps explicitly to WithoutSkin, not to an absent value. Additional foods are separate meal items, not option values.

Variant resolution: accept FoodId plus selected OptionValueIds; validate IDs, group membership, food applicability, no duplicate/conflicting values, required groups, publication state and exact set match. Exactly one active curated variant must resolve; zero matches is expected validation failure, duplicates are catalog integrity errors. A conceptual `SetEquals` match on a single food's variants works independently of input order. Enforce uniqueness per food and option combination (durable representation/index and concurrent write strategy still open). Do not use subset matching for final resolution. Do not hardcode a chicken/boiled/skin rule; determine available selections from existing variant combinations. Partial selection may use candidate filtering; when checking an alternative value, replace the previous value for that group. Show relevant unavailable choices disabled with an explanation, not silently hidden or estimated. Do not show unrelated global options. If the selection is incomplete or invalid, no calculation until an actual variant is resolved. Exact option applicability/defaults and UI behavior for changing multiple groups remain to be implemented.

### 3.2 Nutrient units, values and completeness

Use internal nutrient identity/code, own categories (e.g. vitamins, minerals, macros) and canonical unit per nutrient. External IDs, names, EuroFIR IDs/names and original units belong to external metadata/mappings; no name-only matching. Provider parentId is not a guaranteed nutrient FK; do not copy it into our categories. Nutrient hierarchy and exact unit representation (enum/VO/etc.) remain open.

Use C# `decimal` for amounts, not strings or binary floats. Configure SQL Server precision/scale explicitly per numeric use case; `decimal(19,8)` is an illustration, not a locked schema. Verify round-trip precision, range, conversion and arithmetic limits. Preserve original values and metadata separately, including original precision and missing status. Normalize compatible quantities at import/curation to the canonical unit of that nutrient, and normalize target values to the same unit before comparison. Mass units g/mg/µg can use exact powers of ten; energy and biological equivalents (RAE, RE, mg-ATE) need distinct semantics. Do not conflate equivalent-based definitions or convert them as simple mass without validated rules. Shared conversion rules, no conversion factor repeated per amount. Sum by internal NutrientId across food items after scaling by compatible edible food quantities/reference quantities; avoid double counting overlapping nutrient definitions. Do not intentionally round intermediate calculations; round/format the display only. DisplayDecimalPlaces is a future formatting policy, not a required Nutrient property; provider decimalPrecision is retained as metadata, not a storage scale.

Known zero and unknown are distinct. All original records remain in external storage. Positive-only sparse canonical amount storage is acceptable only if known-zero vs missing/unmapped status remains recoverable for calculations, reports and historical versions. Exact storage strategy is still open (Challenge 5). Report known/available estimated subtotal with an incomplete flag if relevant values are missing; if none are known, show unavailable, not zero. Never claim that an unknown nutrient is present or that incomplete logs establish a deficiency. Recommendations must account for missingness. No need to list irrelevant undefined provider placeholders in the UI.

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

Plain `long` with SQL Server `bigint IDENTITY` is the initial choice. EF Core normally obtains generated values during the INSERT execution (e.g. OUTPUT INSERTED), not via a separate application round trip solely to retrieve a single generated key. A newly created entity may have the default key until persistence; EF can use temporary keys internally. Database-generated keys are not gapless, and a primary/unique constraint is necessary for uniqueness. Parent-child graphs may require dependent execution steps. Future experiments: HiLo/sequence allocation and ID strategy for high-volume or distributed entities. Strongly typed wrappers are agreed for the option/variant design when implemented (type safety independent of generation strategy). Never treat a local primary key as an external provider identity. Public API authorization cannot rely on non-guessable IDs.

## 8. Data import and synchronization

```mermaid
flowchart TD
  SOURCE[One scientific source initially] --> FETCH[Background import / Refit]
  FETCH --> RAW[(Complete external tables)]
  RAW --> MAP[Candidate mapping / curation / normalization]
  MAP --> WRITE[Approved idempotent local writes]
  WRITE --> SQL[(Local curated catalog)]
  SQL --> API[User-facing API]
  SQL -. optional read cache .-> CACHE[Cache]
  CACHE -. cache hit .-> API
```

The local SQL Server catalog is the source for user-facing requests. No live external provider call in the user request path. Background synchronization may be eventually consistent. Start with one source and inspect actual API schemas, data completeness and licenses. Source identity, external IDs, revision/version, provenance, update time and import state should remain traceable. Consider unique constraints on source + external ID and explicit domain mappings. Use bounded batches, checkpoints or equivalent progress tracking and safe reruns when necessary. Avoid silently mixing incompatible sources or overwriting historical intake. On failure retain the last usable published data where possible. Exact synchronization interval, staging/publishing strategy, and record-level recovery policy remain open.

### Source ownership and idempotency

Start with the Norwegian Food Composition Table as intended initial source, subject to reuse/access verification. USDA is an alternative; EFSA reference values are a different dataset purpose; Open Food Facts is a later packaged-food/barcode candidate. User does not select competing data providers. Imported source models are mapped into the NutriLens curated catalog through an anti-corruption layer. No provider DTOs in Domain. Check exact commercial reuse, attribution, image and redistribution terms before adoption.

An external identity is distinct from the SQL Server identity. A candidate unique key is `(Source, ExternalId)` scoped to the appropriate source record/entity type, if the provider guarantees that ID is stable and unique in that scope. External IDs need not be numeric. Validate the real source semantics first. If a source record maps to a variant rather than a parent Food, preserve that relationship. The exact key/mapping and synchronization policy are not finalized (Challenge 7). The provider identity must be distinct from per-value source/provenance codes; decide ownership in Challenge 4. Do not assume names or food descriptions are reliable unique identities.

Retry safe, idempotent imports by record/batch; a failed individual food should not roll back all thousands of other foods. Consider separate failed-record handling, revisions, checksums or checkpoints only as needed. A successful commit with a lost response must not create duplicates on retry. `rowversion` helps optimistic concurrency, not duplicate prevention. Do not retry permanent validation errors. The choice of staging and publication strategy must preserve usable catalog data during partial failures.

### 8.1 Source snapshot findings and curation workflow (9 December 2026)

Five user-provided JSON snapshots were inspected. Counts below rechecked from the files at handover (not a claim about the latest live API):

| File / finding | Observed |
|---|---|
| foods.json | 2,121 foods, 100 constituent IDs per food, 212,100 constituent records |
| nutrients.json | 57 definitions; all 57 referenced by foods |
| food-groups.json | 94 definitions |
| langual.json | 6,907 codes; 268 foods have no codes |
| sources.json | 568 source/method definitions |
| Constituents | 80,505 positive; 39,692 zero; 91,903 missing quantity |
| Undefined nutrient IDs | 43 IDs × 2,121 foods = 91,203 missing entries; no numeric values |
| Defined nutrient missing entries | 700; 30 constituents lack sourceId |
| Units | 32 g, 15 mg, 7 µg, 1 RAE, 1 RE, 1 mg-ATE among definitions |
| Numeric constituent validation | zero unit mismatches against defined nutrients; max source decimal scale 2 |
| Nutrient parentId | 6 absent, 28 refer to a defined nutrient, 23 refer to four category-like IDs |

All external records must be retained, including undefined nutrient references, missing values, zeros, portions, provenance and classification. Do not force a foreign key from every constituent to a defined nutrient without accommodating the 43 undefined IDs. Exact external table layout/raw payload retention and schema strategy remain open; store external data independently from domain models. Provider sourceId may describe a calculation/estimation method rather than a distinct provider. Example sourceId `10` denotes unknown content; `50` estimated naturally occurring zero; `MI0002` recipe calculation. A zero is not necessarily a directly measured value.

FoodGroupId refers to food-groups.json, not FoodId. Group parents form a separate hierarchy. LanguaL codes classify food source, product type, part, heat treatment, cooking and preservation; they are not unique food identifiers. Some are absent or shared across different food products. Examples: `03.007` Chicken, with skin, roasted; `03.246` Chicken, without skin, roasted; `03.390` Chicken, skin, raw; `03.391` Chicken, with skin, landkylling, roasted. The first two provide distinct ready-made compositions (175 vs 134 kcal; 9.3 vs 3.8 g fat per 100 g). Do not estimate cooked skin by subtracting compositions or using raw skin. `G0005` groups baked/roasted; `C0267` and `C0268` distinguish boneless meat with/without skin. Classification alone cannot choose representative records; chicken parts and composite foods can share source codes. A food-specific mapping must be verified.

Curation flow: fetch/store complete external data → generate candidates with provider codes/names → explicit approved mappings to own Food and option values → normalize and publish approved variants. Use a small version-controlled seed/configuration of explicit provider IDs and stable internal codes initially; no hardcoded business-logic ID lists. Later admin tools can manage mappings. Unmatched, ambiguous, duplicate or incomplete candidates need review, not automatic publication. Only publish actual supported compositions; do not materialize the Cartesian product. Do not automatically create domain foods for every external record. Keep the provider adapters and mappings out of Domain. The full catalog mapping list is not yet created.

## 9. Nutrition and history

Future Meal Builder: the catalog resolves selected options to one FoodVariant; Nutrition Tracking groups independently selected variants and quantities into a Meal with MealItems (candidate names). A user-created meal is not a new authoritative catalog food. Additional foods are separate items; modifiers change variant identity. Aggregate per NutrientId with canonical units and completeness. Do not double count ingredients already included in a composition. Exact tracking aggregate boundaries are deferred.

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

Immediate challenges, in order: (4) DataProvider vs DataSource/provenance ownership; (5) missing/zero storage and recoverable completeness; (6) FoodPortion ownership (variant-specific weights suggest variant, not yet approved); (7) external identity, revisions and idempotent synchronization. Verify dataset reuse/access terms and reference-quantity semantics before finalizing source adoption. Then implement the smallest Nutrient vertical slice. Exact nutrient scope, unit type, SQL precision/scale, external schema, option applicability/defaults and durable combination uniqueness, detailed EF mappings, history versioning, further module boundaries, import schedule/recovery, testing and deployment remain open. No full Food/Meal Builder implementation before its milestone.

## 13. Collaboration and decision process

Challenge-first mentoring: developer proposes solutions, explains trade-offs, receives review and hints; direct recommendations when requested. Code submission is optional, only when the developer requests review. Do not revisit the agreed Dynamic Options design until implementation/testing gives a concrete reason. Make the smallest working solution, test, measure, refactor and extend. Keep this document and Git history current. No implementation status is inferred from a design discussion.

## 14. Operational and product guardrails

Keep API request latency independent of upstream data freshness; eventual catalog synchronization is acceptable, but user-specific writes must be reliable and the UI should reflect its own recent actions. Prefer recomputation on actual changes or cheap on-demand queries over a blanket five-minute timer until measured. Separate read and write paths without separate stores initially. Add Redis only after considering local cache, invalidation and multi-instance needs. Avoid keeping EF entities or mutable per-user state in singletons. Scope background work per operation/batch and ensure thread-safe dependencies. Consider cancellation, retry jitter, timeouts, circuit breaking, rate limits and secrets management at appropriate boundaries. A local development SQL Server is not a production hosting decision; verify edition licensing, backups, networking and security before public deployment.

Nutrient assessment must preserve completeness/uncertainty; hidden missing nutrient rows must not imply zero or a proven deficiency. Symptoms, reference targets and dietary intake do not establish clinical status. No diagnostic probabilities, medical treatment recommendations or guaranteed symptom relief. Review evidence, regulatory positioning and privacy for symptom/lab features. AI should be optional and require confirmation where appropriate. Images cannot prove food safety. No user-created authoritative food records initially.

## 15. Handover — 9 December 2026

Resume at **Iteration 1, Challenge 4 — DataProvider vs DataSource**, not at the initial architecture review. Challenges 1–3 are agreed: full external ingestion + curated catalog, own flat single category on Food, global dynamic options instead of flags, typed IDs and behavior enums, variant resolution by exact set, disabled unavailable selections with explanation, Meal Builder UX. The developer asked not to discuss dynamic options further until implementing/testing. Numeric values use decimal; canonical unit per nutrient; original metadata preserved; rounding only at presentation; missingness must be communicated. Exact storage of missing values and other open decisions are listed in section 12. No code has been inspected; projects and references reported created, OpenAPI/build/run/commit not confirmed. No new module implementation is implied.

Next conversation title: **NutriLens — Iteration 1: Data Modeling & Import Decisions**. Start with provider vs source (one challenge at a time); proceed to missing storage, portions, external identity/sync and license/reference verification. Then Iteration 2, the minimal Nutrient slice, not all catalog entities. Use README.md, ARCHITECTURE.md and ROADMAP.md as authoritative together. Use the actual five JSON snapshots where available. Prior chat memory is supplementary; do not infer missing details. The current datasets are local snapshots, not proof of API availability or license.

Norwegian endpoints: `https://www.matvaretabellen.no/api/en/foods.json`, `https://www.matvaretabellen.no/api/en/nutrients.json`, `https://www.matvaretabellen.no/api/en/food-groups.json`, `https://www.matvaretabellen.no/api/en/sources.json`, `https://www.matvaretabellen.no/api/langual.json`.

## References for implementation

- [EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
- [EF Core connection resiliency](https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency)
- [EF Core efficient querying](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying)
