# Revisión previa: `sesion/r1065-zanja-con-agua` (hidrología 059)

Revisión independiente de solo lectura (r1087), 2026-12-28. Diff `main...sesion/r1065-zanja-con-agua`, `94e0a5843..40bb8e48b`, 20 archivos.
Leído, no ejecutado: ni compilación ni pruebas. Las medidas son las de la rama, salvo las cuentas que se indican como propias.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 8
Deuda solucionable pendiente: 3

**K2 es correcta y no hay que tocarla:** conserva la masa, es determinista y es igual en CPU y GPU. Lo abierto está en las pruebas de comparación y en defectos anteriores que la ficha cuenta pero deja sin historia. No hay hallazgos serios.

## Filtro sin modelo
- `comprobar-premisas`, `comprobar-historia -Rama` y `validar-docs`: limpios. `comprobar-spikes`: 1 aviso (H6).
- `comprobar-deuda`: EXACTA solo TD-535 (`BaseGameContent.cs`, esfuerzo M, espera a los mods con teclas); ajena.
- Test antes que implementación en K2 y en el dibujo. Se fusiona con `main` (`4e2720c27`) sin conflictos.

## Hallazgos

### H1 (medio): más de 350 casillas no bastan en `twin-013`; el caso pasa según el caudal
`tests/WaterGpu.Harness/CoreCases.cs`, `WidestAtLeast = 351`, `InletsOf` y `Twin013`
- El 350 supone que se desvía una casilla (1/0,003 ≈ 333). El valle es simétrico y se desvían de dos en dos: hacen falta **667** (cuenta propia: 2/0,003). Encaja con la ficha: con 17 filas hay 411 mojadas y la IoU es 0,99516.
- `widestAtLeast` solo mira el máximo de la serie (1.258), pero el 0,997 se exige en todos los pasos. En la subida hay menos casillas y pasa si ninguna cae justo en el umbral.
- **¿Se ha elegido para que pase?** 25 filas sale de una regla razonable (3 × 8, impar para centrarla), y la ficha publica los otros caudales. Pero de los cuatro probados fallan dos (17 y 33) y no se puede saber si la regla fue anterior a la medida. Un verde así prueba poco.
- La divergencia de 17 filas es ruido del umbral (2.000 frente a 2.001 unidades), no un fallo de K2. La de 33, en el paso 30, es H2.
- Arreglo, sin rebajar nada: `WidestAtLeast` a 667 (los dos casos lo cumplen) y, en el mapa grande de `twin-013`, añadir a la IoU el límite por casilla de 10 unidades hasta el paso 29. Si no lo cumple, decirlo. Corregir el «más de 350» del texto propuesto para ADR-0001 y `agua-nucleo.md`.
- **Para el usuario:** su decisión de «más de 350» se tomó sin saber lo de 17 y 33 filas. Hay que contárselo.

### H2 (medio): los subpasos insuficientes no tienen historia
`src/Simulation/Water/WaterSubstepPlanner.cs`, `WaterSimulation.cs:99`; ficha 059, «Consecuencia para el juego»
- **Es anterior a la rama:** no toca el planificador, y sin difusión el caso de 33 filas sale peor (0,95009).
- Escenario: tormenta sobre suelo seco o muro levantado en el río. El paso se planifica con el resumen de 8 pasos antes, sin contar la lluvia ni la obra que entran en él. El agua oscila decenas de centímetros entre subpasos; el balance sigue exacto.
- El arnés planifica con el resumen del paso anterior, así que **el juego está peor que lo medido**. `agua-nucleo.md` §4 midió el retardo solo con R = 3 y dejó pendiente R = 8.
- Arreglo: ficha nueva en la rama. Primero medir en una partida con R = 8 (tormenta en seco y muro). Después, si hace falta, sumar al calado la lluvia y las obras del propio paso, que son deterministas. Eso cambia §4 (aprobado): lo decide el usuario.
- La misma ficha debe recoger la **energía de los depósitos hondos**: pasa de 1 en tres de cuatro con las dos reglas, y K2 lleva DA-0,3m de 0,997 a 1,025. La oscilación sigue bajo 3 mm.

### H3 (medio): el río cortado de lejos no tiene historia
Ficha 059, «Captura»
- **No lo causa la rama:** se ve igual con 5 cm, y el sombreador solo cambia de umbral. Que el terreno lejano simplificado tape el cauce es verosímil, pero nadie lo ha comprobado.
- Es lo primero que ve el jugador al alejarse. Arreglo: ficha en `render-del-terreno-y-camara` que confirme la causa (misma cámara con el terreno a detalle completo) antes de elegir remedio.

### H4 (menor): los límites por casilla son holgados y su motivo no es exacto
`CoreCases.cs`, `CloseUnits`, `CalmUnits`, `FirstDeepStep`, `LastDeepStep`
- 0,25 mm es estricto y está bien. Los 5 mm vienen de S-7f, que mide otra cosa: la oscilación de un estanque, no la diferencia entre versiones.
- `twin-006`, paso 2: mide 188 con límite 200; otra tarjeta puede fallar. Con el doble de subpasos mide 3: usarlos en ese paso del mapa pequeño permite el límite de 10.
- Pasos finales: la causa probada en el paso 2 no lo está aquí. El commit `d52a9c951` da 55 unidades en el 24 y hasta 90 de la gemela contra sí misma. `twin-013` mide 36 con límite 200. Ajustar a lo medido (100 y 50) y escribir ese motivo.
- Los límites siguen siendo `[PREGUNTA]` al usuario; ADR-0001 no fija ninguno.

### H5 (menor): `TrenchFromTheRiverTests` puede acabar en otra excepción
`tests/Simulation.Tests/World/Terraforming/TrenchFromTheRiverTests.cs:240`
- La ficha lo deja sin investigar. **No afecta a la partida:** `StockpileSheetRequests` evita los cierres del día (`IsClearOfDayCloses`, `SessionTerraformingPorts.cs`). El test pide lámina cada 30 pasos sin mirarlo, y si el agua tarda tapa su propia aserción.
- Arreglo: que `WetCells` no pida lámina cuando su espera coincida con el cierre. Quitar el «no investigado» de la ficha.

### H6 (menor): falta la fila de `spike-difusion-recodos` en `prototypes/indice.md`

### H7 (menor): criterio mal citado
`tests/Simulation.Tests/Water/WindingChannelStormTests.cs:11` dice CA-H059-7 (el dibujo); es CA-H059-4.

### H8 (menor): textos que ya no dicen lo que hace el código
- `data/water/core/core.schema.json`, `diffusion_theta`: «on every wet face»; ya no actúa donde empujaría hacia una orilla. Solo la descripción.
- `SurfaceFlux.cs:57`: cita solo la nota del 2026-12-04; falta la del 2026-12-28.
- Texto propuesto para ADR-0001: «`e` es 0 si sacaría agua de una celda…». También es 0 cuando solo frenaría agua que cae desde la otra celda. Decir «si empuja desde una celda cuya superficie no pasa del lecho de la otra».
- Ficha render 025, CA-H025-2: anotar que la 059 lo sustituye.

## Lo que se pedía mirar
1. **Masa:** K2 solo cambia el caudal. El tope del donante y el movimiento en enteros, igual para las dos celdas, no cambian.
2. **Determinismo:** lee solo el estado anterior, sin depender del orden ni de los hilos. Las caras nuevas están a la misma distancia que la anterior, así que el alcance de activación vale.
3. **CPU y GPU:** misma fórmula, bordes y desigualdades; el paso por la orilla se decide en enteros en las dos.
4. **Pruebas cambiadas:** la IoU de 0,997 y 0,99 no baja; pasar al mapa grande lo decidió el usuario. Las dos huellas se renuevan porque cambia la aritmética. La zanja de herramientas 087 exige lo mismo.
5. **Coste:** CPU +3 a +15 %; GPU sin diferencia (1.078 frente a 1.080 ms), medida solo en el embalse. Aceptable.
6. **Dibujo desde 1 cm:** correcto; `visible_min_depth_m` no cambia y el dato queda fuera del hash.

## Pendiente que no es hallazgo
- Usuario: captura de la crecida de cerca y de lejos, límites por casilla (H4) y renovar las líneas base del soak.
- Principal: soak, batería, textos de ADR-0001, `agua-nucleo.md` e hidrología (con H1 y H8 corregidos), y decidir si el cambio de umbral del `.gdshader` necesita al especialista.
- Deuda solucionable contada arriba: H2, H3 y H5.
