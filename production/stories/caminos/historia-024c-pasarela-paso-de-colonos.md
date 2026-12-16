# Historia 024c: Pasarela: el paso de los colonos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r195-pasarela
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14 (partida de la 024, D110)

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9 (pasarela suelta, bajo el tablero)
**Pruebas**: `pruebas.md` (en borrador), CA-60, CA-60b, CA-62, CA-62b
**Requisitos**: TR-cam-005
**ADR**: ADR-0014 — Rutas (aprobado), D4 (nodos de tablero); ADR-0004 (aprobado)
**Resumen del ADR**: nodos de tablero en capa dispersa; el tablero solo conecta con el suelo en sus extremos.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cotas en 0,1 mm; desempate por menor índice de celda.
- Prohibido: validar con el agua del momento.
- Límite: proporcional al largo de la pasarela.

## Criterios de aceptación
- [x] CA-62 y CA-62b: bajo el tablero, una celda con 2,00 m libres se recorre y una con 1,75 m es una pared; del lecho al tablero no hay paso. — `UnderADeck_*`, `TheRouteGrid_*`, `FromTheBedUnderADeck_ThereIsNoStepOntoIt`
- [x] CA-60 y CA-60b: del terreno al primer sitio de una pasarela suelta se pasa a 0,50 m (26,57°) y no a 0,75 m (36,87°); con un acceso terminado, sí. — `OntoTheFirstSiteOfADetachedFootbridge_*` (a sus dos ángulos sobre la celda de 2 m: 1,00 m y 1,50 m; ver decisiones), `FromAFinishedAccess_TheStepOntoTheDeckIsOpen`

## Notas de implementación
- Se prueba con la transitabilidad de la 013 y la rejilla de la 016, con un doble del terreno.

## Fuera de alcance
- El estado Cortado y el corte por agua (018).

## Archivos
- src/Simulation/Roads/StepPassability.cs
- src/Simulation/Roads/RouteGrid.cs
- tests/Simulation.Tests/Roads/FootbridgePassabilityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgePassabilityTests"`: 18 fallan, 4 pasan (los casos con altura libre suficiente, que ya se recorrían).
```
OntoTheFirstSiteOfADetachedFootbridge(10000, True)  System.NotImplementedException (StepPassability.CanStepBetweenGroundAndDeck)
FromTheBedUnderADeck_ThereIsNoStepOntoIt(3, 3, 5000) System.NotImplementedException
UnderADeck_ACellIsWalkedOnlyWithTheClearance(17500, False)  falla: la celda se recorre
TheRouteGrid_ClosesTheStepsUnderADeckThatIsFinishedLater    falla: el paso sigue abierto
```
**Verde final** (lo rellena /dev-story):

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9458 pasan, 0 fallan; `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Roads"`: 3 pasan; build sin warnings; `dotnet format --verify-no-changes` OK. Sin cambios en `data/`. /soak-test completo: lo pasa la principal.

**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] CA-60 está escrito para una celda de 1 m y la rejilla es de 2 m (ADR-0001): se prueban sus dos ángulos (1,00 m y 1,50 m sobre 2 m) y el límite de 30°. Con la celda real, 0,75 m son 20,6° y se sube. Hay que corregir el texto de CA-60 en `pruebas.md`.
- [PREGUNTA: aplicada la recomendada] Del suelo a un extremo solo se pasa desde una celda vecina que no esté bajo ningún tablero (`CanStepBetweenGroundAndDeck`).
- Se entrega la regla de paso de los sitios de tablero y la pared bajo el tablero en la rejilla. Los nodos de tablero como nodos de `RouteGrid` (ids, zonas, coste) quedan pendientes: necesitan `Passability` y `ConnectivityZones`.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StepPassability, RouteGrid
1. La capa de nodos de tablero de ADR-0014 D4 no está en la rejilla: nadie llama a `CanStepBetweenGroundAndDeck` fuera de los tests — Consecuencia: ninguna ruta cruza una pasarela ni su zona une las dos orillas — Propuesta: deuda (disparador: antes de la 018 o con la historia que conecte la pasarela a la partida; toca `Passability` y `ConnectivityZones`).
2. `IRouteSurface.WalkedHeightTenthMm` documenta «el tablero si lo hay», y la altura libre se mide contra esa cota como suelo — Consecuencia: una fuente que siga ese comentario convertiría en pared todo lo que hay bajo cualquier tablero, por alto que esté — Propuesta: deuda (mismo disparador: cambiar el contrato a «el suelo bajo el tablero»; `IRouteSurface.cs` no estaba reclamado).
3. Ningún código de producción construye `UnderDeckRule` — Consecuencia: en partida no se aplicaría la altura libre aunque haya pasarelas — Propuesta: deuda (mismo disparador; leer `min_clearance_height_m`).

## Dependencias
- Depende de: production/stories/caminos/historia-024a-pasarela-tablero-y-pilares.md; historia-016-rejilla-de-rutas.md
- Desbloquea: historias 018 y 010d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
