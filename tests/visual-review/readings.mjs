// Adds one day of sample readings to a new review database, with known alerts for the browser tests.
// Run by start.ps1 after the sensor setup command. No API accepts readings, so this writes to the review file directly.
import { DatabaseSync } from 'node:sqlite'

const file = process.env.Database__Path
if (!file || !process.env.MMS_QA_PASSWORD) throw new Error('Run start.ps1.')

const db = new DatabaseSync(file, { timeout: 10_000 })
const sensors = db.prepare('SELECT sensor_id AS id, sensor_type AS type, unit, CAST(threshold_value AS REAL) AS threshold FROM SENSOR ORDER BY sensor_id').all()
const addReading = db.prepare('INSERT INTO SENSOR_READING (sensor_id, value, recorded_at) VALUES (?, ?, ?)')
const addAlert = db.prepare('INSERT INTO ALERT (reading_id, message, generated_at) VALUES (?, ?, ?)')
const decimal = value => Number.isInteger(value) ? value + '.0' : String(value)
let alerts = 0

db.exec('BEGIN IMMEDIATE')
for (let hour = 24; hour > 0; hour--) {
  const time = new Date(Date.now() - hour * 3600000).toISOString().replace('T', ' ').replace('Z', '')
  for (const { id, type, unit, threshold } of sensors) {
    // Each sensor exceeds its threshold twice a day, at a different hour.
    const high = (hour + id) % 12 === 0
    const value = Math.round(threshold * (high ? 1.08 : 0.72 + (hour * 7 + id * 3) % 20 / 100) * 1000) / 1000
    const { lastInsertRowid } = addReading.run(id, decimal(value), time)
    if (!high) continue
    addAlert.run(lastInsertRowid, `${type} ${value} ${unit} exceeded the threshold of ${threshold} ${unit}.`, time)
    alerts++
  }
}
db.exec('COMMIT')
db.close()
console.log(`Added ${24 * sensors.length} sample readings and ${alerts} alerts for ${sensors.length} sensors.`)
