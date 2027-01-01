# Historia 032: Uniones de tres y cuatro acequias, con agua (tests de cruce)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH11 y «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Integración (tests de cruce; sin código de producción)
> **Estimación**: M
> **Rama**: `sesion/r1238-031-032`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1215: revisión de criterios como `qa-tester`; corregidos los de tamaños distintos, desborde y zanja mayor que su celda); 2026-12-29 (r1137: tamaño libre, uniones de tamaños distintos y roce de paredes; r1133: creada)

## Contexto
**Origen**: ADR-0020 aplica a una celda con 3 o más caras la fórmula de la cadena, «sin medir con agua», y el spike S-7c lo dejó pendiente (C7). Con la herramienta (016), lo primero que hará el jugador es sacar una acequia de otra. Si la medida falla, ADR-0020 («Riesgos») manda revisar la fórmula antes de ofrecer uniones.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2 y 3; casos límite 14 (dos acequias comparten celda, no cara) y 18.
**Pruebas**: CA-45.
**Requisitos**: TR-agua-015, TR-agua-016.
**ADR**: ADR-0020 (aprobado), D1 (zanja de una celda), D2 («Uniones»), «Riesgos» y «Criterios de validación» 3.
**Ensamblados**: ninguno de producción; tests de Simulation y WaterGpu · **APIs de Godot**: las del arnés

### Qué hay hoy (leído en el código, `dfb1ca3f1`)
- `DitchCells.Update`: fondo = la solera más baja de las caras, nunca por encima de la celda (037); superficie en planta = ½ · Σ ancho × largo, sin contar las caras abiertas (046).
- Esa suma cuenta varias veces el centro de la celda. Con caras de 2 m:

| Celda | Fórmula | Geometría real | Exceso |
|---|---|---|---|
| T, 0,2 m | 0,6 m² | 0,58 m² | +3 % |
| Cruz, 0,2 m | 0,8 m² | 0,76 m² | +5 % |
| T, 0,5 m | 1,5 m² | 1,375 m² | +9 % |
| Cruz, 0,5 m | 2 m² | 1,75 m² | +14 % |
| T, 1 m | 3 m² | 2,5 m² | +20 % |
| Cruz, 1 m | 4 m² | 3 m² | +33 % |

- La cruz de 1 m llega justo a los 4 m² de la celda, y con caras de más de 2 m (`T/n` en un trazo con excursiones; el tope es 5,114 m, 038) la zanja sería **mayor que su celda**: hasta 102.280 cm². `DitchLevelTests` solo prueba hasta 40.000 cm².
- El fondo de la celda de unión es uno solo, el más bajo, para toda su superficie. Una rama de 0,2 × 1 m que sale de una de 0,5 × 0,5 guarda ahí 1,2 m³ en vez de unos 0,7.
- Una rama empieza a su propio hondo bajo el terreno (F1), aunque la acequia de la que nace vaya más honda en ese punto. No es una boca (caso límite 21).
- Una celda de unión no es un extremo: la 046 no abre sus lados. Las ramas ciegas de estos casos acaban en terreno que no baja de su solera, así que siguen cerradas.
- Una rama más honda que la principal **se lleva el agua**: con 0,03 m³/s y pendiente 0,003, la de 0,2 × 1 necesita unos 0,50 m de altura, justo lo que su solera queda por debajo de la otra. La principal no recibe casi nada aguas abajo. Es física, no un defecto (caso límite 21).
- Base de los tests: el montaje `BuiltDitchRig` de la 031 (orden `ditches.build` versión 3, terreno y gemela), `ChannelTestSolver`, `ChannelFidelityTests` (con las referencias que deja la 036; las de S-7c se midieron sin roce de paredes) y, en la GPU, `ChannelWaterMaps` y `Parity`.

## Criterios de aceptación
Soleras de `DitchBed.Resolve`; 0,5 × 0,5 m salvo que se diga otra cosa; pasos de 2 s con los subpasos del planificador; salida libre en las últimas celdas. El caudal de régimen es la media de los 10 últimos minutos.
- [x] **CA-45, una unión no estorba**: la acequia recta de 300 m de S-7c (0,5 × 0,3 m, pendiente 0,001, 0,03 m³/s, 2 h) con una rama ciega de 2 caras a los 150 m, hacia el lado alto. Caudal a 75, 150 y 225 m ± 5 %, llegada a 225 m ± 10 % y almacenado ± 10 % frente a la **misma acequia sin la rama**, medida en el mismo test (la rama añade menos del 2 %). — `ABlindBranch_DoesNotHinderTheDitch`
- [x] **Una acequia que nace de otra, reparto simétrico**: 100 m que acaban en una celda de la que salen dos ramas de 100 m, una a cada lado, con el terreno en espejo (pendiente 0,003). Cada rama lleva 0,015 m³/s ± 5 %, las dos se diferencian ≤ 2 % (la geometría es simétrica; el 2 % deja sitio al orden de las caras y a los enteros), y suman 0,03 ± 5 %. Un segundo caso con todo llano (terreno y pendiente 0, el valor por defecto) y 0,015 m³/s de aporte, con las mismas tolerancias. — `ADitchThatSplitsInTwoAlike_GivesHalfToEach`
- [x] **Tamaños distintos**: de una de 0,5 × 0,5 con 0,03 m³/s y pendiente 0,003 a los 100 m, sale una rama de 100 m y sigue la principal otros 100. Las salidas suman el aporte ± 5 % en los dos casos, y se anota lo que guarda la celda de unión y la llegada a cada final (dato, no falla). — `AWiderBranch_TakesItsShareByManning`, `ADeeperNarrowBranch_TakesTheWater`, `ADeeperBlindBranch_FillsFirst_AndThenTheDitchCarriesItAll`
  - Rama de **1 × 0,5**, a la misma solera: el reparto es el de Manning con la misma altura en las dos (unos 0,009 m³/s la principal y 0,021 la rama), ± 10 % del aporte.
  - Rama de **0,2 × 1**, 0,5 m más honda: se lleva al menos el 90 % del aporte. Con la rama ciega, se llena primero y después la principal lleva el aporte ± 5 %.
- [x] **Confluencia**: dos acequias de 100 m con 0,015 m³/s cada una acaban en la cabecera de una tercera. Aguas abajo, 0,03 m³/s ± 5 %, y a 50 m de la unión la misma lámina ± 10 % que en una acequia sola con 0,03. — `TwoDitchesThatMeet_CarryBothAsOneDitch`
- [x] **Cruce de cuatro caras**: dos acequias rectas de 100 m que se cruzan por la mitad. La principal lleva 0,03 m³/s con pendiente 0,003; la otra está seca, es plana sobre terreno llano a lo ancho y tiene salida libre en los dos extremos. El agua sale por los tres brazos, los dos de la plana se diferencian ≤ 2 %, y las salidas suman 0,03 ± 5 %. Se anota el reparto con la principal (dato, no falla). — `ADitchThatCrossesADryLevelOne_SharesItsWaterWithBothItsArms`
- [x] **Soleras distintas**: terreno llano, principal de 0,5 × 0,5 y pendiente 0,003, y una rama de 0,3 de hondo que nace a 66 m, donde la principal va a 0,698 m. Con 0,03 m³/s (altura de unos 0,175 m, con el roce de las paredes), la rama recibe **0 unidades**. Al cerrar la salida de la principal, el nivel sube y la rama recibe agua sin que nadie lo ordene. — `AShallowBranch_GetsWaterOnlyWhenTheDitchBacksUp`
- [x] **Desborde**: con el reparto simétrico **llano** (en pendiente rebosan antes los finales de las ramas, 0,3 m más bajos que la unión) y las dos ramas ciegas, no hay agua en ninguna celda sin acequia mientras ninguna celda de acequia pasa de 3 cm bajo el terreno; después sí. — `WithBlindBranches_NothingLeavesUntilTheDitchesAreFull`
- [x] **Zanja mayor que su celda**: con la superficie en planta entre 40.001 y 102.280 cm² (cruz de 1 m con caras de hasta 5,114 m), al añadir agua de una en una la superficie libre nunca baja y pasa por la cota de la celda sin saltos de más de 1 unidad. Además se busca un trazo que `ditches.build` acepte y pase de 40.000 cm² en una celda, y se anota el mayor hallado. Si lo hay, se propone limitar la superficie a la de la celda en `DitchCells`, que comparten la gemela y la GPU, y se sigue «Si un criterio no se cumple». — `Surface_OfADitchLargerThanItsCell_…`, `AWeavingCross_IsBuiltWithAJunctionNoLargerThanItsCell` (desde la 055); **había trazo de más de 40.000 cm²** (ver Evidencias)
- [x] Un reparto y una confluencia con 1 m de ancho y 0,06 m³/s, y un reparto con 0,2 × 0,3 m y 0,005 m³/s, con las mismas tolerancias. — las filas de 1 m y 0,2 × 0,3 del reparto y la confluencia
- [x] En todos los casos: balance de masa **exacto, a la unidad**, 0 celdas negativas y mismo hash con 1 y 16 hilos (en el reparto y en el cruce). — `AssertBalance` en los casos con agua; `AJunction_IsTheSameWithOneAndSixteenThreads`
- [x] **GPU**: `channel-water-union3` (reparto) y `channel-water-union4` (cruce) en el arnés, con las mismas condiciones de paridad que `channel-water-straight0`. — arnés, los dos PASS

## Si un criterio no se cumple
No se ajusta la tolerancia. El fallo se anota con su medida y se arregla en la misma rama, con su test antes, si cabe en 5 archivos (candidatos: `DitchCells.cs`, `DitchLevel.cs`, `ChannelFlux.cs` y `water_step.glsl`; la gemela y la GPU, a la vez). Un cambio de la fórmula de la zanja necesita antes una nota a ADR-0020 D1 aprobada por el usuario: la sesión para y la propone con las medidas.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Water/DitchJunctionTests.cs` (nuevo; `Slow` si pasa de 10 s), `tests/Simulation.Tests/Water/DitchLevelTests.cs`, `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.

## Fuera de alcance
- Encuentro con una zanja excavada ([031](historia-031-agua-entre-zanja-excavada-y-acequia.md)).
- Enganchar la herramienta a una acequia existente (imán y empalme: fuera de la 014).
- Compuertas en una unión (OH7) y el aspecto de la unión (017).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los archivos de producción que se toquen, si hay arreglo.

## Qué cambia en el hash, la huella y el soak
Nada, salvo que haga falta un arreglo; entonces, solo con uniones.

## Dependencias
- Depende de: 036 (roce de paredes), 037 (F1 y fondo de la zanja), 040 (tamaño por orden) y 052 (varios trazos en una orden): integradas. Y del montaje de la 031.
- Desbloquea: 016.
- En serie con: 031 (comparten el montaje y los dos archivos del arnés). Las dos caben en una cadena: la 031 primero.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde. Como no hay implementación, se rompe el código a propósito y se anota qué test cae y con qué aserción: (a) la superficie en planta sin el ½; (b) el fondo, la solera más alta; (c) una celda que ignora su tercera cara. Las roturas no se dejan en ningún commit.
**Fallo inicial** (sin implementación: tres roturas a propósito en `DitchCells.Update`, ninguna en un commit; `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~DitchJunctionTests|FullyQualifiedName~DitchLevelTests"`):
- (a) superficie en planta sin el ½: 6 fallos de 32. `ADitchThatSplitsInTwoAlike_…`: `Assert.Equal() Expected: 15000 Actual: 30000`; el desborde.
- (b) el fondo, la solera más alta: 2 fallos. `The branch takes 23,89 L/s`; `AShallowBranch_…`: `Expected: 0 Actual: 10023`.
- (c) una celda ignora su tercera cara: 8 fallos. `Expected: 15000 Actual: 10000` (T), `Expected: 20000 Actual: 10000` (cruz). Sin las aserciones de superficie solo caían los casos de la celda mayor; se añadieron.

**Verde final** (mismo comando): 32 pasan. Arnés `channel-water-union3` y `channel-water-union4`: PASS (IoU 1,00000; mayor diferencia 2 unidades). Rápidas de la solución: 3.975 + 12.257 pasan.

| Caso | Medido |
|---|---|
| CA-45, con y sin rama | 30 L/s a 75, 150 y 225 m en las dos; llegada a 225 m 682 s (668); almacenado 35,09 m³ (34,97) |
| Reparto simétrico | 15 + 15 L/s en pendiente y 7,5 + 7,5 en llano; 1 m: 30 + 30; 0,2 × 0,3: 2,5 + 2,5 |
| Rama de 1 × 0,5 | principal 9,44 L/s, rama 20,56 (Manning: los mismos); finales a 612 y 592 s; celda de unión 1.576 unidades |
| Rama de 0,2 × 1 | rama 30 L/s, principal 0 (no le llega agua); final de la rama a 444 s; unión 5.542 unidades |
| La misma, ciega | principal 30 L/s, 16,5 m³ en la rama |
| Confluencia | 30 L/s y 0,171 m a 50 m (sola 0,171); 1 m: 60 L/s, 0,156 (0,156) |
| Cruce | adelante 16,54 L/s, cada brazo de la llana 6,73 |
| Soleras distintas | 0,167 m en la unión y 0 unidades en la rama; con la salida cerrada, entra |
| Desborde | primera unidad fuera con una celda a 10,002 m |

**Hallazgo (arreglado en la [055](historia-055-una-acequia-no-es-mayor-que-su-celda.md)): una acequia podía ser mayor que su celda.** `ditches.build` acepta trazos que zigzaguean dentro de sus celdas; una cruz de dos, de 1 m, da 98.800 cm² en la celda de unión (la celda mide 40.000; el tope teórico, 102.200). Ya con un solo trazo recto en zigzag se pasa de 40.000. La superficie libre sigue siendo monótona y sin saltos, pero la celda guarda más agua de la que cabe en su planta. La ficha propone limitarla en `DitchCells` (lo comparten la gemela y la GPU); toca el hash solo con esos trazos.

**Decisiones propias**: brazos de 100 m (50 caras); la «llegada» es la primera unidad en la última celda antes de la salida; el terreno de la rama cae desde la principal; la superficie de la celda de unión se comprueba en T y cruz.

## Revisión de código
Sin revisión propia: la sesión es de solo tests y va sin subagentes. Pendiente de la revisión independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A sin arreglos)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
