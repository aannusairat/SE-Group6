# ERD Design

- **Increment:** Structural design (design checkpoint pending).
- **Agent:** ChatGPT (OpenAI).
- **Goal:** Derive a simple normalized relational model from the approved domain structure.
- **References:** [Domain class diagram](../uml/Class%20Diagram/CD01_domain_model.drawio), [requirements](../docs/requirements.md).

## Instructions
Use Draw.io and represent each persistent entity with its PK, FKs and cardinalities. Resolve the work order/part relationship with a junction table. Preserve historical part prices, nullable XOR sources, occurrence uniqueness, one alert per reading and one maintenance record per completed order. Avoid redundant equipment IDs and computed values.

## Outputs and acceptance
[ERD source](../uml/ERD/erd_diagram.drawio), corresponding SVG and [data model notes](../docs/data_model.md). Check 1NF–3NF, key/foreign-key consistency and the main maintenance and IoT constraints. Implementation checks and tests remain pending.
