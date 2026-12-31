# MMS refactoring log

## v0.1.0 — Application Foundation review

The review used `v0.4.0-design` at `66baca2` on `feature/application-foundation`. An independent reviewer inspected seven tracked modifications and 28 untracked files. The main review reproduced both reported defects before applying fixes. See the [task](../prompts/v0.1.0-foundation-review.md) and [test evidence](testing.md).

| Severity and module | Problem | Technique and justification | Before → after |
|---|---|---|---|
| Medium · [API startup](../src/backend/Program.cs) and [tests](../tests/Mms.Api.Tests/FoundationTests.cs) | Resolving the database context created a directory on an anonymous GET. SQLite's default open mode could create a missing file. | Restrict directory creation and ReadWriteCreate to EF design-time tooling. Use ReadWrite at runtime. Provision test databases explicitly. This preserves the readiness contract without creating missing paths. | The new missing-path test failed because the directory existed. It now passes for both a missing directory and a missing file. A fresh CLI migration succeeded twice with one seed row. |
| Medium · [status page](../src/frontend/src/main.tsx) and CSS (`status.css`, replaced in Batch 5) | Native disabling removed keyboard focus during a slow request. | Use `aria-disabled` and guard activation while checking. Preserve the existing visible focus and loading contrast. Restrict the JSON status field to an unknown value until compared. | At 360 px focus moved to BODY and the keyboard retry timed out. At 360 and 1280 px focus stayed on the button through loading, error and live recovery. A second Enter sent no duplicate request. |
| Low · [controller](../src/backend/Controllers/HealthController.cs) and [service](../src/backend/Services/HealthService.cs) | The HTTP controller knew the SQLite exception type. | Move provider-specific handling to the service. The controller maps readiness to HTTP and the service logs the numeric SQLite error code. | The original suite passed. Five targeted checks passed after the move, including safe 503 responses and 429 throttling. |
| Low · [plan](incremental_development_plan.md) | The Foundation row cited NFR-02 without role or resource evidence. The order and preventive checkpoints omitted parts of approved acceptance criteria. | Align the plan with FR-09, FR-12, BR-07 and the partial evidence in the matrix. | The plan now identifies partial checks and includes downtime, additional cost, overdue activities and atomic schedule advancement. |

### Review outcome

No critical or high-severity findings were identified. The browser → controller → scoped service → scoped DbContext path follows C4. The only mapped domain table is FACILITY, with a single sample row and the approved key and attributes. The account class and role values match CD01. Session storage remains transient in the design. The reviewed changes preserve the requirements, ERD, UML and C4 sources.

UC01–UC19, D01–D09, SD01–SD05 and AD01–AD04 describe the business workflows for later increments. The Foundation has no completed functional requirement. BR-10 names corrective downtime while UC18, SD04 and the ERD permit optional downtime on work orders generally. The subsequent D08 approval resolves preventive downtime reporting before FR-17.

The Foundation is ready for student review as the first working candidate, `v0.1.0`. Review, pull request and merge remain pending. The existing `v0.4.0-design` tag identifies the system design baseline.

## v0.2.0 — Authentication and user management

The independent read-only review inspected the working diff and 17 untracked source and test files. The follow-up verified all five corrections and identified no remaining merge blocker. Student review is pending.

| Module | Finding | Change and regression evidence |
|---|---|---|
| [Vite](../src/frontend/vite.config.ts) and [App](../src/frontend/src/App.tsx) | HTTP could forward account traffic and mount authentication before checking the protocol. | Restrict HTTP proxying to health and check HTTPS before mounting the provider. Chrome observed zero account requests on HTTP and a working status page. |
| [SessionStore](../src/backend/Services/SessionStore.cs), AuthService and AdministrationService | A failed transaction could revoke or rotate a valid session. | Serialize commit and session mutation behind an async gate. An injected failed update preserved the prior cookie. A competing reset and login left no valid old-password session. |
| [LoginAttempts](../src/backend/Services/LoginAttempts.cs) | A rejected cache insertion could leave an untracked attempt. | Verify the counter was retained. The 10,001st distinct key was denied in the capacity test. |
| [AdministrationService](../src/backend/Services/AdministrationService.cs) | A last-administrator guard added an unapproved restriction. | Remove the restriction, warn before self-deactivation or demotion, and verify self-deactivation revokes access. A recovery policy needs student approval. |
| [AccountRequests](../src/backend/Dtos/AccountRequests.cs) | A quoted address passed API validation but failed browser input validation. | Share browser-compatible validation across bootstrap, login and writes. The reproduced 204 became 400. |

The [test record](testing.md) covers the final 27 cases and both browser widths.

### Student-approved BR-02 correction

The earlier review correctly identified a missing approval. The [student amendment](../prompts/v0.2.0-authentication-review.md) now authorizes the guard. Both last-administrator operations initially returned 204. The [service](../src/backend/Services/AdministrationService.cs) now checks for a different active Administrator inside the existing writer transaction before mutating the target. Blocked operations return 409 before session revocation. The UI distinguishes this conflict from a duplicate email. The [regression record](testing.md) covers success, denial and competing writes.

## v0.3.0 — Shared integration test setup

The account suite owned the isolated SQLite host, test clock, bootstrap and authenticated requests. Repeating that setup for the new endpoints would duplicate security and cleanup logic. Extracted [MmsApiTest](../tests/Mms.Api.Tests/MmsApiTest.cs) for the [account](../tests/Mms.Api.Tests/AccountTests.cs) and [facility and equipment](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) suites. Each test still receives its own database. The original 33 tests passed before the extraction and again in the 43-test run.

### v0.3.0 independent review corrections

The review found one Medium validation issue and two Low issues. The [registration DTO](../src/backend/Dtos/FacilityEquipment.cs) now checks Unicode scalar values instead of excluding only control characters. Eight previously accepted invisible inputs now return 400. The [equipment page](../src/frontend/src/Equipment.tsx) gives specific guidance and includes the visible word Details in the accessible name. The [testing record](testing.md#v030-facility-and-equipment) now closes the baseline commit’s code span. Verified all three changes against the working files. The migration and unique index remain intact.

## v0.4.0 request reads and equipment display

The [request service](../src/backend/Services/MaintenanceService.cs) initially sorted and filtered a constructed record. EF Core rejected the expression and nine of ten request cases failed with HTTP 500. Moved ordering and ID filtering before projection, sharing the ownership query across both paths. All ten cases passed after the change.

The [equipment page](../src/frontend/src/Equipment.tsx) kept its item type and status badge private. Exported both so [request details](../src/frontend/src/Requests.tsx) use the same labels and colors. Both builds and all 65 tests passed. Chrome displayed equipment status in review and tracking at both widths. [Evidence](testing.md#v040-maintenance-requests)

### v0.4.0 independent review corrections

A lost review response left Pending controls active after a committed approval. The [Requests page](../src/frontend/src/Requests.tsx) now shares one authoritative refresh across successful, conflicting and uncertain decisions. Failed reads keep controls disabled and focus Retry refresh. Both browser widths passed.

The [domain validator](../src/backend/Domain/MaintenanceRequest.cs) measured raw length. Measuring trimmed text and replacing raw textarea limits with submit-time checks resolved two failing boundary cases. The [regression run](testing.md#v040-independent-review-corrections) passed all 68 tests.

## Batch 2 reliability corrections

| Module | Reproduction and cause | Change and result |
|---|---|---|
| Required labels | Four HTTP cases returned 204 for invisible-only names. The control-character regex allowed format characters, isolated marks and fillers. | Extracted the request visibility check into [VisibleText](../src/backend/Domain/VisibleText.cs). All four now return 400 for account, equipment and facility writes. Multilingual round trips passed. |
| LoginAttempts | Filling the cache allowed an already blocked email to log another attempt. Cache compaction could evict live counters. | Replaced the cache with a locked dictionary and ordered expiry queue. The blocked account stayed blocked through second 59 and recovered at second 60. |
| Administration and request lists | The user service loaded whole users. Filtering and sorting a constructed request record caused HTTP 500. An argument named `page` also hid sibling query parameters on page 2. | Projected selected fields after filtering and sorting. Renamed the controller argument to `query` and allowed absent filters. SQL capture showed one bounded list query with no password hash. The page-2 test passed. |
| User and request forms | Conditional rendering discarded the user draft. The history fetch depended on equipment. The first picker retry passed a React event as a page number and blanked the screen. | Kept the user form mounted, loaded equipment on form entry and invoked retry without an event argument. Both viewport checks passed. |
| Submission recovery | Independent review identified a delayed response that could clear a newer retry key. Storage reads could throw on blocked access or malformed JSON. | Guarded cleanup by attempt ID and form lifetime. Blocked unsafe writes on storage failure. The delayed-response test returned one row for the newer attempt and history remained accessible. |

The [test record](testing.md#batch-2-reliability-and-security) includes migration and regression evidence.

## Batch 3 corrections

| Module | Reason | Change and result |
|---|---|---|
| User and Facility profiles | The student found four attributes redundant with identity, role and location data. | Removed B3-C01 to B3-C04 with the EmployeeId normalization, index and conflict handling. Tests moved from 98 to 101 passing. |
| [Equipment form](../src/frontend/src/Equipment.tsx) | Independent review found that a lost response invited a retry that registers a second record. Generated tags had removed the old duplicate-tag protection. | Network failures and server errors on registration now say the record may exist. The browser check dropped a committed response and found one record and an intact draft. |
| [AuthService](../src/backend/Services/AuthService.cs) | Review found a small race where a competing change could report the wrong error. Found by reading, not reproduced. | Recheck the version before verifying the password. The existing concurrency test still passes. |
| [Equipment tests](../tests/Mms.Api.Tests/FacilityEquipmentTests.cs) | Several invalid bodies also sent `assetTag`, so they failed for that reason alone. | Each body now has one defect. All still return 400. |

## Final design corrections

| Module | Reason | Change and result |
|---|---|---|
| [AdministrationService](../src/backend/Services/AdministrationService.cs), [Users form](../src/frontend/src/Users.tsx) | An administrator could replace their own password without the current one. A new test reproduced it with a 204 response. | Added one check in the existing write transaction and a specific error. The form hides the field and reuses one own-account condition. Tests moved from 101 to 103 passing. |
| [Account tests](../tests/Mms.Api.Tests/AccountSecurityTests.cs) | Independent review found an unused role argument, so a role change combined with an own password was untested. | Added that case. It returns 400 as expected. |

## Batch 4 activity log and reopening

| Module | Reason | Change and result |
|---|---|---|
| [MaintenanceRequest](../src/backend/Domain/MaintenanceRequest.cs) | Decision fields would duplicate the activity history and lose earlier cycles. | Removed the four members. Decisions return their event. The list and detail responses keep the same fields. |
| [MaintenanceService](../src/backend/Services/MaintenanceService.cs) | Reopening needs the same checks as approval and rejection. | One shared transition method replaces the review method. Existing review tests still pass. |
| MaintenanceService | Independent review: a server clock behind the last event gave an unexplained 500. | Returns a specific 409. The order test now also fails if the last event is ignored. |
| [Requests](../src/frontend/src/Requests.tsx) | Independent review: a failed action ended in a success notice and lost the typed reason. | The dialog returns with the reason and says the action was not saved. Browser checks cover both views. |
| Requests | A late close event could clear a newly opened dialog. Found by the browser script. | Cancel clears the state directly and old events are ignored. 88 of 88 checks passed after the fix. |
| [MmsDbContext](../src/backend/Data/MmsDbContext.cs) | Independent review: a tracked event could be deleted. | Saving a deleted event is refused and tested. |
| [Service tests](../tests/Mms.Api.Tests/ReopeningTests.cs) | Independent review: the role checks inside the services had no direct test. | Added one test that calls the services without the controllers. |

## Batch 4 unchanged updates

| Module | Reason | Change and result |
|---|---|---|
| User, Facility and Equipment, AdministrationService | Saving a form without changes advanced the version and recorded an event. A new test with blocked writes reproduced it with a 500. | The update methods compare normalized values and return whether they changed. The service stops before saving when nothing changed. The new password hash is part of the same update, so the version still advances once. Tests moved from 129 to 134 passing. |

## Batch 5 interface redesign

| Module | Reason | Change and result |
|---|---|---|
| [Facility](../src/frontend/src/Facility.tsx) | The page added one to the version after every save. An unchanged save keeps the version, so the next real save failed with a false conflict. Reproduced on the old build: 204, then 409. | `saveRecord` reads the record again after a save. The same steps now save both times. Users and Equipment use the same function. |
| Shared.tsx, app.css, status.css | Pages repeated their own lists, cards, dialogs and messages, and the styles depended on Bootstrap components. The approved redesign needed one base. | Replaced by the [ui](../src/frontend/src/ui/) components, [router](../src/frontend/src/router.tsx), [Shell](../src/frontend/src/Shell.tsx) and [Pages](../src/frontend/src/Pages.tsx). Every earlier workflow passed again in the browser. |
| [Pagination](../src/backend/Dtos/Pagination.cs) | Numbered pages need a total. | One method returns it for every list. The last page needs no extra query. Tests moved from 134 to 139 passing. |
| [Form](../src/frontend/src/ui/Form.tsx) | Found by the browser script: a field error appeared as the user pressed Save, moved the button and lost the click. | Leaving a field for a button or link no longer validates it early. The click then validates the whole form. |
| Form | Found by the browser script: after a refused save, the focus moved while the form was still disabled, so nothing was focused. | The focus moves after the form is enabled again. |
| [Activity](../src/frontend/src/Activity.tsx) | Two details of a user event had the same label, "User ID". | The second is now "Performed by user ID". |
| Dialog | Seen in a screenshot: the phone menu showed two close buttons. | The menu keeps its own button. The shared header stays for screen readers. |

Independent review findings, each corrected:

| Module | Problem | Change |
|---|---|---|
| Equipment, Users and Facility forms | A slow save finished after the user had left, discarded the edits of the next form and changed the page. | A form that is gone no longer navigates. A finished save also closes an open discard question. |
| Form | A partly typed date was saved as empty. | The form refuses an incomplete date. |
| Requests | After an uncertain decision, the message could wrongly say that nothing was saved. | The message now only says the request changed and asks the user to check it. |
| Users | A stale deactivation from the edit page asked for a reload, which loses the draft. | It opens the comparison and keeps the draft. |
| Users | A competing edit during a status change could be overwritten. | Any unexpected version opens the comparison. |
| Requests | The chosen asset tag disappeared after selection, and the old error stayed. | The tag stays visible and the error clears. |
| Combobox | New results could move the highlight to another option. | New results clear the highlight. |
| Pages | Addresses such as `#users/summary` opened a blank page. | Only numeric IDs load a record. |
| router | A failed sign-out turned off the unsaved changes guard. | The guard stays on while the form is open. |
| Login | The button could stay busy. | It is always released. |
| Lists and Shell | The focus was lost after some actions, and empty results were not announced. | The focus moves to the list or heading, and the result is announced. |
| [seed.mjs](../tests/visual-review/seed.mjs) | It could wait forever for an unhealthy API. | It stops after 60 attempts. |

## Batch 5 final refinements

| Module | Reason | Change and result |
|---|---|---|
| AdministrationService, MaintenanceService | Lists used `Contains`, which is case-sensitive in SQLite. Options and suggestions built their own `LIKE` pattern. The new test found 0 of 2 records. | [SearchPattern](../src/backend/Services/SearchPattern.cs) builds the one escaped pattern for every search. Tests moved from 139 to 140 passing. |
| [Icon](../src/frontend/src/ui/Icon.tsx), [Login](../src/frontend/src/Login.tsx) | The brief asked for a plain wordmark. The mark and its name were two components. | One `Wordmark` replaces both. The panel draws its gauge as one SVG. |
| [SearchField](../src/frontend/src/ui/Data.tsx) | Found by a browser test: the clear button sat inside the label, so its name became part of the field name. | The field has its own label. The test finds it by its exact name. |
| Sign-in layout | Seen in a render at 740 px: the form was wider than its column. | The column sets the width. The form keeps its margin at every width. |

## v0.5.0 work orders

| Module | Reason | Change and result |
|---|---|---|
| [Activity query](../src/backend/Services/AdministrationService.Activity.cs) | Found by five regression tests: the first version matched equipment through either of two links, which EF Core cannot translate for SQLite. The log answered 500. | One explicit left join on the resolved equipment ID. The tests pass and old events still show their equipment. |
| [Commands](../src/frontend/src/Commands.tsx) | Work orders need the same confirmation, lost-answer and conflict handling as request reviews. | `useCommands` was extracted from the Requests page and serves both. The earlier request browser tests still pass. |
| [Test base](../tests/Mms.Api.Tests/MmsApiTest.cs) | Three test classes each created their own staff accounts. | One shared `Staff` helper. No assertion changed. |
| [Styles](../src/frontend/src/ui/components.css) | Found by the browser tests: "Under maintenance" could not wrap in a narrow details panel, which widened the page by 23 px at 400% zoom. | Badges and dates wrap inside details. All zoom tests pass. |
| Requests list, work order details | Seen in screenshots: the work order link used two lines at every table width, and the completed work touched the facts below it. | Rebalanced the supervisor columns and added the missing space. |

Independent review findings, each corrected:

| Module | Problem | Change |
|---|---|---|
| [Work orders](../src/frontend/src/WorkOrders.tsx) | Medium. A late completion answer moved a technician who had already left the form and discarded the draft of the next page. | A form that is gone no longer navigates. Details pages of requests and work orders no longer move the focus in that case. |
| Work orders | Low. A second refusal with the same message did not reload the technicians. | The list follows each attempt instead of the message. |
| [WorkOrderTests](../tests/Mms.Api.Tests/WorkOrderTests.cs) | Low. The foreign key hid the rule that an order has one source, so the test passed without it. | A real schedule row and the name of each broken rule. The test fails when the rule is weakened. |

Closure:

| Module | Reason | Change and result |
|---|---|---|
| [Auth](../src/frontend/src/Auth.tsx), [Form](../src/frontend/src/ui/Form.tsx), Work orders | Any 401 removes the page, so a technician who typed for longer than the session lasts lost the whole completion. A new browser test reproduced it. | The entries stay in memory and return to the same user on the same order. See the [controls](security.md#v050-controls). The test passes at five widths. |
| [requests.spec](../tests/browser/specs/requests.spec.ts) | An older test could reload before its request was sent and then failed at random. | It waits for the lost answer first. Repeated runs are in [testing](testing.md#v050-closure). |

## v0.7.0 browser regression

| Module | Reason | Change and result |
|---|---|---|
| [Work orders](../src/frontend/src/WorkOrders.tsx) | The supervisor could not see the unit price recorded at usage (BR-08, D15), although the API returned it. | Each used part shows its unit price before the line total. Technicians still receive no prices from the server. |
| [spare-parts.spec](../tests/browser/specs/spare-parts.spec.ts) | It did not wait for the start and left a required answer empty. | It waits for the saved start and answers the question. Causes and results are in [testing](testing.md#v070-browser-regression). |

## v0.9.0 simulated IoT monitoring

An independent review found one Medium and four Low issues. All are corrected, with these optional suggestions.

| Module | Problem | Change |
|---|---|---|
| [MonitoringTests](../tests/Mms.Api.Tests/MonitoringTests.cs) | Medium. The test of the role check in the service used an actor without a session, so it passed without that check. | It signs in each role and compares the refused technician with both allowed roles. |
| [InternalScheduler](../src/backend/Services/InternalScheduler.cs) | Low. A database error during shutdown ended the scheduler with an error. A new test reproduced it. | The error is logged and the scheduler stops normally. |
| [MonitoringService](../src/backend/Services/MonitoringService.cs) | Low. The latest reading of a sensor was found by sorting its whole history. | It uses the index on sensor and time. |
| MonitoringTests | Low. No test proved that a retry stores the same sample once. | A save that fails once now proves it. |
| MonitoringTests | Low. A comment said demoted instead of deactivated. | Corrected. |
| Suggestions: [AddMonitoring](../src/backend/Data/Migrations/20261231110240_AddMonitoring.cs), [SensorSetup](../src/backend/Services/SensorSetup.cs), [Equipment](../src/frontend/src/Equipment.tsx) | A downgrade dropped sensor data, setup errors did not name the entry, and the sensors of a previous machine could show briefly. | The downgrade refuses, the message names the entry, and each machine loads its own panel. |

The [final review](testing.md#v090-failures-and-corrections) confirmed these corrections. It found two Low issues, and neither changed product code.

| Module | Problem | Change |
|---|---|---|
| MonitoringTests | Low. Without the setup lock, the test of simultaneous runs passed in 7 of 8 repeats. No test checked the name in a setup error. | Two new tests, `ASetupRunChecksExistingSensorsOnlyAfterTheOtherWriterEnds` and `ASetupErrorNamesTheEntry`. Both fail without the behaviour they check. |
| MonitoringService | Low. After the clock moves back, the equipment page and the list can disagree on the latest reading. | First kept as a known limit, then fixed in the [final refinements](#v090-final-refinements). |

### v0.9.0 final refinements

The student approved three small changes on 31 December 2026. Evidence is in [testing](testing.md#v090-latest-reading-performance).

| Module | Problem | Change |
|---|---|---|
| [MonitoringService](../src/backend/Services/MonitoringService.cs) | After the server clock moved back, the equipment page could show an old reading and hide a current alert. | It shows the reading with the highest ID, as the list does. The query walks back from the newest reading, so for a sensor that is still reporting its time does not depend on the history. |
| [Monitoring](../src/frontend/src/Monitoring.tsx) | Refresh gave no sign of success when nothing was new. | The page shows the time of the last successful load, also for screen readers. It is the older time of the list and the totals. It disappears when either fails. |
| Monitoring, [components.css](../src/frontend/src/ui/components.css) | In the Sensors panel, the status almost touched the value. | Both share one row with the standard spacing and wrap when the space is narrow. |

An independent review of these changes and of the [equipment test correction](testing.md#v090-failures-and-corrections) found no product defect. It found three Low issues. The Refresh test did not notice a failed refresh, so two assertions changed places. The statement on query time was too broad, and one testing note was out of date. All three are corrected.

### v0.9.0 scheduled task

The student approved D20 on 31 December 2026. Evidence is in [testing](testing.md#scheduled-task-and-summary-wording).

| Module | Problem | Change |
|---|---|---|
| [WorkOrder](../src/backend/Domain/WorkOrder.cs), [WorkOrderService](../src/backend/Services/WorkOrderService.cs) | Editing a schedule changed the task shown on its completed orders, against the intent of D18. | The order saves the task when it is created. Older orders keep it only when it is proved. |
| [Schedules](../src/frontend/src/Schedules.tsx) | Medium, found by the independent review. The edit form said that existing orders show the new text, which was no longer true. | It says that they keep their saved task. |

### Final quality review after v0.9.0

A read-only review of the complete system at `1f37b4d` found one High, one Medium and two Low defects in the code. The student approved the corrections on 31 December 2026. Every defect was reproduced first. Evidence is in [testing](testing.md#final-quality-review).

| ID | Module | Problem | Change |
|---|---|---|---|
| H1 · High | [Completion form](../src/frontend/src/WorkOrders.tsx), [Commands](../src/frontend/src/Commands.tsx), [api](../src/frontend/src/api.ts) | When the stock was too low or a part had changed, the form said that the work order had changed. It kept the old stock, so every further attempt failed too. A failed inventory load had no retry. | The form gives the real reason and brings it into view. It reads the stock again and keeps every entry. A quantity above the stock is marked and not sent. Nothing is sent again without a new confirmation. A failed load has Try again. The server rules did not change. |
| M1 · Medium | [Spare part form](../src/frontend/src/SpareParts.tsx) | After a competing edit, the draft was lost. An unchanged save reported an update. A slow save moved a user who had left, and the next form lost its unsaved changes without a question. | It uses the shared `Conflict`, `saveRecord` and `useMounted`, like the other edit forms. |
| L1 · Low | [UsedPartInput](../src/backend/Dtos/WorkOrders.cs) | The API ignored unknown fields inside a used part. Every other request refuses them. | The same attribute as the other requests. |
| L2 · Low | [AdministrationService](../src/backend/Services/AdministrationService.SpareParts.cs) | The method that reads one part would have given a technician the price. The controller already refused technicians, so no price was exposed. | The service allows only administrators and supervisors. The unreachable branch for technicians is removed. |
| Quantity | Completion form | A number field reports an unfinished entry such as `2-` as empty. The work was completed without that part and without a message. | A text field with a numeric keypad, like the other whole numbers. It keeps what was typed. Everything except a whole number is refused, also an empty field. |
| Date limit | [Schedule](../src/backend/Domain/PreventiveMaintenanceSchedule.cs), [service](../src/backend/Services/MaintenanceService.Schedules.cs), [request](../src/backend/Dtos/Schedules.cs), [form](../src/frontend/src/Schedules.tsx) | An order can move the due date past 2100 (BR-07). After that, every edit and the deactivation were refused. | The stored date is accepted while it is unchanged. The service checks this for updates, because the request alone cannot know the stored date. Every new date keeps the limit. |

One rule in M1 differs from the other forms. If the administrator did not edit the quantity, Keep my draft takes the saved quantity. Otherwise a change to the description could undo the stock deduction of completed work. The student approved this rule.

An independent AI review of all these changes found no Critical, High or Medium defect. It found six Low issues in them, all corrected, and one older one:

- A part with an entered quantity could be missing from the list, if someone renames it while more than 100 parts load. An unfinished entry was then left out, and a valid one was refused without a clear reason. The form now stops, says so and offers Try again.
- The check and the conversion of a quantity removed different white space. Both now use the same function.
- Three tests were too weak: Keep my draft with an edited quantity, a part quantity after an expired session, and the order of the version and date checks.
- The older issue: a completion request with `"parts": [null]` returned 500. Nothing was saved, and the interface never sends it. The student approved the fix afterwards. [WorkOrderService](../src/backend/Services/WorkOrderService.cs) now refuses an empty entry with 400, like every other invalid part.

### Interface polish for v1.0.0

The [brief](../prompts/v1.0.0-final-release.md#interface-polish) of 31 December 2026 allows visual changes only. The gauge of the sign-in page moved from [Login](../src/frontend/src/Login.tsx) to [Charts](../src/frontend/src/ui/Charts.tsx), because the dashboard dial uses the same scale. The dashboard styles moved from `components.css` to [dashboard.css](../src/frontend/src/ui/dashboard.css).

An independent AI review found no High defect. All its findings are in the new code and corrected. Evidence is in [testing](testing.md#interface-polish-for-v100).

| Severity | Problem | Change |
|---|---|---|
| Medium | Between the tested widths, for example at 1180 px, the board cut the work order labels. | The board changes its layout earlier. A test checks 53 widths. |
| Medium | The dial drew no mark for one machine and cut the marks of two. | Its mask uses the coordinates of the whole dial. |
| Medium | A part below 1% of a donut was covered by the next one. | A part below 2% is drawn as 2%. The figures beside it are exact. |
| Medium | In the downtime ranking, only the color told corrective and preventive work apart. | Each row names both with their time. |
| Medium | The link over a whole row covered the exact UTC time in the tooltip. | The time is above the link. |
| Low | The place kept for the downtime ranking was too small, so lists below it moved. | It has five rows, the most that the API returns. |
| Low | A lit window was unreadable for a moment while its color appeared. | It appears without a transition. |
| Low | A negative reading filled its bar. | The bar stays empty. |
| Low | Prints and forced colors lost the board or its bars. | Both keep them. |
| Low | In the report tables, figures with a bar stood higher than the others. | All figures of a row share one line. |

The review counted prints and forced colors as two findings. Two of its suggestions are not applied: another word for machine, and a class for one layout rule that is now removed.

#### Student visual corrections

The visual review of the student and an independent UI review found two remaining issues on 31 December 2026. Evidence is in [testing](testing.md#student-visual-corrections).

| ID | Module | Problem | Change |
|---|---|---|---|
| UI-01 | [Equipment sensors](../src/frontend/src/Monitoring.tsx) | The status stood behind the value, so its place depended on the length of the value. At some widths it moved to the next line for one sensor only, and the bar and the notes moved with it. | Every sensor has the same four rows: name, value, status with its bar, and notes. Sensors side by side share these rows, also without a reading. Threshold and time have their own lines. |
| UI-02 | [Spare parts](../src/frontend/src/SpareParts.tsx) | The empty inventory repeated the button Register spare part of the page header. | The button in the empty state is removed. |

#### Usability corrections

Requested by the student after the manual acceptance on 31 December 2026. Evidence is in [testing](testing.md#usability-corrections).

| ID | Module | Problem | Change |
|---|---|---|---|
| UI-03 | [PageHeader](../src/frontend/src/ui/Data.tsx), [RecordPage](../src/frontend/src/Pages.tsx) | Every detail and nested page already had a link back, but CSS hid it from 1024 px. Only the breadcrumb led back there. | The link shows at every width and says where it goes, such as "Back to work orders". It uses the existing router, so filters and the question about unsaved changes stay. |
| UI-04 | [Work orders](../src/frontend/src/WorkOrders.tsx), [Schedules](../src/frontend/src/Schedules.tsx), [Commands](../src/frontend/src/Commands.tsx) | Starting work and creating a work order from a schedule needed the details page first. | Technicians have Start or Complete in the row. Complete opens the form. Supervisors create a work order in the schedule row, as they already did for requests. List and details share one definition of each action. `useRowAction` holds what the three lists do afterwards. |
| UI-05 | [Format](../src/frontend/src/ui/Format.tsx) | Completed did not say that a review is still missing. | The badge of the saved status Completed adds "Awaiting review". Totals and the filter use that name, and the dashboard says "To review", which fits its board. No new status (BR-06). |

Mark as reviewed, Reassign and Reopen stay on the details page. A review needs the work details, cost and downtime, and the others need a reason. After a conflict, a list now shows the reason at the top of the page, also for requests. The Equipment column of the work order list no longer breaks asset tags at about 1180 px.

### Release-readiness corrections

Found by the audit on 31 December 2026. No application file changed. Evidence is in [testing](testing.md#release-readiness-check).

| Module | Problem | Change |
|---|---|---|
| [monitoring.spec](../tests/browser/specs/monitoring.spec.ts) | The refresh time test used the real clock. It failed when the totals loaded in a later second than the list. | The test sets the browser clock. All assertions stay. |
| [CD01](../uml/Class%20Diagram/CD01_domain_model.drawio), [ERD](../uml/ERD/erd_diagram.drawio) | `quantity_in_stock`, `quantity_used` and `unit_price_at_usage` are `stock_quantity`, `quantity` and `unit_price` in the database. | The diagrams use the names of the database and code. The schema is unchanged. |
| [CD02](../uml/Class%20Diagram/CD02_application_services.drawio) | The operation for schedule totals was missing. | Added `countSchedules`. |
