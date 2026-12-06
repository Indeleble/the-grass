# Historia 028: `$ref` entre archivos de esquema

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-cargador-c
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada archivo de datos tiene su JSON Schema 2020-12; JsonSchema.Net solo en `Content`.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo; nada se resuelve por red.
- Prohibido: dependencias nuevas.
- Límite: 2 s para cargar el juego base (a confirmar).

## Criterios de aceptación
- [x] CA-RC028-1 (decisión 4, 2026-12-05): un `$ref` puede apuntar a una definición de otro archivo de esquema de la misma carpeta de contenido, con ruta relativa, y los datos se validan contra ella. — `Load_ReferenceTo…`, `Load_DataAgainstADefinitionOfAnotherFile_IsAnErrorOfTheData`, `Load_ReferencesThroughSeveralFiles_AreFollowedFromEachFile`, `LoadWithMods_EntryOfATableDescribedInAnotherFile_IsValidatedAgainstIt`
- [x] CA-RC028-2: un archivo o puntero inexistente, una ruta que salga de la carpeta, una dirección de red o un ciclo entre archivos dan un `ContentError` con el archivo del esquema, sin excepción. — `Load_ReferenceThatCannotBeFollowed_IsAnErrorOfItsSchema`, `Load_BrokenReferenceInTheOtherFile_IsAnErrorOfThatFile`, `Load_CycleBetweenFiles_IsAnErrorOfTheFileThatClosesIt`, `Load_OtherFileThatIsNoSchema_IsAnErrorOfThatFile`
- [x] CA-RC028-3: las comprobaciones de unidades, dueño y referencias (`x-clase`, `x-cita`, `x-ref`) se aplican también a lo traído de otro archivo. — `CheckConventions_*`, `CheckOwnership_*`, `Load_CitationOfAnAbsentEntryDescribedInAnotherFile_IsAnError`, `Load_ReferenceMarkToNoTableInAnotherFile_IsAnErrorOfThatFileOnce`, `Load_ListRuleUnderAConditionInAnotherFile_IsAnErrorOfThatFile`
- [x] Determinismo: el resultado no depende del orden de lectura. — `CheckConventions_SchemasInAnyOrder_GiveTheSameErrors`; el cargador lee por nombre y los archivos traídos se ordenan por ruta

## Notas de implementación
- Lo que ADR-0007 no fije (dónde van las definiciones compartidas, cómo se declaran), aplicar la recomendada y marcar `[PREGUNTA]`. No crear archivos en `data/`.
- Si hacen falta más de 6 archivos sin contar tests, parar y consultar.

## Archivos
6 de 6 sin contar tests:
- src/Content/SchemaLinker.cs (nuevo)
- src/Content/ContentLoader.cs
- src/Content/ValidationPipeline.cs
- src/Content/SchemaConventions.cs
- src/Content/ParameterOwnership.cs
- src/Content/SchemaValidator.cs
- tests/Simulation.Tests/Datos/SchemaReferenceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test TheGrass.sln --filter "FullyQualifiedName~SchemaReferenceTests"` → `Con error: 22, Superado: 19, Total: 41`. Fallan porque ningún `$ref` a otro archivo se sigue todavía:

```
Load_ReferenceToADefinitionOfAnotherFile_AcceptsValidData
  ContentLoadException : partida/tiempo.schema.json:3 [extra] no se puede seguir «$ref» dentro del esquema (../comun/medidas.schema.json#/$defs/paso)
Load_DataAgainstADefinitionOfAnotherFile_IsAnErrorOfTheData
  Expected: "partida/tiempo.jsonc:2 extra"   Actual: "partida/tiempo.schema.json:3 extra"
Load_CycleBetweenFiles_IsAnErrorOfTheFileThatClosesIt
  Expected: "comun/otras.schema.json"        Actual: "partida/tiempo.schema.json"
CheckConventions_FieldWithoutClassInAnotherFile_IsAnErrorOfThatFileOnce
  Expected: "comun.schema.json:3 $defs.bloque.n_s"   Actual: "a.schema.json:1 b"
CheckOwnership_ParameterBroughtInByTwoSystems_IsRepeated
  Assert.Single() Failure: The collection was empty
```

Los 19 que ya pasan son guardas de CA-RC028-2 (una referencia que no se puede seguir ya era un error) y casos que coinciden por azar con el comportamiento de partida; valen como regresión.
**Verde final** (lo rellena /dev-story):

`dotnet test TheGrass.sln` → Simulation.Tests 2509 pasan, Presentation.Tests 55 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

**Revisión** (misma sesión, sin subagentes): tres defectos hallados, con su test en rojo (`f3e5b06`) y su arreglo (`8ed54fe`): puntero externo a través de una lista, motivo de una expresión no válida en `pattern`, y regla de lista bajo condición escrita en otro archivo. Veredicto: APPROVED WITH SUGGESTIONS. Soak: no aplica (no cambia `Simulation`).

## Desviaciones
- `/story-readiness` no se había ejecutado.
- La lista de archivos prevista (4) no bastaba: son 6; `SchemaTree.cs` y `ErrorMessages.cs` no se tocan.
- `SchemaLinker.cs` tiene unas 430 líneas con dos clases (`LinkedSchema` y `SchemaLinker`, cada una por debajo de 300): separarlas sería el séptimo archivo. `ContentLoader.cs` pasa de 300 líneas (unas 325) por el mismo motivo.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Una referencia a otro archivo es `ruta.schema.json` o `ruta.schema.json#/puntero`, relativa al archivo que la escribe, con «/»; sin esquema de dirección, sin «/» inicial y con las mayúsculas exactas del disco.
- [PREGUNTA: aplicada la recomendada] Las definiciones compartidas van en cualquier `*.schema.json` de la carpeta de contenido, dentro de `$defs` (o el archivo entero); no se fija carpeta y no se ha creado nada en `data/`.
- [PREGUNTA: aplicada la recomendada] Un archivo de definiciones declara su `x-duena` como cualquier esquema.
- [PREGUNTA: aplicada la recomendada] El ciclo se juzga entre archivos, aunque los punteros no formen bucle. Un archivo puede nombrarse a sí mismo.
- [PREGUNTA: aplicada la recomendada] El puntero debe llevar a un subesquema que el otro archivo escriba y que un `$ref` suyo pudiera seguir (no a través de una lista).
- [PREGUNTA: aplicada la recomendada] Un ciclo usa el mensaje de referencia rota, con el texto del `$ref` que lo cierra.
- [PREGUNTA: aplicada la recomendada] Todo `$ref` roto del otro archivo es error, aunque nadie use esa definición.
- [PREGUNTA: aplicada la recomendada] Un parámetro traído de otro archivo lo declara el esquema que lo trae.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-027-validadores-de-parametros-y-reglas-de-raiz.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A, no cambia `Simulation`.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS.

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 · **Desviaciones**: sin soak (no cambia `Simulation`); archivos sin contar tests: 8 en total (los 6 previstos más `SchemaTree.cs` y `ErrorMessages.cs`, añadidos el 2026-12-06 para el `$ref` local autorreferente, a petición del usuario) · **Evidencias**: `dotnet test TheGrass.sln` 2552 + 55 en verde, `dotnet build` sin warnings, `dotnet format --verify-no-changes` sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Un `$ref` local que vuelve a sí mismo** (`{"$ref": "#/$defs/a"}` con `a` → `a`, por ciclo de dos o por `allOf`): sin arreglo hundía el proceso de tests (`TestPipelineException` tras ~90 s; el desbordamiento de pila no se captura). Test en rojo `aca229f`, arreglo `2dd2c82`: `SchemaTree.LeadsBackToItself` lo detecta al compilar el esquema y es un error del esquema con línea (`ErrorMessages.ReferenceLoop`). Una recursión que baja por los datos (árbol) no cuenta como ciclo.
## Decisiones fuera del diseño
- Texto del error de ciclo local: «$ref que vuelve a sí mismo sin pasar por ningún dato dentro del esquema (…)» (`ErrorMessages.ReferenceLoop`) · se queda, 2026-12-06
- Las de «Decisiones propias» · se quedan, 2026-12-06
