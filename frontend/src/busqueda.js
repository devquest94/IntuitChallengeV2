export function normalizarBusqueda(valor) {
  return (valor ?? '').normalize('NFD').replace(/\p{M}/gu, '').toLocaleLowerCase('es-AR').trim()
}
