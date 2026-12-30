# Rendered diagrams

**The student approved the Batch 1 design. Student review of the later updates below is pending.** Draw.io Desktop 33.0.9 exported all 20 SVGs with editable diagrams. Each embedded model matches its source by cell ID, text, style, geometry and connections. All rendered cell IDs match. Visual checks used native PNG previews of the same sources. Browser rendering of the SVG files awaits student review.

## Native export checklist

| Source | Destination in this folder | Status |
|---|---|---|
| [AD01](../Activity%20Diagram/AD01_corrective_maintenance.drawio) | `AD01_corrective_maintenance.svg` | Matched |
| [AD02](../Activity%20Diagram/AD02_preventive_maintenance.drawio) | `AD02_preventive_maintenance.svg` | Matched |
| [AD03](../Activity%20Diagram/AD03_work_order_execution.drawio) | `AD03_work_order_execution.svg` | Matched |
| [AD04](../Activity%20Diagram/AD04_internal_iot_monitoring.drawio) | `AD04_internal_iot_monitoring.svg` | Matched |
| [C4L1](../Context%20Diagram/C4L1_context.drawio) | `C4L1_context.svg` | Matched |
| [C4L2](../Container%20Diagram/C4L2_container.drawio) | `C4L2_container.svg` | Matched |
| [C4L3](../Component%20Diagram/C4L3_component.drawio) | `C4L3_component.svg` | Matched |
| [CD01](../Class%20Diagram/CD01_domain_model.drawio) | `CD01_domain_model.svg` | Matched |
| [CD02](../Class%20Diagram/CD02_application_services.drawio) | `CD02_application_services.svg` | Matched |
| [SD01](../Sequence%20Diagram/SD01_authentication.drawio) | `SD01_authentication.svg` | Matched |
| [SD02](../Sequence%20Diagram/SD02_corrective_maintenance.drawio) | `SD02_corrective_maintenance.svg` | Matched |
| [SD03](../Sequence%20Diagram/SD03_preventive_maintenance.drawio) | `SD03_preventive_maintenance.svg` | Matched |
| [SD04](../Sequence%20Diagram/SD04_work_order_execution.drawio) | `SD04_work_order_execution.svg` | Matched |
| [SD05](../Sequence%20Diagram/SD05_internal_iot_monitoring.drawio) | `SD05_internal_iot_monitoring.svg` | Matched |
| [SD06](../Sequence%20Diagram/SD06_administration.drawio) | `SD06_administration.svg` | Matched |
| [SD07](../Sequence%20Diagram/SD07_reporting.drawio) | `SD07_reporting.svg` | Matched |
| [UCD01](../Use%20Case%20Diagram/UCD01_overall.drawio) | `UCD01_overall.svg` | Matched |
| [UCD02](../Use%20Case%20Diagram/UCD02_maintenance_planning.drawio) | `UCD02_maintenance_planning.svg` | Matched |
| [UCD03](../Use%20Case%20Diagram/UCD03_maintenance_execution.drawio) | `UCD03_maintenance_execution.svg` | Matched |
| [erd](../ERD/erd_diagram.drawio) | `erd_diagram.svg` | Matched |

## Student verification

1. Open each linked source in the official [Draw.io editor](https://app.diagrams.net/) using **Device → Open Existing Diagram**, or use Draw.io Desktop. Open the original `.drawio` file. Compare with the corresponding SVG above.
2. Fit the diagram to the window, then inspect at 100% zoom. In UCD01–03 check actor symbols, names below the figures, system titles, solid associations and open dashed dependencies. Check the two history extensions and the sensor alert extension. In SD01–07 inspect lifelines, execution bars, return arrows, guard tabs and labels. Check SD01 login failure, SD06 activation and SD07 reporting in particular.
3. In AD01–04 follow each decision, merge and final node. Check AD01 reopening and AD03 direct supervisor review. In CD01, CD02 and the ERD inspect compartments, the 23 associations in CD01 and the ERD, and the eight ActivityLog relationships. Check the three C4 views for readable boundaries and the 13-table count.
4. For an optional fresh export, select **File → Export as → SVG**. Export the entire diagram at 100% with selection-only disabled, a white background, a small border and **Include a copy of my diagram** enabled. Save to a temporary folder using the exact destination name above. [Official SVG guide](https://www.drawio.com/docs/manual/export/export-to-svg/)
5. Open the exported SVG in a browser. Compare it with the editor, checking for clipped characters, missing symbols, arrows or labels. Reopen the embedded diagram in Draw.io to confirm that the shapes and connectors remain editable. Keep the verified files in place. Record any discrepancies before approving an update.

For an existing Windows desktop installation, the official [CLI](https://github.com/jgraph/drawio/wiki/Desktop-App) can export a single file for review. From the repository root, substitute the installed executable path and use the same source and destination stems for each diagram.

```powershell
$drawio = 'C:\Program Files\draw.io\draw.io.exe'
& $drawio --disable-update -x -f svg -e -u --theme light -b 12 -o ".\AD01_corrective_maintenance.svg" 'uml\Activity Diagram\AD01_corrective_maintenance.drawio'
```

The focused UX-015 check updated CD02 and SD02. Both were re-exported with Draw.io Desktop 33.0.9, matched against their sources and inspected in native PNG previews.

## Batch 3 update

CD01, ERD and SD06 were re-exported with native Draw.io after the approved removal of EmployeeId, JobTitle, FacilityType and Address. Embedded cells match their sources. Draw.io omitted the redundant fallback endpoints on a few connected edges. Native PNG previews were inspected. Student review of these three diagrams is pending.

## Final design corrections

Ten diagrams were corrected and re-exported with native Draw.io on 30 December 2026. The source and embedded model of all 20 diagrams match in cells, text, geometry and connections. Native PNG previews of the ten were inspected.

| Diagram | Change |
|---|---|
| CD01 | Removed four ActivityLog attributes that repeated associations. All associations and multiplicities remain. |
| CD02 | Added the password argument, session dependency, two lookups and page arguments. |
| SD03, SD04, SD05 | Added page arguments to match CD02. |
| SD06 | Shows password resets, the own-password rejection and session revocation. |
| SD07 | Aligned the frame with its export. Reports downtime and repair costs by source. |
| AD03 | Separated the review flow from the incoming arrow. |
| C4L2, C4L3 | Named the technologies. |

The ERD shows the complete final design. The [data model](../../docs/data_model.md#staged-schema-delivery) lists the tables that exist today.
