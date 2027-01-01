# Historia 031: `funerary_species` se valida contra el catálogo de especies con `x-ref`

> **Épica**: ciclo-de-vida · **Estado**: Implementada · **Capa**: Núcleo · **Tipo**: Datos · **Estimación**: S
> **Origen**: hallazgo 2 (medio) de `2026-12-19-ciclovida-recursos-revision-independiente.md` (r397): `lifecycle.schema.json:135-141` no lleva `x-ref`; `BaseGameContent.cs:122` llama a `LifecycleBinding.Parameters()` sin especies, así que `FuneraryTreesExist` (`LifecycleBinding.cs:227-237`) no comprueba nada; los comentarios de `LifecycleBinding.cs:37-39` y `lifecycle.jsonc:88` dicen que vegetación no tiene catálogo, pero existe `data/ecology/vegetation/species.jsonc` (`SpeciesBinding.cs:13`, tabla `species`). Una errata o un mod que retire una especie pasa la carga y falla tarde, al plantar el árbol del difunto.
> **Especificación**: `colonos/ciclo-de-vida` (aprobada) y las reglas de datos (`data.md`: «una referencia a un ID de otra tabla se declara con `x-ref`») · **ADR**: ADR-0007

## Criterios de aceptación
- [x] CA-H031-1: `"x-ref": "species"` en los `items` de `funerary_species` del esquema; el `ReferenceValidator` ya cubre los archivos de parámetros.
- [x] CA-H031-2: se retira el parámetro `vegetationSpecies` y `FuneraryTreesExist`, y se corrigen los comentarios obsoletos.
- [x] CA-H031-3: test: una especie inexistente (`"popler"`) da error de carga con su línea; el dato base carga sin error.
- [x] CA-H031-4: sin cambio de hash.

## Archivos
Producción: ≤ 3 (`lifecycle.schema.json`, `LifecycleBinding.cs`, `BaseGameContent.cs`; y `lifecycle.jsonc` solo por el comentario). Recontar contra `main`.

## Dependencias
Depende de: ciclo-de-vida 026 (`Lista`, no hecha; esta historia no necesita su soak) y registro-de-contenido (hecha). Registro: `hallazgos-abiertos.md` (r397).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo validación de carga)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~Settlers.Lifecycle.LifecycleD"` -> Con error: 2, Superado: 104.
- `Load_UnknownFuneraryTree_IsRejectedByNameWithItsLine("popler"/"baobab")`: `Assert.Throws() Failure: No exception was thrown`.

**Verde final**: `dotnet test tests/Simulation.Tests -m:1` filtrado a `Settlers|Session|Content|Guardado|SimCli`, con las lentas -> 3488 pasan, 0 fallan; `dotnet format --verify-no-changes` de lo tocado limpio. CA-H031-4: el cambio solo afecta a la validación de carga.

Tras traer `main` (2027-01-01): rápidas de la solución en verde (simulación: 12464 pasan, 0 fallan, 1 omitida); lentas de `Settlers`, `Session`, `Content` y `SimCli` en Release, 452 pasan, 0 fallan; `dotnet format` de lo tocado limpio; SimCli con río `--seed 1 --days 1`: 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios.

## Revisión de código
Autorrevisión (2026-12-24), `tools/comprobar-premisas.ps1` sin hallazgos. APPROVED: la referencia la comprueba `ReferenceValidator` y no queda código propio; `BaseGameContent.cs` no necesitó cambios (ya cargaba la tabla `species`). Sin sugerencias.

Revisión independiente (`previa-r748-errores-ciclo.md`, 2026-12-24): sin defectos de comportamiento. Falta su repaso de los arreglos.
