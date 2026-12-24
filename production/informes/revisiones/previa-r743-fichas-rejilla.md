# Previa de `sesion/r743-fichas-rejilla` (r745, solo lectura)

Primera pasada: fichas 098, 099, 100, 100b y 101 (`feca643b..c45e4fcd`), contra el código de `9c472de5`, la especificación de `interfaz/herramientas-de-trazado` y las decisiones del usuario del 2026-12-24. Repaso: solo `c45e4fcd..5036bdab` (098, 100, 100b, 101 y 089b). Segundo repaso: solo `5036bdab..892c8c8f` (102 nueva, 088d, 089b, 098 y 100). Tercer repaso, corto: solo `892c8c8f..1b440421` (103 y 103b nuevas, 088d, 089b, 102 y las dependencias de 098 a 100b); solo bloquea lo serio o medio. Cuarto repaso, ligero: estado final (`ca478741`), con el alcance recortado por la principal: ejecutables solo 096, 098, 099, 100, 100b y 101. Sin `dotnet` y sin ejecutar el juego.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Cuarto repaso (`ca478741`)
- Fuera la 102, la 103 y la 103b; ninguna ficha las cita. La 088d y la 089b quedan `Bloqueada` hasta que estén integradas la 098 y la 100b.
- **M8, M9 y M10 (medios) no afectan a ninguna ficha ejecutable:** nacían de la «dueña» del plano (103) y de dibujar con Rellenar o Muro. En las seis ejecutables solo dibuja Excavar. Están anotados como abiertos en «Pendientes al rehacer»: M8 y M10 en las dos bloqueadas, M9 en la 089b. Se resuelven al rehacerlas, antes de pasarlas a `Lista`.
- 100: sin la fuente sustituible (CA-H100-12 fuera) sigue siendo coherente: una sola fuente, `TrenchOptions`, y caminos sin fuente no corta (CA-H100-9 y 10).
- 096, 098, 099, 100b y 101: solo cambian menciones a lo recortado; criterios, archivos y orden entre ellas siguen cuadrando. Nada serio ni medio nuevo.

## Descartados (menores, no cuentan)
- 092: sus archivos siguen contra `TerrainPlanController.cs`, y sigue `Lista` tras dos fichas bloqueadas: no se puede repartir. Va después de la 088d y la 089b, y se recuenta al empezar.

## Cerrados en `1b440421` (en fichas retiradas o rehechas después)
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
- Tabla de la épica: 088d y 089b pasan a `Bloqueada` (hoy dicen `Lista`); añadir 098, 099, 100, 100b y 101; la 092 espera a las dos bloqueadas.
- Al rehacer la 088d y la 089b, recontar archivos: sin la 103 y la 103b, lo común de `TrenchSight`, el controlador y el montaje (M7) vuelve a no tener ficha y no está en sus «Pendientes». El criterio de dibujo de la 089b aún pide celdas y contradice su pendiente de D37: se reescribe entonces.
- La 100 y la 100b se integran juntas o seguidas, sin capturas entre medias. La 099 va antes de la 089a, que sigue `Lista`.
- Las `[PREGUNTA]` con recomendada aplicada (098, 099, 100b, 101 y 096) son del usuario; no cuentan como hallazgo.
