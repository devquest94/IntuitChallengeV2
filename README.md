# Consultas de Afiliados

Gestiona afiliados y consultas médicas en Vue 3, ASP.NET Core 8 y SQLite. El plan incluye hasta seis consultas de nutrición presencial por año y hasta una por mes calendario, por afiliado.

## Ejecutar el proyecto

Requisitos de la prueba local: SDK de .NET 8 y Node.js 22 con npm. Verificá la versión activa con `dotnet --list-sdks` y `node --version`. Si usás NVM, elegí una versión 22 instalada antes de ejecutar npm.

Desde la raíz del proyecto, abrí dos terminales.

**Terminal 1 · API**

```powershell
cd backend
dotnet run --project ConsultasPlan.csproj
```

Swagger abre en [localhost:5000/swagger](http://localhost:5000/swagger). La base `backend/consultas.db` se crea al iniciar. El perfil de desarrollo carga datos de ejemplo en una base nueva.

**Terminal 2 · Vue**

```powershell
cd frontend
npm ci
npm run dev
```

Abrí [localhost:5173](http://localhost:5173). Si cambiás la URL del backend, copiá `.env.example` a `.env.local` y ajustá `VITE_API_BASE_URL`. La API permite por defecto el puerto 5173 de localhost y 127.0.0.1 en desarrollo. Para otros orígenes configurá `Cors:AllowedOrigins`.

Podés usar una base de prueba separada configurando `ConnectionStrings__Consultas` antes de arrancar la API. Por ejemplo, desde `backend` en PowerShell:

```powershell
$env:ConnectionStrings__Consultas = 'Data Source=consultas-demo.db;Default Timeout=5'
dotnet run --project ConsultasPlan.csproj
```

## Probar desde la interfaz

1. En **Afiliados**, creá un afiliado de prueba.
2. En **Nueva consulta**, elegí nutrición, modalidad presencial y una fecha futura con al menos dos días de anticipación. Agendá.
3. Intentá una segunda reserva del mismo mes con el otro profesional de nutrición. El formulario muestra el límite mensual y conserva los datos ingresados.
4. Volvé al detalle de la primera consulta, cancelala y probá de nuevo la segunda reserva. El estado cambia a **Cancelado** y la nueva reserva queda **Pendiente**.
5. Probá nutrición virtual u otra especialidad presencial en el mismo mes con un horario disponible. El cupo de nutrición presencial no interviene.
6. Para comprobar el límite anual con datos independientes de la fecha actual, agendá seis consultas en seis meses distintos del próximo año. La séptima, en un mes libre de ese mismo año, debe devolver el límite anual. Una reserva para enero del año posterior tiene su propio cupo.
7. Si das de baja al afiliado, desaparece del listado de activos y del selector. Sus consultas siguen mostrando su identidad en el historial.

## Política de cupo

- Se usa la **fecha del turno** en Buenos Aires, con año y mes calendario. Los meses sin uso no se acumulan. El cupo se comparte entre sedes y profesionales.
- `Pendiente` y `Confirmado` reservan cupo y `Atendido` lo consume. `Cancelado` e `Inasistencia` lo liberan. Una reserva sin resolver mantiene su plaza hasta el cambio de estado, incluso después del horario.
- El cálculo usa el historial persistido de consultas, incluida la base previa. La estadística visible de un afiliado cuenta únicamente las atenciones de nutrición presencial del año actual.
- El backend revisa y reserva el cupo dentro de la misma transacción SQLite. Cuando ambas restricciones aplican, reporta el límite anual primero.
- Las bases existentes conservan sus columnas y relaciones. Una consulta anterior a la baja lógica que ya perdió su referencia al afiliado sigue visible como **Afiliado sin registro**.

## Operaciones de consulta

| Operación | Ruta |
|---|---|
| Listar, crear y ver detalle | `GET /consultas`, `POST /consultas`, `GET /consultas/{id}` |
| Confirmar o solicitar otro estado válido | `PUT /consultas/{id}/estado` |
| Cancelar | `POST /consultas/{id}/cancelacion` |
| Registrar atención | `POST /consultas/{id}/atencion` |
| Marcar inasistencia | `POST /consultas/{id}/inasistencia` |

Los cambios pasan por una matriz de estados compartida. Una consulta futura se puede confirmar y solo se cancela con al menos 24 horas de anticipación. Atención e inasistencia requieren que haya llegado la hora del turno. Se preserva la condición de registrar atenciones del año en curso. `Atendido`, `Cancelado` e `Inasistencia` son estados finales. Repetir el estado actual es idempotente. La antigua ruta de cancelación con `GET` quedó retirada.

Los conflictos responden con `409` y un cuerpo `ProblemDetails`. Los códigos de cupo son `CUPO_MENSUAL_AGOTADO` y `CUPO_ANUAL_AGOTADO`. Ambos incluyen `periodo` y un mensaje en `detail`.

## Verificación automatizada

Desde la raíz del proyecto:

```powershell
dotnet test backend.tests/ConsultasPlan.Tests.csproj
```

Las pruebas usan la API real, SQLite temporal y un reloj fijo. Cubren el cupo, los límites de calendario, las reservas simultáneas, las 25 combinaciones de estados, la cancelación a las 24 horas exactas, la validación de datos y el historial de afiliados.

Para verificar el build del frontend:

```powershell
cd frontend
npm ci
npm run build
```

## Organización

- `backend/Controllers` contiene los endpoints y sus respuestas HTTP.
- `backend/Services` contiene las operaciones de aplicación, el ciclo de estados, el calendario y el cupo. Los servicios usan EF Core para acceder a SQLite.
- `backend/Contratos` contiene los datos de entrada y salida de la API.
- `frontend/src/views` contiene las pantallas. El cliente HTTP y el formato de fechas se comparten entre vistas.
- `backend.tests` contiene las pruebas de integración.

Swagger y los datos de ejemplo se habilitan con el perfil de desarrollo provisto. El ejercicio contempla el flujo local. La configuración de identidad, permisos de operación y despliegue corresponde al entorno de la organización.
