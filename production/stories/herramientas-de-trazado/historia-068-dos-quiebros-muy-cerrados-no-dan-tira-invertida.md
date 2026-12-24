# Historia 068: Dos quiebros muy cerrados en un tramo corto no dan una tira invertida

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2026-12-24, sesión r759: 1 archivo de producción, 2 como mucho; el primer paso sigue siendo reproducir el caso mínimo, ver «Premisa a verificar»)
> **Capa**: Simulación (piezas del plano)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Origen**: la sesión r505 (arreglo de la previa de 066/067), al exigir contornos simples en los generadores de la 038 y la 039, encontró un defecto **anterior a las historias 066 y 067**: dos quiebros muy cerrados en un tramo corto dan una tira invertida («Strip …904/1 is not anticlockwise») y quiebros solapados, también en trazos sin cruce propio: 14 de 277 y 7 de 279 trazos de los generadores. Caso mínimo (mm): `(100000,100000)→(120000,100000)→(106000,110000)→(126000,110000)`.
**Qué hace**: dos quiebros consecutivos muy cerrados en un tramo corto no producen una tira invertida ni quiebros que se pisan.
**Decisión del usuario (2026-12-24): «Curvas más cerradas»** (`interfaz/herramientas-de-trazado`, regla 11, «Dos quiebros muy juntos»): en vez de rechazar el plano, las dos curvas se cierran más, repartiéndose el tramo, sin bajar del radio mínimo del tipo; si ni así caben, vale lo que ya dice la especificación. Contado en el código: el redondeo usa ya el radio mínimo (`StraightStroke.FilletOf` y `Fillet.Round`), así que hoy no hay margen: las dos curvas que no caben se descartan (`DropOverlapping`), los quiebros quedan como se dibujaron y el evaluador rechaza por radio mínimo. Esta historia no cambia el redondeo; solo arregla las piezas de ese plano rechazado.
[PREGUNTA] (especificación, Preguntas abiertas, 21): ¿pueden las curvas bajar del radio mínimo del tipo en este caso, y hasta qué valor? Si sí, es otra cuenta de archivos (al menos `StraightStroke.cs`, `Biarc.cs`, `RoadPlanLimits.cs` y el valor en `data/`) y va en historia aparte.
**Premisa a verificar (lección de la 060)**: antes de escribir nada, un test con el caso mínimo debe reproducir el fallo en `main`. Si ya no falla, la ficha se descarta con el motivo escrito.

## Criterios de aceptación
- [ ] CA-H068-1: el caso mínimo da piezas con contorno simple y antihorario, nunca una tira invertida: si los cortes de los dos quiebros no caben en la tira, se corta a escuadra entre ellos, como hace `CutWhereItPassesBesideItself`; el plano sigue siendo No construible con los motivos que dé hoy el evaluador, sin motivo nuevo (test sin Godot; fallo inicial: «Strip … is not anticlockwise»).
- [ ] CA-H068-2: los generadores de la 038 y la 039 exigen contornos simples a todos los trazos (se elimina la excepción que hoy los deja pasar) y pasan.
- [ ] CA-H068-3: los planos construibles de los tests de 038/039/040/057/066/067 no cambian; hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).
- [ ] CA-H068-4: en el trazado recto, dos quiebros cuyas curvas de radio mínimo no caben en el tramo que comparten siguen sin arco por debajo del radio mínimo, y el plano es No construible por `min_radius` (test sin Godot sobre `StraightStroke.Round` y el evaluador; fija lo que hay: no pide código).

## Archivos
Producción, contada contra `main` en `9b27c417`:
- `src/Simulation/Roads/RoadPlanPieces.cs`: `AddStrip` y `SplitsOf` toman los cortes de cada quiebro por separado, sin comprobar que quepan en la parte.
- `src/Simulation/Roads/RoadPlanEvaluator.cs`, solo si el caso mínimo se evalúa hoy como construible. Lo reclama `r691-079b`: en ese caso la historia espera a que se integre o a que suelte el archivo.

**Lo que falla hoy**: lo dice el propio test, `tests/Simulation.Tests/Roads/RoadPlanPiecesTests.cs:633-636`: a los generadores no se les exigen contornos simples porque dos quiebros cerrados en una línea corta ya se pisan.

## Fuera de alcance
El cruce de un trazo consigo mismo (066) y las piezas con anillo (067).

## Dependencias
- Depende de: 066 y 067 integradas (los generadores).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
