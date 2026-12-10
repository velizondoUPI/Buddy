# Buddy.Tests

Pruebas automatizadas de `Buddy.Core` con MSTest y Moq. Se ejecutan desde el Explorador de pruebas
de Visual Studio o con `dotnet test`. Las comprobaciones de `Pruebas/PruebasConsola` se conservan
mientras se completa la migración.

## Proyecto

- `net10.0`, ejecutor VSTest, paquetes `MSTest` 4.5.3 y `Moq` 4.20.72.
- Referencia únicamente a `Buddy.Core`; no depende de Windows Forms.
- Ejecución secuencial (`MSTestSettings.cs`) hasta comprobar el aislamiento de todas las pruebas.

## Organización

| Carpeta | Contenido |
|---|---|
| `Infraestructura/` | `EjecucionDePruebas` (carpetas temporales), `PruebaConDatosTemporales` (clase base) y `DatosFicticios` |
| `Controllers/` | Una clase de pruebas por controlador, por ejemplo `UsuarioControllerTests`, y `ControlAccesoDatosTests` |
| `Servicios/` | Pruebas de `ContextoBuddy`, `AccesoBuddy`, `PoliticasAcceso` y `SesionClaims`, que usa Buddy.Web |

| Clase de pruebas | Métodos | Ejecuciones |
|---|---:|---:|
| `UsuarioControllerTests` | 35 | 63 |
| `EntrenadorControllerTests` | 35 | 82 |
| `RutinaControllerTests` | 32 | 64 |
| `ClaseControllerTests` | 25 | 57 |
| `AsignacionRutinaControllerTests` | 13 | 35 |
| `MetaControllerTests` | 20 | 45 |
| `InsigniaControllerTests` (incluye `NotificadorLogros`) | 22 | 32 |
| `NotificacionControllerTests` (incluye `NotificadorRutinas`) | 27 | 50 |
| `VisitaControllerTests` | 16 | 31 |
| `MedicionControllerTests` (incluye `NotificadorMediciones`) | 19 | 34 |
| `RegistroPesoEntrenamientoControllerTests` | 17 | 41 |
| `HistorialRutinasControllerTests` | 10 | 22 |
| `EstadisticasProgresoControllerTests` | 12 | 25 |
| `ContextoBuddyTests` | 10 | 10 |
| `AccesoBuddyTests` | 24 | 33 |
| `CuentaControllerTests` | 15 | 35 |
| `ControlAccesoDatosTests` | 3 | 10 |
| `PoliticasAccesoTests` | 2 | 10 |
| `SesionClaimsTests` | 3 | 10 |
| **Total** | **340** | **689** |

Resultado actual: 689 pruebas superadas, 0 fallidas y 0 omitidas.

Cada prueba sigue el patrón Arrange, Act y Assert, y su nombre indica el método, el escenario
y el resultado esperado: `RegistrarUsuario_CorreoDuplicado_LanzaExcepcion`. Las variantes de un
mismo comportamiento se agrupan con `[DataRow]`.

## Datos

- Solo datos ficticios. Las pruebas nunca leen, copian ni modifican `%LocalAppData%\Buddy`.
- Cada ejecución crea `%TEMP%\BuddyTests\ejecucion-<guid>` y cada prueba, una subcarpeta propia.
- `[TestCleanup]` elimina la carpeta de la prueba aunque haya fallado, y `[AssemblyCleanup]`
  elimina la carpeta de la ejecución. Nunca se elimina `%TEMP%\BuddyTests` ni otra ejecución:
  antes de borrar se verifica que la ruta pertenezca a la ejecución y no a los datos reales.
- Los controladores se crean siempre con los constructores que reciben un repositorio con la carpeta
  temporal. Los constructores sin repositorio usan la carpeta real y no se prueban; por eso sus
  líneas aparecen sin cubrir.
- Los controladores dependientes (`RutinaController`, `ClaseController`, `AsignacionRutinaController`)
  reciben un `EntrenadorController` real que lee la misma carpeta temporal.
- Los escenarios que el controlador no puede producir por sí mismo, como entrenadores inactivos o
  clases inactivas, se preparan guardando datos ficticios con el repositorio
  (`DatosFicticios.EntrenadorFicticio` y `DatosFicticios.GuardarEntrenadores`).
- Cada hash de contraseña usa 600 000 iteraciones. Solo las pruebas de registro y de cambio de
  contraseña lo calculan; los entrenadores preparados comparten un hash generado una vez por ejecución.
- Los controladores que reciben una búsqueda de usuarios (`Func<int, Usuario?>`) usan
  `DatosFicticios.UsuariosRegistrados`, con dos usuarios ficticios, y `DatosFicticios.BusquedaDeUsuarios`.
- Las metas, asignaciones y visitas con fechas pasadas se guardan directamente con el repositorio
  (`GuardarMetas`, `GuardarAsignaciones`, `GuardarVisitas`), porque los controladores solo aceptan
  fechas actuales o futuras. Así las pruebas no dependen de la hora en que se ejecutan.

## Moq

Se usa solo con las interfaces que ya existen en `Buddy.Core`:

- `ICuentasRegistradas`: simula las cuentas de entrenadores en `UsuarioController` y las cuentas de
  usuarios en `EntrenadorController`. `Verify` comprueba qué consultas se realizan, con qué valores
  y cuáles se omiten.
- `IAsignacionesRutina`: simula en `RutinaController` las asignaciones de una rutina (vigentes,
  finalizadas, ausencia de resultados o fallo de la consulta) para evaluar su eliminación.
- `Func<int, Usuario?>`: en `MetaControllerTests` se simula la búsqueda de usuarios para comprobar
  que se consulta una sola vez y que no se consulta cuando el identificador es nulo o no válido.

Los notificadores (`NotificadorLogros`, `NotificadorRutinas`, `NotificadorMediciones`) se prueban en la
clase del controlador con el que trabajan, con controladores reales: notificaciones generadas,
notificaciones pendientes cuando el archivo es de solo lectura o se recuperó del respaldo, y
sincronización posterior sin duplicados.

Además, `AsignacionRutinaControllerTests` comprueba la integración real: `RutinaController` usa el
`AsignacionRutinaController` como `IAsignacionesRutina`, y `EntrenadorControllerTests` configura un
`UsuarioController` real con un `EntrenadorController` como `ICuentasRegistradas`.

Los repositorios no tienen interfaz, por lo que las pruebas de controladores usan repositorios reales
en carpetas temporales (pruebas de integración).

## Buddy.Web

En la etapa 5 se creó `Buddy.Web`, una aplicación Blazor Web App (.NET 10, interactividad Server)
que solo referencia a `Buddy.Core` y guarda sus datos en `%LocalAppData%\BuddyWeb`, separados de los
de Windows Forms. Para usar los controladores existentes desde varias sesiones a la vez se agregaron
dos clases en `Buddy.Core/Servicios`:

- `ContextoBuddy`: crea una sola vez los 13 controladores y los 3 notificadores, y conecta sus
  dependencias, igual que `Program.cs` de Windows Forms.
- `AccesoBuddy`: ejecuta las operaciones de una en una, impide usar el contexto fuera de una
  operación y bloquea la carpeta de datos para que otra instancia no la use al mismo tiempo.

`ContextoBuddyTests` y `AccesoBuddyTests` comprueban la conexión de los controladores, la persistencia,
las carpetas protegidas, el bloqueo de instancias, los registros simultáneos y la exclusión mutua.
Ambas trabajan con carpetas temporales, como el resto de las pruebas.

### Autenticación y roles (etapa 6)

- `CuentaController` guarda en `cuentas_acceso.json` las cuentas de administradores y de socios
  (vinculadas por el ID del socio). Los entrenadores usan sus credenciales existentes. Las contraseñas
  se calculan y verifican con `ServicioContrasenas`.
- Los nombres de usuario no se repiten entre administradores, entrenadores y socios
  (`CuentasCombinadas` une las consultas de nombres en registros y actualizaciones).
- `ControlAccesoDatos` decide qué socios puede consultar cada sesión, y `PoliticasAcceso` qué roles
  entran a cada grupo de módulos (GestionGimnasio, Entrenamiento y Seguimiento).
- `CuentaControllerTests` crea el administrador, inicia sesión con los tres roles, rechaza
  credenciales incorrectas y cuentas inactivas, restablece contraseñas, activa y desactiva cuentas,
  y comprueba que el archivo nunca contiene contraseñas en texto plano.
- `ControlAccesoDatosTests` comprueba que un socio solo accede a sus datos, que un entrenador solo
  accede a los socios con rutinas asignadas por él y que una cuenta desactivada pierde el acceso.
- `PoliticasAccesoTests` y `SesionClaimsTests` comprueban la tabla de permisos y los datos de la
  cookie de sesión (rol e ID de la persona).

## Cobertura

`cobertura.runsettings` aplica los mismos criterios que la etapa 3: mide solo `Buddy.Core.dll` y excluye
el código generado por el compilador. El recopilador está deshabilitado en las ejecuciones normales.

- Visual Studio: *Prueba > Analizar la cobertura de código de todas las pruebas*. Para ver líneas,
  usar *Agregar o quitar columnas* en la ventana de resultados.
- Consola, desde la raíz del repositorio:

```
dotnet test Buddy.Tests --collect "Code Coverage;Format=cobertura"
```

Los resultados se guardan en `TestResults` (excluida de Git).

| Fecha | Pruebas | 13 controladores | Carpeta `Controllers` | `Buddy.Core` |
|---|---:|---:|---:|---:|
| 10/12/2026 | 63 | 142 / 1854 (7,66 %) | 142 / 2154 (6,59 %) | 282 / 3389 (8,32 %) |
| 10/12/2026 | 301 | 1117 / 1854 (60,25 %) | 1183 / 2154 (54,92 %) | 1778 / 3389 (52,46 %) |
| 10/12/2026 | 581 | 1786 / 1854 (96,33 %) | 2067 / 2154 (95,96 %) | 3033 / 3389 (89,50 %) |

| Controlador | Líneas | Cobertura |
|---|---:|---:|
| `UsuarioController` | 142 / 145 | 97,93 % |
| `EntrenadorController` | 267 / 270 | 98,89 % |
| `RutinaController` | 363 / 374 | 97,06 % |
| `ClaseController` | 222 / 225 | 98,67 % |
| `AsignacionRutinaController` | 124 / 135 | 91,85 % |
| `MetaController` | 103 / 110 | 93,64 % |
| `InsigniaController` | 72 / 75 | 96,00 % |
| `NotificacionController` | 111 / 114 | 97,37 % |
| `VisitaController` | 89 / 96 | 92,71 % |
| `MedicionController` | 69 / 76 | 90,79 % |
| `RegistroPesoEntrenamientoController` | 95 / 104 | 91,35 % |
| `HistorialRutinasController` | 65 / 65 | 100,00 % |
| `EstadisticasProgresoController` | 64 / 65 | 98,46 % |

| Servicio | Líneas | Cobertura |
|---|---:|---:|
| `NotificadorLogros` | 68 / 73 | 93,15 % |
| `NotificadorRutinas` | 45 / 50 | 90,00 % |
| `NotificadorMediciones` | 40 / 45 | 88,89 % |

Las líneas sin cubrir son, sobre todo, los constructores que usan la carpeta real, los métodos que
crean la búsqueda a partir de un `UsuarioController` y los bloques que envuelven errores inesperados
de los notificadores.
