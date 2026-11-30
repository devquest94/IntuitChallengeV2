import axios from 'axios'

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000',
  timeout: 15000
})

export const consultasApi = {
  getAll: () => api.get('/consultas'),
  getById: (id, signal) => api.get(`/consultas/${id}`, { signal }),
  create: (data) => api.post('/consultas', data),
  cancelar: (id) => api.post(`/consultas/${id}/cancelacion`),
  marcarInasistencia: (id) => api.post(`/consultas/${id}/inasistencia`),
  registrarAtencion: (id) => api.post(`/consultas/${id}/atencion`),
  confirmar: (id) => api.put(`/consultas/${id}/estado`, { estado: 'Confirmado' })
}

export const afiliadosApi = {
  getAll: () => api.get('/afiliados'),
  create: (data) => api.post('/afiliados', data),
  update: (id, data) => api.put(`/afiliados/${id}`, data),
  delete: (id) => api.delete(`/afiliados/${id}`)
}

export const profesionalesApi = {
  getAll: () => api.get('/profesionales')
}

export function mensajeApi(error, alternativo) {
  const problema = error.response?.data
  const mensajesDeCampos = Object.values(problema?.errors ?? {}).flat()
  return problema?.detail || mensajesDeCampos[0] || alternativo
}
