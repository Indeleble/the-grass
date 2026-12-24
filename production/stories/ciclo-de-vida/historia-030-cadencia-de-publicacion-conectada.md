# Historia 030: La cadencia de publicación del ciclo de vida se lee de `data/` y se usa

> **Épica**: ciclo-de-vida · **Estado**: En curso · **Capa**: Núcleo · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgo 1 (medio) de `2026-12-19-ciclovida-recursos-revision-independiente.md` (r397): `data/settlers/lifecycle/lifecycle.jsonc:94-101` y su esquema (`lifecycle.schema.json:35, 142-155`) declaran `publication_cadence` con `"step"`/`"daily"`, pero `LifecycleBinding.TypedParameters` (`src/Content/LifecycleBinding.cs:51-83`) no lo lee, `SettlerPublication.Publish` (`SettlerPublication.cs:89-110`) tiene la forma fija y `PublicationCadences.Parse` (`src/Simulation/Publication/PublicationCadence.cs:23-30`) solo acepta `"daily"` y `"per_step"`.
> **Especificación**: `colonos/ciclo-de-vida` y `partida/publicacion-a-la-vista` (aprobadas) · **ADR**: ADR-0007, ADR-0029
> `[PREGUNTA: aplicada la recomendada: conectarlo en vez de quitar el campo de data/. Si el usuario no quiere que sea ajustable, la alternativa es quitar el campo de data/ y del esquema (2 archivos más el test)]`

## Criterios de aceptación
- [ ] CA-H030-1: el vocabulario coincide: el esquema y los datos usan `per_step`/`daily` (o `Parse` traduce `step`); el dato base carga sin excepción.
- [ ] CA-H030-2: `LifecycleBinding` lo lee a un registro tipado y `SettlerPublication` publica cada dato con `writer.Publish(cadence, …)`; el dato deja de ser inerte.
- [ ] CA-H030-3: test: una cadencia distinta de la base cambia la forma publicada (hoy el único test lee el JSON del archivo, no el comportamiento).
- [ ] CA-H030-4: sin cambio de hash con la cadencia base.

## Archivos
Producción: ≤ 4 (`lifecycle.schema.json`/`lifecycle.jsonc`, `LifecycleBinding.cs`, `SettlerPublication.cs`, `PublicationCadence.cs` si traduce). Recontar contra `main`.

## Dependencias
Depende de: ciclo-de-vida 026 y publicacion-a-la-vista 008 (hechas). Registro: `hallazgos-abiertos.md` (r397).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial:** `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~LifecycleDefinitionTests|FullyQualifiedName~SettlerPublicationTests"` -> Con error: 8, Superado: 67.
- `Publish_TheLivingRowDaily_*` y `Publish_TheSummaryDaily_*`: `Assert.Equal() Failure: Expected: 0, Actual: 1` (se copian filas aunque la cadencia sea diaria).
- `BaseData_Typed_ExposesThePublicationCadences`: `Expected: ... Identity = Daily ... Actual: ... Identity = None`.
- `Load_ADifferentCadenceWithinTheLivingRow_IsRejectedByName`, `...TheDatumDoesNotHave(summary, "step")`: `Assert.Throws() Failure: No exception was thrown`.
