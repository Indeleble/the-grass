# Historia 079c: Las filas de tramos unidos por nodos de curva no dependen del orden

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Rama**: `sesion/r888-079`
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: arreglo que pide la [079](historia-079-el-plano-manda-un-tramo-por-cada-par-de-nodos.md) en su misma rama («Antes de integrar, todo lo solucionable», punto 3). Al evaluar un plano, los tramos de un trazo partido se tratan como un solo camino (078), pero solo si van seguidos en el plano y dibujados en el mismo sentido. En otro orden, el mismo dibujo daba `overlap`. La herramienta los manda siempre en orden; un mod o una orden escrita a mano, no. Con la 079 el fallo pasa a verse en `OrderOfTheSections_DoesNotChangeTheClassNorTheReasons`: antes, los dos órdenes daban `overlap`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11. **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva») y D8.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Tests en `CurveNodeCrossTests.Rows.cs`, con los tramos barajados, con algunos dibujados al revés y con las dos cosas.
- [x] CA-H079c-1: un trazo partido que no se solapa no da `overlap`. — `SplitStroke_InAnyOrderAndDirection_HasNoOverlap`
- [x] CA-H079c-2: uno que vuelve junto a sí mismo se solapa en los mismos tramos que en orden. — `SplitStrokeComingBackBesideItself_InAnyOrderAndDirection_OverlapsInTheSameSections`
- [x] CA-H079c-3: el eje de la fila se recorre una sola vez, también en otro orden (previa r612, M1). — `LongSplitStroke_InAnotherOrder_IsScannedOnceForItsRow`

## Archivos (2)
`src/Simulation/Roads/RoadPlanEvaluator.cs` (las filas salen de aquí) y `src/Simulation/Roads/CurveNodeRows.cs` (nuevo).

## Qué cambia en el hash, la huella y el soak
Nada: con los tramos en orden, las filas son las de antes. SimCli no construye caminos.

## Evidencias
**Fallo inicial**: 4 fallan. CA-2 (3 casos): Expected `[0, 7]`, Actual `[0, 5, 7]`; CA-3: Expected `1`, Actual `0` (ninguna fila reconocida). CA-1 es una guarda: con esa escalera ya pasaba.
**Verde final**: el de la 079, que pasa las dos juntas (rápidas, lentas de lo tocado y SimCli).

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la revisión independiente previa a integrar) · Archivos: CurveNodeRows, RoadPlanEvaluator
Sin hallazgos. `RoadPlanEvaluator.cs` baja unas 80 líneas.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00: SimCli no construye caminos.)
- [x] Si cambia lo visible: captura y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
