# Previa de `sesion/r743-fichas-rejilla` (r745, solo lectura)

Primera pasada: fichas 098, 099, 100, 100b y 101 (`feca643b..c45e4fcd`), contra el código de `9c472de5`, la especificación de `interfaz/herramientas-de-trazado` y las decisiones del usuario del 2026-12-24. Repaso: solo `c45e4fcd..5036bdab` (098, 100, 100b, 101 y 089b). Sin `dotnet` y sin ejecutar el juego.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2

## Abiertos (nuevos, de los arreglos)
- **M5, medio (089b, criterio «Dibujo»): el área que se cruza a sí misma queda sin resolver y la sesión se parará.** La ficha dice que se dibuja como «no construible» según el evaluador de la 089a y que, si el evaluador lo acepta, «la sesión para». Ya se sabe que lo acepta: `GridResolve.ShapeCells` admite a propósito un polígono que se cruza (`GridResolve.cs:21`) y la 089a no tiene ningún criterio que lo rechace. Escenario: cuatro clics en forma de pajarita; el evaluador da Construible y la sesión sin ventana se corta. Tampoco se dice cómo se dibuja: pintarlo como «no construible» no evita que `EarCutting` lo deje a medias, y el caso se da también de paso, al cerrar el área hasta el cursor. Arreglo recomendado: `TrenchMarks` parte el polígono en sus cruces y dibuja como piezas simples lo mismo que rellena `ShapeCells`, con la clase que dé el evaluador; test con la pajarita y `PlanMesh.Failure` nulo. Si se prefiere rechazarlo, hacen falta un criterio y un motivo en la 089a, y decir igualmente cómo se dibuja.
- **m4, menor (098, «Archivos»): ruta equivocada.** Pone `src/Game/ValleyView.cs`; el archivo es `src/Game/Valley/ValleyView.cs`. Con la ruta escrita, el reclamo no cubre el archivo y `comprobar-deuda.ps1 -Archivos` no encuentra TD-534, que la propia ficha anuncia.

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
- Repaso: 098 en paralelo con 095, 088e, 088e2, 088d y 092 no comparte archivos; la 089b sigue en 5 archivos y sus nuevas dependencias (098 y 100) son coherentes.

## Para la principal
- La 089b ya no pide dibujar celdas: aviso anterior resuelto.
- Al repartir la 088d: la 100 le deja decidir si el muro corta y qué fuente de valor tiene el plano con Muro activo, pero la ficha 088d no lo recoge.
- Las `[PREGUNTA]` con recomendada aplicada (098, 099, 100, 100b, 101 y 089b) son del usuario; no cuentan como hallazgo, salvo la del área que se cruza (M5), que no da una salida.
