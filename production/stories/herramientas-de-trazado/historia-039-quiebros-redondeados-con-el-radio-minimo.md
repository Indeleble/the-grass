# Historia 039: Los quiebros del modo recto se redondean con el radio mínimo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación (herramienta) con una función de `Simulation.Geometry`
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: en `caminomal.png` y `caminomal2.png` las esquinas son ángulos agudos con puntas largas. `RoadPlanAssembler.SectionOf` (`src/Presentation/Tools/RoadPlanAssembler.cs:34-39`) manda cada trazo como polilínea de rectas, sin redondear nada; la geometría ya sabe redondear un quiebro (`Biarc.Fillet.Round`, `src/Simulation/Geometry/Biarc.cs:37`), pero solo lo usa el ajuste del trazo libre.
**Especificación**: `logistica/caminos` (aprobada), regla 2 «Radio mínimo» («ninguna curva, de ningún modo, puede ser más cerrada que `radio_curva_min_m` … la herramienta la abre hasta ese radio y lo muestra») y «Forma de los trazos» (la orden lleva los trazos ya ajustados); `interfaz/herramientas-de-trazado` (aprobada), `pruebas.md` I6 («un quiebro se redondea con ese radio») y CU-05 (quiebro de 90° y 45°: Ajustada; de 170°: No construible `union_angulo`).
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado) D3: «la herramienta la abre hasta el radio mínimo» es la misma función de la geometría y la parte queda marcada «ajustado»; el comando lleva el resultado canónico.
**Ensamblado**: Simulation (geometría pura) y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H039-1: una función pública de `Simulation.Geometry` (nombre provisional `StraightStroke.Round(puntos, CurveLimits)`, reutiliza `Biarc.Fillet.Round`) pone en cada quiebro de un trazo recto un arco de radio `radio_curva_min_m` tangente a los dos tramos; los extremos del trazo no se mueven y cada arco nuevo queda marcado como ajustado. Con quiebros de 90° y 45° (CU-05) el radio del arco es el mínimo ± `tolerancia_geometrica_m` (I6).
- [ ] CA-H039-2: puntos alineados (dentro de la tolerancia) no añaden arco ni marca de ajuste.
- [ ] CA-H039-3: un quiebro sin sitio para su arco (tramos más cortos que el alcance, o dos quiebros seguidos cuyos arcos se pisan) queda sin redondear y la parte sale No construible con `min_radius`. `[PREGUNTA: aplicada la recomendada: no se borra el punto como hace el trazo libre, porque en modo recto cada clic es un nodo que puso el jugador; el motivo dice que la curva es demasiado cerrada]`
- [ ] CA-H039-4: un quiebro de 170° (10° entre ramas) es No construible con `junction_angle` (CU-05: se aplica el límite del nodo aunque tenga 2 ramas). Si el evaluador ya lo da, el test lo fija; si no, se añade al evaluador.
- [ ] CA-H039-5: `RoadPlanAssembler` redondea cada trazo con el radio del tipo (`IRoadRulesReader.Types`) y `AssembledRoadPlan` dice qué tramos salen ajustados; el plano que se consulta y el que se confirma llevan los arcos (misma huella en los dos). `RoadPlanController` le pasa el radio.
- [ ] CA-H039-6: el punto del clic en un quiebro deja de estar en el eje: los puntos de control del trazo pasan a ser el inicio y el fin del arco, como en el ajuste del trazo libre. `[PREGUNTA: aplicada la recomendada: así lo hace ya StrokeFitting; la silueta original se ve en la 041]`

## Archivos
Producción: 3 (4 si CA-H039-4 pide tocar el evaluador), recontados contra `a79dbf7d`.
- src/Simulation/Geometry/StraightStroke.cs (nuevo: redondear los quiebros de un trazo recto)
- src/Presentation/Tools/RoadPlanAssembler.cs (redondea y dice qué tramos se ajustan)
- src/Presentation/Tools/RoadPlanController.cs (pasa el radio del tipo al ensamblador, `RoadPlanController.cs:113`)
- src/Simulation/Roads/RoadPlanEvaluator.cs (solo si el quiebro de 170° no sale ya con `junction_angle`)

## Fuera de alcance
Dibujar la curva (040, que dibuja las piezas del trazo ya redondeado); la silueta original y la etiqueta del ajuste (041); el modo curva (047); el trazo libre.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla y **Verde final** (los rellena /dev-story).

## Dependencias
- Depende de: geometría 003, 004 y 006 (Hechas); caminos 008 (Hecha: el evaluador rechaza un radio menor que el mínimo).
- Desbloquea: 040 (dibuja el trazo redondeado) y 041.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Función pura de geometría: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 040.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
