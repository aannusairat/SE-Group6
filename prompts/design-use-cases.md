# Use Case Design

- **Increment:** Requirements and UML revision (design checkpoint pending).
- **Agent:** ChatGPT (OpenAI).
- **Goal:** Update the MMS use cases to cover all 20 functional requirements.
- **References:** [Requirements](../docs/requirements.md), existing UML, and course use case examples.

## Instructions

- Create three clear Draw.io diagrams: Overall, Maintenance Planning, and Maintenance Execution and Monitoring.
- Preserve the Administrator, Supervisor, and Technician roles and their permissions, including supervisor-managed preventive schedules.
- Keep the IoT simulator internal to MMS. Represent Time only as a periodic trigger and clarify this with a UML note.
- Include login and logout; treat authentication as a precondition for protected use cases. Use associations, include and extend where appropriate.
- Keep the diagrams simple, retain internal use case IDs for traceability, and provide editable sources and SVG images.

## Outputs and acceptance

- [Overall](../uml/Use%20Case%20Diagram/UCD01_overall.drawio)
- [Maintenance Planning](../uml/Use%20Case%20Diagram/UCD02_maintenance_planning.drawio)
- [Execution and Monitoring](../uml/Use%20Case%20Diagram/UCD03_maintenance_execution.drawio)
- [Use case descriptions](../docs/use_case_descriptions.md) and [traceability matrix](../docs/traceability_matrix.md).

All 20 FRs must map to use cases, maintain consistent role permissions, and support the subsequent sequence and activity diagrams. Validate diagram sources and SVG previews before the design checkpoint.
