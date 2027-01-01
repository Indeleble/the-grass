# Historia 028: Quien carga el mundo va con la sesión

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1i)
> **Estado**: Bloqueada (027)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `LoadResult` lleva dentro el mundo cargado, que es de `Loop`, y `Loop` usa los contratos de `Saving`: círculo.
**Qué hace**: `LoadResult` (con `LoadStatus`), `WorldLoader` y la lectura con resultado de `FormatVersionCheck` pasan a `Session`. En `Saving` queda `ThrowIfStateVersionsDiffer`, que usa `StateSectionSet`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0012, ADR-0025 y ADR-0029 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H028-1: el cruce `Saving → Loop` no existe y se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H028-2: los estados de una carga y sus textos de detalle son los mismos en cada caso: versión nueva, versión vieja, archivo dañado, contenido que falta, mods distintos y datos distintos.
- [ ] CA-H028-3: sin cambio de comportamiento: batería rápida y lentas de `Saving` y `Session` en verde antes y después, sin tocar aserciones (solo `using` y nombres de clase); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H028-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- Session/LoadResult.cs (viene de `Saving/`)
- Session/WorldLoader.cs (viene de `Saving/`)
- Session/SaveFileOpening.cs (nuevo: la lectura que devuelve `LoadResult`)
- Saving/FormatVersionCheck.cs
- Session/SessionLoad.cs (solo si le sobra un `using`)

## Fuera de alcance
Cambiar mensajes o versiones.

## Dependencias
Depende de: 027. En serie con montaje 049.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
