# Historia 028: La hierba sigue al agua cada día

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r832-veg-028
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Condición previa**: ninguna (`src/Simulation/Vegetation/` ya existe y está autorizada).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 15, 18, 21 y 24; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-17, CA-18, CA-33 (h a 0), CA-40 (rangos)
**Requisitos**: TR-veg-003
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0002 = 2026-12-01, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [x] CA-17 sobre un mapa: con humedad la hierba sube; cuando baja, lo que pierde pasa a la biomasa seca de su celda. (`Run_MoistAndThenDrier_GreensAndTurnsWhatItLosesDry`, `Run_OnEachSubstrate_TendsToWhatItsFertilityAllows`, `Run_OnGroundThatDried_FollowsItWithTheMemoryOfTheGrass`)
- [x] CA-18 sobre un mapa, con H_ef ≤ 10 todo el verano: al acabar, h es 0 en las celdas que empezaron sin hierba; en las que la tenían queda el 6,5 % de la que había (± 0,2 puntos por el redondeo) `[PREGUNTA: aplicada la recomendada]` (épica, pregunta 11). (`Run_DrySummer_LeavesTheBareCellsBareAndLittleOfTheRest`)
- [x] CA-33: una operación aparte del paso diario recibe las celdas cambiadas por una obra y las vacía en el acto: su h y su biomasa seca pasan a 0, y la masa entera (la verde, h × `biomasa_herb_kg_m2`, y la seca) sale como aporte de materia orgánica de la celda. Mientras no haya sistema de suelo la recibe un puerto neutro que la suma. Las demás celdas no cambian y una celda sin hierba no entrega nada. (`Clear_OfACell_GivesAllItsMassToTheSoilAndLeavesTheRestAlone`, `Clear_OfABareCellOrOfTheSameOneTwice_GivesNothingMore`, `Tally_AddsUpWhatItIsGiven`)
- [x] Conservación: en un año con lluvia, verano y obras, masa que pierde la hierba verde (agostada o quitada por una obra) = biomasa seca guardada + aporte entregado, con diferencia 0 en la unidad mínima. (`Year_WithRainSummerAndWorks_LosesNoMassAndLeavesNoRange`, que también mira los rangos de CA-40)
- [x] El redondeo diario no deja a la hierba ni a su humedad paradas antes de su objetivo, tampoco con las tasas mínimas del esquema (aviso de la revisión de la 027: 0,1 % con los datos actuales y 2,7 % con la tasa mínima). (`Run_ForLongEnough_ReachesItsTargetWhole`, `Run_OnGroundThatDriedLongAgo_FeelsItsMoistureWhole`, `Run_AtItsTarget_StaysThere`)
- [x] Una celda que deja de ser libre pierde su hierba poco a poco, y esa masa pasa a seca. (`Run_OfACellThatIsNoLongerFree_LosesItsGrassLittleByLittleAndKeepsItDry`; con cada dueño, `Run_WithEveryOwnerOnTheMap_GreensOnlyTheFreeCells`)
- [x] Lo que no cabe en la biomasa seca (027) sale por el mismo puerto de materia orgánica. (`Run_WithNoRoomForMoreDryGrass_GivesTheRestToTheSoil`)
- [x] Mismo hash con 1 y con N hilos. (`Days_WithOneThreadOrMany_GiveTheSameHashAndTheSameToTheSoil`, 1 y 8 hilos)
- [x] Rendimiento: un banco con la etiqueta `Slow` recorre 2.048 × 2.048 celdas en el peor día (toda la hierba cambia) con 8 hilos y en Release; las cifras con 8 y con 1 hilo quedan en Evidencias y no pasan de 15 ms con 8 `[PREGUNTA: aplicada la recomendada: la mitad de los 30 ms que el spike reserva a toda la ecología]`. (`Run_WholeMapChanging_FitsItsTime`)

## Notas de implementación
- Se recorre todo el mapa cada día, como pide la regla 24. El spike de ecología ya no bloquea: sin plantas, suelo ni copas, lo que quedaba por saber es este coste, y se mide aquí.
- Si no cabe en 15 ms, la sesión para y lo dice: el arreglo (solo lo que cambia, por bandas o repartido durante el día, la opción que planteó el usuario) es una historia nueva y puede tocar la regla 24.
- La operación que vacía celdas no recorre el mapa: su coste es proporcional a las celdas que recibe. Quién la llama, y en qué paso, es de la 029.
- La humedad entra por `ICellMoisture`, con un doble en las pruebas: no espera a hidrología. En la partida la dará la cercanía al agua (040).
- Celda libre = `FreeCells` (026). Los caminos (`RoadSurfaceCells`) se resuelven una vez por cambio de la red, pero `WorkOrders.TryGetUnfinishedAt` recorre todos los encargos y `Stockpiles.Covers` todos los acopios en cada celda: la medida del rendimiento se hace con caminos, encargos y acopios y, si hace falta, esas celdas se piden una vez por paso.

- Redondeo: el movimiento del día se redondea a la unidad más cercana, pero si da 0 y falta camino, se mueve una unidad (`HerbaceousLayer.Rounded`). Lo mismo con la humedad efectiva: sin eso, el suelo seco al 10 % se quedaba en 10,002 % y daba 1 unidad de hierba donde CA-18 pide 0.
- Con las tasas mínimas del esquema, el último tramo va algo más rápido que la fórmula exacta (como mucho un 1,6 % de cobertura, y solo de paso); con las aprobadas, menos del 0,1 %.
- Los objetivos (sustrato × humedad) y el movimiento del día salen de las fórmulas de la 007 una vez y las celdas los consultan en tablas: `HerbDecay.Over` se llama una vez al día.
- `FreeSoilMap` da la misma respuesta que `FreeCells` para el mapa entero. Caminos, acopios, obras y montones se preguntan una vez por paso y fuera de los hilos; el suelo de un trozo se relee solo si cambia su versión (`ITerrainReader.ChunkVersion`, como `SoilLayers`). Es derivado: ni hash ni guardado.
- Para la 029: los cambios del terreno se ven cuando `TerrainChangeRecorder` ha publicado el paso (fase 1) y el proceso diario corre en la fase 3, así que el orden ya lo garantiza. Hay que darle la fertilidad por sustrato en orden de carga.

**Decisiones propias**
- `[PREGUNTA: aplicada la recomendada]` El puerto recibe la masa en unidades enteras de la capa (3.000 = la biomasa de una cobertura plena), no en kg: así la conservación es exacta. El sistema de suelo hará la conversión con `herb_biomass_kg_m2`.
- `[PREGUNTA: aplicada la recomendada]` Memoria derivada en un mapa de 4 km: 0,5 MB de marcas, 0,72 MB de tablas (con 5 sustratos) y, por trozo, 1 byte si su suelo es uniforme o 256 si no (más unos 40 de cabecera y versión). Medido en `WholeMap_FitsItsMemory` con todos los trozos mezclados (el peor caso, 4 sustratos): 6,0 MB. Cuando alguna seca se llena, hasta 4,2 MB más, que se conservan de un día a otro (8,4 MB reservados el primer día, 2 KB los siguientes; antes, 134 MB cada día). La 029 lo mide en la partida. Si cuenta o no contra los 128 MB de D9 lo decide el usuario (ADR-0008, pregunta 11).
- `[PREGUNTA: aplicada la recomendada]` Con la seca llena, el tope de 15 ms se exige con un cuarto del mapa lleno (las orillas de un río son menos del 1 %); con el mapa entero, irreal, solo se anota: 16 ms.
- Vaciar una celda no toca su humedad efectiva: es del suelo, no de la hierba.
- Un mundo con más de 255 sustratos se rechaza al crear el paso (un byte hace de «aquí no crece nada»); hoy hay 5.

## Fuera de alcance
- Pudrir la hierba seca (F10, CA-24): después del MVP.
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousDayStep.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousLayer.cs
- src/Simulation/Vegetation/OrganicMatterInput.cs (nuevo; el puerto y su neutro)
- src/Simulation/Vegetation/FreeCells.cs (recontado el 2026-12-26: `FreeSoilMap`)
- src/Simulation/Roads/RoadSurfaceCells.cs (recontado el 2026-12-26: dar todas sus celdas de una vez)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousDayStepTests.cs (nuevo), HerbaceousDayStepCostTests.cs (nuevo), HerbaceousGrowthTests.cs y FreeCellsRoadTests.cs; WaterProximityMoistureTests.cs (su banco corre solo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**:

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HerbaceousDayStepTests"`, 2026-12-26, con las firmas vacías: 22 fallan y 2 pasan (`Run_AtItsTarget_StaysThere`, que pide que nada cambie). Por ejemplo:

```
Run_MoistAndThenDrier_...            Assert.Equal() Failure: not within tolerance 0,01   Expected: 0,26    Actual: 0
Run_DrySummer_...                    Assert.Equal() Failure: not within tolerance 0,002  Expected: 0,065   Actual: 1
Run_ForLongEnough_ReachesItsTarget.. Assert.Equal() Failure                              Expected: 3000    Actual: 0
Clear_OfACell_GivesAllItsMass...     Assert.Equal() Failure                              Expected: (0, 0)  Actual: (1300, 700)
Run_WithNoRoomForMoreDryGrass_...    Assert.Equal() Failure                              Expected: 65535   Actual: 65435
Run_NeverAsksTheRoadsFromTheThreads  Assert.True() Failure                               Expected: True    Actual: False
```

El banco también falló primero, con la fórmula entera en cada celda (commit `74c03142`): `Assert.InRange() Failure, Range: (0 - 15), Actual: 49,34`.

**Verde final** (2026-12-26): batería rápida (`Category!=Slow`): Presentation 2492 pasan; Simulation 9822 pasan y 1 omitido; 0 fallan. Lentas de `Vegetation` en Release: 15 pasan. `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` sin cambios, `comprobar-premisas` sin hallazgos y `comprobar-deuda -Rama` sin deudas EXACTA. SimCli (Release), semilla 1, día 1: 12:00 `85950f9b58720786` y 24:00 `6a4b46b6f363a794`, iguales que la referencia (la hierba se monta en la 029).

**Coste** (Release, 2.048 × 2.048, todas las celdas cambian, mediana de 11, con otra sesión usando la CPU al 71-85 %; río, 40 caminos, 30 obras, 30 acopios, 400 montones, rellenos y muros):

| | 8 hilos | 1 hilo |
|---|---|---|
| Crece | 9 ms (5 a 11) | 58 ms (33 a 66) |
| Se agosta | 11-12 ms (8 a 14) | 78 ms (47 a 94) |

Entre paréntesis, lo mejor y lo peor de las seis medidas del código final. Con la CPU saturada, una medida anterior llegó a 50 ms: el banco solo vale con la máquina sin otra carga fuerte.

Tras la revisión previa (r833), con la misma carga y la seca llena, 8 hilos: 10 ms con un cuarto del mapa y 16 ms con el mapa entero; los días normales, 7 ms al crecer y 7 al agostarse (28 y 30 con 1 hilo).

**Arreglos de la previa** (2026-12-26). Fallo inicial (commit `4904778a`, 7 fallan):

```
Run_WithNoRoomForMoreDryGrassAnywhere_...  Assert.Equal() Failure: Collections differ (pos 4)  Expected: 4  Actual: 8
Run_OfNoRealTime_...(0)                    Assert.Throws() Failure: No exception was thrown
New_WithoutOneFertilityPerSubstrate_...    Assert.Throws() Failure: No exception was thrown
New_WithALayerOfAnotherShape_...           Assert.Throws() Failure: No exception was thrown
WholeMap_FitsItsMemory                     Assert.InRange() Failure  Range: (0 - 9000000)  Actual: 134000952
```

`Run_WithEveryOwnerOnTheMap_GreensOnlyTheFreeCells`, ahora en 4 × 3 trozos con sustratos mezclados, pasaba ya (el código era correcto); con un fallo puesto a propósito en la primera celda del trozo, falla.
**Verde final de los arreglos**: rápidas, Presentation 2492 y Simulation 9831 pasan, 1 omitido, 0 fallan; las 16 lentas de `Vegetation` en Release pasan. Los bancos de la 028 y la 040 corrían a la vez, cada uno con 8 hilos, y se hacían fallar: ahora van solos (`ThreadPoolAlone`). Con otra sesión compilando, el de la 028 aún puede pasarse: una de las dos últimas rondas dio 23 ms, con el de 1 hilo a 2,5 veces lo normal.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la independiente antes de integrar) · Archivos: `HerbaceousDayStep.cs`, `HerbaceousLayer.cs`, `FreeCells.cs`, `OrganicMatterInput.cs`, `RoadSurfaceCells.cs` y sus tests
1. El puerto neutro se llamaba `Absent…`, nombre reservado a los neutros sin estado de la sesión: lo detectó `AbsentPortsTests`. Consecuencia: batería en rojo. Arreglado: `OrganicMatterTally`.
2. `RoadSurfaceCells` rehace sus celdas a la primera pregunta tras un cambio, y varios hilos a la vez la habrían corrompido. Arreglado: se pregunta antes de repartir (`Run_NeverAsksTheRoadsFromTheThreads`).
3. Previa independiente (r833, `previa-r832-veg-028.md`): siete hallazgos, H1 a H7, todos arreglados en la rama; falta su repaso.

## Dependencias
- Depende de: 007, 026, 027.
- Desbloquea: 029.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (`production/informes/soak/soak-s1-d10-2026-12-26.md`)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio; soak de 10 días
