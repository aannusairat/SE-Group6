# Data

MMS stores no data files in the repository. All sample records are synthetic and created on demand:

- The [review script](../tests/visual-review/seed.mjs) fills an isolated database with accounts, equipment, requests, work orders, schedules and spare parts.
- [config/sensors.json](../config/sensors.json) lists the simulated sensors.
- The [backend tests](../tests/README.md) create their own temporary databases.
