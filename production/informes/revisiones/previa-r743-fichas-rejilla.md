# Previa de `sesion/r743-fichas-rejilla` (r745, solo lectura)

Primera pasada: fichas 098, 099, 100, 100b y 101 (`feca643b..c45e4fcd`), contra el código de `9c472de5`, la especificación de `interfaz/herramientas-de-trazado` y las decisiones del usuario del 2026-12-24. Repaso: solo `c45e4fcd..5036bdab` (098, 100, 100b, 101 y 089b). Segundo repaso: solo `5036bdab..892c8c8f` (102 nueva, 088d, 089b, 098 y 100). Sin `dotnet` y sin ejecutar el juego.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3

## Abiertos (segundo repaso)
- **M6, medio (102, CA-H102-1 a 4): falta el lazo que deja un hueco, y es el caso difícil.** Con la regla par-impar, un lazo que gira por dentro del área queda sin rellenar, y lo relleno es un anillo que solo se toca a sí mismo en el cruce: no es un anillo simple ni una suma de los lazos del trazo. Escenario, con seis clics: (0, 0), (30 m, 0), (15 m, 40 m), (10 m, 5 m), (20 m, 5 m), (20 m, 15 m). Tiene un solo cruce, en (10,4 m, 7,8 m); (16 m, 8 m) queda fuera y (16 m, 3 m) dentro (comprobado con un cálculo par-impar aparte). Partir por los cruces, que resuelve la pajarita y la estrella, da aquí dos anillos solapados y pinta el hueco que `ShapeCells` no rellena. CA-H102-4 lo cazaría, pero su «lazo de seis vértices» no tiene coordenadas y puede escribirse con un lazo exterior, que no da el caso. Arreglo: poner estas coordenadas en un criterio propio, decir que la zona con hueco se parte en varias piezas simples que comparten lados enteros, con los mismos vértices y en sentidos opuestos (así `PieceSetBuilder.BorderOf` no dibuja el corte como borde), y revisar la estimación S. El orden de CA-H102-6 debe valer también para esas piezas.
- **M7, medio (088d y 089b, «Archivos»): el recuento de 5 omite `src/Presentation/Tools/TrenchSight.cs`.** Lo que se dibuja no sale del plano del controlador, sino de `TrenchSight.PlanOf` (`TrenchSight.cs:114-116`), que siempre arma `Excavate`/`Line` con el ancho de `TrenchOptions`, y `TakeDrawing` y `TakeGhost` no dan nada si la subherramienta no es Excavar (`:65`, `:78`, `:98`). Ni la 096 ni la 097 lo cambian para Muro o Rellenar. Escenario: con Muro o Rellenar activos el trazo no se ve, o se ve como una zanja con su ancho; el criterio nuevo de la 088d («el controlador pone en cada trazo del muro el lado de la celda») no llega al dibujo. Es el sexto archivo en las dos fichas, y la 088d manda parar en ese caso. Contar también quién construye `WallOptions` y `FillOptions` (`TrenchOptions` se construye en `ValleyView.cs`, `ValleyTools.cs` tras la 097). Arreglo: partir cada una o sacar antes una historia común en la que `TrenchSight` dibuje el plano de la subherramienta activa. En parte venía de antes, pero este commit da los dos recuentos por rehechos.
- **m5, menor (088d y 100): el orden inverso no está cerrado.** La 088d admite ir antes que la 100 y dice que esta «cuenta al empezar con que Muro no da valor», pero la 100 no lo recoge: registra `TrenchOptions` como fuente en su constructor y manda parar si necesita `TerrainPlanController.cs`. Escenario: 088d integrada, luego la 100; el muro empieza a cortar, falla el test «Sin corte» de la 088d y la sesión se para. Arreglo: poner la 100 (con la 100b) como dependencia previa de la 088d, igual que en la 089b, y quitar la salida del orden inverso.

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
- La 088d ya recoge que el muro no corta (aviso anterior resuelto); falta el orden (m5).
- La 102 es nueva: hay que añadirla a la tabla de la épica.
- Las `[PREGUNTA]` con recomendada aplicada (088d, 089b, 098, 099, 100, 100b y 101) son del usuario; no cuentan como hallazgo.
