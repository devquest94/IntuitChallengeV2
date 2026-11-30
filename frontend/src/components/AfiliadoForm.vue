<script setup>
import { onMounted, reactive, ref } from 'vue'

const props = defineProps({
  afiliado: { type: Object, required: true },
  guardando: Boolean,
  error: { type: String, default: '' }
})
const emit = defineEmits(['guardar', 'cerrar'])
const campoNombre = ref(null)
const form = reactive({
  nombreCompleto: props.afiliado.nombreCompleto ?? '',
  dni: props.afiliado.dni ?? '',
  email: props.afiliado.email ?? '',
  telefono: props.afiliado.telefono ?? ''
})

onMounted(() => campoNombre.value?.focus())
</script>

<template>
  <form class="card afiliado-form" :aria-busy="guardando" @submit.prevent="emit('guardar', { ...form })">
    <h2 class="card-titulo">{{ afiliado.id ? 'Editar afiliado' : 'Nuevo afiliado' }}</h2>
    <fieldset :disabled="guardando">
      <div class="form-grid">
        <div class="form-group">
          <label for="nombre-afiliado">Nombre completo</label>
          <input id="nombre-afiliado" ref="campoNombre" v-model.trim="form.nombreCompleto"
            maxlength="120" autocomplete="name" required />
        </div>
        <div class="form-group">
          <label for="dni-afiliado">DNI</label>
          <input id="dni-afiliado" v-model.trim="form.dni" inputmode="numeric" pattern="[0-9]{7,8}" maxlength="8" required />
        </div>
        <div class="form-group">
          <label for="email-afiliado">Correo electrónico</label>
          <input id="email-afiliado" v-model.trim="form.email" type="email" maxlength="254" autocomplete="email" required />
        </div>
        <div class="form-group">
          <label for="telefono-afiliado">Teléfono</label>
          <input id="telefono-afiliado" v-model.trim="form.telefono" type="tel" maxlength="40" autocomplete="tel" required />
        </div>
      </div>
      <p v-if="error" class="aviso aviso-error form-aviso" role="alert">{{ error }}</p>
      <div class="acciones acciones-final form-pie">
        <button type="button" class="btn-secondary" @click="emit('cerrar')">Cerrar</button>
        <button type="submit">{{ guardando ? 'Guardando…' : 'Guardar afiliado' }}</button>
      </div>
    </fieldset>
  </form>
</template>

<style scoped>
.afiliado-form { max-width: 760px; margin-bottom: 22px; }
</style>
