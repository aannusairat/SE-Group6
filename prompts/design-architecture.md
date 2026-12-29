# Architecture Revision

- **Increment:** Architecture and UML revision (design checkpoint pending).
- **Agent:** ChatGPT (OpenAI).
- **Goal:** Align the C4 context, container and backend component diagrams with the revised MMS scope.
- **References:** [Requirements](../docs/requirements.md), [class services](../uml/Class%20Diagram/CD02_application_services.drawio), [ERD](../uml/ERD/erd_diagram.drawio), existing architecture views.

## Instructions
Convert the three diagrams to Draw.io while preserving the existing C4 colors and three-tier structure. Include only the three user roles in the system context, the web UI/backend/database containers, and the actual service components. Place the periodic scheduler and sensor worker inside the backend. Keep preventive work order creation manual and ensure all persistent writes use backend data access.

## Outputs and acceptance
[Architecture document](../docs/architecture.md), three editable C4 diagrams and matching SVGs. Ensure the system boundaries, service names, relationships and internal IoT behavior agree with the requirements and UML.
