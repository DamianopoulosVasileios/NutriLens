# NutriLens

**Personal nutrition intelligence — understand what you eat and discover what to eat next.**

> Status (9 December 2026): solution projects and references reported created; source exploration and catalog design in progress. No working feature or deployment has been verified. The features below describe the intended product, not an already operational service.

## Why NutriLens?

Nutrition tracking often focuses on calories and macronutrients. Understanding vitamins, minerals, food combinations and everyday dietary choices can require more effort and knowledge than most people want to invest. Manual weighing and repetitive logging also create friction.

NutriLens aims to make nutritional information actionable through food-first recommendations, understandable nutrient coverage and a low-effort user experience. Its promise is **to help people meet their vitamin, mineral, protein, carbohydrate, fat and other nutritional needs through everyday foods they enjoy**. It is not simply a calorie tracker or a supplement recommendation app. It is a portfolio and learning project with the ambition to become a real, free-to-use web product, initially serving the European market.

## Product promise

**Know what to eat next, not just what you ate.**

The intended experience answers four everyday questions: What nutrients am I getting? Which parts of my recorded intake may need attention? What do vitamins and minerals do? Which foods I actually enjoy could help me meet my dietary targets?

```mermaid
flowchart LR
  P[Profile and preferences] --> G[Personal reference targets]
  F[Choose foods and visual portions] --> I[Estimated intake]
  S[Optional supplements] --> I
  G --> A[Compare recorded intake with targets]
  I --> A
  A --> R[Explain and suggest suitable foods]
  R --> F
```

A user should be able to benefit even without logging every meal. Limited data means limited personalization, not an assumption of deficiency. The intended product is free to use; sustainability and hosting are not finalized.

## Product principles

- **Recommendation-first:** help people decide what to eat rather than merely record what they ate.
- **Minimal input:** tap, scroll and select food-specific portions; exact quantities are optional. Saved meals and repeated entries should reduce repetitive work.
- **Scientific transparency:** use traceable food-composition data and European dietary reference values; distinguish known, missing and estimated data.
- **Privacy and safety:** user-specific data isolation, minimal collection of personal information, no claims of diagnosis from dietary logs or symptoms.
- **Simple, motivating experience:** understandable progress indicators without encouraging excessive intake, perfectionism or punitive streaks.
- **Deterministic core:** AI is optional assistance, not the source of nutrient calculations or scientific facts.

## Intended audience

The initial audience is the general adult population in Europe. Specialized profiles for athletes and dietitians, and professional collaboration, are future possibilities. The initial system is not intended for clinical nutrition or diagnosis.

## Product capabilities

| Capability | Purpose | Planned scope |
|---|---|---|
| Food & Nutrient Catalog | Curated foods, variants, nutrient composition, units and portions | Foundation |
| Nutrition Calculator | Convert selected food quantities to nutrient intake | Foundation |
| Nutrient Encyclopedia | Explain nutrient functions and food sources | Later |
| User Profiles & Food Preferences | Personalize by relevant profile information, likes and restrictions | Later |
| Nutrition Requirements | Determine applicable dietary reference values | Later |
| Nutrition Tracking & History | Meal Builder, record meals and show daily, weekly and monthly intake | Later |
| Nutrient Assessment | Compare recorded intake with reference values; surface uncertainty and upper limits | Later |
| Recommendation Engine | Suggest suitable foods and explain why | Core product goal; later |
| Supplement Tracking | Account for recorded supplement intake | Later |
| Meal Planning | Suggest balanced meals, substitutions and shopping options | Future |
| Barcode / photo assistance | Reduce manual input; require confirmation when appropriate | Future |
| Symptom Explorer | Explain evidence-based associations between reported symptoms and nutrients; suggest food-based educational options and appropriate next steps | Important product concept; deferred until evidence and safety review |
| Optional lab history | User-provided laboratory results, without automatic diagnosis | Future exploration |
| Food quality / ripeness assistance | Identify visible signs of ripeness or spoilage; never certify food safety from a photo | Future exploration |

## Intended experience and scientific boundaries

- Visual, scrollable food cards with food-specific portions (small/medium/large, pieces, handfuls, cups or tablespoons); optional custom amount. Photos are illustrative and must be appropriately licensed.
- Saved/repeated meals, quick logging, food substitutions, suggestions for the next meal, and future ingredient-based meal planning. Preferences and exclusions are first-class inputs, not afterthoughts. Allergy restrictions are safety constraints.
- Dashboard with daily, weekly and monthly nutrient views, including vitamins and minerals as well as macronutrients. Show reference-target coverage, not a medical assessment of nutrient status. No unvalidated overall health score or false precision. A missing nutrient entry must not be interpreted as zero.
- Symptom Explorer (working name): a user may select symptoms such as fatigue and learn which nutritional factors have documented associations. Symptoms are nonspecific; do not infer diagnoses, prescribe supplements or promise symptom relief. Persistent or concerning symptoms should prompt professional evaluation. This is a key product idea, not an implemented or validated medical feature.
- Educational pages explain nutrient functions, sources, storage characteristics, and relevant food combinations. Do not equate weekly intake totals with body stores or assume excess intake on one day offsets all future needs. Upper limits are safety reference values, not goals.
- Optional future AI for food/photo recognition, label extraction and visible food quality; deterministic calculations and verified scientific data remain the core. No automatic claims about actual absorption or food safety.
- Initial scope: general adults, moderate scientific detail. Advanced amino acid profiles, clinical features and athlete/dietitian tools are deferred. Web-first, not mobile-first.

## Meal Builder — agreed product direction

An eFood-style configuration experience, not a long list of every food variant. Search for a recognizable food, choose its preparation, and optionally select meaningful additional characteristics. For example, show Chicken once, then available cooking methods and a “with skin” checkbox. Toggling skin selects a different existing variant; it does not add a separate ingredient or invent a nutritional composition. A food such as banana with one variant needs no redundant questions.

- Use short, curated, localized labels rather than provider names. Common options appear in a primary section; food-specific relevant options appear in an additional section. Show relevant but unavailable combinations disabled with an explanation that nutritional data are unavailable for that combination. Do not display unrelated options or create synthetic values.
- Include only selected, useful variants of single foods in the MVP catalog, not every brand, preparation or composite dish. Retain the full external dataset separately so future expansion is possible. Preparation choices can be extended without hardcoded rules per category.
- A meal can contain multiple independently selected foods/variants and quantities: e.g. chicken, potatoes and broccoli. Search additional foods by category or name. An extra ingredient such as oil is a separate item only if it is not already included in the selected variant's composition. Aggregate the same nutrient across the items after quantity and unit normalization.
- Present the available estimated intake and reference-target coverage. Mark partially available results as incomplete; when all relevant values are unknown, show unavailable rather than a numeric zero or 0% coverage. Explain which nutrients lack data on demand. A missing value does not establish that the food contains the nutrient or that the user is deficient.

Meal Builder is an agreed UX goal, not an implemented feature. Catalog selection and nutrient calculation precede the future tracking/meal workflow.

## Planned data sources

The Norwegian dataset is the intended first source, subject to reuse/access verification. Five provided JSON snapshots have been inspected; see ARCHITECTURE.md for findings and limits. Do not assume complete coverage of all desired vitamins or foods.

- [Norwegian Food Composition Table API](https://www.matvaretabellen.no/en/api/) — intended initial source, licensing pending.
- [USDA FoodData Central API](https://fdc.nal.usda.gov/api-guide/) — alternative or later source.
- [EFSA Dietary Reference Values](https://multimedia.efsa.europa.eu/drvs/index.htm) — candidate for European requirements.
- [Open Food Facts](https://openfoodfacts.github.io/openfoodfacts-server/api/) — future barcode/product integration.

API access being free does not imply unrestricted data or image reuse. Verify attribution, commercial reuse, redistribution and database-license obligations before adoption. Keep provenance and source versions.

The initial nutrient scope is a shortlist to validate against real source responses: energy, protein, carbohydrates, fats, fibre, sugars; selected fat subtypes; vitamins A, B-complex, C, D, E, K; minerals such as calcium, magnesium, potassium, phosphorus, sodium; trace elements such as iron, zinc, copper, selenium and iodine. Additional nutrients are catalog entries, not necessarily new properties or database columns. Exact scope and source semantics are not yet finalized.

## Market positioning

Existing products such as Cronometer, Nutriely and Nutrient Optimiser already offer overlapping nutrition tracking and recommendation features. NutriLens does not claim a unique feature set. Its proposed differentiation is a recommendation-first, low-input, food-preference-aware experience for ordinary adults, with free access and transparent scientific data. Validate this with actual usability research before claiming a competitive advantage.

## Engineering direction

.NET 11, C#, ASP.NET Core Minimal APIs, EF Core and SQL Server. A modular monolith with DDD, rich domain models, Clean Architecture dependency direction, vertical slices and incremental CQRS. External data is imported into a local catalog; user-facing requests do not depend on external providers.

See [ARCHITECTURE.md](ARCHITECTURE.md) for technical decisions and [ROADMAP.md](ROADMAP.md) for small, independently useful iterations.

## Development and running locally

The developer reports the initial solution projects and references are created. Build/run, OpenAPI and initial commit have not been independently confirmed. Exact database configuration, migrations and run instructions will be added after the first working slice. Do not expose unauthenticated write endpoints publicly.

## Development philosophy

This is also a software engineering learning project. Use small working iterations, direct code reviews and architecture challenges. The developer proposes solutions first, compares trade-offs and receives hints or recommendations when needed. Code submission is optional: the developer shares code when a review is desired, not at every checkpoint. Do not reopen agreed decisions without a concrete reason from implementation/testing. See the roadmap for the current challenge. Prefer a simple working implementation to speculative abstractions. Keep the Git history and these documents aligned with actual progress.

Product mockups are concepts, not screenshots of a running product. No implementation or performance claim is made until verified.

## Product presentation

The approved visual direction is a white/mint/green infographic with restrained pastel accents, large rounded feature cards around a central product hub, simple arrows, three problem/solution/audience-or-outcome cards, and an illustrative web dashboard at the bottom. The business-facing image should contain no engineering terminology. Emphasize vitamins prominently while also explicitly including minerals, protein, carbohydrates, fats and balanced meals; show symptom education as a helpful non-diagnostic feature and favorite-food recommendations as the product promise. The separate technical image uses the same visual identity, with module flows, API/data integration, architecture and incremental delivery. These are design concepts, not proof of implementation.

## License

The project's own software license and hosting/business sustainability model have not yet been selected. Third-party dataset terms must be respected independently.
