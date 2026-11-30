<script setup>
import { computed, onMounted, ref, shallowRef } from 'vue'
import AfiliadoForm from '../components/AfiliadoForm.vue'
import DialogoConfirmacion from '../components/DialogoConfirmacion.vue'
import { normalizarBusqueda } from '../busqueda'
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
const busqueda = shallowRef('')
const campoBusqueda = ref(null)
const listaOrdenada = computed(() => [...afiliados.value].sort(
  (a, b) => a.nombreCompleto.localeCompare(b.nombreCompleto, 'es-AR')
))
const afiliadosVisibles = computed(() => {
  const termino = normalizarBusqueda(busqueda.value)
  const dni = termino.replace(/[.\s-]/g, '')
  if (!termino) return listaOrdenada.value

  return listaOrdenada.value.filter(afiliado =>
    normalizarBusqueda(afiliado.nombreCompleto).includes(termino) ||
    (/^\d+$/.test(dni) && afiliado.dni.includes(dni))
  )
})

onMounted(cargar)

function limpiarBusqueda() {
  busqueda.value = ''
  campoBusqueda.value?.focus()
}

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
  <section aria-labelledby="titulo-afiliados">
    <header class="encabezado">
      <div>
        <h1 id="titulo-afiliados">Afiliados</h1>
        <p>Datos de contacto, plan y estado para agendar.</p>
      </div>
      <button v-if="!cargando && !errorCarga" type="button" :disabled="guardando || dandoDeBaja" @click="abrirEdicion({})">
        <span class="icono-mas" aria-hidden="true"></span>
        Nuevo afiliado
      </button>
    </header>
    <p v-if="cargando" class="card estado-carga" role="status">Cargando afiliados…</p>
    <div v-else-if="errorCarga" class="card">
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
      <template v-if="afiliados.length">
        <p class="resultado-lista" role="status">
          {{ afiliadosVisibles.length }} {{ afiliadosVisibles.length === 1 ? 'afiliado' : 'afiliados' }}
          <template v-if="busqueda"> de {{ afiliados.length }}</template>
        </p>
        <div class="panel-lista">
          <div class="barra-filtros">
            <div class="form-group filtro-busqueda">
              <label for="buscar-afiliado">Buscar</label>
              <input id="buscar-afiliado" ref="campoBusqueda" v-model="busqueda" type="search"
                placeholder="Nombre o DNI" />
            </div>
            <button v-if="busqueda" type="button" class="btn-secondary" @click="limpiarBusqueda">Limpiar búsqueda</button>
          </div>
          <div v-if="afiliadosVisibles.length" class="tabla-desplazable">
            <table role="table" aria-label="Afiliados activos">
              <thead role="rowgroup">
                <tr role="row">
                  <th scope="col" role="columnheader">Nombre y contacto</th>
                  <th scope="col" role="columnheader">DNI</th>
                  <th scope="col" role="columnheader">Plan</th>
                  <th scope="col" role="columnheader">Nutrición presencial<br /><span class="dato-secundario">Atendidas este año</span></th>
                  <th scope="col" role="columnheader">Agenda</th>
                  <th scope="col" role="columnheader">Acciones</th>
                </tr>
              </thead>
              <tbody role="rowgroup">
                <tr v-for="a in afiliadosVisibles" :key="a.id" role="row">
                  <td class="celda-identidad" role="cell">
                    {{ a.nombreCompleto }}
                    <small class="dato-secundario">{{ a.email }} · {{ a.telefono }}</small>
                  </td>
                  <td class="dato-dni" role="cell">
                    <span class="etiqueta-movil" aria-hidden="true">DNI</span>
                    {{ a.dni }}
                  </td>
                  <td role="cell">
                    <span class="etiqueta-movil" aria-hidden="true">Plan</span>
                    {{ a.plan }}
                  </td>
                  <td role="cell">
                    <span class="etiqueta-movil" aria-hidden="true">Nutrición presencial atendida este año</span>
                    <strong class="contador">{{ a.consultasUsadas }}</strong>
                  </td>
                  <td role="cell">
                    <span class="etiqueta-movil" aria-hidden="true">Agenda</span>
                    <span :class="['badge', a.bloqueado ? 'badge-bloqueado' : 'badge-habilitado']">
                      {{ a.bloqueado ? 'Bloqueado' : 'Habilitado' }}
                    </span>
                  </td>
                  <td class="celda-acciones" role="cell">
                    <div class="acciones">
                      <button type="button" class="btn-secondary btn-chico" :disabled="guardando || dandoDeBaja"
                        :aria-label="'Editar a ' + a.nombreCompleto" @click="abrirEdicion(a)">
                        Editar
                      </button>
                      <button type="button" class="btn-danger-suave btn-chico" :disabled="guardando || dandoDeBaja"
                        :aria-label="'Dar de baja a ' + a.nombreCompleto" @click="afiliadoABaja = a">
                        Dar de baja
                      </button>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
          <div v-else class="lista-vacia">
            <p>No encontramos afiliados con ese nombre o DNI.</p>
          </div>
        </div>
      </template>
      <div v-else class="card lista-vacia">
        <p>Todavía no hay afiliados activos. Usá «Nuevo afiliado» para registrar uno.</p>
      </div>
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
