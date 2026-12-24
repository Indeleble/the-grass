# Previa de `sesion/r743-fichas-rejilla` (r745, solo lectura)

Primera pasada: fichas 098, 099, 100, 100b y 101 (`feca643b..c45e4fcd`), contra el código de `9c472de5`, la especificación de `interfaz/herramientas-de-trazado` y las decisiones del usuario del 2026-12-24. Repaso: solo `c45e4fcd..5036bdab` (098, 100, 100b, 101 y 089b). Segundo repaso: solo `5036bdab..892c8c8f` (102 nueva, 088d, 089b, 098 y 100). Tercer repaso, corto: solo `892c8c8f..1b440421` (103 y 103b nuevas, 088d, 089b, 102 y las dependencias de 098 a 100b); solo bloquea lo serio o medio. Sin `dotnet` y sin ejecutar el juego.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3

## Abiertos (tercer repaso)
Los tres salen de la regla de la «dueña» del plano, que es nueva en la 103. M6, M7 y m5 están cerrados.
- **M8, medio (103, «Un plano, un dueño» y CA-H103-3): un plano vacío con algo que rehacer deja muertas las demás subherramientas.** La dueña se conserva mientras `CanRedo`, y Esc y el clic derecho deshacen puntos dejándolos por rehacer (`PlanHistory.TakeBack`; regla 2b, paso 3). Escenario: con Excavar, dos clics y dos clics derechos; el plano queda vacío. Se pasa a Muro: `CanDraw` es falso y los clics y AvPág no hacen nada, sin nada a la vista. Descartar está desactivado (`TerrainToolFeed.HasPlan` pide `HasContent`; `ToolPanel.cs:225`); solo se sale rehaciendo la zanja y descartándola, o volviendo a Excavar. La 092 tampoco avisa: quita su mensaje «al deshacer hasta vaciar el plano». Arreglo: con el plano vacío la activa puede dibujar; su primer punto borra lo rehacible (`PlanHistory.Do`) y la hace dueña. Si en vez de eso se rehace, vuelve la dueña anterior. Criterio con ese escenario.
- **M9, medio (103 y 089b): se contradicen sobre confirmar el plano pendiente desde otra subherramienta.** CA-H103-3 dice que con una zanja pendiente y otra subherramienta activa «no se consulta ni se confirma» (igual que CA-H096-2); la 089b exige que en Rellenar la zanja pendiente «se puede confirmar o descartar». Antes la 089b podía resolverlo en `TerrainPlanController.cs`; ahora lo tiene prohibido y manda parar. Escenario: zanja pendiente, Rellenar activa, Enter: la 103 fija en un test que no se envía y la 089b pide que se envíe. Arreglo: elegir una. O la 103 consulta y confirma según la dueña, sea cual sea la subherramienta (y se ajusta lo que fija la 096), o la 089b dice que se confirma al volver a Excavar.
- **M10, medio (103): falta el plano devuelto (regla 8).** `Plan.Return(strokes)` (`TerrainPlanController.cs`, `TakeBackSettledOrders`) añade los trazos rechazados al plano que haya, y la dueña se define solo por «su primer punto». Escenario: se confirma una zanja, se pasa a Muro y se ponen dos puntos; la orden vuelve rechazada: sus trazos entran en un plano cuya dueña es Muro y se dibujan, evalúan y confirman como `FreeWall`. Con el plano vacío y Muro activa pasa lo mismo si la dueña es la activa. Arreglo: cada orden en cola recuerda su dueña; decir qué pasa si vuelve a un plano vacío (recupera su dueña) y a uno de otra dueña (por ejemplo, espera a que ese plano se confirme o se descarte), con un criterio para cada caso y los archivos recontados.

## Descartados (menores, no cuentan)
- 103b, CA-H103b-3: `BaseGameContent` no tiene hoy un método que dé `TerraformingParameters` a `src/Game`. La ficha ya lo prevé y manda parar; conviene que quien la prepare lo mire antes de repartirla.
- 092: sus archivos siguen contra `TerrainPlanController.cs`, y el motivo saldría ahora de `TerrainTool.CanDraw`. Va después de la 088d y la 089b, y se recuenta al empezar.

## Cerrados en `1b440421`
- **M6 (102, 089b):** CA-H102-3b lleva las coordenadas del hueco (áreas de 450,5 y 62 m² y cruce en (10,4 m, 7,8 m), recalculados), los cortes son lados enteros compartidos, el orden vale para esas piezas y la estimación pasa a M. La 089b lo prueba en el dibujo.
- **M7 (088d, 089b):** lo común de `TrenchSight`, el controlador y el montaje sale a la 103 y la 103b (3 archivos cada una); la 088d y la 089b quedan en 5 y ya no los tocan.
- **m5 (088d, 100):** la 100 y la 100b van siempre antes de la 103, la 088d y la 089b, dicho en todas.

## Cerrados en `892c8c8f`
- **M5 (089b):** el área cruzada se admite y se dibuja partida, con la clase del evaluador y test de la pajarita con `PlanMesh.Failure` nulo; ya no manda parar. Lo que falta de la función es M6.
- **m4 (098):** ruta `src/Game/Valley/ValleyView.cs` corregida en «Archivos» y en «Deuda».

## Cerrados en `5036bdab`
- **M1 (098):** 4 archivos, en serie con 096, 094, 097 y 091, y TD-534 anotada. Queda solo la ruta (m4).
- **M2 (098):** el lazo y la U estrecha están en CA-H098-3 con coordenadas que dan el caso.
- **M3 (100, 100b):** el estado intermedio está descrito, las dos se integran juntas o seguidas, y la definición de hecho está corregida.
- **M4 (100, 089b):** corte solo lineal, fuente del valor sustituible (CA-H100-12) y criterio «Sin corte» en la 089b.
- **m1 (100):** el paso guarda su valor; CA-H100-11 cubre los dos casos y cuadra con `PlanHistory`.
- **m2 (098):** anillos en `StrokeBandTests`, triangulación en `TrenchMarksTests` (CA-H098-3b).
- **m3 (101):** en serie con la 095 por `PlanDrawing.cs`, ya no con la 096.

## Comprobado y correcto
- Primera pasada: decisión D37, «solo lo nuevo», deshacer y Esc (regla 6), regla 19, archivos de 099, 100 y 100b, orden entre historias y TDD.
- Repaso: 098 en paralelo con 095, 088e, 088e2, 088d y 092 no comparte archivos; la 089b sigue en 5 archivos y sus nuevas dependencias (098 y 100) son coherentes. (El recuento de la 089b queda corregido por M7.)
- Segundo repaso: las coordenadas y el área de la pajarita, las cinco puntas de la estrella, las citas de `GridResolve.cs:20-21` y `Predicates.cs:38`, y que la 102 no comparte archivos con ninguna. `EarCutter` gira el anillo si hace falta, así que el sentido de las piezas no afecta al relleno.

## Para la principal
- La 089b ya no pide dibujar celdas: aviso anterior resuelto.
- La 088d ya recoge que el muro no corta y el orden (avisos anteriores resueltos).
- La 102, la 103 y la 103b son nuevas: hay que añadirlas a la tabla de la épica.
- Las `[PREGUNTA]` con recomendada aplicada (088d, 089b, 098, 099, 100, 100b, 101 y 103) son del usuario; no cuentan como hallazgo.
