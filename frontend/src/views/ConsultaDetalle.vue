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
  <section>
    <RouterLink to="/consultas">← Volver a consultas</RouterLink>
    <p v-if="cargando" role="status">Cargando consulta…</p>
    <div v-else-if="errorCarga">
      <p class="aviso aviso-error" role="alert">{{ errorCarga }}</p>
      <button type="button" @click="recarga++">Reintentar</button>
    </div>
    <div v-else-if="consulta" class="card card-form detalle">
      <h2>Consulta #{{ consulta.id }}</h2>
      <dl>
        <div><dt>Afiliado</dt><dd>{{ consulta.afiliado?.nombreCompleto ?? 'Afiliado sin registro' }}</dd></div>
        <div v-if="consulta.afiliado"><dt>DNI</dt><dd>{{ consulta.afiliado.dni }}</dd></div>
        <div><dt>Profesional</dt><dd>{{ consulta.profesional?.nombreCompleto }}</dd></div>
        <div><dt>Especialidad</dt><dd>{{ consulta.profesional?.especialidad }}</dd></div>
        <div><dt>Fecha y hora</dt><dd>{{ formatearFechaConsulta(consulta.fechaHora) }}</dd></div>
        <div><dt>Modalidad</dt><dd>{{ consulta.modalidad }}</dd></div>
        <div><dt>Estado</dt><dd>{{ consulta.estado }}</dd></div>
        <div><dt>Motivo</dt><dd>{{ consulta.motivo }}</dd></div>
      </dl>
      <p v-if="exito" class="aviso aviso-exito" role="status">{{ exito }}</p>
      <p v-if="errorAccion" class="aviso aviso-error" role="alert">{{ errorAccion }}</p>
      <div v-if="consulta.accionesPermitidas.length" class="acciones">
        <button
          v-for="estado in consulta.accionesPermitidas"
          :key="estado"
          type="button"
          :class="{ 'btn-danger': estado === 'Cancelado' }"
          :disabled="guardando"
          @click="estado === 'Cancelado' ? solicitaCancelar = true : aplicar(estado)"
        >
          {{ acciones[estado].etiqueta }}
        </button>
      </div>
    </div>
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
.detalle { margin-top: 20px; }
dl { margin-bottom: 24px; }
dl div {
  display: grid;
  grid-template-columns: 110px 1fr;
  gap: 8px;
  padding: 10px 0;
  border-bottom: 1px solid #e8edf3;
}
dt { font-weight: 600; }
dd { margin: 0; overflow-wrap: anywhere; }
</style>
