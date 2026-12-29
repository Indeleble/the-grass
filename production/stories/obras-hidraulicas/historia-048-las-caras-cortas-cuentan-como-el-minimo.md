# Historia 048: Las caras cortas cuentan como el mínimo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1143-caras-cortas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (decisión del usuario sobre el hallazgo 1 de la revisión r1140)

## Contexto
**Especificación**: `agua/obras-hidraulicas` (aprobada), casos límite 17 y 18.
**Pruebas**: CA-23.
**ADR**: ADR-0020 (aprobado), nota del 2026-12-29 «largo mínimo de cara».
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `ChannelQuantisation.Of` da a una cara más corta que el mínimo el largo mínimo; las demás no cambian. Test antes (aserción que falla: una cara de 10 cm da 10 y se esperan 100). `Row_ShorterThanTheMinimum_TakesTheMinimum`.
- [x] La fila de la rejilla, el guardado y el trazo aceptado no cambian. `AFaceShorterThanTheMinimum_GoesWithTheMinimum_AndTheGridKeepsItsLength`; el guardado escribe la fila de la rejilla y el trazo sigue con `MinLengthMm`, sin tocar.
- [x] Con una cara de 1 cm y una zanja de 1,2 m llena junto a un río de 1 m, los subpasos son los de una cara de 1 m (243 antes del factor del canal; el test fija el número con el factor). 303 con el factor, frente a 30.274 sin el mínimo: `Plan_WithAFaceOfOneCentimetre_TakesTheSubstepsOfTheMinimum`.
- [ ] Medida (hecha; **falta que el usuario dé el valor por bueno**, porque frente a la referencia escrita aquí pasa del 5 %; ver «Medida»), sobre una acequia con un tramo de 10 cm y otro de 1 cm: Courant ≤ 1 en cada subpaso, balance de masa exacto y diferencia de caudal a la salida frente a la misma acequia sin recorte y con los subpasos que pida. Se anota; si pasa del 5 %, se dice antes de dar el valor por bueno.
- [x] El área de la zanja de una celda (`DitchCells`) usa el largo recortado: se anota cuánto crece en una cara de 1 cm y el balance sigue exacto. Con 0,5 m de ancho: de 3.550 a 6.025 cm² (×1,7) junto a una cara de 1,41 m, y de 275 a 5.000 cm² (×18) junto a la de 10 cm: `TheDitchOfACellByAFaceOfOneCentimetre_GrowsToTheMinimum`.

## Archivos
Producción: 5.
- src/Simulation/Water/ChannelQuantisation.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterSolverParameters.cs
- src/Simulation/Session/SessionWater.cs
Tests: `ChannelQuantisationTests.cs`, `ChannelSubstepTests.cs`, `ChannelEditsInputTests.cs`, `ChannelShortFaceTests.cs` (nuevo) y los que crean los parámetros, también los de `tests/WaterGpu.Harness`.

## Fuera de alcance
- Cambiar qué trazos se aceptan.

## Qué cambia en el hash, la huella y el soak
Sin acequias, nada. Con caras cortas, el agua de esas acequias.

## Dependencias
- Depende de: 047.
- Desbloquea: 012a, 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --no-build --filter "Category!=Slow&(FullyQualifiedName~ChannelQuantisation|FullyQualifiedName~ChannelEditsInput|FullyQualifiedName~ChannelSubstepTests.Plan|FullyQualifiedName~ChannelShortFace)"` → 13 fallan, 26 pasan:
```
Row_ShorterThanTheMinimum_TakesTheMinimum(lengthMm: 100): Expected LengthCm = 100, Actual LengthCm = 10
Plan_WithAFaceOfOneCentimetre_TakesTheSubstepsOfTheMinimum: Expected 303, Actual 30274
AFaceShorterThanTheMinimum_GoesWithTheMinimum_AndTheGridKeepsItsLength: Expected 100, Actual 1
TheDitchOfACellByAFaceOfOneCentimetre_GrowsToTheMinimum(otherCm: 10): Expected 5000, Actual 275
MinimumOfData_GoesToTheNearestCm: NotImplementedException
```
**Verde final**: rápidas de `TheGrass.sln`: 3749 + 11688 pasan, 0 fallan, 1 omitido. Lentas en Release: `Water` y `Content` 411, `Session` 39, `SimCli` 30; 0 fallan. Build y formato sin avisos; `tests/WaterGpu.Harness` compila (no se ha ejecutado). SimCli `-c Release --seed 1 --days 1` con río: día 1 12:00 `53c88b320adbd892`, igual que la referencia.

### Medida
Un estanque se vacía 20 pasos por una acequia de 0,5 m con una cara de 10 cm y otra de 1 cm; el caudal es el de los 10 últimos, en unidades de 0,1 L.

| Caras | Subpasos | Con el mínimo de 1 m | Mismo largo total en caras iguales | Diferencia |
|---|---|---|---|---|
| 10 | los del planificador (108) | 137.997 | 137.590 | +0,3 % |
| 30 | los del planificador (105) | 117.257 | 118.010 | −0,6 % |
| 10 | por 4 | 144.191 | 152.274 | −5,3 % |
| 30 | por 4 | 113.106 | 116.482 | −2,9 % |

- Courant máximo 0,911 y balance exacto en los cuatro casos con el mínimo.
- **Frente a la referencia que pedía la ficha (las mismas caras con su largo real y sus subpasos) la diferencia es del +92,5 % (10 caras: 137.997 contra 71.695) y del +95,9 % (30: 117.257 contra 59.865).** Pasa del 5 %, pero esa referencia no vale: su Courant llega a 1,95 y 2,27 con los 11.618 y 12.474 subpasos que pide, y no converge (10 caras, 5 pasos tras otros 5: 38.423, y 20.691 con el triple de subpasos, cuando una acequia más larga sin caras cortas da 75.951). Las caras diminutas estrangulan el caudal; el mínimo lo corrige.
- `[PREGUNTA: aplicada la recomendada: se mantiene 1 m y el test compara con el mismo largo en caras iguales (≤ 5 %)]`
- Las filas «por 4» y las de largo real son de una sonda temporal; el test guarda las dos primeras.

### Decisiones propias
- El mínimo se redondea a cm, mitades hacia arriba, como el largo de la cara.
- Lo lee `WaterSimulation` de `WaterSolverParameters` y se lo da a `water.inputs`: un archivo más que los previstos.

## Revisión de código
Repaso de la propia sesión, sin defectos abiertos. Falta la revisión independiente de la rama (`sesiones.md`, «Revisión independiente antes de integrar»).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
