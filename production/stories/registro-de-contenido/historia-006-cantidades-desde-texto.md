# Historia 006: Cantidades y fracciones desde el texto de `data/`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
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
- [ ] CA-RC006-1: GIVEN `0.000336` en un campo `_m3` THEN son 336 cm³; `0.0168` son 16.800 cm³; una masa en `_kg` pasa a g y una duración en `_s` o `_h` a ms.
- [ ] CA-RC006-2: GIVEN `0.0000001` en un campo `_m3` THEN la carga falla con archivo, línea y clave.
- [ ] CA-RC006-3: GIVEN `0.25` y `"4/1461"` en campos de factor THEN quedan 1/4 y 4/1461; denominador 0 o texto mal formado es un error con archivo y clave.
- [ ] CA-RC006-4: GIVEN un parámetro real y la cultura `es-ES` THEN se lee igual que con la invariante.
- [ ] Determinismo: la conversión usa el texto del número, no su `double`.
- [ ] Rendimiento: sin impacto esperado — una vez al cargar.

## Notas de implementación
- El texto del número sale del lector (`JsonElement.GetRawText` o el token de `Utf8JsonReader`).
- La unidad del agua es 0,1 L. Las unidades mínimas son constantes técnicas.
- De la revisión de la 004 (TD-026): le toca un test con un número enorme (como `1e400`), que podría lanzar una excepción en vez de dar un error con archivo, línea y clave.

## Fuera de alcance
- Qué campos existen: los esquemas de cada sistema.

## Archivos
- src/Content/QuantityConverter.cs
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

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md; production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
