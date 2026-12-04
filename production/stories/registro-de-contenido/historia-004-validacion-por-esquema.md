# Historia 004: Validación por esquema con todos los errores en una pasada

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-004
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17 (contenido en `data/`)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (un valor inválido se rechaza con un mensaje que lo nombra); criterios de ADR-0007 (Decisión 6a, preguntas 3 y 4, «Criterios de validación»)
**Requisitos**: TR-datos-001, TR-datos-002
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: un JSON Schema 2020-12 por archivo, con `$schema` y `version_esquema`; todos los errores de un archivo en una pasada, con mensajes en español y el texto técnico entre paréntesis.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: JSONC con un esquema por archivo; todos los errores de una pasada como `archivo:línea [clave] motivo`; esquemas escritos a mano.
- Prohibido: parar en el primer error; lógica en `data/`.
- Límite: ver historia 011.

## Criterios de aceptación
- [x] CA-RC004-1: GIVEN un archivo de prueba con diez errores (tipo, rango, obligatorio ausente, clave desconocida, valor fuera de un conjunto cerrado, entre otros) WHEN se valida THEN salen los diez, cada uno con archivo, línea, clave con ID y motivo. — `SchemaValidatorTests.Validate_FileWithTenErrors_ReportsAllOfThemWithFileLineKeyAndReason`
- [x] CA-RC004-2: GIVEN errores `required`, `type`, `enum`, `minimum` y `additionalProperties` THEN el motivo está en español y conserva el texto técnico entre paréntesis. — `Validate_SchemaKeywordFails_GivesSpanishReasonAndKeepsTechnicalText`
- [x] CA-RC004-3: GIVEN un archivo sin `$schema` o sin `version_esquema` entero THEN es un error. — `Validate_HeaderMissingOrWrong_IsAnError`
- [x] CA-RC004-4: GIVEN un archivo válido THEN no hay errores. — `Validate_ValidFile_HasNoErrors`
- [x] Determinismo: los errores salen en orden de línea y clave. — `Validate_Errors_ComeOrderedByLineAndThenKey`
- [x] Rendimiento: ver historia 011. — N/A en esta historia

## Notas de implementación
- Los diez casos se escriben de nuevo desde SP-5 (el prototipo no se copia).
- Los textos de error son texto de herramienta, no valores de diseño.

## Fuera de alcance
- Referencias entre tablas y validaciones cruzadas (historia 010).

## Archivos
- src/Content/SchemaValidator.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/SchemaValidatorTests.cs
- tests/Simulation.Tests/Datos/SchemaFixtures.cs
- src/Content/JsoncReader.cs (pendiente de la revisión de la 003: el mensaje de sintaxis ya no lleva el `LineNumber` en base 0)
- tests/Simulation.Tests/Datos/JsoncReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaValidatorTests|FullyQualifiedName~JsoncReaderTests"`, solo con las firmas):
```
...SchemaValidatorTests.Validate_FileWithTenErrors_ReportsAllOfThemWithFileLineKeyAndReason [FAIL]
...SchemaValidatorTests.Validate_ValidFile_HasNoErrors [FAIL]
...SchemaValidatorTests.Validate_HeaderMissingOrWrong_IsAnError(...) [FAIL]
...SchemaValidatorTests.Validate_Errors_ComeOrderedByLineAndThenKey [FAIL]
  System.NotImplementedException (SchemaValidator.Validate)
...JsoncReaderTests.TryRead_SyntaxError_GivesOneErrorWithFileLineAndKey(...) [FAIL]
  DoesNotContain "LineNumber": el motivo aún lo lleva
Con error! - Con error:    36, Superado:    27, Omitido:     0, Total:    63
```
**Verde final** (2026-12-04): `dotnet test tests/Simulation.Tests` — 977 pasan, 0 fallan; `dotnet build TheGrass.sln` con 0 advertencias; `dotnet format TheGrass.sln --verify-no-changes` sin cambios.
**Commits**: `3ae3e3e` test → `2b6d2bf` feat → `e92816c` refactor.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario). Desviación aceptada; la historia no cambia `src/Simulation` ni `data/`.
- Implementada por la propia sesión `dev-contenido-004`, sin subagente (`.claude/rules/sesiones.md`).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c (decisión del usuario: actualizar la historia). Las reglas de la capa Content de esta historia no cambian.
- Seis archivos en lugar de los cuatro previstos, por el pendiente de la revisión de la 003.

## Decisiones propias
`[decisión del usuario, 2026-12-04: las menores se cierran con la recomendada; todas se quedan]`

- «Clave con ID»: un elemento de lista se nombra por su `id` si es un texto no vacío (`recursos.lena.masa_g`); si no, por su posición. SP-5 lo escribía `recursos[lena].masa_g`; se mantiene la forma con puntos de la historia 003 (`SchemaValidator.FileReport.KeyOf`).
- Una clave obligatoria ausente da un error por clave, con la línea del objeto al que le falta (`FileReport.AbsentFrom`).
- Los nombres ausentes se sacan del texto técnico de JsonSchema.Net 7.4.0, que da uno por objeto (`SchemaValidator.MissingNames`).
- `$schema` (texto no vacío) y `version_esquema` se exigen aunque el esquema no los pida, y cada una de esas claves da un solo error (`SchemaValidator.HeaderErrors`).
- «Entero» es entero tal como está escrito: `1.0` es un error. No se exige un mínimo.
- Una raíz que no es un objeto da un único error y no se evalúa el esquema.
- Motivos en español para las cinco palabras clave del ADR y además `maximum`; el resto, «no cumple la regla «x» del esquema» (`ErrorMessages.ForKeyword`). Sin texto de la librería (`not`, subesquema `false`): «no cumple el esquema (<ruta en el esquema>)».
- No se informan las ramas `if` ni las alternativas de `anyOf`/`oneOf` cuando alguna se cumple (`SchemaValidator.Applies`).
- Orden: línea, clave (ordinal) y motivo (ordinal).
- API: `new SchemaValidator(schemaText).Validate(file, document)`; recibe el árbol ya leído, para que la migración (historia 007) quepa entre lectura y validación. Un esquema mal escrito lanza la excepción de la librería.
- Mensaje de sintaxis: se quita `LineNumber: n |` y se conserva `BytePositionInLine` (`JsoncReader.WithoutLineNumber`).

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md
- Desbloquea: historias 005, 009, 010 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado; ver «Desviaciones»
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (rendimiento N/A, historia 011) · **Desviaciones**: sin soak (no existe SimCli; aceptada por el usuario); 6 archivos en lugar de 4 (dentro del límite, aceptado) · **Evidencias**: tras `git merge main`, `dotnet build TheGrass.sln` con 0 advertencias, `dotnet test tests/Simulation.Tests` 1004/1004 y `dotnet format TheGrass.sln --verify-no-changes` sin cambios; test `3ae3e3e` antes que feat `2b6d2bf`, refactor `e92816c` aparte
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo), sin cambios obligatorios; sugerencias en deuda técnica (TD-026 a TD-029) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Todas las de «Decisiones propias» (arriba) · se quedan, 2026-12-04
