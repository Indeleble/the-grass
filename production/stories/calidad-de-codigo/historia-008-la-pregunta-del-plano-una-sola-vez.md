# Historia 008: Preguntar por el plano y caducar la respuesta, en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: sesion/r1351-calidad-007
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `DitchPlanController` y `TerrainPlanController` comparten 51 de 151 líneas: `Frame`, `Ask`, `Strokes` con su caché, `PublicationApplied` y los campos `_askedVersion`, `_askedSignature` y `_stale`. Caminos repite parte.
**Qué hace**: `PlanQuery<TPlan>` decide cuándo se pregunta, cuándo una respuesta ya no vale y qué trazos entran. Lo propio de cada herramienta entra como función.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 y ADR-0016 D8 (aprobados) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H008-1: `PlanQuery` tiene tests propios, escritos antes: plan igual no pregunta otra vez; plan nuevo pregunta; cambia lo que lee y la respuesta caduca; sin región servida espera; la respuesta de una versión vieja no se muestra.
- [ ] CA-H008-2: los controladores de terreno y de acequias no guardan la versión ni la firma preguntadas. El de caminos usa `PlanQuery` en lo común y conserva `NextProblem` y `Fingerprint.Matches` como propios.
- [ ] CA-H008-3: cada controlador baja de líneas y ninguno pasa de 300; sus entradas de `size-baseline.txt` se borran o bajan.
- [ ] CA-H008-4: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Presentation/Tools/PlanQuery.cs (nuevo)
- src/Presentation/Tools/DitchPlanController.cs
- src/Presentation/Tools/TerrainPlanController.cs
- src/Presentation/Tools/RoadPlanController.cs

## Fuera de alcance
`ToolPlanFeed` y las tres entradas de publicaciones; la confirmación (009 y 010).

## Dependencias
Depende de: 007. En serie con acequias 014, 031 y 035 y herramientas 115.

## Evidencias
**Exigido**: test de `PlanQuery` y los existentes en verde antes y después.
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter PlanQueryTests`, con `PlanQuery` sin comportamiento): fallan los 9; p. ej. `ThePlanThatIsTheSame_IsNotAskedAgain` con `Assert.Equal() Failure / Expected: 1 / Actual: 0` y `TheStrokesThatEnter_...` con `Assert.Single() Failure: The collection was empty`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
