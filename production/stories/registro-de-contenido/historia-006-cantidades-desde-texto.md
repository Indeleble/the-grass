# Historia 006: Cantidades y fracciones desde el texto de `data/`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-contenido-006
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (consumos pequeños exactos)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0004 (D4, «Criterios de validación» 8)
**Requisitos**: TR-datos-001, TR-determinismo-004
**ADR**: ADR-0004 — Cantidades exactas (estado: aprobado); ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: una cantidad decimal se convierte a su unidad mínima desde el texto, sin `double`; si no es múltiplo, la carga falla; un factor se convierte a `Ratio`; un real se lee como `double` con cultura invariante.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0007 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cantidades y fracciones convertidas desde el texto sin pasar por `double`; unidad en el nombre del campo.
- Prohibido: redondear en silencio.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC006-1: GIVEN `0.000336` en un campo `_m3` THEN son 336 cm³; `0.0168` son 16.800 cm³; una masa en `_kg` pasa a g y una duración en `_s` o `_h` a ms. — `TryVolume_CubicMetres_GivesCubicCentimetres`, `TryMass_Kilograms_GivesGrams`, `TryDuration_SecondsOrHours_GivesMilliseconds`, `TryWater_Litres_GivesTenthsOfLitre`
- [x] CA-RC006-2: GIVEN `0.0000001` en un campo `_m3` THEN la carga falla con archivo, línea y clave. — `TryVolume_NotAMultipleOfTheUnit_FailsWithFileLineAndKey`, `TryVolume_ValueWithoutExactAmount_Fails`
- [x] CA-RC006-3: GIVEN `0.25` y `"4/1461"` en campos de factor THEN quedan 1/4 y 4/1461; denominador 0 o texto mal formado es un error con archivo y clave. — `TryFactor_DecimalOrFraction_GivesTheExactRatio`, `TryFactor_ZeroDenominatorOrBadText_FailsWithFileAndKey`
- [x] CA-RC006-4: GIVEN un parámetro real y la cultura `es-ES` THEN se lee igual que con la invariante. — `TryReal_SpanishCulture_ReadsAsTheInvariantOne`
- [x] Determinismo: la conversión usa el texto del número, no su `double`. — `TryVolume_ValueWithoutExactAmount_Fails("1.0000000000000000000000000000001")`
- [x] Rendimiento: sin impacto esperado — una vez al cargar.

## Notas de implementación
- El texto del número sale del lector (`JsonElement.GetRawText` o el token de `Utf8JsonReader`).
- La unidad del agua es 0,1 L. Las unidades mínimas son constantes técnicas.
- De la revisión de la 004 (TD-026): le toca un test con un número enorme (como `1e400`), que podría lanzar una excepción en vez de dar un error con archivo, línea y clave.

## Fuera de alcance
- Qué campos existen: los esquemas de cada sistema.

## Archivos
- src/Content/QuantityConverter.cs
- src/Content/FileReport.cs (extraído de `SchemaValidator`)
- src/Content/SchemaValidator.cs
- src/Content/JsoncReader.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/QuantityConverterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~QuantityConverterTests"`: fallan los tests de `QuantityConverterTests` (conversión, factor, real y unidad) por la firma sin implementar, y los dos de `Validate_EnormousNumber_GivesAnErrorWithFileLineAndKey` por TD-026:
```
Con error ...QuantityConverterTests.TryMassWaterAndDuration_NotAMultipleOfTheUnit_Fail
  System.NotImplementedException : The method or operation is not implemented.
Con error ...QuantityConverterTests.TryVolume_CubicMetres_GivesCubicCentimetres(field: "volumen_m3", number: "0.000001", expected: 1)
  System.NotImplementedException
Con error ...QuantityConverterTests.Validate_EnormousNumber_GivesAnErrorWithFileLineAndKey(key: "masa_kg")
  System.FormatException : One of the identified items was in an invalid format.
     at System.Text.Json.JsonElement.GetDecimal() ... at Json.Schema.MaximumKeyword.Evaluator
     at TheGrass.Content.SchemaValidator.SchemaErrors(...)
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1197 pasan, 0 fallan. `dotnet build`: 0 advertencias. `dotnet format --verify-no-changes`: sin cambios.
Commits: test `27c670c` → refactor `bb57e74` (`FileReport` a su archivo) → feat `bede498`.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario, aceptada). El cambio es de `Content`; no toca `Simulation`.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c (opción a). Los cambios intermedios no tocan las reglas de `Content`. Las versiones de los ADR coinciden.
- `/story-readiness` no se ha ejecutado en esta sesión.
- Implementado por la propia sesión, sin subagente (`.claude/rules/sesiones.md`, ahorro de tokens).
- TD-026 corregido aquí: `SchemaValidator` lanzaba `FormatException` con `1e400`. Ahora `JsoncReader` rechaza con archivo, línea y clave todo número que no cabe en `decimal`.

## Decisiones propias
`[decisión del usuario, 2026-12-04: confirmada la recomendada]` en todas:
- Agua: se lee de campos `_l` (×10, unidad 0,1 L). No hay conversión de agua escrita en `_m3` (`QuantityConverter.cs`, `WaterUnits`).
- Un factor numérico admite signo y exponente; la fracción `"n/d"` solo cifras sin signo ni espacios.
- Las cantidades negativas se convierten; el rango lo fija el esquema.
- Pedir un campo ausente o con la unidad de otra magnitud es un error del llamante (excepción), no un `ContentError`.
- No se admiten listas de cantidades (el puntero acaba en el índice, sin unidad en el nombre): ningún criterio las pide.
- Un número que no cabe en `decimal` (más de unos 7,9e28 en valor absoluto) se rechaza al leer, en cualquier campo, también en reales.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md; production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado: no existe SimCli (desviación aceptada).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: soak aplazado hasta que exista SimCli (aceptada por el usuario); desviación menor de ADR-0007 en el rechazo de números enormes (TD-050); `/story-readiness` no ejecutado; avisos anotados como deuda (TD-050 a TD-055); TD-026 cerrada · **Evidencias**: `QuantityConverterTests`; `dotnet test tests/Simulation.Tests` 1197/1197, `dotnet build` 0 advertencias y `dotnet format --verify-no-changes` sin cambios, repetidos al cerrar; soak y capturas N/A
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- El agua solo se lee de campos `_l` (×10, unidad 0,1 L) (`QuantityConverter.cs`, `WaterUnits`) · se queda, 2026-12-04
- Un factor numérico admite signo y exponente; la fracción `"n/d"` solo cifras sin signo ni espacios (`QuantityConverter.cs`, `TryFactor`) · se queda, 2026-12-04
- Las cantidades negativas se convierten; el rango lo fija el esquema (`QuantityConverter.cs`, `ReadAmount`) · se queda, 2026-12-04
- Pedir un campo ausente o con la unidad de otra magnitud es un error del llamante, no un `ContentError` (`QuantityConverter.cs`) · se queda, 2026-12-04
- No se admiten listas de cantidades (`QuantityConverter.cs`, `MinimumUnitsPerWritten`) · se queda, 2026-12-04
- Un número que no cabe en `decimal` se rechaza al leer, en cualquier campo, también en reales (`JsoncReader.cs`) · se queda, 2026-12-04
