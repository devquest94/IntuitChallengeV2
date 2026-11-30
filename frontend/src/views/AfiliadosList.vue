<script setup>
import { computed, onMounted, ref } from 'vue'
import AfiliadoForm from '../components/AfiliadoForm.vue'
import DialogoConfirmacion from '../components/DialogoConfirmacion.vue'
import { afiliadosApi, mensajeApi } from '../services/api'

const afiliados = ref([])
const cargando = ref(true)
const guardando = ref(false)
const dandoDeBaja = ref(false)
const errorCarga = ref('')
const errorAccion = ref('')
const errorEdicion = ref('')
const exito = ref('')
const editando = ref(null)
const afiliadoABaja = ref(null)
const listaOrdenada = computed(() => [...afiliados.value].sort(
  (a, b) => a.nombreCompleto.localeCompare(b.nombreCompleto, 'es-AR')
))

onMounted(cargar)

async function cargar() {
  cargando.value = true
  errorCarga.value = ''
  try {
    const { data } = await afiliadosApi.getAll()
    afiliados.value = data
  } catch (error) {
    errorCarga.value = mensajeApi(error, 'No se pudieron cargar los afiliados.')
  } finally {
    cargando.value = false
  }
}

function abrirEdicion(afiliado) {
  errorEdicion.value = ''
  exito.value = ''
  editando.value = afiliado
}

async function guardar(formulario) {
  if (guardando.value || !editando.value) return
  guardando.value = true
  errorEdicion.value = ''
  const id = editando.value.id
  try {
    const { data } = id ? await afiliadosApi.update(id, formulario) : await afiliadosApi.create(formulario)
    afiliados.value = [...afiliados.value.filter(a => a.id !== data.id), data]
    editando.value = null
    exito.value = id ? 'Se actualizaron los datos del afiliado.' : 'Se dio de alta al afiliado.'
  } catch (error) {
    errorEdicion.value = mensajeApi(error, 'No se pudieron guardar los datos del afiliado.')
  } finally {
    guardando.value = false
  }
}

async function darDeBaja() {
  const afiliado = afiliadoABaja.value
  if (!afiliado || dandoDeBaja.value) return
  afiliadoABaja.value = null
  dandoDeBaja.value = true
  errorAccion.value = ''
  exito.value = ''
  try {
    await afiliadosApi.delete(afiliado.id)
    afiliados.value = afiliados.value.filter(a => a.id !== afiliado.id)
    if (editando.value?.id === afiliado.id) editando.value = null
    exito.value = 'Se dio de baja al afiliado. Su historial sigue disponible en Consultas.'
  } catch (error) {
    errorAccion.value = mensajeApi(error, 'No se pudo dar de baja al afiliado.')
  } finally {
    dandoDeBaja.value = false
  }
}
</script>

<template>
  <section>
    <div class="encabezado">
      <h2>Afiliados</h2>
      <button v-if="!cargando && !errorCarga" type="button" :disabled="guardando || dandoDeBaja" @click="abrirEdicion({})">
        Nuevo afiliado
      </button>
    </div>
    <p v-if="cargando" role="status">Cargando afiliados…</p>
    <div v-else-if="errorCarga">
      <p class="aviso aviso-error" role="alert">{{ errorCarga }}</p>
      <button type="button" @click="cargar">Reintentar</button>
    </div>
    <template v-else>
      <p v-if="exito" class="aviso aviso-exito" role="status">{{ exito }}</p>
      <p v-if="errorAccion" class="aviso aviso-error" role="alert">{{ errorAccion }}</p>
      <AfiliadoForm
        v-if="editando"
        :key="editando.id ?? 'nuevo'"
        :afiliado="editando"
        :guardando="guardando"
        :error="errorEdicion"
        @guardar="guardar"
        @cerrar="editando = null"
      />
      <div v-if="listaOrdenada.length" class="table-scroll">
        <table aria-label="Afiliados activos">
          <thead>
            <tr>
              <th scope="col">Nombre y contacto</th>
              <th scope="col">DNI</th>
              <th scope="col">Plan</th>
              <th scope="col">Nutrición presencial atendida este año</th>
              <th scope="col">Bloqueado</th>
              <th scope="col">Acciones</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="a in listaOrdenada" :key="a.id">
              <td>
                {{ a.nombreCompleto }}
                <small class="dato-secundario">{{ a.email }} · {{ a.telefono }}</small>
              </td>
              <td>{{ a.dni }}</td>
              <td>{{ a.plan }}</td>
              <td>{{ a.consultasUsadas }}</td>
              <td>{{ a.bloqueado ? 'Sí' : 'No' }}</td>
              <td>
                <div class="acciones">
                  <button type="button" class="btn-secondary" :disabled="guardando || dandoDeBaja" @click="abrirEdicion(a)">
                    Editar
                  </button>
                  <button type="button" class="btn-danger" :disabled="guardando || dandoDeBaja" @click="afiliadoABaja = a">
                    Dar de baja
                  </button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p v-else>No hay afiliados activos.</p>
    </template>
    <DialogoConfirmacion
      :abierto="afiliadoABaja !== null"
      titulo="¿Dar de baja al afiliado?"
      accion="Dar de baja"
      @cerrar="afiliadoABaja = null"
      @confirmar="darDeBaja"
    >
      {{ afiliadoABaja?.nombreCompleto }} va a dejar de aparecer al agendar. Sus consultas van a seguir en el historial.
    </DialogoConfirmacion>
  </section>
</template>
