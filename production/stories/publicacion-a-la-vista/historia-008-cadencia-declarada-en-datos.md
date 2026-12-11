# Historia 008: Cadencia de publicación declarada en `data/`

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md` (estado: aprobado), regla 18 y «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md`, CA-57 (la cadencia de cada vista viene de `data/`)
**Requisitos**: TR-panel-005
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0007 — Datos y convenciones (aprobado)
**Resumen del ADR**: la cadencia `diaria` o `paso` que declara cada dueño en `data/` decide la forma de publicar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: forma según cadencia declarada en `data/` y tamaño; tipos de datos en `Simulation`; IDs ASCII.
- Prohibido: valores de cadencia escritos en el código.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-PUB008-1: GIVEN los textos `daily` y `per_step` (en inglés, ADR-0026) WHEN se parsean THEN dan las dos cadencias. — `TheTwoTextsOfTheDataGiveTheTwoCadences`
- [x] CA-PUB008-2: GIVEN `Daily`, `PER_STEP`, ` per_step `, `weekly`, vacío o nulo THEN se rechazan con `FormatException` (nulo: `ArgumentNullException`) que nombra el texto (confirmado por el usuario, 2026-12-05: tipos y formatos admitidos). — `AnyOtherTextIsRejectedByName`, `NoTextAtAllIsRejected`
- [x] CA-PUB008-3: `default(PublicationCadence)` no es una cadencia válida (valor «sin declarar») y usarlo para publicar lanza `InvalidOperationException` (confirmado por el usuario, 2026-12-05). — `AnUndeclaredCadencePublishesNothing`
- [x] CA-PUB008-4: GIVEN un dato `diaria` y otro `paso` falsos THEN el diario va por referencia (forma B) y el de paso se copia (forma A) o por trozo (forma C). — `ADailyDatumGoesByReferenceAndOneOfEveryStepByCopy`
- [x] Determinismo: sin impacto.
- [x] Rendimiento: la cadencia se resuelve al cargar, no por paso. — el dueño guarda el `enum` ya parseado

## Notas de implementación
- No se crean archivos de `data/` de ningún sistema: cada dueño declara sus cadencias en su épica. Aquí, el tipo y su uso con datos de prueba.

## Fuera de alcance
- Historia 015: `refresco_panel_hz`.

## Archivos
- src/Simulation/Publication/PublicationCadence.cs
- src/Simulation/Publication/PublicationWriter.cs
- tests/Simulation.Tests/Publicacion/PublicationCadenceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~PublicationCadenceTests"` → `Con error: 12, Superado: 0, Total: 12`; `PublicationCadences.Parse` y `PublicationWriter.Publish` lanzan `NotImplementedException`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 627/627, Simulation 5369/5369. Build sin warnings; `dotnet format --verify-no-changes` OK. Soak aplazado (no existe SimCli).

**Desviaciones y decisiones**:
- `[PREGUNTA: aplicada la recomendada]` Los textos son `daily` y `per_step`, no `diaria` y `paso`: lo que va en `data/` es en inglés (ADR-0026, `CLAUDE.md`).
- El dueño publica su dato con `PublicationWriter.Publish(cadence, ICadencedDatum<TSnapshot>)`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: PublicationCadence, PublicationWriter, PublicationCadenceTests
1. Los textos `daily` y `per_step` no están en el glosario de identificadores — Consecuencia: otro dueño podría escribir otros en sus datos y fallar al cargar — Propuesta: arreglar ahora en la sesión principal (glosario).
2. Quien publica un dato diario por esta vía no pasa por `LayerSnapshots`: su objeto se construye aunque nadie lo mire — Consecuencia: coste diario de más en capas grandes — Propuesta: deuda (disparador: primera capa diaria real; las capas usan `IDailyLayerSource`).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md; production/stories/registro-de-contenido/historia-005-convenciones-de-esquema.md
- Desbloquea: las capas y el panel de las épicas de Presentación

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `PublicationCadenceTests`; test `7610028c` antes que feat `e9240734`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-366, TD-367

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
