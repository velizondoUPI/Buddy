# Carga inicial de Buddy V2

Archivos CSV con datos ficticios para la carga inicial desde **Administración → Carga inicial** en Buddy.Web.

| Archivo | Registros |
|---|---|
| `socios.csv` | 40 socios (quedan sin cuenta de acceso) |
| `entrenadores.csv` | 40 entrenadores: 30 entrenadores personales y 10 instructores de clases grupales |
| `rutinas.csv` | 40 rutinas distintas, creadas por los entrenadores personales |
| `ejercicios_rutinas.csv` | 328 ejercicios de esas rutinas, unidos por la columna `clave_rutina` |

## Orden de importación

1. Socios: `socios.csv`.
2. Entrenadores: `entrenadores.csv`, con la contraseña inicial que defina el administrador. Los archivos no contienen contraseñas.
3. Rutinas: `rutinas.csv` junto con `ejercicios_rutinas.csv`. Requiere que los entrenadores ya estén importados y que los
   ejercicios del catálogo inicial estén activos.

Los registros existentes no se modifican: si un archivo se importa dos veces, la segunda vez todas las filas se rechazan
como duplicadas.
