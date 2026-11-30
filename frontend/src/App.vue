<template>
  <div>
    <nav class="navbar" aria-label="Menú principal">
      <span class="brand">Consultas de Afiliados</span>
      <div class="links">
        <router-link to="/consultas">Consultas</router-link>
        <router-link to="/consultas/nuevo">Nueva consulta</router-link>
        <router-link to="/afiliados">Afiliados</router-link>
      </div>
    </nav>
    <main class="main-content">
      <router-view />
    </main>
  </div>
</template>

<style>
.navbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 24px;
  min-height: 56px;
  flex-wrap: wrap;
  gap: 12px 24px;
  padding-block: 12px;
  background: #1a73e8;
  color: #fff;
}
.brand {
  font-weight: 600;
  font-size: 18px;
}
.links {
  display: flex;
  flex-wrap: wrap;
  gap: 12px 24px;
}
.links a {
  color: #fff;
  text-decoration: none;
  font-size: 14px;
}
.links a.router-link-active {
  font-weight: 600;
  border-bottom: 2px solid #fff;
}
.main-content {
  padding: 32px 24px;
  max-width: 1100px;
  margin: 0 auto;
}
table {
  width: 100%;
  min-width: 650px;
  border-collapse: collapse;
  background: #fff;
  border-radius: 6px;
  overflow: hidden;
  box-shadow: 0 1px 4px rgba(0,0,0,.08);
}
th, td {
  padding: 12px 16px;
  text-align: left;
  font-size: 14px;
}
th {
  background: #f0f4f8;
  font-weight: 600;
  color: #555;
}
tr:not(:last-child) td {
  border-bottom: 1px solid #eee;
}
button {
  padding: 6px 14px;
  border: none;
  border-radius: 4px;
  cursor: pointer;
  font-size: 13px;
  background: #1a73e8;
  color: #fff;
}
button:hover { background: #1558b0; }
button:disabled { opacity: .65; cursor: wait; }
.btn-secondary { background: #e8edf3; color: #243546; }
.btn-secondary:hover { background: #dae2ec; }
.btn-danger { background: #d32f2f; }
.btn-danger:hover { background: #b71c1c; }
.form-group {
  margin-bottom: 18px;
}
.form-group label {
  display: block;
  font-size: 13px;
  font-weight: 600;
  margin-bottom: 6px;
  color: #555;
}
.form-group input,
.form-group select {
  width: 100%;
  padding: 9px 12px;
  border: 1px solid #ccc;
  border-radius: 4px;
  font-size: 14px;
}
.card {
  background: #fff;
  border-radius: 6px;
  padding: 24px;
  box-shadow: 0 1px 4px rgba(0,0,0,.08);
}
.card-form { max-width: 560px; }
.table-scroll { overflow-x: auto; }
.dato-secundario { display: block; margin-top: 4px; color: #526172; }
.acciones, .encabezado { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; }
.encabezado { justify-content: space-between; margin-bottom: 20px; }
.encabezado h2 { margin-bottom: 0; }
.aviso { border-radius: 4px; margin: 0 0 16px; padding: 10px 12px; line-height: 1.45; }
.aviso-error { background: #fff0ef; color: #8b1c1c; }
.aviso-exito { background: #e5f5ec; color: #175036; }
dialog {
  position: fixed;
  margin: auto;
  width: min(420px, calc(100% - 32px));
  border: 0;
  border-radius: 8px;
  padding: 24px;
  color: #243546;
}
dialog::backdrop { background: rgb(20 34 50 / 55%); }
dialog p { margin-bottom: 20px; line-height: 1.45; }
:focus-visible { outline: 2px solid #124eaa; outline-offset: 3px; }
.navbar :focus-visible { outline-color: #fff; }
h2 {
  margin-bottom: 20px;
  font-size: 20px;
}
h3 { margin-bottom: 16px; }
</style>
