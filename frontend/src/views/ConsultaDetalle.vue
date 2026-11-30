<script setup>
import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import DialogoConfirmacion from '../components/DialogoConfirmacion.vue'
import { formatearFechaConsulta } from '../fechas'
import { consultasApi, mensajeApi } from '../services/api'

const acciones = {
  Confirmado: { etiqueta: 'Confirmar consulta', ejecutar: consultasApi.confirmar },
  Cancelado: { etiqueta: 'Cancelar consulta', ejecutar: consultasApi.cancelar },
  Atendido: { etiqueta: 'Registrar atención', ejecutar: consultasApi.registrarAtencion },
  Inasistencia: { etiqueta: 'Marcar inasistencia', ejecutar: consultasApi.marcarInasistencia }
}

const route = useRoute()
const consulta = ref(null)
const cargando = ref(true)
const guardando = ref(false)
const errorCarga = ref('')
const errorAccion = ref('')
const exito = ref('')
const solicitaCancelar = ref(false)
const recarga = ref(0)

watch([() => route.params.id, recarga], ([id], anterior, onCleanup) => {
  const solicitud = new AbortController()
  onCleanup(() => solicitud.abort())
  consulta.value = null
  errorCarga.value = ''
  errorAccion.value = ''
  exito.value = ''
  solicitaCancelar.value = false
  guardando.value = false
  cargar(id, solicitud.signal)
}, { immediate: true })

async function cargar(id, signal) {
  cargando.value = true
  errorCarga.value = ''
  try {
    const { data } = await consultasApi.getById(id, signal)
    consulta.value = data
  } catch (error) {
    if (!signal?.aborted) {
      errorCarga.value = error.response?.status === 404
        ? 'No se encontró la consulta.'
        : mensajeApi(error, 'No se pudo cargar la consulta.')
    }
  } finally {
    if (!signal?.aborted) cargando.value = false
  }
}

async function aplicar(estado) {
  if (guardando.value || !consulta.value) return
  const id = consulta.value.id
  solicitaCancelar.value = false
  guardando.value = true
  errorAccion.value = ''
  exito.value = ''
  try {
    const { data } = await acciones[estado].ejecutar(id)
    if (consulta.value?.id === id) {
      consulta.value = data
      exito.value = 'Se actualizó el estado de la consulta.'
    }
  } catch (error) {
    if (consulta.value?.id === id) {
      errorAccion.value = mensajeApi(error, 'No se pudo actualizar la consulta.')
    }
  } finally {
    if (consulta.value?.id === id) guardando.value = false
  }
}
</script>

<template>
  <section class="vista-compacta" aria-label="Detalle de consulta">
    <RouterLink to="/consultas" class="boton btn-secondary regreso">
      <span class="icono-volver" aria-hidden="true"></span>
      Volver a consultas
    </RouterLink>
    <p v-if="cargando" class="card estado-carga" role="status">Cargando consulta…</p>
    <div v-else-if="errorCarga" class="card">
      <p class="aviso aviso-error" role="alert">{{ errorCarga }}</p>
      <button type="button" @click="recarga++">Reintentar</button>
    </div>
    <template v-else-if="consulta">
      <header class="encabezado">
        <h1>Consulta #{{ consulta.id }}</h1>
        <span :class="['badge', 'badge-' + consulta.estado.toLowerCase()]">{{ consulta.estado }}</span>
      </header>
      <div class="card">
        <dl class="detalle-datos">
          <div>
            <dt>Afiliado</dt>
            <dd>{{ consulta.afiliado?.nombreCompleto ?? 'Afiliado sin registro' }}</dd>
            <dd v-if="consulta.afiliado" class="dato-secundario">DNI {{ consulta.afiliado.dni }}</dd>
          </div>
          <div>
            <dt>Profesional</dt>
            <dd>{{ consulta.profesional?.nombreCompleto }}</dd>
            <dd class="dato-secundario">{{ consulta.profesional?.especialidad }}</dd>
          </div>
          <div>
            <dt>Fecha y hora</dt>
            <dd class="dato-fecha">
              <time :datetime="consulta.fechaHora">{{ formatearFechaConsulta(consulta.fechaHora) }}</time>
            </dd>
          </div>
          <div><dt>Modalidad</dt><dd>{{ consulta.modalidad }}</dd></div>
          <div class="detalle-motivo"><dt>Motivo</dt><dd>{{ consulta.motivo }}</dd></div>
        </dl>
        <p v-if="exito" class="aviso aviso-exito form-aviso" role="status">{{ exito }}</p>
        <p v-if="errorAccion" class="aviso aviso-error form-aviso" role="alert">{{ errorAccion }}</p>
        <div v-if="consulta.accionesPermitidas.length" class="acciones acciones-final form-pie">
          <button
            v-for="estado in consulta.accionesPermitidas"
            :key="estado"
            type="button"
            :class="{ 'btn-danger-suave': estado === 'Cancelado' }"
            :disabled="guardando"
            @click="estado === 'Cancelado' ? solicitaCancelar = true : aplicar(estado)"
          >
            {{ acciones[estado].etiqueta }}
          </button>
        </div>
      </div>
    </template>
    <DialogoConfirmacion
      :abierto="solicitaCancelar"
      titulo="¿Cancelar esta consulta?"
      accion="Cancelar consulta"
      @cerrar="solicitaCancelar = false"
      @confirmar="aplicar('Cancelado')"
    >
      Se libera el horario reservado. Si corresponde, también se libera el cupo de nutrición.
    </DialogoConfirmacion>
  </section>
</template>

<style scoped>
.detalle-datos { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 20px; }
.detalle-datos dt { margin-bottom: 3px; font-size: .8125rem; font-weight: 650; color: var(--secundario); }
.detalle-datos dd { overflow-wrap: anywhere; }
.detalle-motivo { grid-column: 1 / -1; padding-top: 16px; border-top: 1px solid var(--borde); }
.detalle-motivo dd { white-space: pre-wrap; }
@media (max-width: 430px) {
  .detalle-datos { grid-template-columns: minmax(0, 1fr); gap: 14px; }
}
</style>
