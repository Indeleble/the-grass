# Historia 005: Convenciones de esquema: unidades, `_mundo` y un solo dueño

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-005
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 4 (k se aplica a los flujos); revisión cruzada 2026-11-30b, N-A1 y N-A3
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b; criterios de ADR-0007 (Decisión 7 y 8, «Criterios de validación»)
**Requisitos**: TR-datos-004, TR-datos-005
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: cada campo numérico declara `x-clase` (`natural` o `mundo`) y, si es flujo, `x-flujo`; el nombre acaba en `_mundo`, tras la unidad, si y solo si es `mundo`; cada parámetro tiene un dueño (`x-duena`) y se cita por clave.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `x-clase` en cada campo numérico; `_mundo` si y solo si es `mundo`; un dueño por parámetro, citado por clave.
- Prohibido: copiar un valor en dos archivos.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC005-1: GIVEN un esquema con un campo numérico sin `x-clase`, uno `mundo` sin `_mundo`, uno `natural` con `_mundo` y uno con `_mundo` antes de la unidad THEN la comprobación nombra los cuatro. — `SchemaConventionsTests.Check_FourViolations_NamesTheFourWithFileLineAndKey`
- [x] CA-RC005-2: GIVEN la misma clave de parámetro en dos esquemas o dos archivos THEN falla nombrando la clave y los dos sitios; GIVEN un esquema sin `x-duena` THEN falla. — `ParameterOwnershipTests.Check_SameKeyInTwoSchemas_…`, `Check_SameKeyInTwoDataFiles_…`, `Check_SchemaWithoutOwner_Fails`
- [x] CA-RC005-3: GIVEN un archivo que cita `necesidades.jornada_max_h` por clave y la clave existe THEN pasa; si no existe, error con archivo y clave. — `Check_CitationOfAnExistingKey_Passes`, `Check_CitationOfAnAbsentKey_FailsNamingFileAndKey`
- [x] CA-RC005-4: GIVEN un conjunto de esquemas correcto THEN la comprobación pasa y dice cuántos esquemas recorrió. — `Check_CorrectSchemas_PassesAndTellsHowManyItWalked`, `Check_CorrectSet_PassesAndTellsHowManySchemasItWalked`
- [x] Determinismo: errores en orden estable de archivo y clave. — `Check_SeveralFilesInAnyOrder_…`, `Check_SeveralErrorsInAnyOrder_…`
- [ ] Rendimiento: ver historia 011.

## Notas de implementación
- La clave citada de CA-RC005-3 es solo un ejemplo de prueba en memoria.
- La forma exacta de la cita por clave en un archivo: [decisión del usuario, 2026-12-03: confirmada la recomendada: una cadena `<sistema>.<clave>` en un campo que su esquema marca con `x-cita`; ADR-0007 solo dice «por clave»]
- La prueba «cada esquema describe su registro tipado» (pregunta 4) la escribe la historia de cada esquema.

## Fuera de alcance
- Esquemas de cada sistema.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/ParameterOwnership.cs
- src/Content/SchemaTree.cs
- src/Content/ErrorMessages.cs
- tests/Simulation.Tests/Datos/SchemaConventionsTests.cs
- tests/Simulation.Tests/Datos/ParameterOwnershipTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SchemaConventionsTests|FullyQualifiedName~ParameterOwnershipTests"
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Content.SchemaConventions.Check(IReadOnlyList`1 schemas)
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Content.ParameterOwnership.Check(IReadOnlyList`1 schemas, IReadOnlyList`1 data)
Con error! - Con error: 41, Superado: 0, Omitido: 0, Total: 41
```
**Verde final** (lo rellena /dev-story):

```
dotnet build                            0 advertencias, 0 errores
dotnet format --verify-no-changes       sin cambios
dotnet test tests/Simulation.Tests      Con error: 0, Superado: 1095, Total: 1095 (41 de esta historia)
```

## Desviaciones
- Sin `/soak-test`: aplazado hasta que exista SimCli (decisión del usuario; desviación aceptada). La historia no cambia `src/Simulation`.
- Manifiesto: la historia citaba 2026-12-03c; actualizada a 2026-12-04c. Las reglas de la capa `Content` que cita no cambian.
- 6 archivos en lugar de los 4 previstos (`SchemaTree.cs` y `ErrorMessages.cs`): en el límite.
- Sin subagentes: implementó y revisó la propia sesión (`.claude/rules/sesiones.md`, ahorro de tokens).

## Decisiones propias
- [decisión del usuario, 2026-12-04: aceptada la recomendada] Parámetro es cada clave de la raíz de un esquema o de un archivo, salvo `$schema` y `version_esquema`; lo de dentro de sus valores son campos y puede repetirse. Una tabla repartida en dos archivos se señala como repetida.
- [decisión del usuario, 2026-12-04: aceptada la recomendada] Una clave citada existe si la declara un esquema cuyo `x-duena` es el sistema citado; no se exige que un archivo le dé valor.
- [decisión del usuario, 2026-12-04: aceptada la recomendada] `_mundo` en medio de un nombre solo es falta si el campo es `mundo`; en uno `natural` es una palabra (`paso_mundo_s`).
- Es numérico un campo con `type` `integer` o `number`, o `const` o `enum` con números, también dentro de listas, mapas, ramas y `$ref`. `x-clase` va en el campo o en la definición a la que remite.
- Un `$ref` que no se puede seguir dentro del mismo esquema es un error.
- `x-cita: true` va en el esquema de la propia cadena (en una lista, en sus `items`).
- La pareja archivo de datos–esquema la entrega quien llama (`DataFile`); la comprobación no resuelve `$schema`.
- Los parámetros repetidos se anotan en el segundo sitio en orden ordinal de archivo, y el motivo nombra el primero.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-004-validacion-por-esquema.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia `src/Simulation` ni `data/`; desviación aceptada.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (aplazado: rendimiento, a la historia 011) · **Desviaciones**: sin soak (no existe SimCli; aceptada por el usuario); 6 archivos en vez de 4 (aceptado) · **Evidencias**: `SchemaConventionsTests` y `ParameterOwnershipTests`; build sin warnings, `dotnet format` sin cambios y 1095/1095 tests; `dc48023` (test) antes que `e06f1e3` (feat)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios; sugerencias anotadas como deuda (TD-035 a TD-042) · **Captura revisada por**: N/A
**Para la historia siguiente que cree esquemas**: la primera historia que cree esquemas en `data/` debe añadir el test que pase `SchemaConventions.Check` y `ParameterOwnership.Check` sobre los archivos reales.

## Decisiones fuera del diseño
- Las tres de «Decisiones propias» sobre qué es un parámetro, cuándo existe una cita y `_mundo` en medio de un nombre (`ParameterOwnership.cs`, `SchemaConventions.cs`) · se quedan, 2026-12-04
- Qué campo es numérico y dónde va `x-clase`; un `$ref` que no se puede seguir es error; `x-cita` va en el esquema de la cadena; la pareja datos–esquema la entrega quien llama; el repetido se anota en el segundo sitio en orden ordinal (misma sección) · se quedan, 2026-12-04
