# Tests

The automated tests use xUnit. Integration tests send real HTTP requests to the API and use isolated temporary SQLite databases, so they never touch the development database.

## Test files

| File | What it verifies | Main requirements |
|---|---|---|
| [FoundationTests](Mms.Api.Tests/FoundationTests.cs) | Health check, migration, HTTPS, default security settings | NFR-01, NFR-03, NFR-05 |
| [AccountTests](Mms.Api.Tests/AccountTests.cs) | Login, sessions, roles, user management, last administrator rule | FR-01, FR-02, BR-02 |
| [FacilityEquipmentTests](Mms.Api.Tests/FacilityEquipmentTests.cs) | Facility updates, equipment registration and editing, unique asset tags | FR-03, FR-04, FR-05, BR-01 |
| [MaintenanceRequestTests](Mms.Api.Tests/MaintenanceRequestTests.cs) | Request submission, ownership, approval, rejection, safe retries | FR-06, FR-07, BR-03, BR-14 |
| [ReliabilityTests](Mms.Api.Tests/ReliabilityTests.cs) | Text validation, login limits, competing edits, paging | NFR-05, NFR-07, BR-15 |

[MmsApiTest](Mms.Api.Tests/MmsApiTest.cs) is the shared setup for the API tests. It contains no test cases.

## Test types

- **Unit and component tests** check one part without sending HTTP requests, such as password hashing, cookie settings and the login limiter.
- **Integration tests** check the API, services and SQLite database together. Most tests are in this group.
- **System checks** in a real browser are run separately. Their results are in the [testing document](../docs/testing.md).

## Run the tests

From the repository root, after the [setup](../README.md#43-run-mms-locally):

```powershell
dotnet build MMS.slnx --no-restore
dotnet test MMS.slnx --no-build
```
