const zona = 'America/Argentina/Buenos_Aires'
const relojBuenosAires = new Intl.DateTimeFormat('es-AR', {
  timeZone: zona,
  year: 'numeric', month: '2-digit', day: '2-digit',
  hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
})
const fechaLocal = new Intl.DateTimeFormat('es-AR', {
  timeZone: 'UTC', day: '2-digit', month: '2-digit', year: 'numeric',
  hour: '2-digit', minute: '2-digit', hourCycle: 'h23'
})

export function ahoraBuenosAires() {
  const partes = Object.fromEntries(relojBuenosAires.formatToParts(new Date()).map(({ type, value }) => [type, value]))
  return `${partes.year}-${partes.month}-${partes.day}T${partes.hour}:${partes.minute}`
}

export function formatearFechaConsulta(fecha) {
  // SQLite y la API devuelven la hora de Buenos Aires sin offset. UTC evita otro ajuste del navegador.
  return fechaLocal.format(new Date(`${fecha}Z`))
}
