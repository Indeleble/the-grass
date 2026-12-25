# Historia 079b-4: El cruce se dibuja hasta un cabo suelto más corto que su corte

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
> **Rama**: sesion/r820-079b
> **Capa**: Base (geometría) y Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: hallazgo S2 de `production/informes/revisiones/previa-r820-079b.md`. Con la 079b el corte de un cruce puede caer pasado un nodo de curva. Al borrar el tramo que sigue a ese nodo queda un cabo más corto que el corte, y el cruce se quedaba sin plataforma.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11. **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D4 y D8. No cambia: una plataforma por unión; el tramo cubierto no tiene tira, como en la 079b.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Regla
`[PREGUNTA: aplicada la recomendada]` Borrar sigue permitido y el cabo se dibuja como plataforma hasta su final. Rechazar el borrado impediría deshacer una curva.
1. Cabo suelto: camino construido y entero cuyo extremo no tiene otro camino. Solo cambia algo cuando su corte no cabe.
2. El redondeo de la esquina se reduce a lo que cabe. Si aun así el final del cabo queda en parte dentro del camino vecino, se corta en el borde de ese camino; si queda dentro del todo, no añade borde. Si solo queda un camino con borde, su tira empieza en el nodo y la plataforma es lo que los cabos ocultos cubren por detrás. Si los finales de dos cabos se cruzan, el contorno pasa por las puntas de ambos.
3. Un plano con una rama nueva más corta que su corte sigue dando `overlap`, igual que uno que parte un camino a esa distancia.

## Criterios de aceptación
Tests en `CurveNodeBesideACrossingTests` (`.LooseEnds.cs`).
- [x] CA-H079b4-1: borrar lo que sigue al nodo de curva deja todas las uniones con plataforma y las piezas sin huecos ni solapes. También al borrar dos tramos cualesquiera de cinco planos. — `DeletingWhatFollowsTheNode_KeepsThePlatformOfTheCrossing`, `DeletingAnySection_LeavesEveryJunctionDrawn`
- [x] CA-H079b4-2: de 25° a 155°, con cabos de 2 a 9 m y las cuatro parejas de anchos, la plataforma cubre lo que cubriría un ramal largo hasta esa distancia. También con un solo camino más y con dos cabos vecinos, de 30° a 85°. — `AnyLooseEnd_IsPartOfThePlatform`, `TwoLooseEndsSideBySide_ArePartOfThePlatform`, `LooseEndsInsideTheOnlyRoadLeft_ArePartOfThePlatform`
- [x] CA-H079b4-3: un camino que sigue recto desde el cabo se construye; uno que hace esquina ahí y deja al cruce sin sitio da `overlap`. — `RoadThatJoinsTheLooseEnd_IsBuiltOnlyIfTheCrossingIsStillDrawn`
- [x] CA-H079b4-4: otro camino puede unirse al cruce con cabo. — `RoadThatJoinsACrossingWithALooseEnd_IsBuilt`
- [x] CA-H079b4-5 (guarda): una rama nueva más corta que su corte sigue dando `overlap`. — `NewRoadShorterThanItsCut_StillOverlaps`
- [x] CA-H079b4-6: mover un nodo de la cadena o su final (`MoveNodeHandler`) nunca deja el cruce sin plataforma. — `MovingANodeOfTheChain_NeverLeavesTheCrossingUndrawn`

## Archivos (5)
En `src/Simulation/Geometry`: `JunctionPieces.cs`, `JunctionBuilder.cs`, `BranchAxis.cs` y `LooseEnds.cs` (nuevo). En `src/Simulation/Roads`: `CurveBranches.cs`.

## Límite conocido
- **Tres cabos vecinos** de 3 o 4 m de ancho y 2 a 3 m de largo: si los dos de fuera tapan al central, falta su punta (10 de 75 combinaciones medidas; ninguna con 1,5 m). La unión se dibuja. El arreglo pide el contorno de la unión de todas las bandas, no de dos en dos. `[PREGUNTA]`: historia propia o aceptarlo.
- **Cuña de hasta 6 cm** junto al nodo, donde asoma la base de un cabo oculto entre un camino ancho y uno estrecho. El test la admite solo con anchos distintos (`WedgeMm`).

## Dependencias
Depende de la 079b, en esta misma rama.

## Qué cambia en el hash, la huella y el soak
Solo cambian las piezas de cruces con un cabo corto, que antes no tenían. El guardado no cambia.

## Evidencias
**Fallo inicial** (2026-12-25, con `JunctionBranch.EndsLoose` sin efecto): fallan 7 casos por aserción.
- Al borrar, y al unir otro camino: `Assert.All() Failure … JunctionCause { Reason = overlap, First = 0, Second = 0 }, Pieces = null`.
- El barrido de geometría: `Assert.True() Failure`, primer caso `25 2000 1500 1500 True`.
- El de mover nodos fallaba por el propio test (miraba la red con la obra sin acabar) y se corrigió. No se ha comprobado si, ya corregido, fallaba sin el arreglo: queda como guarda.
**Fallo inicial de M3 y M4** (2026-12-26): fallan 6 casos por aserción. M3: `(-105, 2000, 1500), (-75, 2000, 1500): 1900 mm along, -730 mm beside`. M4: `Assert.True() Failure`, `25 2000 4000 1500 1` y los cuatro de `LooseEndsInsideTheOnlyRoadLeft_*`, sin piezas. El barrido sacó además un cabo a más de 90° que se ocultaba estando a la vista; arreglado aquí.
**Verde final** (con M3 y M4): 12.255 rápidas de `TheGrass.sln` pasan (9.767 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidos. `Roads` y `Geometry` con sus lentas: 1.963 pasan. Build sin warnings, formato limpio, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.
**Verde final**: primera entrega, build sin warnings, `dotnet format` limpio y `comprobar-premisas.ps1` sin hallazgos. Rápidas de `TheGrass.sln`: 12.251 pasan (9.763 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidos (4 esperan a la 079). Lentas de `Roads` y `Geometry`: 32 pasan. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

**Captura:** pendiente; la sesión no tiene ventana. Qué mirar: borrar el arco que sigue a un cruce a 35° deja un cabo unido al cruce, sin hueco.

## Revisión de código
Autorrevisión (2026-12-26); falta el repaso del revisor independiente de M3 y M4. M3 no usa el vértice común que proponía la previa: quitaría las puntas de los dos cabos. `comprobar-premisas.ps1` sin hallazgos. Las decisiones se toman en enteros (`Predicates`). El camino nuevo solo se usa cuando el de siempre da `overlap` y hay un cabo suelto, así que ningún cruce que ya se dibujaba cambia.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
