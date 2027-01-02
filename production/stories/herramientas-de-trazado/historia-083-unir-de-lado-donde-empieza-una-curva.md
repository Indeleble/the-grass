# Historia 083: Unir de lado justo donde empieza una curva cerrada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (comprobado el 2027-01-02: `r863-herr-079` está en `main` desde el 2026-12-26, `f3625e1a0`). El primer paso es la medida (CA-H083-1): nadie ha ejecutado aún el test omitido, que sigue con su `Skip`. En serie con la 056: `r1021-056`, aparcada y sin integrar, cambia `RoadPlanJunctions.cs` y `RoadPlanPieces.cs`; la medida no los toca, el arreglo sí
> **Capa**: Simulación (geometría de uniones)
> **Tipo**: Lógica · **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26 (r864: `r847` integrada; contra `07349c36` el `Skip` de `CurveNodeCrossTests.Network.cs:188` sigue puesto, así que el escenario no está medido como resuelto; `JunctionBuilder.cs:77-82` y `:182` no han cambiado de sitio)

## Contexto
**Origen**: CA-H078-5 (a+1°) y previa r612. Toda unión de menos de 50° por el lado exterior de un arco de 90° de r = 3 m sale `overlap` (a 1,5 m y 4 m de ancho; medido el 2026-12-22); ya pasaba antes de la 078. Decisión del usuario (2026-12-22): **se permite**, alargando la esquina del cruce dentro de la curva.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 11 · **ADR**: ADR-0016 (aprobado), D4.

## Criterios de aceptación
- [ ] CA-H083-1 (antes de tocar producción): se quita el `Skip` de `CurveNodeCrossTests.Network.cs:188` (contra `42b37fe0`, con la 079b-3 y la 079b ya dentro) y se anota si pasa. Si falla, se anota por ancho el ángulo mínimo construible y cuál de las dos comprobaciones da `overlap`: la esquina no cabe en el brazo (`JunctionCorners.CutsOf`, vía `JunctionBuilder.cs:82-84`) o las piezas se pisan (`JunctionOverlap.IsPartition`, `JunctionBuilder.cs:182`).
- [ ] CA-H083-2: con la unión a `union_angulo_min_grados + 1°` (según `data/`) por el lado exterior de un arco de 90° de radio mínimo, el plano es construible, con tres ramas y plataforma, a 1,5 m y a 4 m. Es el test omitido, activado.
- [ ] CA-H083-3: lo mismo con el plano de la curva partido por sus nodos, como lo mandará la 079.
- [ ] CA-H083-4: por debajo del mínimo sigue rechazándose con `junction_angle` (test que ya pasa).

Si CA-H083-1 pasa sin código, la historia se cierra como cubierta, con CA-H083-3 y sin archivos de producción.

## Archivos (4 como máximo; los fija la medida)
- `src/Simulation/Geometry/JunctionCorners.cs` (corte de la esquina)
- `src/Simulation/Geometry/JunctionBuilder.cs`
- `src/Simulation/Roads/RoadPlanJunctions.cs` (cómo se da el brazo más allá del nodo de curva)
- `src/Simulation/Roads/RoadPlanPieces.cs` (la tira del tramo siguiente, si la plataforma lo invade)

**Se para y se consulta** si la esquina tiene que pasar al tramo siguiente: es diseño de ADR-0016 D4 antes que código.

## Dependencias
078, 079b-3, 079b y `r847` (en `main`); `r863-herr-079` integrada (comparte `RoadPlanJunctions.cs`).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (o punto del día 1 sin cambios).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
