# Historia 021: Capas de mods en el cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-cargador
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mod «Con error»
**Pruebas**: criterios de ADR-0007 (Decisión 5, 6 y 10)
**Requisitos**: TR-datos-002, TR-datos-003, TR-datos-006
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada capa se valida antes y después de componer; datos base inválidos bloquean la partida y un mod inválido no se activa; el orden de carga entra en el hash.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: revalidar el resultado; errores con `archivo:línea [clave] motivo`.
- Prohibido: que un mod inválido tumbe la carga entera.
- Límite: ver historia 022.

## Criterios de aceptación
- [x] CA-RC021-1: GIVEN el juego base válido y un mod que rompe una referencia entre tablas WHEN se carga THEN el mod queda «Con error», no se aplica, y el juego base y los demás mods sí. — `LoadWithMods_ModThatBreaksAReference_IsLeftOutAndTheRestApplies`, `…PatchThatBreaksAReference…`, `…ModThatBreaksACrossCheck…`, `…ModEntryThatBreaksItsSchema…`, `…InvalidBaseGame_Throws`, `…SchemaWithAnId…`
- [x] CA-RC021-2: GIVEN un mod con una cantidad que no es múltiplo de la unidad mínima, o con un ID mal formado que el esquema no filtra, THEN queda «Con error» sin que la carga lance una excepción. — `LoadWithMods_QuantityThatIsNotExact_PutsTheModInError`, `…MalformedIdThatTheSchemaLetsThrough…`
- [x] CA-RC021-3: GIVEN los mismos mods en otro orden THEN el hash del contenido cargado cambia (el cargador usa el hash compuesto). — `LoadWithMods_SameModsInAnotherOrder_GivesAnotherHash`, `…AcceptedMod_GivesTheCompoundHash…`, `…NoMods_GivesTheBaseGame`
- [x] CA-RC021-4: GIVEN un esquema no válido en una tabla con capas THEN el error nombra el archivo del esquema. — `LoadWithMods_SchemaThatCannotTakeLayers_NamesTheSchemaFile`, `TryBuild_UnusableSchemaWithAFile_NamesTheFile`
- [x] CA-RC021-5 (TD-094): GIVEN un cambio de capa sin `id` de texto THEN el error lleva la posición o la línea de la entrada. — `LoadWithMods_ChangeWithoutIdThatTheSchemaLetsThrough_NamesItsLine`, `TryCompose_ChangesWithoutId_NamesThePositionOfEach`
- [x] Determinismo: mismo conjunto y orden, mismos errores y mismo hash. — `LoadWithMods_SameModsTwice_GivesTheSameErrorsAndHash`

## Notas de implementación
- De la 025 (2026-12-05): `LayeredTable` no conoce el archivo de su esquema y el error solo da la tabla; pasarle la ruta al conectar las capas al cargador (cubre CA-RC021-4).
- El usuario permite (2026-12-05) que la historia pase de 6 archivos si hace falta.
- `ValidationPipeline.Validate` trabaja sobre un archivo por tabla (`TableSource`) y `LayerValidator` no ejecuta referencias ni cruzadas: hay que unirlos (revisión de la 010).
- Las entradas compuestas de capas no tienen línea y las referencias esperan un documento con líneas.
- `LayeredTable.Build` corre al final y no devuelve errores (revisión de la 009).
- Si hacen falta más de 6 archivos, parar y consultar.

## Fuera de alcance
- Carpeta de mods, manifiesto y orden efectivo (historia 014, vertical slice).
- Historia 022: rendimiento.

## Archivos
- src/Content/ContentLoader.cs
- src/Content/ModdedContent.cs (nuevo)
- src/Content/LayerValidator.cs
- src/Content/LayerTableSchema.cs
- src/Content/LayerComposer.cs
- src/Content/TableBinding.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/ContentLoaderLayerTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ContentLoaderLayerTests"` → 19 con error, 0 superados, con solo firmas (`LoadWithMods`, `LoadedContent`, `LayeredTable.SchemaFile`).
```
LoadWithMods_* → System.NotImplementedException : 1  (ContentLoader.LoadWithMods)
TryBuild_UnusableSchemaWithAFile_NamesTheFile → Assert.Equal() Failure: Expected: "recursos/recursos.schema.json"  Actual: "recursos"
TryCompose_ChangesWithoutId_NamesThePositionOfEach → el motivo no lleva la posición del cambio
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 2299 (Simulation) + 55 (Presentation) superados, 0 con error · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

## Desviaciones
- 8 archivos de código y test (permiso del usuario, 2026-12-05). `ValidationPipeline.cs` no cambia: se reutiliza tal cual sobre el contenido compuesto.
- `LoadWithMods_SchemaWithAnId_AppliesOneModAfterAnother` se añadió en la revisión, después de la implementación: es una guarda y pasó sin cambios.
- Soak: no aplica (`src/Simulation` no cambia).
- Sin `/story-readiness` previo registrado.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] El cargador recibe las capas de los mods ya leídas y en su orden (`SourcedLayer`); leer la carpeta, el manifiesto y migrar sus archivos es de la historia 014.
- [PREGUNTA: aplicada la recomendada] `LoadWithMods()` devuelve el contenido y los mods «Con error»; `Load()` (`IContentSource`) devuelve solo el contenido.
- [PREGUNTA: aplicada la recomendada] Con mods, un esquema base que no sirve para capas (sin `properties.<tabla>.items`) bloquea la carga como fallo del juego base; sin mods no se exige.
- [PREGUNTA: aplicada la recomendada] Cada mod se juzga sobre todo el contenido compuesto con el esquema completo de cada archivo (incluidas las reglas de raíz, con la cabecera y los parámetros del base), referencias, cruzadas y tipado; sus errores llevan el origen sin línea, también los de cantidades.
- [PREGUNTA: aplicada la recomendada] El tipado solo corre sobre un mod que ha pasado la validación: sus errores no salen en la misma pasada.
- [PREGUNTA: aplicada la recomendada] TD-094: el compositor, sin líneas, da la posición del cambio dentro de la capa de su tabla, contando desde 1.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: historias 014 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
