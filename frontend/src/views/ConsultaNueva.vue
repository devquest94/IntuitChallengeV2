<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { normalizarBusqueda } from '../busqueda'
import { ahoraBuenosAires } from '../fechas'
import { afiliadosApi, consultasApi, mensajeApi, profesionalesApi } from '../services/api'

const router = useRouter()
const afiliados = ref([])
const profesionales = ref([])
const cargando = ref(true)
const guardando = ref(false)
const errorCarga = ref('')
const errorGuardado = ref('')
const fechaMinima = ref(ahoraBuenosAires())
const form = reactive({
  afiliadoId: '',
  profesionalId: '',
  modalidad: 'Presencial',
  fechaHora: '',
  motivo: ''
})
const hayAfiliadosHabilitados = computed(() => afiliados.value.some(afiliado => !afiliado.bloqueado))
const esNutricionPresencial = computed(() => {
  const profesional = profesionales.value.find(p => p.id === form.profesionalId)
  return form.modalidad === 'Presencial' && normalizarBusqueda(profesional?.especialidad) === 'nutricion'
})

onMounted(cargar)

async function cargar() {
  cargando.value = true
  errorCarga.value = ''
  try {
    const [respuestaAfiliados, respuestaProfesionales] = await Promise.all([
      afiliadosApi.getAll(),
      profesionalesApi.getAll()
    ])
    afiliados.value = respuestaAfiliados.data
    profesionales.value = respuestaProfesionales.data
  } catch (error) {
    errorCarga.value = mensajeApi(error, 'No se pudieron cargar los afiliados y profesionales.')
  } finally {
    cargando.value = false
  }
}

async function guardar() {
  if (guardando.value) return
  errorGuardado.value = ''
  fechaMinima.value = ahoraBuenosAires()

  if (!form.fechaHora || form.fechaHora <= fechaMinima.value) {
    errorGuardado.value = 'Elegí una fecha y hora futuras de Buenos Aires.'
    return
  }

  const motivo = form.motivo.trim()
  if (!motivo) {
    errorGuardado.value = 'Ingresá el motivo de la consulta.'
    return
  }

  guardando.value = true
  try {
    const { data } = await consultasApi.create({ ...form, motivo })
    await router.push('/consultas/' + data.id)
  } catch (error) {
    errorGuardado.value = mensajeApi(error, 'No se pudo agendar la consulta. Intentá de nuevo.')
  } finally {
    guardando.value = false
  }
}
</script>

<template>
  <section class="vista-compacta" aria-labelledby="titulo-nueva">
    <RouterLink to="/consultas" class="boton btn-secondary regreso">
      <span class="icono-volver" aria-hidden="true"></span>
      Volver a consultas
    </RouterLink>
    <header class="encabezado">
      <h1 id="titulo-nueva">Nueva consulta</h1>
    </header>
    <div class="card">
      <p v-if="cargando" class="estado-carga" role="status">Cargando opciones…</p>
      <div v-else-if="errorCarga">
        <p class="aviso aviso-error" role="alert">{{ errorCarga }}</p>
        <button type="button" @click="cargar">Reintentar</button>
      </div>
      <div v-else-if="!hayAfiliadosHabilitados" class="lista-vacia">
        <p>Necesitás un afiliado habilitado para agendar una consulta.</p>
        <RouterLink to="/afiliados" class="boton btn-secondary">Ver afiliados</RouterLink>
      </div>
      <p v-else-if="!profesionales.length" class="estado-carga">No hay profesionales disponibles para agendar.</p>
      <form v-else :aria-busy="guardando" @submit.prevent="guardar">
        <fieldset :disabled="guardando">
          <div class="form-grid">
            <div class="form-group">
              <label for="afiliado">Afiliado</label>
              <select id="afiliado" v-model="form.afiliadoId" required>
                <option disabled value="">Seleccioná un afiliado</option>
                <option v-for="a in afiliados" :key="a.id" :value="a.id" :disabled="a.bloqueado">
                  {{ a.nombreCompleto }} · DNI {{ a.dni }}{{ a.bloqueado ? ' · Bloqueado' : '' }}
                </option>
              </select>
            </div>
            <div class="form-group">
              <label for="profesional">Profesional</label>
              <select id="profesional" v-model="form.profesionalId" required>
                <option disabled value="">Seleccioná un profesional</option>
                <option v-for="p in profesionales" :key="p.id" :value="p.id">
                  {{ [p.nombreCompleto, p.especialidad, p.sede?.nombre].filter(Boolean).join(' · ') }}
                </option>
              </select>
            </div>
            <div class="form-group">
              <label for="modalidad">Modalidad</label>
              <select id="modalidad" v-model="form.modalidad"
                :aria-describedby="esNutricionPresencial ? 'ayuda-cupo' : undefined" required>
                <option value="Presencial">Presencial</option>
                <option value="Virtual">Virtual</option>
              </select>
            </div>
            <div class="form-group">
              <label for="fecha-hora">Fecha y hora de Buenos Aires</label>
              <input id="fecha-hora" v-model="form.fechaHora" type="datetime-local" :min="fechaMinima" required />
            </div>
            <p v-if="esNutricionPresencial" id="ayuda-cupo" class="aviso aviso-info form-ancho">
              Nutrición presencial tiene un cupo de hasta 1 consulta por mes y 6 por año.
            </p>
            <div class="form-group form-ancho">
              <label for="motivo">Motivo</label>
              <textarea id="motivo" v-model="form.motivo" rows="3" maxlength="500" required></textarea>
            </div>
          </div>
          <p v-if="errorGuardado" class="aviso aviso-error form-aviso" role="alert">{{ errorGuardado }}</p>
          <div class="acciones acciones-final form-pie">
            <button type="submit" :disabled="guardando">{{ guardando ? 'Agendando…' : 'Agendar consulta' }}</button>
          </div>
        </fieldset>
      </form>
    </div>
  </section>
</template>
