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
| `Controllers/` | Una clase de pruebas por controlador, por ejemplo `UsuarioControllerTests` |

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

## Moq

Se usa solo con las interfaces que ya existen en `Buddy.Core`:

- `ICuentasRegistradas`: simula las cuentas de entrenadores en `UsuarioController` y comprueba con
  `Verify` qué consultas realiza el controlador.
- `IAsignacionesRutina`: se utilizará en las pruebas de `RutinaController`.

Los repositorios no tienen interfaz, por lo que las pruebas de controladores usan repositorios reales
en carpetas temporales (pruebas de integración).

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

| Fecha | Pruebas | `UsuarioController` | 13 controladores | `Buddy.Core` |
|---|---:|---:|---:|---:|
| 10/12/2026 | 63 | 142 / 145 (97,93 %) | 142 / 1854 (7,66 %) | 282 / 3389 (8,32 %) |
