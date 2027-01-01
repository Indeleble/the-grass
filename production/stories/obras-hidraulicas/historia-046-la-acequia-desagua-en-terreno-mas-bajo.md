# Historia 046: La acequia desagua en el terreno más bajo que toca su extremo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1191-desague
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1191: implementada)

## Contexto
**Origen**: el usuario, 2026-12-29: «aclarar que una acequia desagua hacia cualquier agujero. Si la acequia termina en un valle y no tiene algo que tapone el agua, el agua se derramaría por el valle. Será tarea del jugador allanar el terreno o lo que necesite si prevé que la acequia puede terminar hacia algo que la desagüe».
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 («Desagüe de los extremos»), casos límite 2, 23 y 24.
**Pruebas**: CA-58 a CA-61.
**Requisitos**: TR-ohid-001, TR-agua-015.
**ADR**: ADR-0020 (aprobado), D1, D3 y nota «desagüe de los extremos» del 2026-12-29; ADR-0008 (aprobado), D7 (cambios de la rejilla).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `ef74739a6`)
- La acequia es una cadena de caras con canal. Su última celda tiene **una sola** cara con canal; por las otras tres el agua solo pasa como lámina, y `SurfaceFlux.DepthUnits` mide la lámina sobre la **más alta** de las dos celdas. Resultado: el agua no sale hasta llenar la zanja y subir al terreno, aunque al lado haya un barranco.
- `WaterChannelEdits` (en `WaterProcesses.cs`) es el único sitio por el que los canales llegan al agua, y da lo mismo a la gemela y a la GPU. Solo mira las caras cambiadas, no las celdas.
- `DitchCells.Update` da a la celda la superficie de **todas** sus caras con canal: contar también las abiertas agrandaría la zanja.

## Regla
1. **Celda de extremo**: la que tiene una sola cara con canal. No lo es la celda del hueco de una boca (marca de la 044).
2. **Celda de codo**: la que tiene justo dos caras con canal, en ángulo recto, si ninguna de las dos celdas siguientes de la acequia tiene también sus dos caras en ángulo recto. Así cuenta la esquina de verdad, pero no los escalones con los que la rejilla dibuja una diagonal o una curva abierta; si contaran, una acequia en diagonal por una ladera perdería agua en cada celda y la misma acequia en recto no (confirmado por el usuario, 2026-12-31).
3. **Cara abierta**: cara sin canal de una celda de extremo o de codo cuya otra celda tiene la cota **efectiva** (terreno más muro) por debajo de la solera de la acequia en esa celda. Cuentan solo las celdas que comparten cara con ella: ni las diagonales ni las que están a una celda de distancia. A la misma cota que la solera, cerrada. El borde del mapa, cerrado.
4. Da igual si el terreno bajo es natural o excavado (ladera, cauce, zanja, explanada o bancal) y qué extremo es, el primero o el último. Se mira **siempre**, no solo al construir.
5. La cara abierta es para el agua un canal más: ancho y largo de la cara con canal de esa celda (en un codo, los de la cara de menor índice), y solera la de la acequia. La caída y el remanso son los de la 037.
6. **No es una obra**: no entra en la rejilla, no ocupa ni bloquea la celda de fuera, no cuenta para F1 ni para la tierra excavada, y no da aviso ni rechazo.

## Criterios de aceptación
Acequia plana de 0,5 × 0,3 m en terreno a 10,00 (solera a 9,70), caras de 2 m, salvo que se diga otra cosa. El agua, con la gemela.
- [x] **Extremo en ladera**: 100 m de acequia; la celda siguiente está a 9,50 y el terreno sigue bajando. Aporte de 0,015 m³/s en la cabecera. Test antes (aserción que falla: hoy la superficie en la última celda llega a 10,00). En régimen sale por el extremo el aporte ± 5 %, la superficie en la última celda no pasa de 9,80 y no hay agua en ninguna celda que no sea de la acequia o de ladera abajo.
  Test: `SlopeBeyondTheEnd_CarriesAwayWhatComesIn`.
- [x] **Se vacía**: 20 m con 0,15 m de agua y sin aporte: tras 1 h quedan menos de 1 cm en la última celda.
  Test: `WithoutInflow_TheDitchEmptiesByItsEnd`.
- [x] **Extremo tapado**: con la celda siguiente a 9,71, a 9,70 justos o a 9,50 con un muro de 1 m encima, sale **0 unidades** mientras la superficie no llega a 10,00; después rebosa, como hoy.
  Test: `PluggedEnd_LetsNothingOutUntilTheDitchOverflows, End_OpensOnlyBelowTheBed_CountingTheWall`.
- [x] **Qué celdas cuentan** (tabla de casos sobre las caras abiertas, sin agua): un hueco a 9,00 al lado del extremo abre su cara; en diagonal o a una celda de distancia, ninguna. Con hueco a los tres lados, tres caras. En el primer extremo, igual que en el último. En una celda recta, en una unión de tres caras y en el borde del mapa, ninguna.
  Test: `End_OpensOnlyTowardsAHoleThatSharesAFace, End_WithAHoleOnItsThreeSides…, StraightCellAndJunction_OpenNothing, EndOnTheBorder…`.
- [x] **Codo**: una acequia en L (5 caras y 5 caras) con el terreno de fuera de la esquina a 9,50 abre las dos caras de fuera. Una a 45° y otra en pendiente 1:3 por la rejilla, con todo el terreno de un lado a 9,50, no abren ninguna salvo en sus extremos.
  Test: `Corner_OpensItsTwoOuterFaces, Corner_LetsTheWaterOut…, CornerOfTwoSections…, Staircase_OpensOnlyAtItsEnds`.
- [x] **Boca**: en la celda del hueco de una boca no se abre ninguna cara, tampoco con una celda más baja a su lado.
  Test: `HoleCellOfAMouth_OpensNothing`.
- [x] **Excavar junto al extremo después**: terreno llano, zanja con 0,15 m de agua. Se baja la celda de al lado a 9,80: no pasa nada. A 9,00: desde el paso siguiente el agua pasa a ella. El terreno acepta la excavación, porque la celda no está bloqueada.
  Test: `DiggingBesideTheEndLater…, DiggingBesideAnEnd_SendsItsOpenFace…`.
- [x] **Taparlo después**: con el agua saliendo, se rellena la celda de fuera hasta 9,75. En el paso siguiente no pasa ni una unidad por el canal y su caudal guardado es 0. Al volver a excavarla, vuelve a salir.
  Test: `CoveringTheHoleLater…`.
- [x] **Remanso**: si el agua de fuera sube a 9,85, entra en la acequia por el extremo, y la superficie en la última celda es 9,85 ± 1 cm.
  Test: `WaterOutsideAboveTheBed_BacksUpIntoTheDitch`.
- [x] **Continuar la acequia**: si se construye otra que usa la cara abierta, manda su canal; al quitarla, la cara vuelve a ser abierta.
  Test: `AnotherDitchThroughTheOpenFace_TakesItsPlace…`.
- [x] **La zanja no crece**: con 0, 1 y 3 caras abiertas, la celda de extremo tiene la misma superficie en planta y la misma capacidad, y con la misma agua, el mismo nivel.
  Test: `DitchCellsTests.OpenFacesOfAnEnd_AddNothingToItsSurfaceInPlan, ACellWithOnlyOpenFaces…`.
- [x] En todos los casos con agua: balance de masa **exacto, a la unidad**, 0 celdas negativas y mismo hash con 1 y 16 hilos (en la ladera).
  Test: `cada paso de DitchOpenEndsTests; hilos en SlopeBeyondTheEnd…`.
- [x] **Guardar y cargar** con el agua saliendo por el extremo: el hash tras 100 pasos es el de la partida que no se cortó.
  Test: `DiggingBesideAnEnd_SendsItsOpenFace_AndASaveMidwayGivesTheSameHash`.
- [x] **Paridad con la GPU**: casos nuevos del arnés `channel-water-open-end-slope` (ladera), `channel-water-open-end` (vaguada) y `channel-water-open-end-shut` (sale, se tapa y se vuelve a abrir), con las condiciones de paridad de `channel-water-straight0`. El sombreador no cambia.
  Test: `arnés channel-water-open-end, -open-end-slope y -open-end-shut: PASS`.
- [x] Sin acequias no se mira ninguna cara y el hash no cambia (punto del día 1 a las 12:00).
  Test: punto del día 1 (ver Verde final).

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Water/DitchOpenEnds.cs (nuevo: de la rejilla a las caras abiertas)
- src/Simulation/Water/WaterProcesses.cs (`WaterChannelEdits`: las añade y las quita; mira también las celdas cambiadas y hasta dos celdas alrededor de una cara cambiada)
- src/Simulation/Water/ChannelQuantisation.cs (marca de cara abierta en `ChannelFace`)
- src/Simulation/Water/DitchCells.cs (la superficie en planta no la cuenta, salvo en una celda que no tenga otra)
Tests: `tests/Simulation.Tests/Water/DitchOpenEndsTests.cs` (nuevo), `DitchCellsTests.cs`, `ChannelEditsInputTests.cs`
(cableado por los procesos reales y guardado; no hizo falta `SessionDitchesTests.cs`), `WaterProcessesTests.cs`
(ayudas de excavar y depositar); `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.
Al integrar, la principal añade «extremo abierto» (`open_end`) al glosario. `outlet` no sirve: ya es la salida del río.

## Si no cabe
Si la cara abierta obliga a tocar `CpuWaterSolver.cs`, `GpuChannelRecords.cs` o el sombreador, la sesión para y lo dice.

## Fuera de alcance
- Que una celda **recta** pierda agua por el costado: su pared aguanta.
- Terreno más bajo que el de la acequia pero no que su solera: hace de tapón, y el agua sale al rebosar.
- Recortar el trazo en la boca ([041](historia-041-recortar-en-la-boca-y-partir-al-cruzar.md)): no cambia.
- El dibujo del extremo abierto ([017h](historia-017h-la-cinta-de-agua-dibujada.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres que ya existen. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
El hash con acequias que tengan un extremo abierto (su caudal es estado del agua, como el de cualquier canal). La cara abierta se deduce: no se guarda. Sin acequias, nada.

## Dependencias
- Depende de: 037 (caída, remanso y fondo de la celda baja), 038 (solera con signo en la GPU) y 044 (marca de boca).
- Desbloquea: 031, 033 y 016.
- En serie con: 033 (`DitchCells.cs`), 031 y 032 (archivos del arnés).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests y arnés en verde; el test antes que la implementación.
**Fallo inicial** (con las firmas `ChannelFace.IsOpenEnd` y las celdas cambiadas de `WaterChannelEdits.Of`,
sin comportamiento): `dotnet test tests/Simulation.Tests -m:1 --filter
"FullyQualifiedName~DitchOpenEndsTests|FullyQualifiedName~DitchCellsTests|FullyQualifiedName~ChannelEditsInputTests"`
→ 16 con error, 37 superados. Aserciones:
- `SlopeBeyondTheEnd_CarriesAwayWhatComesIn`: `Assert.InRange() Failure ... Actual: 10,0104` (superficie ≤ 9,80).
- `End_OpensOnlyTowardsAHoleThatSharesAFace`: `Expected: [FaceIndex { Value = 130 }] Actual: []`.
- `WaterOutsideAboveTheBed_BacksUpIntoTheDitch`: `Actual: 9,70` (se esperaban 9,85 ± 1 cm).
- `OpenFacesOfAnEnd_AddNothingToItsSurfaceInPlan(open: 3)`: `Expected: 10000 Actual: 20000`.
**Verde final**:
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 15.928 superados, 0 con error, 1 omitido. Build sin avisos y
  `dotnet format` limpio.
- Lentas en Release: `Water`, 111 superados, 0 con error, 5 omitidos. `Session` (39) y `SimCli` (30), antes de los dos
  refactors finales, que no cambian comportamiento; las repite la batería de la principal.
- SimCli `--seed 1 --days 1`, con río: día 1 a las 12:00 `53c88b320adbd892`, el mismo que antes.
- Arnés de GPU: `channel-water-open-end`, `-open-end-slope`, `-open-end-shut`, `-straight0`, `-mouth-out`, `-mouth-in` y
  `-shut`, PASS (`-moved` y `-grow`, en la primera ronda). En los tres nuevos, IoU 1,0 y 0 unidades de diferencia en un
  paso desde el mismo estado.
- Arreglos de la revisión previa (r1194): los tests nuevos nacen en verde, porque el comportamiento ya era correcto. Con
  seis cambios puestos a propósito en `DitchOpenEnds.cs` (apertura heredada, conducto heredado, primera o última cara en
  el codo, compuerta cerrada sin contar, boca solo por un lado) falla en cada caso el test que le toca.

**Deuda**: ninguna EXACTA. De las CARPETA (TD-434, TD-452 y TD-485) no se cumple ningún disparador.
**Pendiente**: el soak, que pasa la principal por tanda.

## Revisión de código
2026-12-30, r1191: repaso propio del diff, sin defectos abiertos. Halló que se buscaban caras abiertas también en los
pasos sin cambios (corregido).
Revisión independiente `previa-r1191-desague.md` (r1194): 3 hallazgos menores, cerrados en la rama; falta su repaso.

## Decisiones propias
- (Confirmado por el usuario, 2026-12-31) La cara abierta va siempre abierta del todo y no es conducto, aunque la cara
  con canal de la celda tenga la compuerta cerrada (`DitchOpenEnds.From`).
  Tests: `OpenFace_IsWhollyOpenAndNoConduit…, ShuttingTheGateOfTheLastFace…, ShutGateInAStraightStretch…`.
- En el arnés, los 600 pasos van en una vaguada de una celda de ancho y la ladera ancha, en 100: después la lámina deja
  celdas justo en el umbral mojado y el IoU bajaba a 0,973 con 1 unidad de diferencia (medido en la revisión previa).
- El hueco de una boca es la celda baja por **superficie**, como en `FaceChannels.TakesUp`.
- Una celda sin más canal que caras abiertas suma su superficie como las demás (mitad si son varias); su solera
  queda en su propia cota, así que no tiene zanja.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
