# Historia 012: Réplica por trozo, igual a la publicación completa

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-vista
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), regla 13
**Pruebas**: criterios de ADR-0010 (validación 7)
**Requisitos**: TR-capas-001
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0011 (aprobado)
**Resumen del ADR**: la vista aplica todas las publicaciones en orden a su réplica (arrays por trozo y versión) y devuelve cada búfer en cuanto sobra; la réplica por deltas es igual a la de una publicación completa.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Game (`TheGrass.Presentation`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la réplica aplica todas las publicaciones en orden; se devuelve cada búfer en cuanto sobra.
- Prohibido: retener un span, array o publicación tras `Release`; leer fuera de la vista.
- Límite: tomar, aplicar y devolver dentro de ≤ 0,5 ms por fotograma en el principal.

## Criterios de aceptación
- [ ] CA-PUB012-1: GIVEN un `FullSnapshot` y publicaciones posteriores WHEN se aplican THEN la réplica inicia con él e ignora trozos de pasos anteriores o iguales a su origen.
- [ ] CA-PUB012-2: GIVEN pasos al azar (semilla), tomas aleatorias y fusiones THEN la réplica incremental es igual a la construida desde una publicación completa del mismo paso, y la secuencia de sucesos recibida es la de todos los pasos.
- [ ] CA-PUB012-3: `ChunkVersion(capa, trozo)` es el paso de la última edición; capa o trozo inexistente lanza `ArgumentOutOfRangeException`; sin datos, versión 0 (confirmado por el usuario, 2026-12-05).
- [ ] Determinismo: tomas con semilla fija.
- [ ] Rendimiento: aplicar es proporcional a los trozos sucios.

## Notas de implementación
- `ViewMirror` de ADR-0010 «Interfaces». `TryTakeDirtyForRender` y el tope de subidas por fotograma quedan fuera de esta historia (ADR-0017, aprobado el 2026-12-07): no se implementan aquí.

## Fuera de alcance
- Terrain3D y render (ADR-0017).

## Archivos
- src/Presentation/View/ViewMirror.cs
- src/Presentation/View/MirrorLayer.cs
- src/Presentation/View/PublicationConsumer.cs
- tests/Presentation.Tests/View/ViewMirrorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ViewMirrorTests"` → `Con error: 15, Superado: 0`: `System.NotImplementedException` en `PublicationConsumer.Consume` y `ViewMirror.ChunkVersion`; el de capas repetidas, `Assert.Throws() Failure: No exception was thrown`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-005-publicacion-completa.md; production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md
- Condición previa (permiso del usuario): carpetas nuevas bajo `src/Presentation/` y `tests/Presentation.Tests/`.
- Desbloquea: réplica del terreno (épica del terreno) y capas (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
