# Historia 025: Montaje de reglas y evaluador de caminos en `Presentation`

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015b-3, 016 y montaje 019a-2)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-025
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: informe de preparación del 2026-12-17; se saca de la [018b](historia-018b-confirmar-y-seguir-la-orden.md), que era presentación pura y escondía lógica: alguien tiene que dar a `RoadPlanEvaluator` sus reglas y unir captura, consulta y confirmación. Eso va con TDD en `Presentation`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 8
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 y D8; ADR-0011 (aprobado); ADR-0029 (aprobado) D1 (`Game` no carga `data/` por su cuenta).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0029 2026-12-12
**Ensamblado**: Presentation y Game (una propiedad) · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-17)**: `RoadPlanEvaluator` pide un `IRoadRulesReader` en el constructor; la clase `RoadPlanRules` existe y nadie la construye todavía en `src/`. Los parámetros de caminos en la raíz los ponen montaje 019p, 019a-1 y 019a-2.

## Criterios de aceptación
- [ ] CA-H025-1: la partida montada expone el `IRoadRulesReader` con el que evalúa `BuildRoadHandler`: la misma instancia o una con los mismos valores, sin volver a leer `data/`.
- [ ] CA-H025-2: `RoadPlanController` recibe reglas, `CaptureBuilder` (015b-3), ejecutor (012) y confirmación (016); dado un plano que cambia, lanza una consulta con la captura de la última publicación y, al recogerla, entrega el `PreviewResult` de ese plano y esa versión. Test con ejecutor inmediato.
- [ ] CA-H025-3: un resultado de una versión anterior del plano no se entrega.
- [ ] CA-H025-4: `Confirm()` delega en 016 con la última publicación; sin reglas o sin captura posible, el resultado es «consulta fallida» y no se envía nada.
- [ ] CA-H025-5: un fotograma sin cambios de plano ni resultados nuevos no asigna memoria.
- [ ] CA-H025-6: `IRoadRulesReader` se añade a lo que `ArchitectureTests` permite nombrar a `Presentation`, con su porqué.

## Archivos
Producción: 3, con tope de 5.
- src/Simulation/Session/SessionRoads.cs (de montaje 019a-1: expone las reglas)
- src/Presentation/Tools/RoadPlanController.cs (nuevo)
- src/Game/HostedGame.cs (existe: expone las reglas a `Game`)
- tests/Presentation.Tests/Tools/RoadPlanControllerTests.cs y tests/Simulation.Tests/ArchitectureTests.cs (no cuentan)

Si exponer las reglas pide tocar además `GameSession.cs` o más de un archivo de `Session/`, se recuenta antes de empezar.

## Fuera de alcance
Enganchar el controlador a la escena (018b-1 y 018b-2); textos.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 015b-3, 016 y montaje [019a-2](../montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md).
- Desbloquea: 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
