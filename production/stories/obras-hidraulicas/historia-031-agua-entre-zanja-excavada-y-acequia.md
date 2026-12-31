# Historia 031: El agua pasa entre una zanja excavada y una acequia (tests de cruce)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración (tests de cruce; sin código de producción)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1215: criterios revisados contra el código, con las 040, 041, 046 y 052 integradas); 2026-12-29 (r1141: el extremo junto a la zanja desagua; r1137: rehecha con la regla nueva de la toma; r1133: creada)

## Contexto
**Origen**: petición del usuario (2026-12-29). El jugador excava zanjas de 2 m (terraformación: baja la celda) y traza acequias (canal en las caras: no la baja). Nadie ha comprobado con agua el paso de una a otra. Va antes de la 016, que las pone juntas en manos del jugador. Práctica 5 de épica (`.claude/rules/sesiones.md`).
**Regla nueva** (usuario, 2026-12-29): el hondo se mide desde el terreno de la orilla y solo entra agua si la de la zanja supera el fondo de la acequia en la boca. La ficha anterior medía desde el fondo de la zanja; sus criterios y su pregunta sobre el límite de hondura ya no valen. Cuentas: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §2 y «Aplicación y correcciones».
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 3 y 9, F1; casos límite 1 a 3 y 20 a 24.
**Pruebas**: CA-10, CA-49, CA-51, CA-52 (la parte del agua; el corte del trazo ya lo prueba la 041) y CA-60.
**Requisitos**: TR-agua-015, TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D1, D2, «Criterios de validación» 2 y nota del 2026-12-29; ADR-0001 (aprobado), D3 y D4.
**Ensamblados**: ninguno de producción; tests de Simulation y WaterGpu · **APIs de Godot**: las del arnés

### Qué hay (leído en el código, `dfb1ca3f1`)
- La 037 prueba la boca en caras sueltas y en un caso; la 038, su paridad. Aquí se prueban las obras **enteras**, construidas con `ditches.build` (versión 3: una orden con uno o varios trazos, 052), con la zanja excavada y el agua de las dos.
- Sin boca entre las dos (zanja excavada después, junto al extremo), la 046 abre el extremo si el fondo de la zanja queda por debajo de la solera. Si no, el agua solo pasa por encima del terreno (`SurfaceFlux.DepthUnits`).
- **Qué es hueco para el trazo** (041, regla del usuario del 2026-12-31): una zanja excavada o el cauce **mientras no se rellene**, sin mirar alturas. Con cualquier relleno es terreno y la acequia sigue por ella. Aquí los trazos se dan ya cortados; el corte es de los tests de la 041.
- `ChannelMouthTests` (037) ya prueba la boca con la zanja de una celda y su nivel fijo, y `DitchOpenEndsTests` (046) el extremo abierto en acequias cortas. Lo nuevo aquí: la orden de verdad, la zanja de 20 m que sube y baja, y los dos sentidos encadenados.
- Base de los tests: `ChannelTestSolver`, `PlannedByTheGame` (en `ChannelMouthTests.cs`: los subpasos del juego, con lo de la 051) y `ChannelNarrowBackwater`; en la GPU, `ChannelWaterMaps` y `Parity`. Los montajes `MouthRig`, `Rig` (046) y `Game` (`BuildDitchTests`) no unen orden, terreno y agua: hace falta uno que lo haga, común con la 032.
- Abierto, y no bloquea: el caudal que entra de un depósito sin aporte depende de los subpasos ([049](historia-049-la-difusion-y-los-subpasos-en-las-acequias.md)). Por eso los criterios de caudal llevan aporte.

## Escenario común
Terreno a 10,00 m. Zanja de 1 × 10 celdas (20 m) y 1 m de hondo (fondo a 9,00). Acequia recta de 100 m y 0,5 m de ancho, alineada con ella, con boca. Dos variantes: **llana** (terreno llano, pendiente 0, la de por defecto) e **inclinada** (terreno y acequia con pendiente 0,01; la zanja y su terreno siguen llanos, fondo horizontal a 9,00). Pasos de 2 s, como `MouthRig`, con los subpasos del planificador.
**Referencia**: la misma acequia sola, medida en el mismo test, con el aporte en su cabecera y salida libre en su última celda. **Régimen**: el caudal cambia menos del 1 % en media hora.

## Criterios de aceptación
- [ ] **A. La zanja da agua solo si llega al fondo de la acequia.** Zanja con 0,5 m de agua (superficie a 9,50), sin aporte, variante llana, 1 h. Con hondo 0,30 y 0,50: **0 unidades** en la acequia. Con 0,51: entra agua, y el nivel medio de la zanja no baja nunca de 9,49.
- [ ] **A con aporte**: hondo 0,60 y 0,03 m³/s en el extremo cerrado de la zanja. El nivel de la zanja sube hasta que la acequia se lo lleva todo: en régimen, caudal a 50 m de 0,03 m³/s ± 5 % y altura allí, la de la referencia ± 10 %. En llano, la altura en la boca es de unos 0,29 m, y la zanja queda a unos 9,69; en la inclinada, unos 0,12 m y 9,52 (curva de `ChannelNarrowBackwater`). Las dos variantes.
- [ ] **E. La acequia vierte en la zanja**: hondo 0,3, aporte en la cabecera (0,03 m³/s la inclinada; 0,015 la llana, que con 0,03 iría llena hasta el borde), zanja con salida que la mantiene a 0,3 m de agua. La última solera queda a 9,70 en la variante llana. El agua cae 0,40 m y **no remansa**: caudal y altura a 50 m, los de la referencia, ± 5 % y ± 10 %. Las dos variantes.
- [ ] **E con la zanja llena**: al cerrar la salida, la zanja sube. Por debajo de la solera, la altura a 50 m no cambia (± 2 mm). Con la zanja a 9,90, la superficie en la última celda de la acequia es 9,90 ± 1 cm.
- [ ] **F. Cruce**: dos acequias de hondo 0,3 a los lados de la zanja, como las deja la 041: una orden con dos trazos, cada uno con su boca (variante llana, 0,015 m³/s). La primera vierte; la segunda recibe **0 unidades** hasta que la zanja tiene 0,70 m (28 m³), y después lleva el aporte ± 5 %.
- [ ] **Nivel sin escalones hacia arriba**: en régimen, la superficie libre nunca sube más de 5 mm de una celda a la siguiente en el sentido del agua, tampoco en la boca (la tolerancia de `ChannelMouthTests`).
- [ ] **Desborde**: variante llana, acequia de 60 m y hondo 0,3 que vierte en la zanja sin salida, 0,015 m³/s durante 1,5 h (81 m³ para unos 49 de hueco). No hay agua en ninguna celda sin zanja ni acequia mientras ninguna celda de las dos pasa de 9,97 (los 3 cm de `PluggedEnd_…`; rebosa antes por la cabecera, unos 1 cm más alta que la zanja); al final sí, y las celdas de la zanja tienen el mismo nivel ± 1 cm.
- [ ] **Zanja junto al extremo, sin boca** (usuario, 2026-12-29: desagua hacia cualquier agujero): la acequia, de hondo 0,3 y a medio llenar, acaba en la celda de al lado de la zanja. Vierte en ella a 9,70 y da, en régimen, el mismo caudal ± 5 % y la misma altura a 50 m ± 10 % que la misma acequia con boca (variante llana, 0,015 m³/s). Con una celda de tierra entre el extremo y la zanja no pasa **ni una unidad** hasta que rebosa.
- [ ] **Hondonada natural** (caso F bis): con hondo 0,3 y una hondonada de 0,4 m a mitad de trazo, la solera baja con ella y no vuelve a subir: variante llana, 0,015 m³/s en cabecera, salida libre; a la salida corta 0,70 m; en régimen, caudal al final ± 5 % del aporte y sin agua fuera de las celdas de la acequia.
- [ ] **Zanja a medio rellenar** (regla de la 041): la acequia, de hondo 0,3, cruza de lado a lado la zanja por una celda rellenada de 9,00 a 9,50; las demás siguen a 9,00 y secas. Es una sola acequia: su solera baja a 9,20 en esa celda y no vuelve a subir. Variante llana, 0,015 m³/s: **0 unidades** en el resto de la zanja y, en régimen, caudal al final ± 5 % del aporte.
- [ ] En todos los casos: balance de masa **exacto, a la unidad**, 0 celdas negativas y mismo hash con 1 y 16 hilos (en un caso por sentido).
- [ ] **GPU**: `channel-water-trench-out` (A con aporte, llana) y `channel-water-trench-in` (E, inclinada), con las condiciones de paridad de `channel-water-straight0`.
- [ ] Un caso por sentido con 1 m de ancho, 0,5 de hondo y 0,06 m³/s (inclinada), y otro con 0,2 × 0,3 m y 0,005 m³/s (llana), con las mismas tolerancias.

## Si un criterio no se cumple
No se ajusta la tolerancia. El fallo se anota con su medida y se arregla en la misma rama, con su test antes, si cabe en 5 archivos (candidatos: `DitchCells.cs`, `DitchLevel.cs`, `ChannelFlux.cs` y `water_step.glsl`; la gemela y la GPU, a la vez). Si obliga a cambiar la fórmula de ADR-0020 D1, la sesión para y lo dice.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Water/TrenchAndDitchTests.cs` (nuevo, `Slow` si pasa de 10 s), `Water/BuiltDitchRig.cs` (nuevo: orden, terreno y gemela; lo reutiliza la 032), `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.

## Fuera de alcance
- Uniones de 3 o más caras con canal ([032](historia-032-uniones-de-acequias-con-agua.md)).
- Recortar y partir el trazo ([041](historia-041-recortar-en-la-boca-y-partir-al-cruzar.md)).
- El río del valle con y sin toma: criterio de la [040](historia-040-construir-acequia-con-tamano-y-toma.md).
- Infiltración ([033](historia-033-infiltracion-desde-la-acequia.md)), compuertas y conductos.
- El aspecto del encuentro (017e a 017i).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los archivos de producción que se toquen, si hay arreglo.

## Qué cambia en el hash, la huella y el soak
Nada, salvo que haga falta un arreglo; entonces, solo con acequias.

## Dependencias
- Depende de: 040 (y por ella, 036, 037 y 038), 046 y 052: todas integradas.
- Desbloquea: 016.
- En serie con: 032, que va después (comparten el montaje y los dos archivos del arnés).

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde. Como no hay implementación, se rompe el código a propósito y se anota qué test cae y con qué aserción: (a) la solera de la boca, medida desde la celda de la zanja; (b) el fondo de la zanja por encima de la celda; (c) la caída sin límite de pendiente. Las roturas no se dejan en ningún commit.
**Fallo inicial** (lo rellena /dev-story, con las aserciones de las tres roturas):
**Verde final** (lo rellena /dev-story, con caudal, altura y tiempo de cada caso):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A sin arreglos)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
