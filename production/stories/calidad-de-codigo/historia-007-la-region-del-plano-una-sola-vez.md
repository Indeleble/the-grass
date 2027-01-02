# Historia 007: La región del plano se declara y se espera en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: sesion/r1351-calidad-007
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: comprobar si ha llegado la región pedida está tres veces con dos algoritmos: `DitchPlanController.cs:205` (búsqueda binaria), `TerrainPlanController.cs:221` y `RoadPlanController.cs:195` (recorrido).
**Qué hace**: `PlanRegion` guarda la región pedida y la servida y responde si ya ha llegado. Los tres controladores la usan por composición.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 y ADR-0011 (aprobados) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H007-1: `PlanRegion` tiene tests propios, escritos antes: sin región pedida, región servida entera, le falta un trozo, trozos de sobra y región vacía. — `PlanRegionTests`
- [x] CA-H007-2: los tres controladores no guardan `_region` ni `_servedRegion` ni recorren trozos por su cuenta. — Grep: ningún `_region` ni `_servedRegion` en los tres controladores
- [x] CA-H007-3: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones. — `Presentation.Tests` sin cambiar ninguna aserción
- [x] CA-H007-4: un fotograma sin cambios no reserva memoria nueva en `PlanRegion`. — `PlanRegionTests.AFrameWithNothingNew_AllocatesNothing`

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
**Fallo inicial** (`dotnet test tests/Presentation.Tests -m:1`, con `PlanRegion` de firmas vacías): los 7 tests de `PlanRegionTests` que esperan que la región llegue fallan con `Assert.True() Failure / Expected: True / Actual: False` (y `AFrameWithNothingNew_AllocatesNothing` con `Expected: 100 / Actual: 0`). Los demás tests del proyecto pasaban (4222), salvo `DitchFieldTimeTests` y `DitchAxisFieldTimeTests`, dos medidas de tiempo que ya fallaban sin tocar código (medianas 8,18 y 4,42 ms).
**Verde final** (`dotnet test tests/Presentation.Tests -m:1` tras el refactor): 4229 pasan; fallan solo las dos medidas de tiempo de acequias que ya fallaban antes. Tras renombrar el campo, los 410 tests de controladores, feeds, fantasma y `PlanRegion` pasan. La batería rápida de la solución se pasa al final de la cadena (ver historia 008).

**Deuda**: `comprobar-deuda.ps1` solo avisa de TD-513 (CARPETA, `OrderTracker`): su disparador (órdenes de una partida cargada) no se cumple aquí.

**Decisiones propias**: `PlanRegion` es `internal`; caminos pregunta `Covers(_capture.Region)` en vez de guardar lo pedido, como hacía antes.

## Revisión de código
Autorrevisión de la sesión (2027-01-01), commits `1b498414c..b907f5a47`; la independiente queda pendiente, antes de integrar.
- Sin defectos. La búsqueda binaria de acequias y el recorrido doble de terreno y caminos dan lo mismo con regiones ordenadas; queda el recorrido, que no reserva memoria.
- Una región publicada `default` sigue contando como vacía, en un solo sitio.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
