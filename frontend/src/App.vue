<template>
  <header class="navbar">
    <div class="navbar-contenido">
      <span class="marca">
        <span class="marca-icono" aria-hidden="true"></span>
        Consultas de Afiliados
      </span>
      <nav class="nav-acciones" aria-label="Menú principal">
        <RouterLink
          to="/consultas"
          class="boton boton-nav"
          :class="{ 'nav-activo': $route.name === 'consulta-detalle' }"
          exact-active-class="nav-activo"
        >
          Consultas
        </RouterLink>
        <RouterLink to="/afiliados" class="boton boton-nav" exact-active-class="nav-activo">
          Afiliados
        </RouterLink>
        <RouterLink to="/consultas/nuevo" class="boton" exact-active-class="nav-nueva-activa">
          <span class="icono-mas" aria-hidden="true"></span>
          Nueva consulta
        </RouterLink>
      </nav>
    </div>
  </header>
  <main class="main-content">
    <RouterView />
  </main>
</template>
