# Historia 052: El disco de un camino toma su tamaño de los datos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A5)
> **Estado**: Bloqueada (054)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `RoadShapePieces.cs:18` fija en el código cuánto sobresale el disco de un camino (`DiscOverRoad = 1.6`), que es aspecto.
**Qué hace**: pasa a los datos de las herramientas con el mismo valor.
**Especificación**: N/A (mismo aspecto) · **ADR**: ADR-0007 (aprobado) · **Ensamblado**: Content y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H052-1: un test, escrito antes, comprueba que el disco usa el valor de los datos y que menos de 1 se rechaza al arrancar.
- [ ] CA-H052-2: `DiscSides` se queda en el código con el comentario de que es un valor técnico del dibujo.
- [ ] CA-H052-3: los datos tienen su migración; `Presentation.Tests` y las lentas de `Content` en verde.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/PlanViewParameters.cs
- src/Content/PlanViewFields.cs
- src/Presentation/Tools/RoadShapePieces.cs

Si la migración pide además `DrawingToolBinding.cs`, son 6: sigue dentro del límite de `CLAUDE.md` y la ficha lo anota.

## Fuera de alcance
Otros números del dibujo.

## Dependencias
Depende de: 054 (agrupa `DrawingToolParameters`).

## Evidencias
**Exigido**: test de los datos.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
