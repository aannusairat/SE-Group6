# Sequence Diagram Design

- **Increment:** Behavioral design (design checkpoint pending).
- **Agent:** ChatGPT (OpenAI).
- **Goal:** Model the five core MMS interactions using Draw.io.
- **References:** [Requirements](../docs/requirements.md), [use case descriptions](../docs/use_case_descriptions.md).

## Instructions
- Cover authentication, corrective maintenance, preventive maintenance, work order execution and review, and internal IoT monitoring.
- Use relevant lifelines, request/return messages, and alt, opt and loop fragments when needed.
- Enforce role/ownership rules, valid state changes, unique work order sources, atomic inventory/cost writes and manual preventive scheduling.
- Keep IoT simulation internal; no external device or automatic request generation.

## Outputs and acceptance

[Five editable sequence diagrams](../uml/Sequence%20Diagram/) and corresponding SVGs. Match the approved use cases and business rules, keep service responsibilities clear, and link the scenarios in the traceability matrix. Class-level APIs will be reconciled in the next design step.
