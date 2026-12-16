# Historia 024c: Pasarela: el paso de los colonos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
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
- [ ] CA-62 y CA-62b: bajo el tablero, una celda con 2,00 m libres se recorre y una con 1,75 m es una pared; del lecho al tablero no hay paso.
- [ ] CA-60 y CA-60b: del terreno al primer sitio de una pasarela suelta se pasa a 0,50 m (26,57°) y no a 0,75 m (36,87°); con un acceso terminado, sí.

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

## Dependencias
- Depende de: production/stories/caminos/historia-024a-pasarela-tablero-y-pilares.md; historia-016-rejilla-de-rutas.md
- Desbloquea: historias 018 y 010d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
