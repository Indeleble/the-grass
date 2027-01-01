# Historia 048: Las caras cortas cuentan como el mínimo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1143-caras-cortas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (arreglos de la revisión r1147)

## Contexto
**Especificación**: `agua/obras-hidraulicas` (aprobada), casos límite 17 y 18.
**Pruebas**: CA-23.
**ADR**: ADR-0020 (aprobado), nota del 2026-12-29 «largo mínimo de cara».
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `ChannelQuantisation.Of` da a una cara más corta que el mínimo el largo mínimo; las demás no cambian. Test antes (aserción que falla: una cara de 10 cm da 10 y se esperan 100). `Row_ShorterThanTheMinimum_TakesTheMinimum`.
- [x] La fila de la rejilla, el guardado y el trazo aceptado no cambian. `AFaceShorterThanTheMinimum_GoesWithTheMinimum_AndTheGridKeepsItsLength`; el guardado escribe la fila de la rejilla y el trazo sigue con `MinLengthMm`, sin tocar.
- [x] Con una cara de 1 cm y una zanja de 1,2 m llena junto a un río de 1 m, los subpasos son los de una cara de 1 m (243 antes del factor del canal; el test fija el número con el factor). 303 con el factor, frente a 30.274 sin el mínimo: `Plan_WithAFaceOfOneCentimetre_TakesTheSubstepsOfTheMinimum`.
- [x] Medida (hecha; **valor de 1 m dado por bueno por el usuario, 2026-12-30**: el error del recorte es −4,9 % y −1,2 %, pero con muchas caras cortas pasa del 5 %; ver «Medida»), sobre una acequia con un tramo de 10 cm y otro de 1 cm: Courant ≤ 1 en cada subpaso, balance de masa exacto y diferencia de caudal a la salida frente a la misma acequia sin recorte y con los subpasos que pida. Se anota; si pasa del 5 %, se dice antes de dar el valor por bueno.
- [x] El área de la zanja de una celda (`DitchCells`) usa el largo recortado: se anota cuánto crece en una cara de 1 cm y el balance sigue exacto. Con 0,5 m de ancho: de 3.550 a 6.025 cm² (×1,7) junto a una cara de 1,41 m, y de 275 a 5.000 cm² (×18) junto a la de 10 cm. **Peor caso**, una acequia de una sola cara de 1 cm (no se divide entre dos): de 50 a 5.000 cm² (×100); con 1 m de hondo caben 500 L en cada una de sus dos celdas, y no 5 L. La excavación usa el largo real, así que ahí cabe más agua que tierra se sacó. Cota: nunca supera la zanja de una cara normal de 1,41 m (7.050 cm²). `TheDitchOfACellByAFaceOfOneCentimetre_GrowsToTheMinimum`.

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
- La tabla compara con caras iguales, que piden casi los mismos subpasos: vale como test de regresión, pero **no mide el error del recorte**, porque parte se compensa. La fila «10, por 4» (−5,3 %) pasa del 5 %.
- Frente a la referencia que pedía la ficha (las mismas caras con su largo real y sus subpasos) sale +92,5 % (10 caras: 137.997 contra 71.695) y +95,9 % (30: 117.257 contra 59.865). **La causa es la difusión θ** (`diffusion_theta` = 0,9), que se aplica una vez por subpaso: con los 11.618 y 12.474 subpasos que piden las caras de 1 cm frena unas cien veces más que con 100. No es que las caras cortas estrangulen el caudal, ni es el Courant.

**Error real del mínimo de 1 m** (cifras de la revisión r1147, frente a las caras reales con θ = 1; coinciden en ≤ 0,6 % con las mismas ecuaciones en `double`). Siempre lleva algo menos de agua:

| Frente a las caras reales con θ = 1 | 10 caras | 30 caras |
|---|---|---|
| Solo el recorte (θ = 1, 16 veces más subpasos) | −4,9 % | −1,2 % |
| Con los subpasos del planificador y θ = 0,9, como en el juego | −15,2 % | −3,6 % |

La diferencia entre filas es del paso de tiempo y de θ, no del recorte: con caras iguales también sale (−15,4 % y −3,0 %).

**Muchas caras cortas** (r1147; cálculo en `double` sin θ, 30 caras). El recorte alarga la acequia y el error crece con los metros añadidos:

| Caras cortas | Largo real → recortado | Caudal |
|---|---|---|
| 4 seguidas de 10 cm | 37,1 → 40,7 m | −3,2 % |
| 10 seguidas de 10 cm | 29,2 → 38,2 m | −8,8 % |
| Una de cada dos, de 10 cm | 22,7 → 36,2 m | −16,2 % |
| Las 30 de 70 cm | 21,0 → 30,0 m | −12,3 % |

Un solo trazo no llega a esos casos: da a todas sus caras el mismo largo, y en rectas, arcos y quebrados solo salen caras de menos de 1 m con 9 caras o menos (el recorte añade como mucho 3,8 m). Hay que encadenar muchos trazos de una o dos caras.

- `[PREGUNTA: aplicada la recomendada: se mantiene 1 m. El recorte quita hasta un 4,9 % en el montaje del test y hasta un 16 % en una cadena de muchas caras cortas. Con 0,5 m serían −2,8 % y −0,8 % en ese montaje, con el doble de subpasos cuando manda la acequia]`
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

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
