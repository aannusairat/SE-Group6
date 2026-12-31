# MMS design system

Industrial Precision is the approved visual direction. It covers every existing page and is the base for new modules. The code is in [src/frontend/src/ui](../src/frontend/src/ui/). It uses React, TypeScript and CSS, with no extra packages.

## Principles

- **Instruments are the signature.** Asset tags look like stamped plates. The sign-in page shows a gauge face, and the dashboard opens with an [instrument board](#instrument-board). Everything else stays quiet.
- **Data first.** Lists are compact. Numbers use figures of equal width. Details have their own page.
- **Status is never color alone.** Every status has an icon and a word.
- **Amber marks position.** It shows the current page, the selected total and the gauge needle on the sign-in page. It is not used for buttons or white text. On the instrument board amber is a status, so the needle there is white.
- **Nothing is invented.** Every total comes from the API and follows the access rules of the user.

## Tokens

[tokens.css](../src/frontend/src/ui/tokens.css) defines all values. Components use role names such as `--action` or `--text-muted`, not raw colors.

| Approved color | Value | Use |
|---|---|---|
| Deep Navy | `#172B3A` | Navigation, the instrument board and strong text |
| Steel Blue | `#365B70` | Primary actions, links and focus |
| Industrial Amber | `#C58B35` | Current position marks |
| Soft Gray | `#F4F6F8` | Page background |
| White | `#FFFFFF` | Surfaces |
| Charcoal | `#263442` | Body text |

Supporting colors add green, amber, red and gray inks for status. Text contrast is at least 4.5:1. Control borders and status marks are at least 3:1. Industrial Amber on white is 2.95:1, so status marks on white use the darker `#BD8426`. The instrument board has its own lighter status colors, the `--lamp-*` tokens, with at least 3:1 on both of its navy tones.

| Group | Rule |
|---|---|
| Type | Hanken Grotesk for the interface and the wordmark. Barlow Semi Condensed 600 only for asset tags and record IDs. Arabic uses the system font. |
| Space | Steps of 4 px, `--s1` to `--s12` |
| Shape | 3 px plates, 6 px controls, 10 px surfaces. Shadows only on floating layers and, as a thin edge, on buttons. |
| Targets | Controls are 38 px high, and 44 px on touch or small screens. Compact row actions on a desktop are 32 px. |
| Motion | 140, 220 and 420 ms. The charts of the instrument board open once in 1100 ms. All motion stops when the system asks for reduced motion. |

Both fonts are stored in the repository with their Open Font License texts, so the browser contacts no other server.

## Wordmark and sign-in panel

The logo is the word MMS in Hanken Grotesk 750 with tight spacing. Use the `Wordmark` component. It takes the color of its surroundings: white on navy, navy on white. Add no symbol, outline or second color. The browser tab shows the same word in white on navy.

The sign-in panel has three parts: the wordmark at the top, the product name with one sentence at the bottom, and a gauge face cut by the panel edge. The gauge is decoration and hidden from screen readers. Its needle settles once and stays still with reduced motion. On phones the panel becomes a short header without the sentence. The system status page uses the same panel.

## Components

| File | Contents |
|---|---|
| [Button](../src/frontend/src/ui/Button.tsx) | `Button`, `LinkButton`, `IconButton`. Kinds: primary, secondary, quiet, danger. `IconButton` always needs a label. |
| [Data](../src/frontend/src/ui/Data.tsx) | `PageHeader`, `Panel`, `Facts`, `Metrics`, `SearchField`, `FilterSelect`, `DataTable`, `Pagination` |
| [Charts](../src/frontend/src/ui/Charts.tsx) | `Dial`, `Donut`, `Columns`, `Meter` and the gauge of the sign-in panel, in SVG and CSS |
| [Dialog](../src/frontend/src/ui/Dialog.tsx) | `Dialog` as modal, side sheet or navigation drawer, and `ConfirmDialog` |
| [Feedback](../src/frontend/src/ui/Feedback.tsx) | `Notice`, `EmptyState`, `LoadError`, `Skeleton`, `useToast` |
| [Form](../src/frontend/src/ui/Form.tsx) | `useForm`, `TextField`, `SelectField`, `PasswordField`, `Combobox` |
| [Format](../src/frontend/src/ui/Format.tsx) | `DateTime`, `CalendarDate`, `DateLeaf`, `duration`, `Downtime`, `UserText`, `EmailAddress`, `AssetTag`, `RecordId`, `StatusBadge`, `Priority` |
| [Icon](../src/frontend/src/ui/Icon.tsx) | One line icon set and the `Wordmark` |
| [validate](../src/frontend/src/ui/validate.ts) | Field rules that mirror the server. The server decides. |

| Page support | Contents |
|---|---|
| [router](../src/frontend/src/router.tsx) | Hash routes, list state in the address, unsaved changes guard |
| [Shell](../src/frontend/src/Shell.tsx) | Sidebar, drawer, breadcrumb, profile menu and the role map |
| [Pages](../src/frontend/src/Pages.tsx) | `usePage`, `useRecord`, `useCounts`, `useRowAction`, `ListPanel`, `ListBody`, `RecordPage` |
| [Conflict](../src/frontend/src/Conflict.tsx) | Stale edits, and saving with a check for real changes |
| [Commands](../src/frontend/src/Commands.tsx) | `useCommands` for actions such as approve, start or reassign: confirm, send, read back and recover |

## Instrument board

The dashboard starts with one navy board. It shows the four areas of FR-18 with a chart and its totals. Its styles are in [dashboard.css](../src/frontend/src/ui/dashboard.css).

| Part | Rule |
|---|---|
| `Dial`, equipment | One mark for each machine, up to 120. More machines share the marks. The needle stands where the operational machines end. |
| `Donut`, requests and schedules | Shares of one total |
| `Columns`, work orders | Amounts of the four stages, in order |
| Totals | Windows of an annunciator. A window lights up only while something waits: pending requests, overdue schedules or equipment out of service. |
| Lists | Supervisors start with the waiting requests and due schedules, which they can open. Administrators start with alerts and results. |

- A chart shows only values of the API. It is hidden from screen readers, because the totals beside it give every value as text.
- Color is never the only cue. Later statuses have longer marks, parts have gaps, and a total under the pointer or the focus points out its part.
- Before the data arrives, the board shows its modules without values, so the page does not jump.
- `Meter` is a thin bar under a figure in a list. It compares a value with the largest one, or a reading with its threshold, which is a line at 80% of the scale.
- The sensors of an equipment record share four rows: name, value, status with its bar, and notes. So they line up for every value and width.

## Patterns

**Lists.** Totals, toolbar, table, then pagination. The default is 10 records, with 25 and 50 as options. Page, size, search and filters stay in the address, so Back, reload and shared links keep them. Any filter change returns to page 1. The column titles stay visible while a long list scrolls. When the list is narrower than 860 px, each row becomes a labeled card with the same data and actions.

**Way back.** Every detail and nested page passes `back` to `PageHeader`. The link names its target and returns to the list with its filters.

**Row actions.** A row offers an action that needs only a confirmation or a short dialog. Work that needs a full form links to it. Use the same command as the details page and `useRowAction` for what follows.

**Forms.** Errors appear beside the field when the user leaves it or submits. The first error gets the focus. Drafts stay after a refused or lost save. The work completion form also returns its entries when the same user signs in after an expired session. Leaving a changed form asks first, including Back, sign-out and closing the tab.

**Amounts.** `Money` shows costs as `12.500 JOD`. Labels of cost fields name the currency.

**Totals.** `Metrics` cells filter a list, link to one with `href`, or show plain figures. Use a link only if the role can open the target. `Downtime` shows None for zero. A duration that was never measured says so instead of showing zero.

**Saving.** A message confirms the result. If nothing changed, it says "No changes to save". If someone else saved first, the user compares both versions and chooses.

**States.** Loading shows a skeleton. A failure explains the problem and offers a retry. An empty list says what belongs there. Refreshing keeps the current rows on screen.

**Confirmation.** Decisions and account status changes ask first. Escape and Cancel change nothing, and the focus returns to where it was. A refusal that the user can correct keeps the dialog open with the typed values.

**Formats.** Times are local, for example `30 Dec 2026, 15:42`, with the UTC value in the tooltip. Shutdown times are entered in local time and stored in UTC. Installation dates have no time zone. Missing values say "Not provided", "Not recorded" or "Never". Wrap text typed by users in `UserText`, so Arabic and English keep their own direction.

## Add a module

1. Add its section, label, icon, group and roles to `destinations` in [Shell](../src/frontend/src/Shell.tsx), and its page to `pages` in [App](../src/frontend/src/App.tsx). The server still enforces access.
2. For a list, combine `useListState`, `usePage`, `ListPanel`, `ListBody`, `DataTable` and `Pagination`. [Users](../src/frontend/src/Users.tsx) is a full example.
3. Return `totalCount` from the list route with `PageResult`. Add a summary route only if real totals help the user.
4. For a form, combine `useForm`, `useUnsaved` and `saveRecord`. [Facility](../src/frontend/src/Facility.tsx) is the shortest example.
5. For an action on a record, use `useCommands`. [WorkOrders](../src/frontend/src/WorkOrders.tsx) is an example.
6. Add new statuses to `statuses` in Format, with an icon and a word. A status can also name what it waits for, such as Completed with "Awaiting review".
7. Check the page at 360, 390, 768, 1280 and 1920 px, with the keyboard only and with reduced motion.

## Technical notes

- Only the base layer of Bootstrap 5 is loaded. The Bootstrap component styles are replaced by the components above.
- Date fields use the browser control, so their typing order follows the browser language.
- There is one light theme. A dark theme is not in the approved scope.
