# Historia 045: Limpieza de reservas, umbral del agua y cargas de muros

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: En curso (CA-1 y CA-2 hechos; CA-3 y CA-4 bloqueados por reclamos, ver Evidencias) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores H4, M1, M2 y M3 de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`), agrupados por su recomendación.
> **Especificación**: `mundo/terraformacion` (aprobada) · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [x] CA-H045-1 (H4): las reservas suman por sitio y variante antes de truncar a unidades (`EarthReservations.cs:166,173,197`), y filtran los candidatos con `Units = 0` (también los comprometidos); caso: comprometido partido 1,5 + 1,5 unidades reserva 3, no `null`.
- [x] CA-H045-2 (M1): `CommittedEarth.Take` (`:111`) falla con un error con nombre si el invariante se rompe, no con `IndexOutOfRange`.
- [ ] CA-H045-3 (M2): `UnderwaterProcess` (`:34-35`) usa el umbral de entrada al agua que ya tiene `Stockpiles` (`_entersWaterAtMm`), una sola fuente.
- [ ] CA-H045-4 (M3): la carga de `Walls` (`:257-270`) comprueba que el tramo de cada sección exista y sea de muro; un guardado corrupto da «guardado dañado».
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
- CA-H045-3 y CA-H045-4: sin empezar (ver «Archivos»).

**Implementación**: `1c83b140` (H4) y `905b97f6` (M1), cada una después de su test.

**Verde final** (sobre el estado de la rama, parcial): `dotnet test TheGrass.sln --filter "Category!=Slow"` 8706 correctas, 0 con error; lentas `World` 1 y `Session` 30 correctas; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sobre `src/Simulation/World/Terraforming`: sin hallazgos. Hash no medido con SimCli (indicación de la tarea); los casos con múltiplos de 400 cm³ y un solo corte por sitio y variante dan los mismos candidatos y fuentes que antes.

## Revisión de código
Autorrevisión de CA-1 y CA-2 (la independiente la reparte la principal).
- `EarthReservations`: los comprometidos se unen por sitio y variante (`Joined`) y las fuentes se sacan de sus piezas por cm³ exactos (`SourcesOf`), así `Take` nunca resta de un registro más de lo que tiene y la suma de fuentes sigue siendo unidades × 400. `AvailableEarthCm3` y `Reserve` comparten `CandidatesFor`, y un test lo exige con comprometidos. El comprometido ya va delante del libre y el orden entre cortes se conserva.
- Posible refactor aparte (no hecho): `CommittedEarth.Return` repite el bucle que ahora es `IndexOfRecord`.
- Pendiente de la revisión independiente: que un comprometido y un libre del mismo sitio y variante sigan sin unirse (decisión consciente: conserva «lo del encargo, primero»).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors en commits aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
