<script setup>
import { onMounted, ref } from 'vue'
import DialogoConfirmacion from '../components/DialogoConfirmacion.vue'
import { formatearFechaConsulta } from '../fechas'
import { consultasApi, mensajeApi } from '../services/api'

const consultas = ref([])
const cargando = ref(true)
const idCancelando = ref(null)
const consultaACancelar = ref(null)
const errorCarga = ref('')
const errorAccion = ref('')
const exito = ref('')

onMounted(cargar)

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
  <section>
    <h2>Consultas</h2>
    <p v-if="cargando" role="status">Cargando consultas…</p>
    <div v-else-if="errorCarga">
      <p class="aviso aviso-error" role="alert">{{ errorCarga }}</p>
      <button type="button" @click="cargar">Reintentar</button>
    </div>
    <p v-else-if="!consultas.length">No hay consultas registradas.</p>
    <template v-else>
      <p v-if="exito" class="aviso aviso-exito" role="status">{{ exito }}</p>
      <p v-if="errorAccion" class="aviso aviso-error" role="alert">{{ errorAccion }}</p>
      <div class="table-scroll">
        <table aria-label="Consultas registradas">
          <thead>
            <tr>
              <th scope="col">Afiliado</th>
              <th scope="col">Profesional</th>
              <th scope="col">Fecha y hora</th>
              <th scope="col">Modalidad</th>
              <th scope="col">Estado</th>
              <th scope="col">Acciones</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="consulta in consultas" :key="consulta.id">
              <td>{{ consulta.afiliado?.nombreCompleto ?? 'Afiliado sin registro' }}</td>
              <td>
                {{ consulta.profesional?.nombreCompleto }}
                <small class="dato-secundario">{{ consulta.profesional?.especialidad }}</small>
              </td>
              <td>{{ formatearFechaConsulta(consulta.fechaHora) }}</td>
              <td>{{ consulta.modalidad }}</td>
              <td><span :class="['badge', 'badge-' + consulta.estado.toLowerCase()]">{{ consulta.estado }}</span></td>
              <td>
                <div class="acciones">
                  <RouterLink :to="'/consultas/' + consulta.id" :aria-label="'Ver consulta ' + consulta.id">
                    Ver
                  </RouterLink>
                  <button
                    v-if="consulta.accionesPermitidas.includes('Cancelado')"
                    type="button"
                    class="btn-danger"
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

<style scoped>
.badge {
  padding: 3px 10px;
  border-radius: 12px;
  font-size: 12px;
  font-weight: 600;
}
.badge-pendiente    { background: #fff3cd; color: #856404; }
.badge-confirmado   { background: #d4edda; color: #155724; }
.badge-cancelado    { background: #f8d7da; color: #721c24; }
.badge-atendido     { background: #d1ecf1; color: #0c5460; }
.badge-inasistencia { background: #e2e3e5; color: #383d41; }
</style>
