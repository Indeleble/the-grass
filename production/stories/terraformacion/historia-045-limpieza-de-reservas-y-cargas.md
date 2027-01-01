# Historia 045: Limpieza de reservas, umbral del agua y cargas de muros

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-26) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores H4, M1, M2 y M3 de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`), agrupados por su recomendación.
> **Especificación**: `mundo/terraformacion` (aprobada) · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [x] CA-H045-1 (H4): las reservas suman por sitio y variante antes de truncar a unidades (`EarthReservations.cs:166,173,197`), y filtran los candidatos con `Units = 0` (también los comprometidos); caso: comprometido partido 1,5 + 1,5 unidades reserva 3, no `null`.
- [x] CA-H045-2 (M1): `CommittedEarth.Take` (`:111`) falla con un error con nombre si el invariante se rompe, no con `IndexOutOfRange`.
- [ ] ~~CA-H045-3 (M2)~~ (movido a la 045b): `UnderwaterProcess` (`:34-35`) usa el umbral de entrada al agua que ya tiene `Stockpiles` (`_entersWaterAtMm`), una sola fuente.
- [ ] ~~CA-H045-4 (M3)~~ (movido a la 045b): la carga de `Walls` (`:257-270`) comprueba que el tramo de cada sección exista y sea de muro; un guardado corrupto da «guardado dañado».
- [ ] CA-H045-5: sin cambio de hash en los casos normales; cada punto con su test antes.

## Archivos
Producción: 4 (`EarthReservations.cs`, `CommittedEarth.cs`, `UnderwaterProcess.cs`, `Walls.cs`); tests no cuentan. Recontar contra `main`.

**Recuento contra `main` (r382): salen 6.** CA-H045-3 necesita exponer `_entersWaterAtMm` en `Stockpiles.cs` (`internal int EntersWaterAtMm`), y `UnderwaterProcess.EntersAtMm` y sus usos (`ClosingSurroundings.cs:19`, `CellExtractionQuery.cs:26`) pasan a leerlo. CA-H045-4 no cabe en `Walls.cs`: `Walls.ReadRows` no ve los segmentos; la comprobación (que el tramo de cada sección exista y sea `SegmentTask.Wall`) va en `WorkOrders.Saving.cs:58-62`, con ambos leídos y antes de `Restore` para que una carga fallida no cambie nada. Propuesta: partir en 045a (CA-1, CA-2, hecha) y 045b (CA-3 y CA-4: `UnderwaterProcess.cs`, `Stockpiles.cs`, `Walls.cs`, `WorkOrders.Saving.cs`, y `ClosingSurroundings.cs`/`CellExtractionQuery.cs` solo si se unifica también su umbral).

## Fuera de alcance (descartados con motivo en el informe r353)
H5 y H6 (medir en la 023 / TD-463), M4 (lo corrige la recepción con `Full`), M5 (pocas decenas de acopios), M6 (decisión del usuario, no código).

## Dependencias
Después de la 043 (mismo archivo `EarthReservations.cs`). Registro: `hallazgos-abiertos.md` (r353).

## Evidencias
**Fallo inicial**
- CA-H045-1 (`9a03a10a`, test): `Reserve_WithTheCommittedEarthSplitInTwoCuts_AddsItUpBeforeTruncating` falla en `Assert.NotNull` (`Reserve` devuelve `null` con dos comprometidos de 600 cm³ y reserva de 3 unidades); `AvailableEarth_WithCommittedEarthSplitInTwoCuts_IsWhatReserveCanTake` falla en `Assert.Equal`: esperado 1200, real 800. El caso de menos de una unidad ya pasaba (guarda, no fallo).
- CA-H045-2 (`84bcda66`, test): `Take_OfEarthTheCutDoesNotKeep_FailsWithANamedError` falla en `Assert.Throws`: esperado `InvalidOperationException`, real `IndexOutOfRangeException`.
- CA-H045-3 y CA-H045-4: sin empezar (ver «Archivos»); van a la 045b.
- Hallazgos de la revisión previa (`dca8f8ba`, test): R1 `Reserve_WithSeveralLotsAndCuts_DrawsInTheOrderOfTheCuts` falla en `Assert.Equal`: fuentes esperadas (corte 2, 400), (corte 2, 400) y reales (corte 2, 400), (corte 3, 400); R2 `Reserve_WithCommittedAndFreeEarthOfOneLot_AddsThemUpBeforeTruncating` falla en `Assert.NotNull` (`Reserve` devuelve `null` con 600 comprometidos + 200 libres y 2 unidades); R3 `Take_MoreThanTheCutKeeps_FailsWithANamedErrorAndKeepsTheRecords` falla en `Assert.Throws` (no se lanza nada). R4 es refactor, sin test nuevo.
- R5 (`55311b80`, test): `Reserve_WithSeveralLotsCompletingAUnit_TakesTheOneThatAppearsFirst` ya pasaba con el `Dictionary` (da el orden de inserción, que no es contrato). Comprobado por mutación: recorrer `sums` por sitio y variante descendentes lo hace caer en `Assert.Equal` (esperado capa `[1]`, real `[0]`); mutación revertida.

**Implementación**: `1c83b140` (H4) y `905b97f6` (M1), cada una después de su test. Revisión previa: R1 y R2 `a8843a9e`, R3 `8764a18d`, R4 (refactor aparte) `Return` con `IndexOfRecord`; R5 `296fcdc1`.

- R6 (test): el caso de R5 coincidía con el orden ascendente de la variante (grava antes que limo en `resources.jsonc`). `Reserve_WithTheCutsInTheOppositeOrder_TakesTheLotThatAppearsFirst` es su simétrico (limo en el corte 2, grava en el 3; esperado limo). Mutación en `KeptCandidates`: recorrer `firstSeen` por variante ascendente hace caer solo el simétrico; descendente hace caer solo el de R5; ambas revertidas.

**Verde final** (tras R6): `dotnet test TheGrass.sln --filter "Category!=Slow"` 8722 correctas (Simulation) y 1872 (Presentation), 0 con error; lentas `World` 1 y `Session` 30 correctas (tras R5, sin código nuevo desde entonces); `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sobre `src/Simulation/World/Terraforming` sin hallazgos. Hash no medido con SimCli (indicación de la tarea); los casos con múltiplos de 400 cm³ y un solo corte por sitio y variante dan los mismos candidatos y fuentes que antes.

## Revisión de código
Autorrevisión de CA-1 y CA-2 (la independiente la reparte la principal).
- `EarthReservations`: los comprometidos se unen por sitio y variante (`Joined`) y las fuentes se sacan de sus piezas por cm³ exactos (`SourcesOf`), así `Take` nunca resta de un registro más de lo que tiene y la suma de fuentes sigue siendo unidades × 400. `AvailableEarthCm3` y `Reserve` comparten `CandidatesFor`, y un test lo exige con comprometidos. El comprometido ya va delante del libre.
- Tras la revisión previa (R1-R4): el orden entre cortes se conserva de verdad (R1): un candidato por pieza, en el orden de los cortes, con las unidades que completa la suma corrida de su sitio y variante (`KeptCandidates`); `SourcesOf` saca los cm³ de las piezas del grupo desde su desplazamiento y `Merged` une fuentes contiguas del mismo corte. R2: el libre del mismo sitio y variante completa la unidad del comprometido con un candidato extra de como mucho 1 unidad, colocado tras los cortes; el libre conserva su sitio con sus unidades enteras, así que sin comprometido nada cambia. R3: `Take` calcula todos los cortes antes de escribir y falla con «keeps less…» si un registro tiene menos de lo que se toma, sin dejar nada a medias. R4: `Return` usa `IndexOfRecord`. R5: los lotes que completan unidad se recorren en el orden en que aparecen por primera vez entre los cortes (lista de claves paralela a la suma), no en el de un `Dictionary`; el resultado actual no cambia.
- Decisión aplicada: R1 por la vía conservadora, sin hash nuevo (el orden de `main` en partidas normales); el hash no se ha medido con SimCli.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors en commits aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
