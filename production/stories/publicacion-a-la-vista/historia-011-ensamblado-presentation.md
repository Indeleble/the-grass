# Historia 011: Ensamblado `Presentation`, sus tests y el test de arquitectura

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/publicacion-a-la-vista-011-ensamblado-presentation
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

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
- [ ] CA-PUB011-1: GIVEN la solución WHEN se ejecuta `dotnet test` THEN un tipo de `Presentation` se instancia y prueba sin cargar Godot.
- [ ] CA-PUB011-2: el test de arquitectura falla si `Presentation` referencia Godot, `Content` o `Game`, o si `Simulation` o `ModApi` referencian `Presentation`.
- [ ] CA-PUB011-3: `Game` enlaza `Presentation` y `dotnet build` pasa sin warnings.
- [ ] CA-PUB011-4: GIVEN `Presentation` y `Game` THEN no referencian tipos de estado de trabajo de `Simulation` fuera de `TheGrass.Simulation.Publication` y de los comandos (comprobación del test).
- [ ] Determinismo: no toca la simulación.
- [ ] Rendimiento: sin impacto.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Condición previa (permiso del usuario, no concedido todavía): crear `src/Presentation/` y `tests/Presentation.Tests/` (carpetas y proyectos nuevos).
- Desbloquea: historias 012 a 015; épicas de Presentación

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
