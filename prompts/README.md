# Agent Prompts

This folder stores the instructions given to the AI agents. The [AI development log](../docs/ai_development_log.md) records the results, corrections and review status of each task.

## Design prompts

| Prompt | Purpose |
|---|---|
| [Requirements](design-requirements-revision.md) | Revise the requirements and project scope |
| [Use cases](design-use-cases.md) | Design the use case diagrams |
| [Sequence diagrams](design-sequence-diagrams.md) | Design the main interactions |
| [Activity diagrams](design-activity-diagrams.md) | Design the main workflows |
| [Class diagram](design-class-diagram.md) | Revise the domain and service classes |
| [ERD](design-erd.md) | Design the database model |
| [Architecture](design-architecture.md) | Revise the C4 architecture views |

## Implementation prompts

| Version | Implementation | Review and corrections |
|---|---|---|
| v0.1.0 | [Application foundation](v0.1.0-application-foundation.md) | [Foundation review](v0.1.0-foundation-review.md) |
| v0.2.0 | [Authentication and users](v0.2.0-authentication-user-management.md) | [Authentication review](v0.2.0-authentication-review.md) |
| v0.3.0 | [Facility and equipment](v0.3.0-facility-equipment-management.md) | [Equipment review](v0.3.0-facility-equipment-review.md) |
| v0.4.0 | [Maintenance requests](v0.4.0-maintenance-requests.md) | [Request review](v0.4.0-maintenance-requests-review.md), [UI refinement](v0.4.0-maintenance-requests-ui-refinement.md) |
| v0.5.0 | [Work orders](v0.5.0-work-orders.md) | None |
| v0.6.0 | [Preventive maintenance](v0.6.0-preventive-maintenance.md) | None |
| v0.7.0 | [Spare parts and costs](v0.7.0-spare-parts-costs.md) | Browser regression, in the same file |
| v0.8.0 | [History, reports and dashboard](v0.8.0-history-reporting.md) | None |
| v0.9.0 | [Simulated IoT monitoring](v0.9.0-simulated-iot-monitoring.md) | Closure, final refinements and their review, integration, scheduled task and final quality review, in the same file |
| v1.0.0 | [Final release](v1.0.0-final-release.md) | Interface polish, student visual corrections, usability corrections and release-readiness audit, in the same file |

## Enhancement prompts after v0.4.0

One file per batch. Follow-up briefs are sections of the same file.

| Batch | Prompt | Follow-ups included |
|---|---|---|
| 1 | [Design alignment](v0.4.0-batch-1-design-alignment.md) | Design closure, UML and ERD correction, notation recovery, consistency check |
| 2 | [Core reliability and security](v0.4.0-batch-2-core-reliability-security.md) | None |
| 3 | [Profiles, accounts and asset tags](v0.4.0-batch-3-profiles-accounts-asset-tags.md) | Corrections and closure |
| Design | [Final design review and corrections](v0.4.0-final-design-corrections.md) | None |
| 4 | [Activity log and reopening](v0.4.0-batch-4-activity-log-reopening.md) | Unchanged updates |
| 5 | [Interface redesign](v0.4.0-batch-5-ui-redesign.md) | Final refinements, quality gate and final corrections |
