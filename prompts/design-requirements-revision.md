# Agent task — Requirements and scope revision

- Agent: ChatGPT (OpenAI, GitHub-connected coding workflow)
- Increment: Design revision following the existing v0.3.0-design baseline; no new tag assigned yet.
- Goal: Consolidate the agreed MMS requirements and define testable quality targets while preserving the GP06 case-study functionality.
- References: prior docs/requirements.md, docs/architecture.md, incremental plan, instructor's project instructions and SmartLib example (SD00); existing use case and class diagrams.

## Instructions summarized from the student discussion

- Keep the scope small and realistic, retain the core maintenance capabilities, and limit the functional requirements to 20.
- Explicitly allow supervisors to create/update/deactivate periodic schedules and generate related work orders manually.
- Move IoT simulation inside the application. Do not add external device integration or ML.
- Use measurable NFRs, clarify role access and domain constraints.
- Preserve existing branches and tags; work on an isolated branch and review through a pull request.
- Use the requirements to update use cases first, then sequence/activity diagrams, validate the class diagram, create a normalized ERD, align architecture, and implement. Reconcile the incremental plan at the end rather than rewriting historical tags.

## Outputs and acceptance criteria

- Update docs/requirements.md with exactly 20 FRs, 9 proposed NFRs and explicit business rules.
- Retain equipment registry, corrective/preventive work, inventory, history, downtime, response time, repair cost, reports and simulated alerts.
- Provide a migration map for subsequent design documentation. Do not claim code/tests have been implemented.
- Student review is required; design diagrams and traceability remain subsequent tasks.

## FR ID migration (old → revised)

| Previous IDs | Revised IDs |
|---|---|
| FR-01, FR-02 | FR-01 |
| FR-03 | FR-02 / NFR-02 |
| FR-04 | FR-02 |
| FR-05 | FR-03 |
| FR-06, FR-07 | FR-04 |
| FR-08 | FR-05 |
| FR-09, FR-10, FR-13 | FR-06, FR-07 / BR-03 |
| FR-11, FR-12 | FR-07 |
| FR-14–FR-16 | FR-08 |
| FR-17–FR-19 | FR-09 / BR-06 |
| FR-20 | FR-10 |
| FR-21, FR-22 | FR-11 |
| FR-23 | FR-12 |
| FR-24 | FR-08 / BR-07 |
| FR-25 | FR-13 |
| FR-26 | FR-14 |
| FR-27 | FR-15 |
| FR-28, FR-29 | FR-16 |
| FR-30 | FR-18 |
| FR-31–FR-33 | FR-17 / BR-10 |
| FR-34–FR-36 | FR-19 |
| FR-37 | FR-20 |
| FR-38, FR-39 | FR-18 |

## NFR migration (old → revised)

| Previous IDs | Revised IDs |
|---|---|
| NFR-01 | NFR-01 |
| NFR-02, NFR-11 | NFR-02 |
| NFR-03 | NFR-03 |
| NFR-04 | NFR-04 |
| NFR-05, NFR-10 | NFR-05 |
| NFR-06, NFR-07 | NFR-06 |
| NFR-08, NFR-09 | NFR-07 |
| NFR-12 | NFR-08 |
| NFR-13 | NFR-09 |

## Business rule migration (old → revised)

| Previous IDs | Revised IDs |
|---|---|
| BR-01 | BR-01 |
| BR-02 | BR-02 |
| BR-03 | BR-03 |
| BR-04, BR-05 | BR-05 |
| BR-06 | BR-10 |
| BR-07 | BR-11 |
| BR-08 | BR-06 / BR-09 |

## Results

[Revised requirements](../docs/requirements.md). No application code or executable tests were generated for this task. Design consistency and the new NFR targets remain to be reviewed and verified before implementation.
