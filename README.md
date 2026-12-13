# Buddy V2 - Sistema de gestión de gimnasios

Proyecto universitario desarrollado para el curso de Técnicas de Programación.

## Descripción

Buddy es un sistema de administración de gimnasios que permite gestionar socios, entrenadores, rutinas, clases grupales, pagos y seguimiento del progreso físico.

La versión 2.0 incorpora una interfaz web desarrollada con Blazor, conservando la aplicación original de Windows Forms.

## Desarrollador

- Vinicio Antonio Elizondo Pérez

## Tecnologías utilizadas

- C#
- .NET 10
- ASP.NET Core Blazor
- Windows Forms
- JSON
- MSTest
- Moq
- Sonar Analyzer
- Git y GitHub
- Trello

## Funcionalidades principales

- Autenticación y control de acceso por roles.
- Administración de usuarios y entrenadores.
- Creación y asignación de rutinas.
- Gestión de clases grupales.
- Registro de cargas de entrenamiento.
- Seguimiento de mediciones físicas y metas personales.
- Estadísticas de progreso.
- Insignias y notificaciones.
- Control de mensualidades e historial de pagos.
- Generación de comprobantes de pago.
- Reportes financieros y operativos.
- Carga masiva de socios, entrenadores, rutinas y ejercicios mediante CSV.

## Estructura del proyecto

| Proyecto o carpeta | Descripción |
|---|---|
| Buddy | Aplicación original de Windows Forms. |
| Buddy.Core | Modelos, controladores, servicios y persistencia de datos. |
| Buddy.Web | Aplicación web desarrollada con Blazor. |
| Buddy.Tests | Pruebas automatizadas con MSTest. |
| Pruebas | Pruebas de consola y herramientas de cobertura. |
| Documentacion | Documentación y archivos de carga inicial. |

## Requisitos de ejecución

- Visual Studio compatible con .NET 10.
- SDK de .NET 10.
- Navegador web.

## Cómo ejecutar el proyecto

1. Clonar o descargar el repositorio.
2. Abrir el archivo Buddy.slnx en Visual Studio.
3. Establecer Buddy.Web como proyecto de inicio.
4. Ejecutar la aplicación mediante F5.
5. Configurar la cuenta de administrador si es la primera ejecución.
6. Iniciar sesión y utilizar las funcionalidades disponibles.

## Carga inicial de datos

Los archivos CSV se encuentran en la carpeta Documentacion/CargaInicial.

Desde el módulo Administración > Carga inicial se pueden importar:

- 40 socios.
- 40 entrenadores.
- 40 rutinas con sus respectivos ejercicios.

La aplicación valida los datos, identifica duplicados y presenta un resumen de los registros importados y rechazados.

## Testing y calidad de código

El proyecto incorpora pruebas automatizadas para verificar el funcionamiento de los controladores y la lógica de negocio.

Para ejecutar las pruebas, utilizar el Explorador de pruebas de Visual Studio o el siguiente comando:

    dotnet test Buddy.Tests/Buddy.Tests.csproj

Se utiliza Sonar Analyzer para identificar problemas de calidad y aplicar buenas prácticas de programación.

## Gestión del proyecto

La planificación y el seguimiento de las actividades se realizan mediante Trello. El control de versiones se gestiona mediante Git y GitHub.

## Documentación

La documentación del proyecto se encuentra en la carpeta Documentacion.

## Repositorio

https://github.com/velizondoUPI/Buddy

## Propósito académico

Buddy V2 fue desarrollado como parte del curso de Técnicas de Programación durante el año 2026, aplicando principios de programación orientada a objetos, patrones de diseño, buenas prácticas, pruebas automatizadas y control de versiones.