# Historia 031: El agua pasa entre una zanja excavada y una acequia (tests de cruce)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Bloqueada (2026-12-29: el usuario cambia la regla de la toma: el fondo se mide desde el terreno y solo entra agua si la superficie de origen lo supera; rehacer criterios)
> **Capa**: Núcleo
> **Tipo**: Integración (tests de cruce; sin código de producción)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1133: creada)

## Contexto
**Origen**: petición del usuario (2026-12-29). El jugador excava zanjas de 2 m (terraformación: baja la celda) y traza acequias (canal en las caras: no la baja). Cada una está probada por su lado; nadie ha comprobado con agua el paso de una a otra. Va antes de la 016, que las pone juntas en manos del jugador. Práctica 5 de épica (`.claude/rules/sesiones.md`).
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 3 y 9, F1; casos límite 1 a 3; «Frontera con los vecinos» (zanja de 2 m, de terraformación).
**Pruebas**: CA-05, CA-10.
**Requisitos**: TR-agua-015, TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D1, D2 y «Criterios de validación» 2 (las tolerancias); ADR-0001 (aprobado), D3 y D4.
**Ensamblados**: ninguno de producción; tests de Simulation y WaterGpu · **APIs de Godot**: las del arnés

### Qué hay hoy (leído en el código, `0e4c5245a`)
- La cota de una cara es la **menor** de sus dos celdas (`DitchBed.GroundOf`, `DitchCells.FloorOf`). En la cara entre zanja y terreno, la solera queda a `ditch_depth_m` bajo el **fondo de la zanja excavada**.
- La solera nunca sube (`DitchBed.Resolve`). Una acequia que **sale** de una zanja de hondo D arrastra ese fondo: bajo terreno llano, la cara i queda a `D + 0,3 + 0,006·i` m (pendiente 0,003), y con más de 1,2 m se rechaza.
- **Consecuencia que verá el jugador**: la zanja por defecto mide 1 m (`default_trench_depth_m`, `data/game/tools/drawing.jsonc`), así que hoy una acequia **no puede salir de ella**: la segunda cara pide 1,306 m. Ver el criterio 6.
- Una acequia que **entra** en una zanja sí se puede trazar siempre: la última cara se hunde hasta `D + 0,3`. El fondo de la última celda de terreno es el de su cara más baja (`DitchCells.Update`): esa celda guarda más agua de la que se ve.
- Sin cara con canal entre las dos (zanja excavada después, junto al extremo), el agua solo pasa por encima del terreno (`SurfaceFlux.DepthUnits`).
- Base de los tests: `ChannelTestSolver` y `ChannelFidelityTests`; en la GPU, `ChannelWaterMaps` y `Parity` (`ChannelWaterCases.cs`).

## Escenario común
Zanja de 1 × 10 celdas (20 m) con el fondo plano, a D bajo el terreno, y acequia `narrow` recta de 100 m, alineada con ella. El terreno cae a lo largo de la acequia con su misma pendiente S. Las soleras salen de `DitchBed.Resolve` con los valores de `ditch_types.jsonc`, nunca a mano. Aporte de 0,03 m³/s, 2 h de juego, pasos de 2 s con 8 subpasos (Courant < 1 con 1,1 m de agua, fijado a mano hasta la 010).
**Referencia**: la misma acequia sola, con el aporte en su cabecera y la salida en su última celda. Lámina normal esperada (Manning, n = 0,035): 0,20 m con S = 0,001 y 0,10 m con S = 0,01.

## Criterios de aceptación
- [ ] **De la zanja a la acequia**, con D = 0,3 y 0,8 m y S = 0,001 y 0,01 (4 casos): aporte en el extremo cerrado de la zanja, salida al final de la acequia. En los 10 últimos minutos, el caudal a 50 m del arranque es 0,03 m³/s ± 5 %, y la lámina allí, la de la referencia ± 10 %.
- [ ] **De la acequia a la zanja**, los mismos 4 casos: aporte en la cabecera de la acequia, salida en el extremo de la zanja. Mismas tolerancias; el agua cae a la zanja sin remansar la acequia.
- [ ] **Nivel sin escalones hacia arriba**: en régimen, la superficie libre (η de `DitchLevel`) nunca sube más de 5 mm de una celda a la siguiente en el sentido del agua, tampoco en el paso `[PREGUNTA: aplicada la recomendada: 5 mm, un orden por debajo de la lámina]`.
- [ ] **Desborde**: acequia que entra en una zanja sin salida, D = 0,8, terreno llano, acequia de 60 m, 1 h (108 m³ para unos 47 m³ de hueco). No hay agua en ninguna celda sin zanja ni acequia mientras la superficie no llega al terreno; al final sí la hay, y las celdas de la zanja tienen el mismo nivel ± 1 cm.
- [ ] **Zanja junto al extremo, sin cara con canal**: con la acequia a medio llenar no pasa **ni una unidad** a la zanja; cuando rebosa, pasa. Es lo que hace hoy el modelo; el test lo fija `[PREGUNTA: aplicada la recomendada: queda un tabique de tierra entre las dos, como en el mundo real; para unirlas se traza la acequia hasta dentro de la zanja]`.
- [ ] **Límite de hondura** (test del manejador, con 0,3 y 1,2 m, pendiente 0,003 y terreno llano): desde una zanja de 0,8 m se acepta un trazo de 17 caras y se rechaza el de 18 con `ditch_too_deep` en la cara de índice 17; desde una de 1 m, en la de índice 1. `[PREGUNTA al usuario, antes de la 016: ¿debe poder salir una acequia de la zanja por defecto? Recomendada: sí, subiendo max_ditch_depth_m de 1,2 a 2 (solo datos; rango seguro 0,5–3). Alternativas: bajar default_trench_depth_m a 0,8, o dejarlo y que la herramienta diga el motivo. Aquí no se cambia ningún dato: el test fija lo de hoy]`
- [ ] En todos los casos: balance de masa **exacto, a la unidad** (aporte = salida + lo que queda), 0 celdas negativas y mismo hash con 1 y 16 hilos (en un caso por sentido).
- [ ] **GPU**: dos casos en el arnés, `channel-water-trench-out` y `channel-water-trench-in` (D = 0,8, S = 0,01), con las mismas condiciones de paridad que `channel-water-straight0`.
- [ ] Un caso con `wide` y 0,06 m³/s en cada sentido (D = 0,8, S = 0,01), con las mismas tolerancias.

## Si un criterio no se cumple
No se ajusta la tolerancia. El fallo se anota con su medida y se arregla en la misma rama, con su test antes, si cabe en 5 archivos (candidatos: `DitchCells.cs`, `DitchLevel.cs`, `ChannelFlux.cs` y `water_step.glsl`; la gemela y la GPU, a la vez). Si obliga a cambiar la fórmula de ADR-0020 D1, la sesión para y lo dice.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Water/TrenchAndDitchTests.cs` (nuevo, `Slow` si pasa de 10 s), `tests/Simulation.Tests/HydraulicWorks/BuildDitchTests.cs` (límite de hondura), `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.

## Fuera de alcance
- Uniones de 3 o más caras con canal ([032](historia-032-uniones-de-acequias-con-agua.md)).
- Infiltración ([033](historia-033-infiltracion-desde-la-acequia.md)).
- Soleras fijadas (OH9), compuertas y conductos.
- El aspecto del encuentro (017e a 017i).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los archivos de producción que se toquen, si hay arreglo.

## Qué cambia en el hash, la huella y el soak
Nada, salvo que haga falta un arreglo; entonces, solo con acequias.

## Dependencias
- Depende de: 009, 011 y 012 (Implementadas e integradas).
- Desbloquea: 016.
- En serie con: 032 (comparten los dos archivos del arnés); 010 y 012a, si amplían esos mismos archivos.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde. Como no hay implementación, se rompe el código a propósito y se anota qué test cae y con qué aserción: (a) la cota de la cara, la mayor de las dos celdas; (b) la capacidad de la zanja, a 0 en `DitchLevel`; (c) el caudal de canal, a 0 en la cara de encuentro. Las roturas no se dejan en ningún commit.
**Fallo inicial** (lo rellena /dev-story, con las aserciones de las tres roturas):
**Verde final** (lo rellena /dev-story, con caudal, lámina y tiempo de cada caso):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A sin arreglos)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
