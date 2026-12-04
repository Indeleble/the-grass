# Historia 003: Ensamblado `TheGrass.Content` y lectura de JSONC

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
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
- [ ] CA-RC003-1: GIVEN JsonSchema.Net 7.4.0 WHEN se prepara la historia THEN quedan anotadas en «Evidencias» la versión, las transitivas, la licencia leída del paquete y la API que se usará; si la licencia no es MIT sin condiciones, se para y se consulta.
- [ ] CA-RC003-2: GIVEN un texto JSONC con comentarios y comas finales THEN se lee como árbol, y cada nodo conserva su número de línea.
- [ ] CA-RC003-3: GIVEN un texto con un error de sintaxis o una clave repetida en un objeto THEN hay un único error con el formato `archivo:línea [clave] motivo`.
- [ ] CA-RC003-4: GIVEN la solución THEN `Simulation` y `ModApi` no referencian `Content` ni JsonSchema.Net (test de arquitectura en verde).
- [ ] Rendimiento: sin impacto esperado — carga única al arrancar.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md
- Condición previa **cumplida** (permiso del usuario, 2026-12-04): crear la carpeta y el proyecto nuevos `src/Content/`, añadirlo a `TheGrass.sln` y añadir el paquete JsonSchema.Net 7.4.0 (esa versión exacta, ningún otro paquete directo).
- Desbloquea: historias 004, 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
