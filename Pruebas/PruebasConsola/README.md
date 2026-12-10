# Pruebas de consola de Buddy

Comprobaciones automáticas de la lógica de negocio (`Models`, `Controllers` y `Data`).
Son temporales: se reemplazarán por la metodología de pruebas que se defina en clase.

## Qué cubren

| Secciones | PBI | Comprobaciones |
|---|---|---|
| 1–10 | 1.2.1 Registro de entrenadores | 62 |
| 11–14 | 1.2.2 Consulta, actualización y cambio de contraseña | 42 |
| 15–21 | 1.3.1 Creación de rutinas | 52 |
| 22–30 | 1.2.3 Asignación de rutinas | 56 |
| 31–34 | 1.3.2 Consulta de rutinas | 29 |
| 35–41 | 1.3.3 Modificación de rutinas | 58 |
| 42–47 | 1.3.4 Eliminación de rutinas | 47 |
| 48–55 | 1.4.1 Registro de clases del gimnasio | 99 |
| 56–62 | 1.4.2 Consulta de clases disponibles | 53 |
| 63–69 | 1.4.3 Asignación de instructores a clases | 71 |
| 70–77 | 1.5.1 Registro y seguimiento de metas personales | 128 |
| 78–85 | 1.5.2 Asignación de insignias por logros | 92 |
| 86–93 | 1.5.3 Asignación de insignias por incumplimiento | 62 |
| 94–101 | 1.6.1 Notificaciones de rutinas asignadas | 98 |
| 102–109 | 1.6.2 Notificaciones de logros | 56 |
| 110–116 | 1.6.3 Consulta del historial de notificaciones | 40 |
| 117–124 | 1.7.1 Registro y consulta del historial de visitas | 85 |
| 125–132 | 1.7.2 Consulta del historial de rutinas | 59 |
| 133–141 | 1.7.3 Registro y consulta de mediciones físicas | 135 |
| 142–151 | 1.7.4 Seguimiento de cambios en los pesos de entrenamiento | 123 |
| 152–160 | 1.8.1 Estadísticas de progreso físico | 65 |
| 161–163 | Etapa 2: aislamiento, registro y persistencia de usuarios | 18 |
| **Total** | | **1530** |

La sección 35 incluye una comprobación que lee una copia temporal del
`rutinas.json` real; si ese archivo no existe, se omite y el total es 1529.

Las secciones 161–163 usan `UsuarioController` con usuarios ficticios en una carpeta única de `%TEMP%`, fuera de
OneDrive. Antes de escribir comprueban que la carpeta no sea la real y que el repositorio la utilice. De los datos
reales solo leen los nombres y las huellas de los archivos, para confirmar que no cambian.

Las secciones 152–160 siembran el ejemplo aprobado de mediciones opcionales (peso 85, 83, 82 y 81 kg con cintura
ausente, 92, 90 y ausente), con IDs que no siguen el orden cronológico, dos mediciones del mismo día, una registrada
mucho después de medirse, indicadores nunca medidos o medidos una sola vez y valores extremos. El desempate por ID no se
prueba con un solo usuario, porque `MedicionController` impide dos mediciones suyas con la misma fecha y hora.

Las secciones 142–151 siembran rutinas que repiten identificadores locales de ejercicios y el nombre
"Press de banca", una rutina eliminada y asignaciones activas, finalizadas, programadas, ajenas, de una rutina
inexistente y de un usuario nacido durante su asignación, porque `AsignarRutina` no acepta fechas pasadas.
También siembran registros con fechas de registro controladas, porque `RegistrarPesoEntrenamiento` siempre usa
la hora actual. La sección 146 renombra, elimina y vuelve a crear ejercicios con `ModificarRutina` y elimina
lógicamente una rutina con `EliminarRutina`, siempre en carpetas temporales.

Las secciones 133–141 siembran mediciones con fechas de registro controladas, porque `RegistrarMedicion`
siempre usa la hora actual: una medición registrada después que las demás, pero medida antes, y dos
mediciones de usuarios distintos en el mismo instante. Desde el PBI 1.7.3, `TipoNotificacion` tiene cuatro
valores: la comprobación de la sección 94 verifica exactamente `RutinaAsignada = 0`, `MetaCumplida = 1`,
`InsigniaLogro = 2` y `MedicionRegistrada = 3`, y la de la sección 102 exige exactamente esos cuatro nombres en orden.

Las secciones 125–132 siembran entrenadores, rutinas y asignaciones con fechas de asignación controladas,
rutinas modificadas antes, después y en el mismo instante de la asignación, una rutina eliminada y
referencias a una rutina y un entrenador inexistentes.

Las secciones 117–124 siembran visitas pasadas, abiertas, futuras y que cruzan la medianoche, porque
`RegistrarEntrada` siempre usa la hora actual. Ninguna comprobación depende de que transcurra un tiempo
mínimo entre dos llamadas a `DateTime.Now`.

Las secciones 110–116 siembran un historial con notificaciones a las 00:00, al mediodía y en el último
instante representable de un día, y comprueban con huellas, fechas de modificación y la lista de archivos
que ninguna consulta escribe.

Desde el PBI 1.6.2, `TipoNotificacion` tiene tres valores: la comprobación de la sección 94
que exigía un único valor ahora verifica exactamente `RutinaAsignada = 0`, `MetaCumplida = 1`
e `InsigniaLogro = 2`. Las secciones 102–109 siembran metas cumplidas en el pasado para la
sincronización retroactiva y provocan el error inesperado con un identificador máximo, como la 101.

Las secciones 94–101 siembran asignaciones finalizadas y asignaciones de una rutina inexistente,
porque `AsignarRutina` no acepta fechas pasadas. El error inesperado de la sección 101 se provoca
con una notificación de identificador máximo, que agota la numeración.

Las secciones 78–85 siembran metas cumplidas en el pasado para probar la asignación
retroactiva, el orden de la evidencia y la insignia "Antes de tiempo".
Las secciones 86–93 siembran metas vencidas, porque `RegistrarMeta` no acepta fechas límite pasadas.

Desde el PBI 1.5.3 el catálogo tiene ocho insignias. En las secciones 78 y 80 se adaptaron
5 comprobaciones (7 ejecuciones) para que se refieran solo a las insignias por logros;
sus resultados esperados no cambiaron.

Las secciones 70–77 usan usuarios ficticios. Las metas vencidas o que vencen hoy
se siembran en el JSON temporal, porque `RegistrarMeta` solo acepta fechas límite futuras.

Desde el PBI 1.4.3, `ClaseController` recibe un `EntrenadorController`. Las secciones
48–62 lo crean con `NuevoClaseController`, que usa un controlador de entrenadores vacío;
sus comprobaciones y resultados esperados no cambiaron.

## Pendientes conocidos

- La concurrencia entre asignaciones y eliminaciones de rutinas
  (varias sesiones a la vez) deberá revisarse durante la migración a Blazor.
  Hoy `EliminarRutina` vuelve a verificar las asignaciones justo antes de guardar,
  pero no hay bloqueo entre sesiones simultáneas.
- Lo mismo ocurre con el registro de clases: los nombres duplicados y el siguiente
  identificador se calculan con los datos en memoria de cada sesión, por lo que dos
  sesiones simultáneas podrían registrar el mismo nombre o el mismo ID.
- Las consultas de clases trabajan con los datos cargados al crear el controlador,
  por lo que no reflejan cambios hechos por otra sesión.
- La asignación de instructores verifica los conflictos de horario con los datos en
  memoria; dos sesiones simultáneas podrían asignar el mismo instructor a clases superpuestas.
- Las clases inactivas no cuentan en los conflictos de horario: una futura reactivación
  de clases deberá validar de nuevo la disponibilidad del instructor.
- No se conserva un historial de instructores anteriores; solo el actual y su fecha.
- Las metas personales tampoco conservan un historial de avances; solo el valor actual
  y la fecha de la última actualización.
- Los duplicados y el siguiente identificador de las metas se calculan con los datos en
  memoria; la concurrencia entre sesiones deberá revisarse durante la migración a Blazor.
- Las insignias no se asignan solas: durante la migración a Blazor habrá que invocar
  `EvaluarInsignias` después de actualizar una meta y reintentar si falla el guardado
  (la evaluación es retroactiva y no duplica insignias).
- Una meta vence sin que el usuario haga nada: en Blazor habrá que invocar
  `EvaluarInsigniasIncumplimiento` al iniciar sesión o mediante una tarea diaria.
  La fecha de obtención es el momento en que se cumplió la condición (el día siguiente
  a la fecha límite), no el momento en que se guardó la asignación.
- Las metas triviales (por ejemplo, de 0 a 0,01) también otorgan insignias.
- Las insignias y sus identificadores se calculan con los datos en memoria; la concurrencia
  entre sesiones deberá revisarse durante la migración a Blazor.
- Un `insignias_usuarios.json` con duplicados impide cargar las insignias aunque exista un
  respaldo válido, porque `RepositorioJson` solo usa el respaldo cuando el archivo no puede leerse.
- Las notificaciones no se generan solas: en Blazor habrá que asignar las rutinas mediante
  `NotificadorRutinas.AsignarRutina` e invocar `SincronizarNotificaciones` al iniciar sesión.
  Si `AsignarRutina` lanza un error inesperado al notificar, la asignación ya quedó guardada:
  la interfaz no debe tratarlo como una asignación fallida ni repetirla.
- La primera sincronización generará notificaciones retroactivas de las asignaciones
  anteriores al PBI 1.6.1, con su fecha original.
- La sincronización con asignaciones recuperadas del respaldo presupone que el respaldo es válido
  y que las asignaciones no se modifican ni se eliminan; deberá revisarse si se agregan esas operaciones.
- Una notificación pendiente usa el nombre que tenga la rutina al sincronizar; una ya guardada
  conserva su texto original.
- El identificador del usuario que reciben las notificaciones no sustituye la autenticación ni
  la autorización de Blazor. Los identificadores y duplicados se calculan con los datos en memoria
  (concurrencia pendiente), las notificaciones antiguas no se depuran y un `notificaciones.json`
  con duplicados impide recurrir al respaldo.
- Las notificaciones de logros tampoco se generan solas: en Blazor habrá que actualizar las metas
  mediante `NotificadorLogros.ActualizarProgreso` e invocar `NotificadorLogros.SincronizarNotificaciones`
  al iniciar sesión. Un error inesperado en `ActualizarProgreso` indica que la meta ya se guardó.
  No hay transacción conjunta entre metas, insignias y notificaciones: lo pendiente se recupera
  sincronizando, que es idempotente aunque antes del error se hayan guardado insignias.
- Las metas cumplidas y las insignias de un respaldo se notifican, porque se presupone que el respaldo
  es válido, que una meta cumplida es definitiva y que no se eliminan metas ni insignias.
- Solo se notifican las insignias por logros; las de incumplimiento quedan fuera del PBI 1.6.2.
- El historial de notificaciones (PBI 1.6.3) queda listo para una página de Blazor: consulta con
  `ObtenerNotificacionesUsuario` y sus filtros, mensaje según `TieneNotificaciones`, detalle con
  `ObtenerNotificacion` (no marca como leída) y lectura explícita con `MarcarComoLeida`.
  El identificador del usuario debe obtenerse de la identidad autenticada; verificar el propietario
  no sustituye la autenticación ni la autorización. Las fechas se comparan por los días almacenados,
  sin conversiones de zona horaria, y no hay paginación. Al agregar un tipo de notificación hay que
  agregar su texto en `NotificacionController.NombreTipo`; la sección 115 falla si se omite.
- Las notificaciones de actividad física se agregarán cuando exista su módulo, con un valor nuevo
  al final de `TipoNotificacion` y un notificador que use `NotificacionController.Registrar`.
- Las notificaciones de insignias por incumplimiento y mensualidades quedan para sus PBI:
  se agregará un valor al final de `TipoNotificacion` y un notificador que use `NotificacionController.Registrar`.
- El historial de visitas (PBI 1.7.1) queda listo para Blazor: elegir el usuario, ofrecer
  `RegistrarEntrada` o `RegistrarSalida` según `ObtenerVisitaEnCurso`, consultar con `ObtenerVisitas`
  y elegir el mensaje según `HayVisitasRegistradas`. Registrar visitas, indicar la hora de salida
  manualmente y consultar el historial de otros usuarios deberán restringirse al personal autorizado.
  No hay duración máxima: una visita olvidada sigue en curso hasta registrar su salida.
  Solo se verifica que el usuario exista; el estado de la cuenta y las mensualidades quedan para sus PBI.
  `UsuarioController` no indica si sus datos vienen del respaldo, limitación que deberá revisarse.
  Un `visitas.json` con identificadores repetidos o visitas superpuestas impide cargar las visitas
  aunque exista un respaldo válido. Dos sesiones simultáneas podrían registrar dos entradas abiertas
  del mismo usuario, lo que bloquearía la siguiente carga (concurrencia pendiente). Sin paginación
  ni conversiones de zona horaria; las estadísticas de asistencia quedan para su PBI.
- El historial de rutinas (PBI 1.7.2) queda listo para Blazor mediante `HistorialRutinasController`, de solo
  lectura: `ObtenerHistorial` con filtros por usuario, fecha de asignación y estado, `ObtenerEntrada`,
  `ObtenerEjercicios` y el mensaje según `HayAsignaciones`. Un usuario común solo debe ver su propio historial;
  la consulta general queda para el personal autorizado. No hay versiones históricas de las rutinas: los
  ejercicios son los actuales y `RutinaModificadaDespuesDeAsignar` solo refleja las fechas disponibles, que pueden
  verse afectadas por respaldos antiguos o cambios del reloj. Los nombres de rutinas y entrenadores son los actuales.
  `Finalizada` indica que terminó el período, no que el usuario completó los entrenamientos.
  `DatosRecuperadosDelRespaldo` advierte la procedencia de los datos, pero no su consistencia entre archivos.
- Las mediciones físicas (PBI 1.7.3) quedan listas para Blazor: registrar mediante
  `NotificadorMediciones.RegistrarMedicion`, consultar con `ObtenerMediciones` y sus filtros, elegir el mensaje
  según `HayMediciones` e invocar `NotificadorMediciones.SincronizarNotificaciones` al iniciar sesión. Si la
  notificación queda pendiente, la medición ya se guardó y no debe registrarse de nuevo. La interfaz debe conservar
  la fecha de la medición en los reintentos y deshabilitar el botón mientras se procesa: el rechazo de duplicados
  solo detecta la misma fecha y hora exacta. Los datos corporales son sensibles: un usuario común solo debe ver los
  suyos y el registro y la consulta general quedan para el personal autorizado. Las mediciones no se modifican ni
  se eliminan (corrección pendiente, con trazabilidad), no actualizan el perfil del usuario ni sus metas y el IMC
  no se clasifica. Con mediciones del respaldo las consultas funcionan, pero el registro y la sincronización de
  notificaciones quedan bloqueados. Un archivo con identificadores repetidos o dos mediciones de un usuario en el
  mismo instante impide cargarlo aunque exista un respaldo válido. Concurrencia, zonas horarias y paginación pendientes.
- Los pesos de entrenamiento (PBI 1.7.4) quedan listos para Blazor mediante `RegistroPesoEntrenamientoController`:
  elegir una asignación del usuario y un ejercicio de su rutina (`HistorialRutinasController.ObtenerEjercicios`),
  registrar cada grupo de series con `RegistrarPesoEntrenamiento`, consultar con `ObtenerRegistros` y mostrar la
  tabla o gráfica con `ObtenerEvolucion`. Un ejercicio se identifica por su rutina y su ID local, nunca por su nombre;
  el nombre guardado es el del momento del registro. Se admiten registros idénticos, por lo que la interfaz debe
  deshabilitar el botón mientras se procesa, mostrar lo guardado y consultar el historial antes de repetir una
  operación de resultado incierto; esto no garantiza idempotencia y un duplicado guardado todavía no se puede
  corregir. No se registran pesos de rutinas eliminadas, de ejercicios que ya no están en la rutina ni fuera del
  período de la asignación, y el registro se bloquea si las rutinas, las asignaciones o los propios registros
  proceden de un respaldo. Sin libras, cargas negativas de ejercicios asistidos, estadísticas, récords ni catálogo
  de ejercicios; la evolución entre rutinas distintas queda para el catálogo del proyecto #2. Concurrencia, zonas
  horarias y paginación pendientes.
- Las estadísticas de progreso físico (PBI 1.8.1) quedan listas para Blazor mediante `EstadisticasProgresoController`,
  de solo lectura: `ObtenerEstadisticas` devuelve los nueve indicadores con valor inicial, final, diferencia y cantidad
  de valores, y `ObtenerEvolucion` alimenta la gráfica con un punto por medición, incluidos los nulos. La interfaz debe
  usar el usuario autenticado, calcular los períodos de 7, 30 o 90 días con `desde` y `hasta`, distinguir el historial
  vacío del período sin coincidencias con `MedicionController.HayMediciones`, mostrar `MensajeDatosInsuficientes`
  cuando la diferencia es null y `MensajeDatosDeRespaldo` si los datos proceden de un respaldo. La diferencia de grasa
  se expresa en puntos porcentuales y la del IMC usa valores ya redondeados. Sin clasificaciones, diagnósticos,
  predicciones ni estadísticas de otros módulos; formularios y gráficas pendientes.
- Si una prueba se interrumpe antes de terminar, su carpeta en `datos-prueba` no se borra.
  Con el proyecto dentro de OneDrive, `File.Replace` puede fallar de forma ocasional
  por un bloqueo del archivo; basta con volver a ejecutar.
- El orden de las consultas de rutinas y clases usa la cultura del equipo
  (`CurrentCultureIgnoreCase`); las pruebas usan nombres cuyo orden no depende de ella.

Las comprobaciones de usuarios (PBI 1.1.x) cubren lo principal; las validaciones campo por campo se harán con MSTest.

## Cómo ejecutarlas

Desde la carpeta raíz del repositorio:

```
dotnet build Pruebas\PruebasConsola -nologo -v q
dotnet run --project Pruebas\PruebasConsola --no-build
```

La última línea muestra `Resultado: X aprobadas, Y fallidas.`
El código de salida es 0 solo si todas pasan.

## Datos

- Cada ejecución crea una carpeta nueva en `bin\...\datos-prueba\<guid>` y la borra al terminar.
  La carpeta `bin` está excluida de Git.
- Nunca escriben en `%LocalAppData%\Buddy`.
- Las secciones 161–163 crean su carpeta en `%TEMP%\BuddyPruebas-<guid>` y borran solo esa carpeta. Si la ejecución
  se interrumpe, puede quedar sin borrar; contiene únicamente datos ficticios.
- **Excepciones de solo lectura:** la sección 10 lee los usuarios reales y la sección 35 copia el `rutinas.json` real
  a la carpeta de prueba. No modifican los originales. Si no hay usuarios reales, se omiten 3 comprobaciones de la sección 10.
- Las futuras pruebas de MSTest deberán ser completamente independientes de los datos reales: no los leerán ni los
  copiarán, y usarán siempre los constructores que reciben un repositorio con una carpeta temporal.

## Cobertura de código

Desde la carpeta raíz del repositorio:

```
powershell -ExecutionPolicy Bypass -File Pruebas\MedirCobertura.ps1
```

El script compila, ejecuta `PruebasConsola.exe` con `Microsoft.CodeCoverage.Console.exe` (incluido en Visual Studio)
y la configuración de `Pruebas\configuracion-cobertura.xml`, que mide solo `Buddy.Core.dll` y excluye el código
generado por el compilador. Si las comprobaciones no terminan con 0 fallidas, descarta la medición. Muestra la
cobertura de líneas de cada controlador y tres cifras globales, calculadas sumando líneas y no promediando
porcentajes. Los resultados quedan en `TestResults\cobertura` (excluida de Git); el archivo `.coverage` puede abrirse
en Visual Studio con *Importar resultados* en la ventana de resultados de la cobertura de código.

Medición inicial (10/12/2026, 1530 aprobadas y 0 fallidas):

| Ámbito | Líneas cubiertas | Líneas totales | Cobertura |
|---|---:|---:|---:|
| `Buddy.Core` completo | 3091 | 3389 | 91,21 % |
| Carpeta `Controllers` | 2062 | 2154 | 95,73 % |
| Los 13 `*Controller.cs` | 1766 | 1854 | 95,25 % |

Es un diagnóstico, no la cifra oficial del requisito del 60 %, que se obtendrá con MSTest. Incluye las líneas que
solo se ejecutan al preparar datos, y depende de los datos reales en las secciones 10 y 35. Los constructores de
conveniencia que usan la carpeta real no se ejecutan en las pruebas, por lo que aparecen sin cubrir.

## Origen

El proyecto original estaba en una carpeta temporal que el sistema borró.
Se reconstruyó desde el historial de la sesión de desarrollo aplicando,
en orden, las mismas escrituras y ediciones. Volvió a dar 212 de 212.
