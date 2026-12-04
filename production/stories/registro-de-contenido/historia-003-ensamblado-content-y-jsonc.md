# Historia 003: Ensamblado `TheGrass.Content` y lectura de JSONC

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-003
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (formato)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 (Decisión 1 y 2, nota del 2026-12-02)
**Requisitos**: TR-datos-001, TR-datos-002 (formato)
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `data/` es JSONC leído solo por `TheGrass.Content`, el único ensamblado con JsonSchema.Net 7.4.0.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content (nuevo)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Content` es el único que lee `data/`; referencia `Simulation`, `ModApi` y JsonSchema.Net 7.4.0. Errores con el formato `archivo:línea [clave] motivo`.
- Prohibido: Godot, `Presentation`, `Game`, `WaterGpu`; TOML; validación solo con la BCL; lógica en `data/`. `Simulation` y `ModApi` sin `Content` ni JsonSchema.Net.
- Límite: ver historia 011.
- `[2026-12-04: reglas revisadas contra el manifiesto 2026-12-04b (opción (a), decisión del usuario). Los cambios desde 2026-12-03c son de agua y canales: no afectan a criterios ni alcance.]`

## Criterios de aceptación
- [x] CA-RC003-1: GIVEN JsonSchema.Net 7.4.0 WHEN se prepara la historia THEN quedan anotadas en «Evidencias» la versión, las transitivas, la licencia leída del paquete y la API que se usará; si la licencia no es MIT sin condiciones, se para y se consulta. — «Verificación de JsonSchema.Net»
- [x] CA-RC003-2: GIVEN un texto JSONC con comentarios y comas finales THEN se lee como árbol, y cada nodo conserva su número de línea. — `TryRead_CommentsAndTrailingCommas_ReadsTheTree`, `LineOf_AnyNode_ReturnsTheLineWhereItsValueStarts`, `LineOf_UnusualText_StillCountsLines`
- [x] CA-RC003-3: GIVEN un texto con un error de sintaxis o una clave repetida en un objeto THEN hay un único error con el formato `archivo:línea [clave] motivo`. — `TryRead_SyntaxError_GivesOneErrorWithFileLineAndKey`, `TryRead_RepeatedKey_GivesOneErrorAtTheRepetition`, `TryRead_SameNameInDifferentPlaces_IsNotRepeated`
- [x] CA-RC003-4: GIVEN la solución THEN `Simulation` y `ModApi` no referencian `Content` ni JsonSchema.Net (test de arquitectura en verde). — `ReferenciasProhibidasTests.Ensamblado_NoReferenciaNadaProhibido`
- [x] Rendimiento: sin impacto esperado — carga única al arrancar.

## Notas de implementación
- `JsonCommentHandling.Skip` y `AllowTrailingCommas` (BCL). Las líneas salen de `Utf8JsonReader`.
- Las reglas de calidad las hereda de `Directory.Build.props`.

## Fuera de alcance
- Historia 004: validación por esquema. Historia 013: carga dentro de Godot.

## Archivos
- src/Content/Content.csproj
- src/Content/JsoncReader.cs
- src/Content/ContentError.cs
- TheGrass.sln
- tests/Simulation.Tests/Simulation.Tests.csproj
- tests/Simulation.Tests/Datos/JsoncReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Verificación de JsonSchema.Net** (CA-RC003-1, 2026-12-04; paquetes restaurados en `src/Content/obj/paquetes/`, carpeta ignorada por git, y leídos allí):

| Paquete | Versión | Relación | Licencia leída del paquete |
|---|---|---|---|
| JsonSchema.Net | 7.4.0 (fijada `[7.4.0]`) | directa | `<license type="expression">MIT</license>` en el `.nuspec`; `LICENSE` incluido: texto MIT |
| JsonPointer.Net | 5.3.1 | transitiva | igual: expresión MIT y `LICENSE` MIT |
| Json.More.Net | 2.1.1 | transitiva | igual: expresión MIT y `LICENSE` MIT |
| Humanizer.Core | 2.14.1 | transitiva | expresión MIT en el `.nuspec`; el paquete no trae archivo `LICENSE` |

- Ninguno añade acuerdos ni condiciones: sin `requireLicenseAcceptance` a verdadero y sin mención de «maintenance fee» en los README incluidos (solo una invitación voluntaria a patrocinar).
- API que se usará (historia 004; comprobada en `JsonSchema.Net.xml` del paquete, `lib/net8.0`): `Json.Schema.JsonSchema.FromText(string)`, `JsonSchema.Evaluate(JsonNode, EvaluationOptions)`, `EvaluationOptions.OutputFormat` con `OutputFormat.List`, y `EvaluationResults.IsValid`, `InstanceLocation` (puntero JSON), `Errors` y `Details`. Por eso el lector entrega un `JsonNode` y las líneas por puntero JSON.
- Pendiente de ADR-0007, no de esta historia: carga dentro de Godot mono y del juego exportado (historia 013).

**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~JsoncReaderTests"`, solo con las firmas):
```
Con error TheGrass.Simulation.Tests.Datos.JsoncReaderTests.TryRead_CommentsAndTrailingCommas_ReadsTheTree [FAIL]
Con error ...LineOf_AnyNode_ReturnsTheLineWhereItsValueStarts(jsonPointer: "/recursos/1/masa_kg", expectedLine: 11) [FAIL]
Con error ...TryRead_RepeatedKey_GivesOneErrorAtTheRepetition(..., line: 4, key: "lena.id") [FAIL]
Con error ...ToString_ErrorWithoutLine_OmitsIt [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Content.JsoncReader.TryRead(...) in src\Content\JsoncReader.cs
Con error! - Con error:    35, Superado:     0, Omitido:     0, Total:    35
```
**Verde final** (2026-12-04): `dotnet test tests/Simulation.Tests` — 709 pasan, 0 fallan (35 de `JsoncReaderTests`, incluidos los de arquitectura); `dotnet build TheGrass.sln` con 0 advertencias; `dotnet format TheGrass.sln --verify-no-changes` sin cambios.
**Commits**: `3f428a5` test → `f9ccdb9` test (corrección) → `25ecd9c` feat → `b06b12c` refactor.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04). La historia no cambia `Simulation`.
- Implementada por la propia sesión `dev-contenido-003`, sin subagente (`.claude/rules/sesiones.md`).
- Corrección de un test entre el rojo y el verde (`f9ccdb9`): ante un comentario sin cerrar se esperaba la línea 3 y el lector señala la 2, donde se abre; se fijó la 2.

## Decisiones propias
`[decisión del usuario, 2026-12-04: se quedan con la recomendada; se enseñarán juntas al cerrar la épica]`

- Árbol: `JsonNode` (BCL) más las líneas consultadas por puntero JSON (RFC 6901), el mismo que da JsonSchema.Net en `InstanceLocation` (`JsoncDocument` en `JsoncReader.cs`).
- La línea de un nodo es aquella donde empieza su valor, no la de su nombre (`JsoncDocument.LineOf`).
- Clave en los mensajes: nombres separados por puntos y los elementos de lista por su índice (`lista.1.id`); la raíz es `$`. En un error de sintaxis es la clave más interna ya identificada (`NodeIndex.CurrentKey`).
- Motivos en español: `clave repetida` y `sintaxis no válida (<texto técnico>)` (`JsoncReader`).
- Clave repetida: comparación ordinal del nombre ya decodificado (`"a"` y `"a"` son la misma; `id` e `Id`, no).
- Una cadena que no se puede decodificar (sustituto suelto) es un error de sintaxis (`JsoncReader.FindFirstError`).
- `ContentError.Line` es anulable, como en las interfaces de ADR-0007; sin línea el formato es `archivo [clave] motivo`.
- API: `bool JsoncReader.TryRead(file, text, out document, out error)`; el lector recibe texto y no abre archivos.
- Paquete fijado como `[7.4.0]` (versión exacta) en `Content.csproj`.
- `JsoncDocument` va en `JsoncReader.cs`, para no pasar de 6 archivos.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Condición previa **cumplida** (permiso del usuario, 2026-12-04): crear la carpeta y el proyecto nuevos `src/Content/`, añadirlo a `TheGrass.sln` y añadir el paquete JsonSchema.Net 7.4.0 (esa versión exacta, ningún otro paquete directo).
- Desbloquea: historias 004, 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado; ver «Notas de cierre»
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4, más la línea de rendimiento (aplazados: ninguno) · **Desviaciones**: cierre sin soak (aceptado por el usuario hasta que exista SimCli; la historia no cambia `src/Simulation` ni `data/`); versión del manifiesto 2026-12-04b frente a 2026-12-04c (el cambio no afecta a la historia, según el usuario) · **Evidencias**: tras `git merge main` (`f1f5c8b`), `dotnet build TheGrass.sln` con 0 advertencias, `dotnet test tests/Simulation.Tests` 867 pasan y 0 fallan, `dotnet format TheGrass.sln --verify-no-changes` sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

### Sugerencias de la revisión (sin deuda técnica)
1. El texto técnico del error de sintaxis incluye el `LineNumber` de `System.Text.Json`, contado desde 0, y no coincide con la línea del mensaje (`JsoncReader.FindFirstError`). **Para resolver en la historia 004.**
2. BOM al principio del archivo. **Para la historia 011.**
3. Con varias claves repetidas solo se informa la primera. Cumple CA-RC003-3.
4. El test de arquitectura mira las referencias del ensamblado compilado: no vería un paquete declarado en un csproj y sin usar.
5. Menores: `ReaderOptions` y `TreeOptions` repiten los mismos ajustes, y falta un test de objeto truncado (`{"a":1`).

## Decisiones fuera del diseño
- Las diez de «Decisiones propias» · se quedan con la recomendada aplicada, 2026-12-04 (usuario); se enseñarán juntas al cerrar la épica.
