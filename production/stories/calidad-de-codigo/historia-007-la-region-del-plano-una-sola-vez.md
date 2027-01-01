# Historia 007: La región del plano se declara y se espera en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: comprobar si ha llegado la región pedida está tres veces con dos algoritmos: `DitchPlanController.cs:205` (búsqueda binaria), `TerrainPlanController.cs:221` y `RoadPlanController.cs:195` (recorrido).
**Qué hace**: `PlanRegion` guarda la región pedida y la servida y responde si ya ha llegado. Los tres controladores la usan por composición.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 y ADR-0011 (aprobados) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H007-1: `PlanRegion` tiene tests propios, escritos antes: sin región pedida, región servida entera, le falta un trozo, trozos de sobra y región vacía.
- [ ] CA-H007-2: los tres controladores no guardan `_region` ni `_servedRegion` ni recorren trozos por su cuenta.
- [ ] CA-H007-3: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones.
- [ ] CA-H007-4: un fotograma sin cambios no reserva memoria nueva en `PlanRegion`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Presentation/Tools/PlanRegion.cs (nuevo)
- src/Presentation/Tools/DitchPlanController.cs
- src/Presentation/Tools/TerrainPlanController.cs
- src/Presentation/Tools/RoadPlanController.cs

## Fuera de alcance
La pregunta al evaluador (008) y la confirmación (009 y 010).

## Dependencias
Ninguna de esta épica. No comparte archivos con las 162, 162-2 ni 090 de herramientas. En serie con acequias 014, 031 y 035 y herramientas 115, que tocan estos controladores.

## Evidencias
**Exigido**: test de `PlanRegion` y los existentes en verde antes y después.
**Fallo inicial** (lo rellena /dev-story; el de `PlanRegion`, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
