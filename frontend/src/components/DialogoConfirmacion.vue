<script setup>
import { ref, watch } from 'vue'

const props = defineProps({
  abierto: Boolean,
  titulo: { type: String, required: true },
  accion: { type: String, required: true }
})
defineEmits(['cerrar', 'confirmar'])

const dialogo = ref(null)
watch(() => props.abierto, (abierto) => {
  if (abierto) {
    dialogo.value.showModal()
  } else if (dialogo.value.open) {
    dialogo.value.close()
  }
}, { flush: 'post' })
</script>

<template>
  <dialog ref="dialogo" :aria-label="titulo" @cancel.prevent="$emit('cerrar')">
    <h2>{{ titulo }}</h2>
    <p><slot /></p>
    <div class="acciones acciones-final">
      <button type="button" class="btn-secondary" autofocus @click="$emit('cerrar')">Volver</button>
      <button type="button" class="btn-danger" @click="$emit('confirmar')">{{ accion }}</button>
    </div>
  </dialog>
</template>
