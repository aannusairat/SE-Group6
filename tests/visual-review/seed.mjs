// Fills a new review database through the real API, so every rule and activity event applies.
// Run by start.ps1. Uses synthetic people and equipment only.
const origin = 'https://localhost:7180/api/'
const password = process.env.MMS_QA_PASSWORD
if (!password) throw new Error('Run start.ps1.')

class Session {
  cookies = new Map()

  async send(path, method = 'GET', body) {
    const headers = { cookie: [...this.cookies].map(([name, value]) => name + '=' + value).join('; ') }
    if (method !== 'GET') headers['X-CSRF-TOKEN'] = (await this.send('auth/csrf')).token
    // The antiforgery cookie may have just been issued.
    headers.cookie = [...this.cookies].map(([name, value]) => name + '=' + value).join('; ')
    if (body) headers['Content-Type'] = 'application/json'
    const response = await fetch(origin + path, { method, headers, body: body && JSON.stringify(body) })
    for (const cookie of response.headers.getSetCookie()) {
      const [pair] = cookie.split(';')
      this.cookies.set(pair.slice(0, pair.indexOf('=')), pair.slice(pair.indexOf('=') + 1))
    }
    if (!response.ok) throw new Error(method + ' ' + path + ' returned ' + response.status + ' ' + await response.text())
    return response.status === 204 ? undefined : response.json()
  }

  static async signIn(email) {
    const session = new Session()
    await session.send('auth/login', 'POST', { email, password })
    return session
  }
}

for (let attempt = 0; ; attempt++) {
  const health = await fetch(origin + 'health').catch(error => error)
  if (health.ok) break
  if (attempt > 60) throw new Error('The API did not start. Last result: ' + (health.status ?? health.message))
  await new Promise(resolve => setTimeout(resolve, 500))
}

const people = [
  ['Omar Saleh', 'supervisor@mms.example', 'Supervisor', '+962 7 9000 0101', 'Mechanical systems'],
  ['Lina Barakat', 'supervisor2@mms.example', 'Supervisor', '+962 7 9000 0102', 'Electrical systems'],
  ['Yousef Nasser', 'technician@mms.example', 'Technician', '+962 7 9000 0201', 'Pumps and hydraulics'],
  ['سارة الخطيب', 'sara@mms.example', 'Technician', '+962 7 9000 0202', 'التكييف والتبريد'],
  ['Hadi Mansour', 'hadi@mms.example', 'Technician', '+962 7 9000 0203', 'Conveyors'],
  ['Maya Qasem', 'maya@mms.example', 'Technician', null, 'Controls and PLC'],
  ['Tariq Zaid', 'tariq@mms.example', 'Technician', '+962 7 9000 0205', null],
  ['Dana Khoury', 'dana@mms.example', 'Administrator', '+962 7 9000 0301', null],
  ['Sami Odeh', 'sami@mms.example', 'Technician', null, 'Boilers'],
  ['Noor Awad', 'noor@mms.example', 'Technician', '+962 7 9000 0207', 'Fire safety'],
  ['Khaled Rimawi', 'khaled@mms.example', 'Technician', '+962 7 9000 0208', 'Welding'],
  ['Alexandria Montgomery-Featherstonehaugh', 'alexandria.montgomery-featherstonehaugh@mms.example', 'Supervisor',
    '+44 20 7946 0958', 'Long name layout check'],
]
const units = [
  ['Centrifugal pump', 'Pumps', 'Pump house', 'Grundfos', 'NK 80-200'],
  ['Air compressor', 'Compressed air', 'Compressor room', 'Atlas Copco', 'GA 37'],
  ['Belt conveyor', 'Conveyors', 'Packing hall, line 1', 'Interroll', 'BM 4410'],
  ['Rooftop chiller', 'HVAC', 'Roof, east wing', 'Carrier', '30RB'],
  ['Steam boiler', 'Boilers', 'Boiler house', 'Bosch', 'UL-S 4000'],
  ['CNC milling machine', 'Machine tools', 'Workshop, bay 3', 'Haas', 'VF-2'],
  ['Emergency generator', 'Power', 'Generator yard', 'Cummins', 'C150D5'],
  ['Freight elevator', 'Lifting', 'Warehouse B', 'KONE', 'TranSys'],
  ['وحدة مناولة الهواء', 'HVAC', 'المبنى الشمالي، الطابق 2', 'Daikin', 'D-AHU'],
  ['Hydraulic press', 'Machine tools', 'Workshop, bay 1', 'Schuler', 'MSP 200'],
]
const faults = [
  'Vibration rises sharply above 1,400 rpm. The coupling guard is warm after ten minutes.',
  'Oil on the floor under the left housing. Topped up twice this week.',
  'Trips on overload about once per shift, always during start-up.',
  'Outlet pressure drops from 6 to 4 bar when line 2 opens.',
  'الجهاز يصدر صوتًا مرتفعًا عند التشغيل، والقراءة على اللوحة 85°C.',
  'Emergency stop does not latch. The machine is isolated and tagged out.',
  'Display is blank after the power cut. The unit still runs in manual mode.',
]

const admin = await Session.signIn('admin@mms.example')
for (const [fullName, email, role, phoneNumber, specialization] of people)
  await admin.send('users', 'POST', { fullName, email, role, phoneNumber, specialization, password })

const equipment = []
for (let index = 0; index < 50; index++) {
  const [name, category, location, manufacturer, model] = units[index % units.length]
  const status = index % 11 === 5 ? 'OutOfService' : index % 6 === 3 ? 'UnderMaintenance' : 'Operational'
  equipment.push(await admin.send('equipment', 'POST', {
    name: name + ' ' + (Math.floor(index / units.length) + 1), category, location, manufacturer, model, status,
    serialNumber: 'SN-' + (482000 + index * 37), description: index % 3 ? null : 'Inspect the drive guard before any work.\nLock out at panel ' + (index + 1) + '.',
    installationDate: (2014 + index % 11) + '-' + String(index % 12 + 1).padStart(2, '0') + '-15',
  }))
}

const facility = await admin.send('facility')
await admin.send('facility', 'PUT', {
  expectedVersion: facility.version, name: 'Zarqa Bottling Plant', location: 'Zarqa Industrial City, Block 7',
  description: 'Two bottling lines, a warehouse and shared utilities.', contactEmail: 'facility@mms.example', contactPhone: '+962 5 900 0000',
})

const technicians = [await Session.signIn('technician@mms.example'), await Session.signIn('sara@mms.example')]
const supervisor = await Session.signIn('supervisor@mms.example')
for (let index = 0; index < 34; index++) {
  const { requestId } = await technicians[index % 3 === 2 ? 1 : 0].send('requests', 'POST', {
    equipmentId: equipment[index * 7 % 50].equipmentId, submissionId: crypto.randomUUID(), description: faults[index % faults.length],
  })
  const path = 'requests/' + requestId
  if (index % 5 === 1) await supervisor.send(path + '/reject', 'POST', { expectedVersion: 1, expectedCycle: 1,
    reason: 'Duplicate of an earlier request for the same fault.' })
  if (index % 5 === 2 || index % 5 === 4) await supervisor.send(path + '/approve', 'POST', { expectedVersion: 1, expectedCycle: 1 })
  if (index % 10 === 4) await supervisor.send(path + '/reopen', 'POST', { expectedVersion: 2, expectedCycle: 1,
    reason: 'The fault returned after the first visit.', confirmed: true })
}

// Six work orders in every status. Requests 23, 28, 30 and 33 stay approved without one.
const [yousef, sara] = (await supervisor.send('work-orders/technicians')).filter(item => ['Yousef Nasser', 'سارة الخطيب'].includes(item.fullName))
  .sort((a, b) => a.userId - b.userId).map(item => item.userId)
const ago = hours => new Date(Date.now() - hours * 3600000).toISOString()
async function addOrder(request, technicianId, priority) {
  const { version, reviewCycle } = await supervisor.send('requests/' + request)
  const { workOrderId } = await supervisor.send('requests/' + request + '/work-order', 'POST',
    { expectedVersion: version, expectedCycle: reviewCycle, technicianId, priority })
  return 'work-orders/' + workOrderId
}
const reviewed = await addOrder(3, yousef, 'High')
await technicians[0].send(reviewed + '/start', 'POST', { expectedVersion: 1 })
await technicians[0].send(reviewed + '/complete', 'POST', { expectedVersion: 2, otherCost: 145.5, downtimeStart: ago(30), downtimeEnd: ago(27.25),
  maintenanceDescription: 'Replaced the coupling insert and aligned the shaft.\nTest run for 30 minutes at 1,450 rpm without vibration.' })
await supervisor.send(reviewed + '/review', 'POST', { expectedVersion: 3 })
const completed = await addOrder(8, sara, 'Medium')
await technicians[1].send(completed + '/start', 'POST', { expectedVersion: 1 })
await technicians[1].send(completed + '/complete', 'POST', { expectedVersion: 2, otherCost: 0,
  maintenanceDescription: 'تم تنظيف المرشح وضبط الحساس دون إيقاف الجهاز.' })
await technicians[0].send(await addOrder(10, yousef, 'High') + '/start', 'POST', { expectedVersion: 1 })
await addOrder(13, yousef, 'Low')
const moved = await addOrder(18, sara, 'Medium')
await technicians[1].send(moved + '/start', 'POST', { expectedVersion: 1 })
await supervisor.send(moved + '/reassign', 'POST', { expectedVersion: 2, technicianId: yousef, confirmed: true,
  reason: 'Sara is needed for the chiller. القراءة 85°C' })
await addOrder(20, sara, 'High')

// Preventive schedules in every state. The fourth already has a work order, so its due date has moved on.
const day = offset => {
  const date = new Date()
  date.setDate(date.getDate() + offset)
  return [date.getFullYear(), String(date.getMonth() + 1).padStart(2, '0'), String(date.getDate()).padStart(2, '0')].join('-')
}
const plans = [
  [0, 'Grease both pump bearings and check the shaft seal.', 30, day(-12)],
  [1, 'Change the oil and the air filter.', 90, day(5)],
  [8, 'تنظيف المرشحات وفحص حزام المروحة.', 60, day(0)],
  [4, 'Annual safety valve test. Isolate the boiler first.', 365, day(20)],
  [2, 'Check the belt tension and tracking.', 14, day(-3)],
]
const schedules = []
for (const [index, task, intervalDays, nextDueDate] of plans)
  schedules.push((await supervisor.send('schedules', 'POST', { equipmentId: equipment[index].equipmentId, task, intervalDays, nextDueDate })).scheduleId)
await supervisor.send('schedules/' + schedules[3] + '/work-order', 'POST',
  { expectedVersion: 1, expectedDueDate: plans[3][3], technicianId: yousef, priority: 'Medium' })
await supervisor.send('schedules/' + schedules[4], 'PUT',
  { expectedVersion: 1, task: plans[4][1], intervalDays: 14, nextDueDate: plans[4][3], isActive: false })

const khaled = (await admin.send('users?search=khaled')).items[0]
await admin.send('users/' + khaled.userId + '/deactivate', 'POST', { expectedVersion: khaled.version })
console.log('Seeded 13 accounts, 50 equipment records, 34 requests, 7 work orders and 5 schedules.')
