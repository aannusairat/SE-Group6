# MMS development guide

Work from [v0.4.0-design](docs/requirements.md) at `66baca2`. Read the relevant FR, NFR, BR, use cases, UML/C4 and ERD before coding. Apply the approved [enhancement checklist](docs/enhancement_checklist.md) over superseded baseline rules. Follow the [increment plan](docs/incremental_development_plan.md) and the [course rules](#course-rules). Flag conflicts and obtain student approval before changing requirements, architecture, security or the logical data model.

- Before each task, discover relevant installed skills, read their instructions and apply them within the requested scope. Record the exact skills used in the [AI log](docs/ai_development_log.md). For reviews, include the working diff and inspect untracked files directly. Use an independent reviewer when requested and available.
- Use the agentic workflow for executable changes. Keep each increment small and reviewable. Apply SOLID, DRY and KISS. Prefer direct, readable code and constructor injection. Introduce an abstraction only for a real boundary or a demonstrated need.
- Keep presentation in `src/frontend`, API controllers and DTOs at the HTTP boundary, rules and resource checks in application services and domain models, and EF Core mappings and migrations in data access. Validate inputs server-side at the boundary and enforce invariants in the domain. Use asynchronous I/O with cancellation.
- Preserve the single facility, three roles, immutable historical links and 13-table ERD approved in Batch 1. Use the [security design](docs/security.md). Default to protected endpoints. Never trust a role or owner ID supplied by a client. Keep sessions transient. Use explicit transactions for related writes and test concurrent changes on SQLite.
- Keep secrets, personal data, database files, keys, logs, build outputs and installed dependencies out of Git. Review dependency versions and lockfiles. Use `npm.cmd` and `npx.cmd` on Windows PowerShell.
- Review Clean Code and security together. Check tier boundaries, service lifetimes, validation, access control, error disclosure and data integrity. Separate configured controls from planned work. Dependency scans alone cannot establish security.
- Refactor only for a demonstrated problem. Run the baseline before editing executable code, reproduce defects, make the smallest justified change and rerun targeted and regression tests. Record the module, reason, technique and before/after evidence in the [refactoring log](docs/refactoring_log.md).
- Run the [README](README.md) build, tests and relevant scenarios. Link requirement → design → code → test. Record actual results, failures and corrections in [testing](docs/testing.md), [traceability](docs/traceability_matrix.md) and the [AI log](docs/ai_development_log.md). Leave student review pending until confirmed.
- Preserve branches and student changes. Students review via pull request and tag the merged checkpoint. Only perform Git writes when explicitly requested.

## Course rules

These rules come from the CS13477 project instructions, Fall 2026.

- Keep `README.md`; in `docs/`: project description, requirements, increment plan, architecture, AI log, traceability matrix, testing and report; and the `uml/` sources with `uml/rendered/`, `src/`, `tests/`, `data/`, `prompts/` and `config/`.
- The increment plan gives each version its type, scope, evidence and requirement links, plus the main question, tools and acceptance criteria.
- An increment is complete when its goal, requirements, design, code and tests agree, students have reviewed and understand it, it can be demonstrated, the records are updated, the pull request is merged and the merged commit is tagged. Use semantic versions and the `-design` suffix for design checkpoints.
- Produce all executable code through the agentic workflow. Keep each meaningful task in `prompts/`. The AI log names the agent, prompt, pull request, corrections and the student who reviewed the output.
- Classify tests as unit, component, integration or system tests and link them to requirements. Record failures.
- Never delete branches. Keep the commit history.
- The README holds only group information, overview, diagram list, repository structure with setup, versions and contributions. It is the first page of the final PDF report, `se_report_group_06.pdf`.

## Documentation

Keep every document and record that the [course rules](#course-rules) require. Add anything else only when development, review or operation needs it.

- Update an existing document before creating one. State a new file's purpose in the pull request.
- Record each fact once and link to it: rules in requirements, scope and decisions in the checklist, results in testing, defects and refactoring in the refactoring log, tasks and reviews in the AI log, mappings in the matrix.
- Write one AI log row per significant task, in the course format: version, agent and prompt, changed modules, issues and corrections, student review. Do not repeat test results there.
- Keep one prompt file per increment or batch. Add corrections and reviews as sections. Record the goal, requirement and design links, key instructions, acceptance criteria, agent and result links.
- In testing, record the commands, counts, failures and limits of the final run. Leave out routine successes and environment details that do not affect the result.
- Correct outdated status when you touch a document. Never remove evidence, failures, limits or pending student review to shorten one.
- Propose file removals to the student with the reason and the new location. Delete only after approval.
