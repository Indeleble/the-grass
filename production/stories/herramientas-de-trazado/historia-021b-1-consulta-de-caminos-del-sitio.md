# Historia 021b-1: La consulta de caminos de un sitio, con uso y barro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015b-2 y 021a)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-021b-1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 1 de 2 de la [021b](historia-021b-seccion-de-caminos-de-la-ficha.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16: velocidad relativa en cada sentido con sus factores, motivo si no se puede pasar, uso frente a `umbral_sendero`.
**Requisitos**: TR-trazado-008
**ADR**: ADR-0016 (aprobado) D8 y la nota del 2026-12-14 (D117): funciones de consulta puras de cada dueño sobre la captura.
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H021b1-1: `IWorldReaders` ofrece un lector de uso y barro por celda, con implementación por defecto `null` como `Water`, para no romper a quien no lo tiene; `RoadStateReaders` lo da desde el estado y `CaptureReaders` desde las capas publicadas por 021a.
- [ ] CA-H021b1-2: `RoadSiteQuery`, sobre esos lectores, da la velocidad relativa en cada sentido con sus factores, o el código del motivo si no se puede pasar, y el uso como fracción de `umbral_sendero` con el umbral ya cargado de `data/`.
- [ ] CA-H021b-3 (parte de simulación): la consulta da lo mismo sobre la captura que sobre el estado del mismo paso.
- [ ] CA-H021b-5: consultar no cambia el estado ni el hash.

## Archivos
Producción: 5, tope.
- src/Simulation/Preview/IWorldReaders.cs
- src/Simulation/Preview/CaptureReaders.cs (de 015a)
- src/Simulation/Preview/CaptureRoadGroundReader.cs (nuevo)
- src/Simulation/Roads/RoadStateReaders.cs
- src/Simulation/Roads/RoadSiteQuery.cs (nuevo)
- tests/Simulation.Tests/Roads/RoadSiteQueryTests.cs (nuevo; no cuenta)

## Fuera de alcance
Publicar uso y barro (021a); réplica, sección y textos (021b-2); escalón abierto, clima y superficies bajo pasarela.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 015b-2 (comparte `CaptureReaders.cs`) y 021a.
- Desbloquea: 021b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
