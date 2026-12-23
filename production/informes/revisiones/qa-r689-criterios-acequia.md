# QA r689: criterios de aceptación de las historias de núcleo de la acequia (2026-12-23)

> Sesión `r689-qa-acequia`, solo lectura, con ojos de `qa-tester`. Fichas 002, 007, 008, 009, 010, 011, 012 y 012a (`551d1c0b`), contrastadas con `pruebas.md` de obras hidráulicas, `data/water/core/core.jsonc` y el código de agua.
> Veredicto: **CON AJUSTES**. Ninguna ficha está mal planteada; hay criterios sin umbral, con unidades ambiguas o sin la propiedad de conservación o determinismo que exige `.claude/rules/simulation.md`. Lo que sigue es texto propuesto para que la principal lo pegue.

## Lo leído en el código y que afecta a los criterios
- `FaceChannelRow` (`src/Simulation/World/Terrain/FaceChannels.cs:14`) tiene `WidthCm`, `BedUnits` (unidades de `Elevation`), `LengthMm` (`ushort`), `OpeningPermille` e `IsConduit`: **no hay «fondo»** por fila; el fondo es de la celda (007).
- `GeoRound.ToInt32` (`src/Simulation/Geometry/GeoRound.cs:13`) redondea con empates lejos de cero: para largos positivos equivale a «mitad hacia arriba». Pero va de `double`; la cuantización mm→cm puede ser entera (`(mm + 5) / 10`).
- El agua de una celda es **profundidad** en unidades de cota sobre los 4 m², no volumen (`FaceMoves.cs:78-83`: `Surface = bed + water`). La 007 habla de «V» sin decir en qué unidad.
- La película (`SurfaceFlux.IsFilm`, `FaceMoves.cs:59`) corta el caudal con la profundidad de superficie; con η de zanja hay que decidir con qué profundidad se mira.
- Los umbrales de paridad del arnés son constantes de `tests/WaterGpu.Harness/CoreCases.cs:20-21` (IoU 0,997 hidrograma; 0,99 obstáculo). `cfl_alpha` 0,85 y `cfl_surface_factor` 0,7 están en `data/water/core/core.jsonc:13-14`.
- `MaxDepthTenthsOfMillimetre` va al guardado en `WaterSaving.cs:186`: añadir un campo al resumen cambia el formato.

## 002 · Puerto `ChannelEdits`
Falta: test de cara **repetida** (solo hay el de fuera de orden); el criterio cita «solera y fondo en 0,1 mm», pero la fila no tiene fondo; los tests de frontera en mm no dan el valor esperado; CA-02 no dice qué pasa con dos cambios de la misma cara en el mismo paso.
- Sustituir en el criterio 1: «… cada entrada con la cara y o bien la fila cuantizada (ancho en cm, solera en unidades de `Elevation`, largo en cm, apertura en milésimas, marca de conducto) o bien el borrado. Tests antes: una entrada fuera de orden **y** una cara repetida lanzan `ArgumentException`.»
- Sustituir en el criterio 2: «Tests de frontera con lo esperado: 1.414 mm → 141 cm; 1.415 mm → 142; 2.000 → 200; 4 mm → 0 (que sea rechazado o se anote como 0: `[PREGUNTA: aplicada la recomendada: un largo que da 0 cm lanza, porque una cara de canal sin largo dividiría por 0 en la 009]`); 65.535 → 6.554. Propiedad: |cm·10 − mm| ≤ 5 en todos los mm de 1 a 65.535.»
- Añadir a CA-02: «Si en el mismo paso una cara se pone y se quita, la entrada del n + 1 lleva solo el estado final (el borrado, o nada si no había fila antes).»

## 007 · Zanja de una celda y su nivel
Falta: la unidad de V; la continuidad en «justo llena»; la propiedad de conservación (η → agua → η); el caso borde de una cara en el borde del mapa.
- Sustituir en el criterio 2: «`DitchLevel`, con el agua `W` de la celda en unidades de cota sobre 4 m² (la de `WaterState`) y la superficie `S` en cm²: capacidad de la zanja `C = S · (cota − fondo) / 40.000` en las mismas unidades; con `W ≤ C`, η = fondo + ⌊W · 40.000 / S⌋; con `W > C`, η = cota + (W − C). Sin zanja, η = cota + W, bit a bit con `FaceSide` de hoy. Tests de frontera: W = 0 (η = fondo), W = C (η = cota en las dos ramas, sin salto), W = C + 1 (η = cota + 1). Propiedad con 10.000 pares (S, W) de semilla fija: η monótona en W, η ≥ fondo, y aritmética en `long` sin desbordar con S = 4 m² y la mayor cota del mapa.»
- Añadir: «Una cara con fila en el borde del mapa cuenta para su única celda; test.»
- El criterio 6 (200 ediciones barajadas) está bien; añadir «y lo mismo con dos semillas distintas».

## 008 · Caudal de canal como estado
Falta: qué guardado antiguo se usa en el test; el caso de `-0,0` y NaN en el hash por bits.
- Sustituir el criterio 3: «Guardado: ida y vuelta con el mismo hash con 0, 1 y 50 canales; un guardado sin canales escrito con el formato de `main` (fichero de prueba fijado en `tests/`, o el escrito por el código de antes en el mismo test) carga y da el mismo hash.»
- Añadir: «Poner `-0,0f` en un caudal de canal se guarda como `0,0f` (o el test fija que no se puede producir); un NaN lanza al escribirlo (como el caudal de superficie, si así lo hace hoy; si no, `[PREGUNTA]`).»

## 009 · El agua corre por la acequia (gemela)
Lo más serio. Falta: los parámetros del test inicial (sin ellos, «tiene agua» puede pasar con 1 unidad); el balance al **borrar una fila con agua** dentro; la película con η; CA-23; el test del valle no tiene tope de tiempo; los casos límite 2, 3 y 18 no tienen criterio.
- Completar el criterio 1: «… cadena recta de 10 caras de 0,5 m, solera 0,3 m bajo la superficie de un depósito de 1 m de hondo y 20×20 celdas, R y fricción de `data/water/core`; tras 600 pasos la última celda tiene ≥ 10 mm de lámina sobre su fondo (hoy, 0).»
- Añadir: «Borrar la fila de una cara con agua en la zanja en mitad de la corrida: balance 0, sin celdas negativas, el agua queda en la celda (η vuelve a cota + W) y el caudal de canal y su resto van a 0 (D1).»
- Añadir: «La película se mira con η − fondo en las celdas con zanja: una zanja con 1 mm de agua sobre su fondo y la celda seca no mueve nada si la película es mayor; test de frontera con película − 1 y + 1.»
- Añadir CA-23: «Mismo hash tras 1.000 pasos con el paso hecho de una vez y repartido en N trozos (como el criterio 8 de la 012).»
- Sustituir el criterio 6: «En el valle (semilla 1, escenario de la 006) el agua llega a la última celda (≥ 10 mm) antes de 2 días de juego `[PREGUNTA: aplicada la recomendada: tope generoso para que falle si no llega; el tiempo real se anota]`.»
- Los criterios 5 (S-7c: 5 % / 10 % / 10 %) y 4 (balance 0, 1 y 16 hilos) están bien; añadir al 5 «balance 0 y 0 negativas en cada escenario».
- Casos límite 2, 3 y 18: o un criterio cada uno o quitarlos de la cabecera «Especificación».

## 010 · Planificador SCp
Falta: la fórmula de N₂ con un caso numérico; cómo se mide el Courant del canal; el guardado de versión anterior del resumen; el desfase entre el largo «del propio paso» y la profundidad «de R pasos atrás».
- Sustituir el criterio 3: «N₂ = ⌈`StepSeconds` · √(g · h) / (`cfl_alpha` · L_min)⌉, sin `cfl_surface_factor` (nota del 2026-12-04), h = `MaxChannelDepth` en m y L_min en m. Caso numérico fijado en el test con los valores de `core.jsonc` (p. ej. h = 0,5 m, L_min = 141 cm). Con el río más hondo, N = N₁. En el escenario sin río de la 009, el test mide en cada subpaso (|u| + √(g h)) · dt / L ≤ 1 en todas las caras de canal.»
- Añadir: «Un canal puesto en el paso n con su celda ya mojada: N₂ usa el largo del paso n y la profundidad del resumen de n − R; test que fija ese comportamiento `[PREGUNTA: aplicada la recomendada: es lo de D4; el riesgo de los R pasos se acota con el test de Courant de arriba]`.»
- Completar el criterio 4: «… y un guardado de `main` (resúmenes sin el campo) carga con `MaxChannelDepth` = 0 y el mismo hash.»

## 011 · Canales en la GPU (TFx)
Falta: paridad de la **marca por trozo** con la gemela; cómo se comprueba «sube solo lo cambiado».
- Añadir: «La máscara y la marca «tiene canales» de cada trozo, desempaquetadas, coinciden con la marca de `DitchCells` (007) tras las mismas 100 ediciones.»
- Sustituir en el criterio 2: «… y sube solo lo cambiado: un contador de bytes subidos por paso (expuesto para el arnés) da, para una edición aislada, ≤ los registros de los trozos tocados y sus vecinos a 2 celdas; tras `Load`, todo.»
- Completar el criterio 1 con tests de los demás campos: «… y el largo 511 (máximo de 9 bits) se empaqueta; 512 cm lanza.»

## 012 · Núcleo GPU
Falta: los umbrales concretos; qué es «lo entero»; determinismo entre dos ejecuciones de GPU; celdas negativas.
- Sustituir el criterio 2: «… IoU de celdas con agua ≥ 0,997 (`HydrographIoU`, `CoreCases.cs:20`), balance igual a la unidad, 0 celdas negativas, y bit a bit el agua entera por celda y el resto entero por cara `[PREGUNTA: aplicada la recomendada: los caudales `float32` con la tolerancia de D9, el resto de enteros igual]`.»
- Añadir: «Dos ejecuciones del mismo caso en la GPU dan el mismo hash.»
- Completar el criterio 4: «… test en el arnés: se lee la imagen de la lámina y, en una celda con zanja a medio llenar, nivel = η y profundidad = η − fondo de la gemela, igual en entero.»

## 012a · `MaxChannelDepth` en la GPU
Bien acotada. Añadir: «Frontera: con el río más hondo, N igual con los dos solvers e igual a N₁; y con el resumen de R pasos atrás que lee el solver de GPU tras cargar una partida, el mismo N que la gemela.»

## Para la principal
- Pegar los textos en las fichas (los `[PREGUNTA]` ya llevan la recomendada aplicada) antes de pasar 009, 010 y 012 a `Lista`.
- 009 es la que más necesita el ajuste: sin umbral en el test inicial y en el del valle, los dos pueden pasar o no fallar nunca.
