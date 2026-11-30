# Consultas de Afiliados

**Challenge Desarrollador .NET · Daniel Gonzalez**

La entrega está en la rama **Develop**. Ahí vas a encontrar el proyecto listo para correr, las pruebas y las capturas.

[Leer la consigna original (PDF)](https://github.com/devquest94/IntuitChallengeV2/blob/Develop/Challenge.pdf) · [Abrir la solución completa](https://github.com/devquest94/IntuitChallengeV2/tree/Develop) · [Leer el informe técnico](https://github.com/devquest94/IntuitChallengeV2/blob/Develop/docs/Guia-tecnica.pdf)

## Punto de partida

Esta rama conserva la base del ejercicio con datos de ejemplo. Las instrucciones que siguen corresponden a esa base.

Sistema de gestión de consultas médicas para los afiliados de un plan de salud. Permite registrar afiliados, asignar consultas con profesionales de distintas especialidades y hacer seguimiento del estado de cada consulta.

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/)

---

## Backend

```bash
cd backend
dotnet run
```

El servidor levanta en **http://localhost:5000**.

La base de datos SQLite (`consultas.db`) se crea automáticamente en la primera ejecución junto con los datos iniciales.

**Swagger:** http://localhost:5000/swagger

---

## Frontend de la entrega

La entrega usa Vue 3, Vite+ y pnpm. Está en la rama [Develop](https://github.com/devquest94/IntuitChallengeV2/tree/Develop). Abrí el [README de la solución](https://github.com/devquest94/IntuitChallengeV2/blob/Develop/README.md#cómo-levantar-el-proyecto) para instalar las dependencias con el lockfile y arrancar la agenda.

## Estructura del proyecto

```
/
├── backend/     # API REST (.NET 8 · EF Core · SQLite)
└── frontend/    # SPA (Vue 3 · Vite)
```
