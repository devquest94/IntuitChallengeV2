<script setup>
import { computed, onMounted, ref, shallowRef } from 'vue'
import DialogoConfirmacion from '../components/DialogoConfirmacion.vue'
import { normalizarBusqueda } from '../busqueda'
import { ahoraBuenosAires, formatearFechaConsulta } from '../fechas'
import { consultasApi, mensajeApi } from '../services/api'

const estados = ['Pendiente', 'Confirmado', 'Atendido', 'Cancelado', 'Inasistencia']
const consultas = ref([])
const cargando = ref(true)
const idCancelando = ref(null)
const consultaACancelar = ref(null)
const errorCarga = ref('')
const errorAccion = ref('')
const exito = ref('')
const busqueda = shallowRef('')
const estado = shallowRef('')
const campoBusqueda = ref(null)

const consultasOrdenadas = computed(() => {
  const ahora = ahoraBuenosAires()
  const esProxima = (consulta) => consulta.fechaHora.slice(0, 16) >= ahora &&
    (consulta.estado === 'Pendiente' || consulta.estado === 'Confirmado')

  return [...consultas.value].sort((a, b) => {
    const proximaA = esProxima(a)
    const proximaB = esProxima(b)
    if (proximaA !== proximaB) return proximaA ? -1 : 1

    const porFecha = a.fechaHora.localeCompare(b.fechaHora) || a.id - b.id
    return proximaA ? porFecha : -porFecha
  })
})

const consultasVisibles = computed(() => {
  const termino = normalizarBusqueda(busqueda.value)
  return consultasOrdenadas.value.filter(consulta => {
    if (estado.value && consulta.estado !== estado.value) return false
    if (!termino) return true

    return [
      consulta.afiliado?.nombreCompleto ?? 'Afiliado sin registro',
      consulta.profesional?.nombreCompleto,
      consulta.profesional?.especialidad
    ].some(valor => normalizarBusqueda(valor).includes(termino))
  })
})

const conFiltros = computed(() => Boolean(busqueda.value || estado.value))

onMounted(cargar)

function limpiarFiltros() {
  busqueda.value = ''
  estado.value = ''
  campoBusqueda.value?.focus()
}

async function cargar() {
  cargando.value = true
  errorCarga.value = ''
  try {
    const { data } = await consultasApi.getAll()
    consultas.value = data
  } catch (error) {
    errorCarga.value = mensajeApi(error, 'No se pudieron cargar las consultas.')
  } finally {
    cargando.value = false
  }
}

async function cancelar() {
  const consulta = consultaACancelar.value
  if (!consulta || idCancelando.value !== null) return

  consultaACancelar.value = null
  idCancelando.value = consulta.id
  errorAccion.value = ''
  exito.value = ''
  try {
    const { data } = await consultasApi.cancelar(consulta.id)
    consultas.value = consultas.value.map(item => item.id === data.id ? data : item)
    exito.value = 'Consulta #' + data.id + ' cancelada.'
  } catch (error) {
    errorAccion.value = mensajeApi(error, 'No se pudo cancelar la consulta.')
  } finally {
    idCancelando.value = null
  }
}
</script>

<template>
  <section aria-labelledby="titulo-consultas">
    <header class="encabezado">
      <div>
        <h1 id="titulo-consultas">Consultas</h1>
        <p>Los próximos turnos aparecen primero.</p>
      </div>
    </header>
    <p v-if="cargando" class="card estado-carga" role="status">Cargando consultas…</p>
    <div v-else-if="errorCarga" class="card">
      <p class="aviso aviso-error" role="alert">{{ errorCarga }}</p>
      <button type="button" @click="cargar">Reintentar</button>
    </div>
    <div v-else-if="!consultas.length" class="card lista-vacia">
      <p>Todavía no hay consultas registradas.</p>
      <RouterLink to="/consultas/nuevo" class="boton">Agendar consulta</RouterLink>
    </div>
    <template v-else>
      <p v-if="exito" class="aviso aviso-exito" role="status">{{ exito }}</p>
      <p v-if="errorAccion" class="aviso aviso-error" role="alert">{{ errorAccion }}</p>
      <p class="resultado-lista" role="status">
        {{ consultasVisibles.length }} {{ consultasVisibles.length === 1 ? 'consulta' : 'consultas' }}
        <template v-if="conFiltros"> de {{ consultas.length }}</template>
      </p>
      <div class="panel-lista">
        <div class="barra-filtros">
          <div class="form-group filtro-busqueda">
            <label for="buscar-consulta">Buscar</label>
            <input id="buscar-consulta" ref="campoBusqueda" v-model="busqueda" type="search"
              placeholder="Afiliado, profesional o especialidad" />
          </div>
          <div class="form-group filtro-estado">
            <label for="filtrar-estado">Estado</label>
            <select id="filtrar-estado" v-model="estado">
              <option value="">Todos los estados</option>
              <option v-for="opcion in estados" :key="opcion" :value="opcion">{{ opcion }}</option>
            </select>
          </div>
          <button v-if="conFiltros" class="btn-secondary" type="button" @click="limpiarFiltros">Limpiar filtros</button>
        </div>
        <div v-if="consultasVisibles.length" class="tabla-desplazable">
          <table role="table" aria-label="Consultas registradas">
            <thead role="rowgroup">
              <tr role="row">
                <th scope="col" role="columnheader">Afiliado</th>
                <th scope="col" role="columnheader">Profesional</th>
                <th scope="col" role="columnheader">Fecha y hora</th>
                <th scope="col" role="columnheader">Modalidad</th>
                <th scope="col" role="columnheader">Estado</th>
                <th scope="col" role="columnheader">Acciones</th>
              </tr>
            </thead>
            <tbody role="rowgroup">
              <tr v-for="consulta in consultasVisibles" :key="consulta.id" role="row">
                <td class="celda-identidad" role="cell">{{ consulta.afiliado?.nombreCompleto ?? 'Afiliado sin registro' }}</td>
                <td role="cell">
                  <span class="etiqueta-movil" aria-hidden="true">Profesional</span>
                  {{ consulta.profesional?.nombreCompleto }}
                  <small class="dato-secundario">{{ consulta.profesional?.especialidad }}</small>
                </td>
                <td class="dato-fecha" role="cell">
                  <span class="etiqueta-movil" aria-hidden="true">Fecha y hora</span>
                  <time :datetime="consulta.fechaHora">{{ formatearFechaConsulta(consulta.fechaHora) }}</time>
                </td>
                <td role="cell">
                  <span class="etiqueta-movil" aria-hidden="true">Modalidad</span>
                  {{ consulta.modalidad }}
                </td>
                <td role="cell">
                  <span class="etiqueta-movil" aria-hidden="true">Estado</span>
                  <span :class="['badge', 'badge-' + consulta.estado.toLowerCase()]">{{ consulta.estado }}</span>
                </td>
                <td class="celda-acciones" role="cell">
                  <div class="acciones">
                    <RouterLink
                      :to="'/consultas/' + consulta.id"
                      class="boton btn-secondary btn-chico"
                      :aria-label="'Ver detalle de la consulta ' + consulta.id"
                    >
                      Ver detalle
                    </RouterLink>
                    <button
                      v-if="consulta.accionesPermitidas.includes('Cancelado')"
                      type="button"
                      class="btn-danger-suave btn-chico"
                      :disabled="idCancelando !== null"
                      :aria-label="'Cancelar consulta ' + consulta.id"
                      @click="consultaACancelar = consulta"
                    >
                      {{ idCancelando === consulta.id ? 'Cancelando…' : 'Cancelar' }}
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <div v-else class="lista-vacia">
          <p>No hay consultas que coincidan con los filtros. Probá otro nombre o estado.</p>
        </div>
      </div>
    </template>
    <DialogoConfirmacion
      :abierto="consultaACancelar !== null"
      titulo="¿Cancelar esta consulta?"
      accion="Cancelar consulta"
      @cerrar="consultaACancelar = null"
      @confirmar="cancelar"
    >
      Se libera el horario reservado. Si corresponde, también se libera el cupo de nutrición.
    </DialogoConfirmacion>
  </section>
</template>
