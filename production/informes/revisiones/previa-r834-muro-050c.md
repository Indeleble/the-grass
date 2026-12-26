# Revisión previa: r834-muro-050c (terraformación 050c)

Revisor: `r835-previa-r834`, solo lectura. Diff `main...sesion/r834-muro-050c` hasta `bee23695`. Tercera pasada, 2026-12-26.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

El hallazgo y la deuda son lo mismo (H3): se cierra borrando dos líneas.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre el worktree de la rama: sin hallazgos. `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA. De carpeta: TD-459, 505, 509 y 510 cerradas u obsoletas; TD-503 y 511 son de acopios, que la rama no toca (disparador sin cumplir).
- `git merge-tree` con `main` (ya con vegetación 028): sin conflictos; no comparten archivos.
- Sin `dotnet`, como pide el encargo. De la ficha, sin repetir: 12.339 rápidas en verde (1 omitida), 13 lentas de `Terraforming`, formato limpio y hash del día 1 sin cambios. No consta que se compilara después de `bee23695`; lo cubre la batería al integrar.

## H1 · Menor · Cerrado
Línea más corta que sus celdas. Arreglado en `7c3286d0` (test) y `4763b7c3` (código); detalle comprobado en la segunda pasada.

## H2 · Menor · Cerrado
`using` sin uso en `WorkOrdersSavingTests.cs`. `bee23695` borra esa única línea; el archivo no usa ningún tipo ni extensión de `MapGeneration`.

## Hallazgos abiertos
### H3 · Menor · Dos `using` sin uso en el archivo de tests nuevo
`tests/Simulation.Tests/World/Terraforming/WallPublishedLineTests.cs:1` y `:9`.
- **Qué:** `using System;` y `using TheGrass.Simulation.MapGeneration;`. El archivo no nombra ningún tipo de esos espacios de nombres (`int.MinValue` usa el alias del lenguaje) y `MapGeneration` no declara métodos de extensión. Se me pasó en las dos pasadas anteriores.
- **Consecuencia:** ninguna al ejecutar; es código muerto, que «Antes de integrar, todo lo solucionable» no deja pasar. Build y formato no lo detectan.
- **Arreglo:** borrar las dos líneas, en un commit aparte y sin test nuevo. Comprobado por inspección, sin compilar: conviene compilar `tests/Simulation.Tests` al hacerlo.

## Lo comprobado, sin defectos
La primera pasada (hasta `3e0f99fd`) revisó reparto, huecos y demoliciones, orden de secciones, versiones del comando y del guardado, hash, publicación, TDD y alcance: sin más defectos. Desde `02af785e` solo cambia la línea de H2. La rama no añade otros `using` en archivos que ya existían.

## Para la principal
- Tras H3 basta repasar esas dos líneas.
- Al integrar, la fila 050c de la épica pasa a `Implementada`; la 088d4 deja de esperar por ella.
- No pide soak propio: el hash del día 1 12:00 no cambia según la ficha (`85950f9b58720786`) y SimCli no confirma encargos.
- Fuera de la rama: los `using` sin uso no hacen fallar la compilación (H2 y H3 pasaron en verde). Vigilarlo con un script o con el analizador (IDE0005) sería una tarea aparte.
