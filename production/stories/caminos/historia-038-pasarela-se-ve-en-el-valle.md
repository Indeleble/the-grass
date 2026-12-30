# Historia 038: Pasarela: se ve en el valle

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] Un nodo dibuja la malla de la 037 y la rehace solo cuando cambia la red publicada.
- [ ] La pasarela no se pinta además sobre el terreno como camino: `RoadFieldTracker` salta sus tramos. Test antes.
- [ ] Captura (la revisa el usuario), con semilla anotada: una pasarela sobre un cauce, con caminos en sus dos extremos.

**Qué debe mirar el usuario**: que el tablero enlaza con los caminos sin escalón, que los pilares llegan al suelo y que debajo no hay camino pintado. Además, en un extremo sin camino de acceso el pilar sobresale 0,1 m del final del tablero (0,15 m por debajo de su cara superior): ¿se queda así o se mete hacia dentro?

## Archivos (6)
`src/Game/Terrain/FootbridgeView.cs` (nuevo), `src/Game/Valley/ValleyView.cs`, `src/Presentation/View/`: `FootbridgeSight.cs`, `FootbridgeMesh.cs`, `RoadFieldTile.cs`, `ValleyRoadField.cs`.

El salto del segundo criterio se hace en `RoadFieldSection.DrawnIn` (`RoadFieldTile.cs`), que es de donde `RoadFieldTracker` recibe los tramos; `RoadFieldTracker.cs` no cambia.

## Dependencias
037, montaje 031a. Para la captura, herramientas 111. En serie por `ValleyView.cs` con 048.

## Evidencias
**Exigido**: test xUnit del salto antes que la implementación; captura.
**Fallo inicial** (con solo las firmas): `dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~Footbridge|FullyQualifiedName~ValleyRoadFieldTests"`: 10 fallan, 35 pasan.
- `ValleyRoadFieldTests.Take_AFootbridge_PaintsNoTileUnderIt`: `Assert.Equal() Failure: Collections differ / Expected: [0] / Actual: [0, 3]`.
- `FootbridgeMeshTests.Of_AFootbridgeStillStanding_HasItsMesh` (2 casos): `Assert.Single() Failure: The collection was empty`.
- `FootbridgeSightTests` (7): `System.NotImplementedException` en `FootbridgeSight.TakeDrawing`.
**Verde final** (2026-12-28):
- `dotnet build TheGrass.sln -m:1`: 0 advertencias, 0 errores.
- `FullyQualifiedName~Footbridge|FullyQualifiedName~ValleyRoadFieldTests`: 45 de 45.
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 3511 de 3511; Simulation 11203 pasan y 1 se omite.
- `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow"`: 17 de 17. En Debug, con la batería entera de Presentation, fallaron por tiempo pruebas de `PlanTriangulationSpeedTests` (código que la rama no toca); en Release pasan.

**Captura: PENDIENTE** (sesión sin ventana; no se ha arrancado el juego). La toma y la revisa el usuario: semilla anotada, una pasarela sobre un cauce con caminos en sus dos extremos.

## Revisión de código
Pendiente: revisión previa a la integración (`production/informes/revisiones/previa-r1085-pasarela-vista.md`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
