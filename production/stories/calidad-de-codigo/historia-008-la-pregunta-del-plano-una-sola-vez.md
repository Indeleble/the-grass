# Historia 008: Preguntar por el plano y caducar la respuesta, en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1)
> **Estado**: Hecha (2027-01-02)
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
- [x] CA-H008-1: `PlanQuery` tiene tests propios, escritos antes: plan igual no pregunta otra vez; plan nuevo pregunta; cambia lo que lee y la respuesta caduca; sin región servida espera; la respuesta de una versión vieja no se muestra. — `PlanQueryTests` (9)
- [x] CA-H008-2: los controladores de terreno y de acequias no guardan la versión ni la firma preguntadas. El de caminos usa `PlanQuery` en lo común y conserva `NextProblem` y `Fingerprint.Matches` como propios. — los dos controladores no tienen `_askedVersion` ni `_askedSignature`; caminos usa `PlanQuery` y conserva `NextProblem`
- [x] CA-H008-3: cada controlador baja de líneas y ninguno pasa de 300; sus entradas de `size-baseline.txt` se borran o bajan. — acequias 368 → 278, terreno 302 → 240, caminos 305 → 263; `size-baseline.txt` no existe todavía (historia 001), nada que bajar
- [x] CA-H008-4: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones. — `Presentation.Tests` sin cambiar ninguna aserción

## Archivos
Reales, 5 de producción (previstos 4):
- src/Presentation/Tools/PlanQuery.cs (nuevo)
- src/Presentation/Tools/DitchTraces.cs (nuevo)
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
**Verde final** (`dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`): Presentation 4221 pasan, Simulation 12478 pasan (1 omitido), 0 fallan. Lentas de `Tools` y las dos medidas de tiempo de acequias, en Release: 7 pasan (esas dos solo fallaban en la pasada sin filtro en Debug). Build sin warnings y `dotnet format --verify-no-changes` limpio. `comprobar-antes-de-revisar.ps1`: sin using sin uso, premisas ni tests aflojados; solo TD-513 (CARPETA, su disparador no se cumple aquí) y el aviso de evidencias, atendido con esta ficha. Sin hash con río: no se toca `src/Simulation`.

**Decisiones propias**:
- `DitchTraces.cs` es un quinto archivo no previsto: sin sacar el montaje de trazas, acequias se quedaba en 308 líneas.
- `PlanQuery.cs` tiene también `PlanStrokes` (qué trazos entran), que caminos no usa: sus chunks dependen además de la red.
- 007 estaba `Implementada`, no `Hecha`, al empezar (cadena en la misma rama).
- `DitchGhost` sigue guardando su propia versión y firma: no estaba en el alcance.

## Revisión de código
Autorrevisión de la sesión (2027-01-01), commits `027e0aae9` y el refactor siguiente; la independiente queda pendiente, antes de integrar.
- Sin defectos. Se conserva el orden de antes: sin trazos no se consume la publicación; caminos apunta la versión aunque no haya tramos; la región de caminos es la declarada en la captura.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
