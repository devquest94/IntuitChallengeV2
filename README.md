# Consultas de Afiliados

**Challenge Desarrollador .NET · Daniel Gonzalez**

Agenda de turnos para un plan de salud. Cada afiliado tiene hasta **6 consultas de nutrición presencial por año y 1 por mes**. Si en marzo usa cero, en abril sigue teniendo una. La API controla el cupo aunque el pedido llegue desde Swagger o desde dos pantallas al mismo tiempo.

[Leer la consigna original (PDF)](Challenge.pdf) · [Documento técnico con las pruebas y capturas](docs/Guia-tecnica.pdf) · [Rama de la entrega](https://github.com/devquest94/IntuitChallengeV2/tree/Develop)

![Consulta confirmada en la agenda de prueba](docs/capturas/agenda.png)

## Cómo levantar el proyecto

Para repetir la prueba usá el SDK de .NET 8, **Node.js 22.22.0** y **pnpm 11.25.0**. El frontend usa **Vite+ 1.8.0**. Dentro de la línea 22 de Node requiere 22.18.0 o superior. Las demás versiones compatibles figuran en `frontend/package.json`. Usá `dotnet --list-sdks` y `node --version` para revisar tu equipo. Si bajaste el ZIP, descomprimilo y abrí dos terminales en la carpeta del README. Para bajar la rama de trabajo desde GitHub:

```shell
git clone --branch Develop https://github.com/devquest94/IntuitChallengeV2.git
cd IntuitChallengeV2
```

**Terminal 1 · API**

```shell
cd backend
dotnet run --project ConsultasPlan.csproj
```

Al arrancar en desarrollo, la API crea `backend/consultas.db` y carga fichas de ejemplo en una base nueva. Los datos quedan guardados cuando cerras la app. Abrí [Swagger](http://localhost:5000/swagger) para probar rutas o [el estado de la API](http://localhost:5000/health) para comprobar que responde.

**Terminal 2 · Interfaz**

Desde `frontend`, `pnpm --version` debe mostrar `11.25.0`, la versión fijada en `package.json`. Si usás el Node 22 de la prueba y todavía no tenés el comando `pnpm`, podés usar `corepack pnpm` en su lugar. Por ejemplo, `corepack pnpm install --frozen-lockfile` y `corepack pnpm dev`.

```shell
cd frontend
pnpm install --frozen-lockfile
pnpm dev
```

Entrá a [la agenda local](http://localhost:5173). El servidor usa el puerto 5173. Si cambias la URL de la API, copia `.env.example` a `.env.local` dentro de `frontend` y ajustá `VITE_API_BASE_URL`. Para usar otro origen en desarrollo, agregalo a `Cors:AllowedOrigins` en la API.

Para probar en una base separada, desde la primera terminal y antes de iniciar la API, podes usar `$env:ConnectionStrings__Consultas = 'Data Source=consultas-demo.db;Default Timeout=5'` en PowerShell. La proxima vez que arranques con esa variable, vas a ver los mismos datos.

### Cómo se instalan las dependencias

La instalación usa las versiones e integridades guardadas en `pnpm-lock.yaml`. Si una dependencia declarada cambia y el archivo queda desactualizado, `--frozen-lockfile` detiene la instalación. Cuando quieras actualizar un paquete, revisá los cambios del lockfile junto con el cambio de versión.

Vite+ se instala dentro del proyecto. Su comando `vp` queda disponible a través de los scripts de pnpm. El plugin de Vue usa el mismo motor de Vite+ mediante el alias `vite` de `package.json`. Al actualizar Vite+, hay que revisar ese alias y las versiones fijadas en `pnpm-workspace.yaml`. [Guía oficial de actualización](https://viteplus.dev/guide/upgrade-project)

La instalación mantiene el control de scripts. El script opcional de `fsevents` está deshabilitado y, si otra dependencia pide ejecutar uno, `strictDepBuilds` frena la instalación hasta que se revise. [Política de scripts de pnpm](https://pnpm.io/supply-chain-security)

## Un recorrido para probarlo

| Paso | Qué hacer | Resultado esperado |
|---|---|---|
| 1 | En **Afiliados**, dar de alta una ficha nueva. Intentar otra con el mismo DNI. | Se crea una ficha. El segundo pedido avisa que el DNI ya esta en uso. |
| 2 | En **Nueva consulta**, elegir esa ficha, un profesional de nutricion y la modalidad presencial. Usar enero del proximo año y un horario libre a mas de 24 h. | Se abre el detalle en estado **Pendiente**. |
| 3 | Confirmar el turno. Intentar otro en enero con el segundo nutricionista y otro horario. | El formulario conserva los datos y muestra el limite mensual. |
| 4 | Probar nutrición virtual u otra especialidad en enero, en un horario libre. | Se puede agendar. Ninguna de las dos usa el cupo presencial de nutrición. |
| 5 | Reservar una presencial de nutricion en cada mes de febrero a junio. Intentar una en julio. | Se aceptan seis en total. La de julio devuelve el limite anual. En enero del año siguiente arranca otro cupo. |
| 6 | Volver al primer turno, cancelarlo y agendar de nuevo en enero. | Queda **Cancelado** en el historial. El horario y el lugar del mes vuelven a estar disponibles. |
| 7 | Dar de baja a la ficha de prueba. Buscar sus turnos en **Consultas**. | Sale del selector para altas. El historial conserva el nombre y el DNI. |

[Ver el alta](docs/capturas/alta.png) · [Ver el limite mensual](docs/capturas/cupo-mensual.png) · [Ver el límite anual](docs/capturas/cupo-anual.png) · [Ver el detalle](docs/capturas/detalle.png) · [Ver la ficha](docs/capturas/afiliados.png)

## Cómo se cuenta el cupo

- Se cuenta por afiliado y por **fecha del turno en Buenos Aires**. El mes y el año son calendario. El cupo se comparte entre profesionales y sedes.
- **Pendiente** y **Confirmado** ocupan lugar. **Atendido** lo consume. **Cancelado** e **Inasistencia** liberan el lugar. Un pendiente vencido sigue ocupando cupo hasta que se registre que paso.
- La columna **Nutrición presencial · Atendidas este año** muestra atenciones realizadas. Las reservas pendientes tambien cuentan para agendar, aunque el numero de atendidas siga en cero.
- La API consulta el historial y guarda la reserva en una misma transacción SQLite. Si se agotan el mes y el año a la vez, informa el año primero.
- Una consulta futura se puede confirmar. Para cancelar tienen que faltar **24 h o más**, incluida la hora exacta. Desde la hora del turno se puede registrar atención o inasistencia. Para registrar atencion se conserva la regla del año en curso.
- **Atendido**, **Cancelado** e **Inasistencia** son definitivos. Repetir el mismo estado deja el resultado igual. Si una base anterior ya perdio el vinculo con un afiliado, el turno aparece como **Afiliado sin registro**.
- El DNI identifica la ficha al darla de alta o cambiar su documento. Un cero adelante en un DNI de siete cifras no habilita otra ficha. Una baja conserva su DNI. Las fichas duplicadas que pudieran existir en bases antiguas requieren revision antes de unir sus historias.

## API para probar desde Swagger

| Recurso | Rutas |
|---|---|
| Afiliados | `GET /afiliados`, `GET /afiliados/{id}`, `POST /afiliados`, `PUT /afiliados/{id}`, `DELETE /afiliados/{id}` (baja lógica) |
| Turnos | `GET /consultas`, `GET /consultas/{id}`, `POST /consultas` |
| Estado | `PUT /consultas/{id}/estado` admite, por ejemplo, `{"estado":"Confirmado"}` |
| Acciones | `POST /consultas/{id}/cancelacion`, `POST /consultas/{id}/atencion`, `POST /consultas/{id}/inasistencia` |
| Catálogos | `GET /profesionales`, `GET /sedes` |

Ejemplo para `POST /consultas`. Reemplazá los dos IDs por los de tu base y elegí una fecha futura. La fecha sin zona indica hora de Buenos Aires.

```json
{
  "afiliadoId": 1,
  "profesionalId": 4,
  "fechaHora": "2027-01-12T11:00:00",
  "modalidad": "Presencial",
  "motivo": "Control del plan alimentario"
}
```

El alta devuelve `201` con el detalle y la ruta en `Location`. Un dato invalido devuelve `400`, un recurso inexistente `404` y un conflicto de agenda `409`. Para el cupo, el cuerpo del error incluye un texto para mostrar y estos campos:

| `code` | `periodo` de ejemplo | Qué hacer |
|---|---|---|
| `CUPO_MENSUAL_AGOTADO` | `2027-01` | Elegir otro mes con cupo. |
| `CUPO_ANUAL_AGOTADO` | `2027` | Elegir otro año con cupo. |

Otros conflictos frecuentes son `HORARIO_OCUPADO`, `DNI_EN_USO` y `CANCELACION_FUERA_DE_PLAZO`. El campo `detail` explica el motivo.

## Decisiones de diseño

**Patrón Resultado para explicar un rechazo.** Si un afiliado ya reservó nutrición presencial en enero e intenta sacar otro turno ese mes, la agenda tiene que decirle por qué se rechaza. `CupoNutricion` identifica el conflicto y el período. El servicio devuelve esa información en `Resultado<ConsultaDto>` y el controlador la traduce a HTTP 409 con el código `CUPO_MENSUAL_AGOTADO`. Así, el formulario puede mostrar el motivo y conservar los datos para que la persona elija otra fecha. [Resultado](backend/Services/Resultado.cs) · [Respuesta HTTP](backend/Controllers/ErroresHttp.cs)

**Una máquina de estados para los turnos.** Un turno confirmado se puede cancelar cuando faltan exactamente 24 horas. Un segundo después, el plazo ya venció. Centralicé esa decisión en `CicloConsulta`: la API usa la misma función para armar `accionesPermitidas`, que Vue usa para mostrar los botones, y para volver a validar el pedido al recibirlo. Esto importa si alguien deja el detalle abierto y hace clic después de que venció el plazo. Los cinco estados se pueden seguir en un solo archivo y las pruebas recorren las 25 combinaciones de origen y destino. [Reglas de estado](backend/Services/CicloConsulta.cs) · [Pruebas de transiciones y plazos](backend.tests/OperacionesTests.cs)

**Cuándo usaría Strategy.** El máximo mensual y el anual pertenecen a la misma cobertura. Cada reserva tiene que cumplir los dos, por eso dejé ambos controles juntos en `CupoNutricion`. Si más adelante hubiera planes con reglas distintas y la agenda tuviera que elegir cuál aplicar según el afiliado, ahí tendría sentido separar esas políticas con Strategy. [Regla de cupo](backend/Services/CupoNutricion.cs)

## Estructura y pruebas

| Carpeta | Responsabilidad |
|---|---|
| `backend/Controllers` y `backend/Contratos` | Rutas HTTP, datos de entrada y respuestas. |
| `backend/Services` | Alta y baja de fichas, turnos, calendario, cupos y reglas para cambiar de estado. |
| `backend/Data` y `backend/Models` | Acceso a SQLite con EF Core y datos de ejemplo. |
| `frontend/src/views` y `frontend/src/components` | Pantallas de agenda, filtros, formularios y dialogos. El cliente HTTP vive en `frontend/src/services`. |
| `backend.tests` | Pruebas de la API con SQLite temporal y un reloj fijo. |
| `docs` | Informe de entrega y capturas del recorrido real. |

Desde la raiz, la suite se puede correr con:

```shell
dotnet test backend.tests/ConsultasPlan.Tests.csproj
```

**39 casos verificados.** Incluyen las 25 combinaciones de estado, cupos mensual y anual, cambio de año, pedidos simultaneos, DNI duplicado, bajas y consultas con datos anteriores. Las pruebas crean su propia base.

Para compilar el front, desde `frontend`:

```shell
pnpm install --frozen-lockfile
pnpm build
```

El build queda en `frontend/dist`. Para probar lo que se va a distribuir, dejá la API levantada, cerrá `pnpm dev` con Ctrl+C si lo tenés abierto y ejecutá `pnpm preview`. Tanto desarrollo como la vista previa usan [localhost:5173](http://localhost:5173), el origen habilitado por la API. Los tres comandos del frontend ejecutan `vp dev`, `vp build` y `vp preview`, respectivamente.

En Windows con Node 22.22.0, medí el tiempo total de `pnpm build` con las mismas pantallas y dependencias de la aplicación. Después de una pasada de calentamiento por herramienta, alterné cinco compilaciones de cada una. La mediana pasó de **1,65 s con Vite 5 a 1,11 s con Vite+** (33 % menos en este equipo). También abrí la agenda y el detalle de una consulta en Edge, en desarrollo y sobre el build servido por preview.

## Alcance

La solución conserva .NET 8, Vue 3 y SQLite de la base. Swagger y los datos de ejemplo estan habilitados en desarrollo.

Mantuve el bloqueo que ya tiene la ficha al agendar. Dejé el login, los permisos y el despliegue para el entorno de la empresa. Si una base vieja ya tiene fichas duplicadas o una consulta perdió su afiliado, hace falta revisar esos datos antes de unir historias. La agenda conserva esos turnos y muestra “Afiliado sin registro” cuando falta el vínculo.
