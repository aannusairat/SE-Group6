# Configuration

This folder contains the configuration files and settings required to manage the application's environment, database connections, and system behavior.

| File | Purpose |
|---|---|
| [sensors.json](sensors.json) | Simulated sensors for the [setup command](../README.md#set-up-the-simulated-sensors). Each entry has an asset tag, sensor type, unit and positive threshold with up to three decimals. List each type once per equipment. |

## Sample thresholds

These thresholds are **simulation values, not industrial safety limits**. They only make the demo readings and alerts plausible. Never use them to operate or protect a real machine. Limits for real equipment come from its manufacturer and the applicable standards.

They match the first machines of the [review data](../tests/visual-review/seed.mjs).

| Equipment | Sensor | Threshold | Simulated meaning |
|---|---|---|---|
| EQP-000001, centrifugal pump | Temperature | 80 °C | Bearing temperature |
| | Vibration | 7.1 mm/s | Vibration of the pump housing |
| EQP-000002, air compressor | Temperature | 105 °C | Oil and air outlet temperature |
| | Pressure | 10 bar | Outlet pressure |
| EQP-000003, belt conveyor | Vibration | 4.5 mm/s | Vibration of the drive |
| EQP-000005, steam boiler | Temperature | 190 °C | Steam temperature |
| | Pressure | 12.5 bar | Steam pressure |
| EQP-000009, air handling unit | Temperature | 45 °C | Supply air temperature |

Asset tags depend on the order of registration. In another database, the same tag can be a different machine. Check the list before running the setup there. The setup only adds sensors, so a later change to a threshold in this file does not reach an existing sensor.
