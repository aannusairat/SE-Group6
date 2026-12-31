# Rendered diagrams

Draw.io Desktop 33.0.9 exported all 20 SVGs with editable diagrams inside. Each embedded model matches its source in text, geometry and connections. PNG previews of the changed diagrams were inspected. The student approved the Batch 1 design and the final design corrections. Student review of the later CD02 and SD02 updates, including the v0.5.0 change to CD02 the v0.9.0 changes to CD01, CD02, SD03 and the ERD, and the release check corrections to CD01, CD02 and the ERD, is pending. At the v0.5.0 closure the CD02 source, export and code agreed. At the v0.9.0 closure the monitoring classes in CD02 and the sensor tables in the ERD agreed with the code. The [release check](../../docs/testing.md#release-readiness-check) compared all sources with their exports, and CD01, CD02 and the ERD with the code. The [AI log](../../docs/ai_development_log.md) records the changes.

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

The ERD shows the final schema. The [data model](../../docs/data_model.md#staged-schema-delivery) lists the release that added each table.
