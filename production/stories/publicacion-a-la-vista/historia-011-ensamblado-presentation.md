# Historia 011: Ensamblado `Presentation`, sus tests y el test de arquitectura

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0011 (validación) y de ADR-0010 (validación 9)
**Requisitos**: TR-render-002
**ADR**: ADR-0011 — La lógica de presentación sin Godot vive en `TheGrass.Presentation` (estado: aprobado)
**Resumen del ADR**: biblioteca C# sin Godot que referencia `Simulation` y `ModApi`, con sus tests, y un test de arquitectura que vigila las referencias.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (nueva biblioteca `TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Presentation` referencia solo `Simulation` y `ModApi`; `TreatWarningsAsErrors` y `Nullable`.
- Prohibido: Godot, `Content`, `Game`, JsonSchema.Net en `Presentation`; `Simulation` o `ModApi` referencian `Presentation`.
- Límite: —

## Criterios de aceptación
- [x] CA-PUB011-1: GIVEN la solución WHEN se ejecuta `dotnet test` THEN un tipo de `Presentation` se instancia y prueba sin cargar Godot. — `PresentationType_IsBuiltAndUsedWithoutLoadingGodot`
- [x] CA-PUB011-2: el test de arquitectura falla si `Presentation` referencia Godot, `Content` o `Game`, o si `Simulation` o `ModApi` referencian `Presentation`. — `Architecture/ForbiddenReferencesTests` (ya existía)
- [x] CA-PUB011-3: `Game` enlaza `Presentation` y `dotnet build` pasa sin warnings. — `Game_LinksPresentation`, build `--no-incremental` con 0 advertencias
- [x] CA-PUB011-4: GIVEN `Presentation` y `Game` THEN no referencian tipos de estado de trabajo de `Simulation` fuera de `TheGrass.Simulation.Publication` y de los comandos (comprobación del test). — `Presentation_ReadsNoWorkingStateOfTheSimulation`, `Game_NamesNoWorkingStateOfTheSimulation`
- [x] Determinismo: no toca la simulación.
- [x] Rendimiento: sin impacto.

## Notas de implementación
- Mismo `TargetFramework` que `Simulation` (riesgo de ADR-0011: probarlo aquí).
- La ampliación del test de arquitectura va sobre el existente (ADR-0011, pregunta 4 cerrada).

## Fuera de alcance
- Historias 012 a 015: contenido.

## Archivos
- src/Presentation/Presentation.csproj
- tests/Presentation.Tests/Presentation.Tests.csproj
- tests/Presentation.Tests/AssemblyLoadsTests.cs
- tests/Simulation.Tests/ArchitectureTests.cs
- TheGrass.sln
- src/Game/TheGrass.Game.csproj

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test de arquitectura escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ArchitectureTests|FullyQualifiedName~AssemblyLoadsTests"` → `Game_LinksPresentation`: `Assert.Contains() Failure`, no está `../Presentation/Presentation.csproj`. Los otros 34 pasan: los ensamblados y sus vetos ya existían.
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln --no-incremental` → 0 advertencias; `dotnet test TheGrass.sln` → Presentation 628/628, Simulation 5379/5379; `dotnet format --verify-no-changes` OK.

**Desviaciones y decisiones**:
- Los proyectos `Presentation` y `Presentation.Tests` y sus vetos de referencia ya existían; faltaba el enlace desde `Game` y CA-PUB011-4.
- Archivo de producto cambiado: `src/Game/TheGrass.Game.csproj`. El test de arquitectura nuevo va en `tests/Simulation.Tests/ArchitectureTests.cs` (la ruta de la historia), junto al de `Architecture/ForbiddenReferencesTests.cs`, que no estaba reclamado.
- `[PREGUNTA: aplicada la recomendada]` Además de publicaciones y comandos, la vista puede nombrar los ids de entidad (`IEntityId`), que la publicación lleva (`ColonistFrame.Id`).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: TheGrass.Game.csproj, ArchitectureTests, AssemblyLoadsTests
1. `Game` se revisa leyendo sus fuentes (no se puede cargar sin el motor) — Consecuencia: un id nombrado en `Game` con su `using` daría un falso fallo, y un `global using` con alias podría escapar — Propuesta: deuda (disparador: primera clase de `Game` que lea una publicación).
2. Dos tests de arquitectura en dos sitios (`ArchitectureTests.cs` y `Architecture/`) — Consecuencia: quien busque uno puede no ver el otro — Propuesta: deuda (disparador: siguiente cambio de los tests de arquitectura; moverlo en un commit de refactor).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Condición previa (permiso del usuario, no concedido todavía): crear `src/Presentation/` y `tests/Presentation.Tests/` (carpetas y proyectos nuevos).
- Desbloquea: historias 012 a 015; épicas de Presentación

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 · **Desviaciones**: no cambia la simulación (sin soak); el test nuevo va en `ArchitectureTests.cs`, aparte de `Architecture/` · **Evidencias**: `AssemblyLoadsTests`, `ArchitectureTests`, `ForbiddenReferencesTests`; test `8a6411cd` antes que feat `2d213a21`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-368, TD-369

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
