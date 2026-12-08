# Historia 016: Operaciones `add_to` y `remove_from` sobre listas

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha — vertical slice (ADR-0021 D12)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-registro-016
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: criterios de ADR-0021 D12 y ADR-0007
**Requisitos**: TR-datos-006
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D12; ADR-0007 (estado: aprobado)
**Resumen del ADR**: dos operaciones más sobre un campo de lista de una entrada existente: `add_to` añade al final los valores que no estén, en el orden dado; `remove_from` quita los que estén (nombres de ADR-0026; los ADR 0007 y 0021 las citan como `anadir_a` y `quitar_de`).
**Versión del ADR**: ADR-0021 2026-12-06 (nota de nombres); ADR-0007 2026-12-06 (nota de nombres)
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada entrada guarda su origen; el compuesto se revalida.
- Prohibido: resolver por el orden de un contenedor.
- Límite: 500 ms por mod (a confirmar).

## Criterios de aceptación
- [x] CA-RC016-1: GIVEN una entrada con la lista [a, b] y una capa con `add_to` [b, c, d] THEN queda [a, b, c, d] y la entrada tiene como origen la capa.
- [x] CA-RC016-2: GIVEN `remove_from` [a, z] THEN se quita `a` y `z` se ignora.
- [x] CA-RC016-3: GIVEN cualquiera de las dos sobre un campo que no es lista de escalares, o sobre un ID ausente THEN error de validación con archivo y clave. `[decisión del usuario, 2026-12-03: confirmada la recomendada: sobre un ID ausente es error, como parchear]`
- [x] Determinismo: mismas capas en el mismo orden, mismo resultado y mismo hash.
- [x] Rendimiento: ver historia 011. Medido aparte (ver Evidencias).

Tests (`ListLayerOperationTests`): CA-1 `TryCompose_AddTo_*`; CA-2 `TryCompose_RemoveFrom*`; CA-3 `TryCompose_ListChangeOfAnAbsentId_IsAnError`, `TryCompose_ListChangeOfWhatIsNoListOfScalars_IsAnError` y `TryBuild_ListChangeThatDoesNotFit_PutsTheModInError`; determinismo `TryBuild_SameListLayersTwice_GivesTheSameContentAndHash`.

## Notas de implementación
- La sintaxis en el archivo de capa la fija esta historia junto al esquema de capas (ADR-0021 D12).
- Sintaxis fijada: el cambio es un objeto con el `id` de la entrada y, bajo el nombre de cada lista, los valores que se añaden o se quitan: `{ "id": "firewood", "tags": ["b", "c"] }`. Una lista dentro de un objeto se escribe anidada, como en `patch`. Cómo declara el archivo de un mod la operación y la tabla sigue sin decidir: no existe aún el lector de archivos de mod.

## Decisiones propias
1. Decidido (2026-12-08): la sintaxis es la misma que la de `patch` (`id` y listas, con objetos anidados): `{ "id": "firewood", "tags": ["b", "c"] }`.
2. Decidido (2026-12-08): `add_to` sobre una lista que la entrada no tiene la crea y el esquema juzga el resultado; así dos mods pueden añadir a una lista opcional sin pisarse.
3. Decidido (2026-12-08): `remove_from` sobre una lista que la entrada no tiene es error, como un ID ausente; así se ven las erratas en el nombre del campo.
4. Decidido (2026-12-08): los números se comparan por valor (`1` es igual a `1.0`); un texto nunca es igual a un número ni a un booleano.
5. `remove_from` quita todas las apariciones de cada valor; `add_to` no repite un valor dado dos veces. Una lista que se queda vacía se conserva como `[]` y la juzga el esquema.
6. Nombres `add_to` y `remove_from`: no son decisión propia, los fija ADR-0026 (tabla de equivalencias) y el manifiesto.

## Desviaciones
- La ruta de tests de la historia (`tests/Simulation.Tests/Datos/`) no existe: se usa `tests/Simulation.Tests/Content/`.
- El mensaje de error nuevo está en `LayerComposer` y no en `ErrorMessages.cs`, que quedaba fuera de los reclamos de la sesión.
- Para no tocar `LayerTableSchema.cs` (fuera de los reclamos), `LayerValidator` le pide que lea `add_to` y `remove_from` como un `patch`.
- `/soak-test` aplazado: SimCli no existe (respuesta dada para esta sesión).
- No consta un `/story-readiness` previo de esta historia en la sesión.
- No hay un test propio de las dos operaciones a través de `ContentLoader` con mods; usan el mismo camino de capas que sí se prueba.
- Cómo declara el archivo de un mod la operación y la tabla sigue sin decidir, porque aún no hay lector de archivos de mod (TD-241).

## Fuera de alcance
- Orden efectivo (014).

## Archivos
- src/Content/ContentLayer.cs
- src/Content/LayerComposer.cs
- src/Content/LayerValidator.cs
- tests/Simulation.Tests/Content/ListLayerOperationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Content/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ListLayerOperationTests` con solo los valores `AddTo`/`RemoveFrom` y un `NotImplementedException` en `LayerComposer.Apply`:
- `Con error: 31, Superado: 0, Total: 31`.
- 22 casos: `System.NotImplementedException` (los de `TryCompose_*`).
- 9 casos (`TryBuild_*`): la capa de lista se leía como entrada completa (`Assert.Empty() Failure`, `Assert.DoesNotContain() Failure` por `required key is missing`, `Assert.Contains() Failure`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 3710 (Simulation) + 598 (Presentation) pasan, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios.

**Medida de coste** (test temporal, no commiteado; Release, mejor de 15; componer 200 entradas con un mod que cambia las 200):

| Lista / valores | `patch` | `add_to` | `remove_from` |
|---|---|---|---|
| 5 / 3, textos | 0,50 ms | 1,01 ms | 0,90 ms |
| 50 / 20, textos | 0,41 ms | 4,16 ms | 3,79 ms |
| 50 / 20, números | 0,49 ms | 5,69 ms | 5,00 ms |

La primera implementación (comparar cada valor con cada uno) daba 47 ms en el último caso; el refactor la hizo lineal. `add`, `replace` y `patch` no ganan coste. Presupuesto: 500 ms por mod.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ContentLayer.cs, LayerComposer.cs, LayerValidator.cs, ListLayerOperationTests.cs
1. El mensaje `NotAListOfScalars` vive en `LayerComposer` y los demás en `ErrorMessages` — Consecuencia: quien revise o cambie los textos para modders puede saltárselo — Propuesta: arreglar al integrar, o deuda (disparador: la próxima historia que toque `ErrorMessages.cs`)
2. `LayerValidator.EntryFindings` disfraza `add_to`/`remove_from` de `patch` para llamar a `LayerTableSchema.ValidateEntry` — Consecuencia: si `ValidateEntry` gana algo propio de `patch`, se aplicará también a las listas sin que se vea — Propuesta: deuda (disparador: la próxima historia que toque `LayerTableSchema.cs`; que reciba «es parcial»)
3. `LayerComposer` junta componer capas y operar sobre listas (unas 220 líneas) — Consecuencia: ninguna hoy — Propuesta: deuda (disparador: una operación de capa más; extraer las listas a su archivo)
4. Un valor que no es lista, cuando el esquema no lo detecta solo, da un error con el ID del mod y la clave pero sin archivo ni línea, como el resto de errores de composición (ADR-0007, pregunta 1) — Consecuencia: el modder busca el cambio por su clave — Propuesta: descartar

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-009-validacion-de-capas.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. Aplazado: SimCli no existe.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. No aplica: no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: soak aplazado (no existe SimCli) y las de `## Desviaciones` · **Evidencias**: `ListLayerOperationTests`; tras `git merge main`, build sin warnings, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln` en verde en tres pasadas (3775 de Simulation y 598 de Presentation, sin omitidos)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencias 1 a 3: TD-238 a TD-240; la 4, descartada) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Sintaxis de `add_to` y `remove_from` igual que la de `patch` (`LayerComposer.cs`) · se queda, 2026-12-08
- `add_to` crea la lista que no existe (`LayerComposer.cs`) · se queda, 2026-12-08
- `remove_from` sobre una lista que no existe es error (`LayerComposer.cs`) · se queda, 2026-12-08
- Los números se comparan por valor (`LayerComposer.cs`) · se queda, 2026-12-08
- `remove_from` quita todas las apariciones, `add_to` no repite y una lista vacía se conserva como `[]` (`LayerComposer.cs`) · se queda con el cierre «recomendadas»; no se preguntó por separado
