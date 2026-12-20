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
- [ ] CA-H039-2: puntos alineados no añaden arco ni marca de ajuste. Un punto está alineado cuando se aparta de la cuerda que une sus dos vecinos no más de `tolerancia_geometrica_m` (desviación lateral en metros, no un ángulo); el test usa un punto a la tolerancia (alineado) y otro a dos veces la tolerancia (quiebro).
- [ ] CA-H039-3: **la clase la da el evaluador, no la herramienta.** Hoy `RoadPlanLimits.ReasonsOf` solo mira la flecha de cada primitiva (`RoadPlanLimits.cs:43-51`), así que un quiebro entre dos rectas sin arco no da nada. Se añade: en un trazo, un quiebro entre dos primitivas seguidas sin arco entre ellas (el vértice común se aparta de la cuerda que une los extremos opuestos de las dos primitivas más de `tolerancia_geometrica_m`, la misma medida que CA-H039-2) es una curva de radio 0, No construible con `min_radius` en esa parte (regla 2: «ninguna curva, de ningún modo, puede ser más cerrada que `radio_curva_min_m`»). `StraightStroke.Round` deja sin redondear el quiebro que no tiene sitio para su arco (tramos más cortos que el alcance R·tan(desvío/2), o dos quiebros seguidos cuyos arcos se pisan), y por eso esa parte sale No construible con `min_radius`. Test antes que la implementación, en `RoadPlanLimits` (aserción que falla hoy: una polilínea con un quiebro de 90° sin arco sale construible). `[PREGUNTA: aplicada la recomendada: no se borra el punto como hace el trazo libre, porque en modo recto cada clic es un nodo que puso el jugador; el motivo dice que la curva es demasiado cerrada]`
- [ ] CA-H039-4 (CU-05, precedencia: **primero el ángulo, después el sitio**): en cada quiebro se mira antes el ángulo entre ramas (180° − desvío) con la misma función de límites de las uniones (`JunctionLimits`, `union_angulo_min_grados` y su valor con ramas cortas). Si es menor, `StraightStroke.Round` no lo redondea y el evaluador da `junction_angle`, no `min_radius`: un quiebro de 170° (10° entre ramas) es No construible con `junction_angle` aunque su arco tampoco cupiera (a 170° el alcance sería R·tan 85° ≈ 11,4 R). Un desvío de 150° (30° entre ramas, el límite exacto) se admite y se redondea si cabe. Los quiebros de 90° y 45° con sitio salen Ajustada (CU-05) y sin `junction_angle`.
- [ ] CA-H039-5: `RoadPlanAssembler` redondea cada trazo con el radio del tipo (`IRoadRulesReader.Types`) y `AssembledRoadPlan` dice qué tramos salen ajustados; el plano que se consulta y el que se confirma llevan los arcos (misma huella en los dos). `RoadPlanController` le pasa el radio.
- [ ] CA-H039-6: el punto del clic en un quiebro deja de estar en el eje: los puntos de control del trazo pasan a ser el inicio y el fin del arco, como en el ajuste del trazo libre. `[PREGUNTA: aplicada la recomendada: así lo hace ya StrokeFitting; la silueta original se ve en la 041]`
- [ ] CA-H039-7: los tests del evaluador y del manejador que hoy dan por construible una polilínea con quiebros sin arco se revisan uno a uno: la regla 2 dice que no lo es. Si son más de unos pocos o tocan otro módulo, se para y se cuenta.
- [ ] CA-H039-8 (decisión del usuario, 2026-12-20, tras la previa de la 038): un quiebro más cerca de una unión que la suma de sus cortes, o dos quiebros a menos de la suma de sus cortes (p. ej. dos giros de 90° a 1 m), se RECHAZAN con un aviso del evaluador (clase y texto neutros, identificador técnico en inglés en el glosario si hace falta) y no se absorben en la unión; hoy esas piezas se solapan. El rechazo mira los cortes del radio mínimo (`min_radius`) y no usa números de diseño nuevos. Test con las entradas límite: justo en el umbral se acepta, un milímetro por debajo se rechaza. Recontar los archivos de producción contra `main` al añadirlo (`RoadPlanLimits.cs`, el evaluador).

## Archivos
Producción: 4, y 5 si hace falta el condicional; recontados contra `0f66c30e` tras la revisión previa (hallazgo 7).
- src/Simulation/Geometry/StraightStroke.cs (nuevo: redondear los quiebros de un trazo recto, con la precedencia de CA-H039-4)
- src/Simulation/Roads/RoadPlanLimits.cs (`ReasonsOf`: quiebro sin arco = `min_radius`, salvo que el ángulo dé `junction_angle`)
- src/Presentation/Tools/RoadPlanAssembler.cs (redondea y dice qué tramos se ajustan)
- src/Presentation/Tools/RoadPlanController.cs (pasa el radio del tipo y los límites del ángulo al ensamblador, `RoadPlanController.cs:113`)
- src/Simulation/Roads/RoadPlanEvaluator.cs (solo si la llamada a `RoadPlanLimits.ReasonsOf` tiene que pasarle los límites del ángulo de las uniones porque `RoadTypeLimits` no los trae)

## Fuera de alcance
Dibujar la curva (040, que dibuja las piezas del trazo ya redondeado); la silueta original y la etiqueta del ajuste (041); el modo curva (050 y 051, antes 047); el trazo libre.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla y **Verde final** (los rellena /dev-story).

## Dependencias
- Depende de: geometría 003, 004 y 006 (Hechas); caminos 005 (Hecha: límites de las uniones) y 008 (Hecha: el evaluador rechaza un radio menor que el mínimo).
- En serie con 038 por `RoadPlanEvaluator.cs` (si se toca) y con 050 por `RoadPlanAssembler.cs`, y con 051 por `RoadPlanController.cs`. No depende de la 038: puede ir primero.
- Desbloquea: 040 (dibuja el trazo redondeado) y 041.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Cambia el evaluador, que también usa el manejador del comando: si la partida del soak construye caminos, soak corto de 10 días; si no, basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 040.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
