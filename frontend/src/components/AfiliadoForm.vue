<script setup>
import { reactive } from 'vue'

const props = defineProps({
  afiliado: { type: Object, required: true },
  guardando: Boolean,
  error: { type: String, default: '' }
})
const emit = defineEmits(['guardar', 'cerrar'])
const form = reactive({
  nombreCompleto: props.afiliado.nombreCompleto ?? '',
  dni: props.afiliado.dni ?? '',
  email: props.afiliado.email ?? '',
  telefono: props.afiliado.telefono ?? ''
})
</script>

<template>
  <form class="card card-form afiliado-form" @submit.prevent="emit('guardar', { ...form })">
    <h3>{{ afiliado.id ? 'Editar afiliado' : 'Nuevo afiliado' }}</h3>
    <div class="form-group">
      <label for="nombre-afiliado">Nombre completo</label>
      <input id="nombre-afiliado" v-model.trim="form.nombreCompleto" maxlength="120" autocomplete="name" required />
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
    <p v-if="error" class="aviso aviso-error" role="alert">{{ error }}</p>
    <div class="acciones">
      <button type="submit" :disabled="guardando">{{ guardando ? 'Guardando…' : 'Guardar afiliado' }}</button>
      <button type="button" class="btn-secondary" :disabled="guardando" @click="emit('cerrar')">Cerrar</button>
    </div>
  </form>
</template>

<style scoped>
.afiliado-form { margin-bottom: 20px; }
</style>
