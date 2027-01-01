# Historia 030: La cadencia de publicación del ciclo de vida se lee de `data/` y se usa

> **Épica**: ciclo-de-vida · **Estado**: Implementada · **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgo 1 (medio) de `2026-12-19-ciclovida-recursos-revision-independiente.md` (r397): `data/settlers/lifecycle/lifecycle.jsonc:94-101` y su esquema (`lifecycle.schema.json:35, 142-155`) declaran `publication_cadence` con `"step"`/`"daily"`, pero `LifecycleBinding.TypedParameters` (`src/Content/LifecycleBinding.cs:51-83`) no lo lee, `SettlerPublication.Publish` (`SettlerPublication.cs:89-110`) tiene la forma fija y `PublicationCadences.Parse` (`src/Simulation/Publication/PublicationCadence.cs:23-30`) solo acepta `"daily"` y `"per_step"`.
> **Especificación**: `colonos/ciclo-de-vida` y `partida/publicacion-a-la-vista` (aprobadas) · **ADR**: ADR-0007, ADR-0029
> `[PREGUNTA: aplicada la recomendada: conectarlo en vez de quitar el campo de data/. Si el usuario no quiere que sea ajustable, la alternativa es quitar el campo de data/ y del esquema (2 archivos más el test)]`

## Criterios de aceptación
- [x] CA-H030-1: el vocabulario coincide: el esquema y los datos usan `per_step`/`daily` (o `Parse` traduce `step`); el dato base carga sin excepción.
- [x] CA-H030-2: `LifecycleBinding` lo lee a un registro tipado y `SettlerPublication` publica cada dato con `writer.Publish(cadence, …)`; el dato deja de ser inerte.
- [x] CA-H030-3: test: una cadencia distinta de la base cambia la forma publicada (hoy el único test lee el JSON del archivo, no el comportamiento).
- [x] CA-H030-4: sin cambio de hash con la cadencia base.

## Archivos
Producción: ≤ 4 (`lifecycle.schema.json`/`lifecycle.jsonc`, `LifecycleBinding.cs`, `SettlerPublication.cs`, `PublicationCadence.cs` si traduce). Recontar contra `main`.

## Dependencias
Depende de: ciclo-de-vida 026 (`Lista`, no hecha; esta historia no necesita su soak) y publicacion-a-la-vista 008 (hecha). Registro: `hallazgos-abiertos.md` (r397).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~LifecycleDefinitionTests|FullyQualifiedName~SettlerPublicationTests"` -> Con error: 8, Superado: 67.
- `Publish_TheLivingRowDaily_*` y `Publish_TheSummaryDaily_*`: `Assert.Equal() Failure: Expected: 0, Actual: 1` (se copian filas aunque la cadencia sea diaria).
- `BaseData_Typed_ExposesThePublicationCadences`: `Expected: ... Identity = Daily ... Actual: ... Identity = None`.
- `Load_ADifferentCadenceWithinTheLivingRow_IsRejectedByName`, `...TheDatumDoesNotHave(summary, "step")`: `Assert.Throws() Failure: No exception was thrown`.

**Verde final**: `dotnet test tests/Simulation.Tests -m:1` filtrado a `Settlers|Publicacion|Content|Session` -> 3246 pasan, 0 fallan; `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpio. Tras el refactor de TD-252, `Settlers|Publicacion` -> 1001 pasan.

Tras traer `main` (2027-01-01): rápidas de la solución en verde (simulación: 12464 pasan, 0 fallan, 1 omitida); lentas de `Settlers`, `Session`, `Content` y `SimCli` en Release, 452 pasan, 0 fallan; `dotnet format` de lo tocado limpio; SimCli con río `--seed 1 --days 1`: 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios.

Archivos de producción (6): `lifecycle.jsonc`, `lifecycle.schema.json`, `LifecycleBinding.cs`, `LifecycleDefinition.cs`, `SettlerPublication.cs`, `SessionProcesses.cs`.
Deuda: TD-380 queda resuelta por esta historia; TD-252 pagada en `refactor` aparte.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] `identity` y `death` solo admiten `daily`: sus fichas llevan texto y no tienen forma por paso.
- [PREGUNTA: aplicada la recomendada] `age`, `stage` y `pregnancy` viajan en una fila: la carga exige la misma cadencia.
- `daily` = objeto construido al cambiar el día o una ficha (ADR-0010 D4, forma B).
- `step` pasa a `per_step` sin migración de esquema: no hay versión publicada ni mods.
- Las cadencias no entran en el hash de contenido (solo afectan a la vista).

## Revisión de código
Autorrevisión sobre `de61f9be..HEAD`, tras el filtro sin modelo (`comprobar-premisas`: sin hallazgos). Sin defectos.
- Arquitectura y determinismo: la publicación solo lee; `Publish_DoesNotChangeTheHash` sigue en verde.
- TDD: `test` antes que `feat`.
- Menor, sin cambio: `SheetsDatum.CopyTo` es inalcanzable desde `data/` (el esquema lo impide) y lanza.

Revisión independiente (`previa-r748-errores-ciclo.md`, 2026-12-24): sin defectos de comportamiento. Falta su repaso de los arreglos.
