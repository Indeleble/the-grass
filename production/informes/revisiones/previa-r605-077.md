# Revisión previa: sesion/r605-077 (historia 077, nodos de un trazo con curvas)

> **Revisor**: r606-previa-077 (solo lectura, Opus) · **Fecha**: 2026-12-22 · **Diff**: `main...sesion/r605-077` (`a9a6d2c3..61c375cc`, 8 commits)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r605-077`: EXACTAS TD-152 (disparador no cumplido, sigue en Espera) y TD-155 (pagada en `e0cbfbcb`, el registro aún la da abierta: es tarea de la principal). Las CARPETA no se cumplen con esta rama; TD-142 ya figuraba con el disparador cumplido.
- Batería: no se ha ejecutado (solo lectura). Cito el verde final de la ficha.

## Comprobado sin defecto
- **TDD**: `3b08cdb1` (test) va antes de `f4be4401` (implementación) y el fallo inicial es por aserción (`Expected: 3 Actual: 1`…). TD-155 también tiene su test antes (`fddfdd8c`) y su refactor aparte. Los dorados (`3b6a7993`) se registraron después de la implementación, como corresponde a unos vectores de salida.
- **Determinismo y simetría**: las distancias, la regla 3c/3d, P6a y el radio se deciden en enteros (`Int128`, `ArcRadius.IsAtLeast`). Hay dos sitios donde un `double` decide: `Math.Truncate` de la flecha ideal y `Rounded()` del punto medio, en `ArcSampling.cs` (`Halve`/`TowardsTheLine`). Los dos se calculan con operaciones IEEE y `DetMath.Sqrt`, y siempre desde el extremo menor, así que son deterministas y simétricos (lo mismo que ya hace `WriteInterior`). Los empates se resuelven por el menor en (X, Z). D6 solo se da con un trazo que vuelve sobre el mismo milímetro.
- **TD-155**: el tipo de excepción pasa de `ArgumentOutOfRangeException` a `ArgumentException`. Todos los llamadores que construyen un `Stroke` capturan `ArgumentException` (`RoadNetwork.Saving.cs:149`, `BuildRoadCommands.cs:90`, `EditRoadHandlers.cs:129`), así que nada se rompe.
- **Dorados**: he comprobado a mano `turn_30`. Con R = 3022 mm, la flecha ideal de cada mitad es 25,6 → 25 y el punto medio teórico (99972,4; 100103,0) se redondea a 99972,100103. Coincide. Las cadenas y P6a también coinciden con la regla 3d y con lo que dice la ficha.
- CA-H077-1, -3, -4, -4b, -4c, -5, -6, -7, -8, -9 y -10 tienen cada uno su test, con el nombre que da la ficha. D1, D2, D3 y D6 son razonables.

## Hallazgos
**M1 (medio) — la cota de 2,5 mm de CA-H077-2b no acota nada y no sirve para `IsInLine`.** Archivos: `tests/.../StrokeNodesGoldenVectors.cs` (`MaxAsideMm` y `AsideAtOneChord`) y la ficha (Desviaciones, CA-H077-2b).
- **Depende de la longitud.** Medir «mm de lado a una cuerda de muestreo» depende de lo larga que sea esa cuerda: 2,29 mm a 30° son 5,85 mrad y 1,79 mm a 20° son 6,80 mrad (lo he calculado sobre los dorados).
- **No es una cota.** Solo se mide en los dorados, y el barrido aleatorio va de 10° a 35° sin medir tangentes. Con giros pequeños del camino de tierra (r = 3 m) la flecha entera de cada mitad pesa mucho:
  - 7°: flecha 6, mitad 1,5 → 1, desvío ≈ 22 mrad, unos 4,0 mm a una cuerda de 183 mm;
  - 8°: ≈ 29 mrad, unos 6 mm;
  - 10°: ≈ 23 mrad.
  Un dorado de 8° haría fallar el test.
- **`IsInLine` no lo admitiría, ni con 1 mm.** `JunctionBuilder.cs:273` acepta un seno de hasta 4t/(w + 2·R_esquina): 0,73 mrad con w = 1,5 m y 0,5 mrad con w = 4 m (t = 1 mm, R_esquina = 2 m). Por tanto, la CA-H078-2 escrita con «±1 mm a una cuerda» ya era incompatible antes de esta rama, y con 2,5 mm todo nodo de punto medio daría `Bend`.
- **No se arregla con mejor redondeo.** Con mitades de flecha entera y simétricas, el error mínimo es de medio milímetro de flecha, unos 4/c_mitad rad (≥ 5 mrad en cuanto el arco es corto). Elegir otro punto de corte y otras flechas buscando en enteros (con `Tangent.AtEndOf` exacto) es posible, pero ni garantiza 0,5 mrad ni compensa su complejidad.
- **Subir `IsInLine` en general es arriesgado.** Cambiaría las piezas de todas las uniones de 3 o más ramas casi opuestas (un error de hasta (w/2 + R)·sen/2 ≈ 60 mm a 30 mrad), además del hash I7 y de los guardados de CA-H078-7.
- **Arreglo en la rama:**
  1. Medir en mrad, no en milímetros.
  2. Añadir un test de barrido de giros de 3° a 39°, de 0,5° en 0,5° y en los dos sentidos, que anote el máximo y compruebe `desvío ≤ ángulo de giro suave`. Ese ángulo es el de `StraightStroke.IsGentleTurn`, el giro cuya flecha a radio mínimo queda bajo la tolerancia: 2·acos(1 − t/R) ≈ 51,6 mrad hoy. La estimación da como mucho unos 42 mrad, así que se cumple.
  3. Corregir la Desviación de la ficha.
  4. Para la 078, el texto de abajo.

**M2 (medio) — D4 sí se da con los datos de hoy, y entonces una curva corta queda sin nodo.** Archivos: `StrokeNodes.cs` (`Candidates`, `if (halved.First.SagittaMm != 0 && …)`) y la ficha (D4).
- **Escenario:** un giro de 4° entre clics con piernas largas no es suave (el límite está en ≈ 2,96°), así que `Round` lo redondea: flecha 2 y cuerda de 209 mm, menor que `s`. Cada mitad tendría 0,5 → 0, así que no hay candidato y el arco queda sin ningún nodo, cuando la regla 2 pide uno en su punto medio. Pasa con giros de unos 3° a 5,9°.
- La ficha dice que «no pasa con los radios de `data/`», y es falso. Ningún test lo cubre: el barrido aleatorio empieza en 10°.
- **Arreglo en la rama:** un test que fije lo que pasa con 4° y corregir D4. La decisión es del usuario: [PREGUNTA, recomendada: aceptarlo como excepción de la regla 2, porque es un arco más llano que la tolerancia del radio mínimo partido en dos; la alternativa es poner el nodo en el extremo menor del arco]. La principal la anota en la especificación.

## Texto propuesto para CA-H078-2 (sustituye la tercera viñeta)
- **Nodo de curva frente a `IsInLine`**: un nodo de 2 ramas que sale de `Split` (077) se une con **un solo corte compartido**, a inglete como un vértice interior de la tira. Esto vale cuando el ángulo entre las tangentes de sus dos ramas (`HeadingOf`) no pasa del de un giro suave de `StraightStroke`: el giro cuya flecha a radio mínimo queda bajo `tolerancia_geometrica_m`, que hoy son ≈ 51,6 mrad con r = 3 m y 1 mm, calculado en enteros como `IsGentleTurn`. `IsInLine` no cambia, y las uniones de 3 o más ramas siguen igual (mismo hash, CA-H078-7).
- **Test:** para el camino más ancho y el más estrecho de `data/`:
  - con el desvío máximo del barrido de la 077 y con una rama desviada a propósito hasta ese límite menos 1 mrad: ni `Bend` ni plataforma, y las dos tiras con los mismos dos vértices de corte;
  - con el límite más 1 mrad: el nodo tiene su pieza de quiebro, como hoy.

## Repaso tras los arreglos (`07318a9b..99f43bf7`, 2026-12-22)
- **M1 cerrado.** `StrokeNodesGoldenVectors` mide ahora en mrad contra `GentleTurnMrad` (2·acos(1 − t/R), calculado de `data/`, 51,64 mrad). `StrokeNodesTurnSweep` barre 3°-39° cada 0,5° y en los dos sentidos, comprueba cada nodo y anota el máximo (24,2 mrad a 7,5°, el doble de holgado que el límite; coincide con mi estimación de ≤ 42). La ficha 077 (CA-H077-2b y Desviaciones) y el texto de CA-H078-2 (un solo corte compartido, `IsInLine` intacto, test a límite ∓ 1 mrad) coinciden con lo propuesto.
- **M2 cerrado.** D4 reescrita («sí pasa con los datos de hoy») y la excepción, decidida por el usuario (2026-12-22), queda fijada por `ArcWhoseHalvesRoundToLines_HasNoNode` (3,5°, 4°, 5°, −4°: afirma que el arco existe, que su mitad sale con flecha 0 y que `Split` devuelve el trazo sin partir) y por `FromTheFirstTurnWithAMiddleNode_EveryLargerTurnHasOne` (desde 5,5°, todo giro mayor tiene nodo). Recomendación: la principal anota la excepción en la especificación.
- **Tests sin fallo inicial: aceptable.** Son guardas de regresión de un comportamiento que ya existía; no hay implementación nueva a la que preceda un test. Lo justifican por escrito en la ficha, y los tests tienen aserciones que fallarían ante un cambio (M2 asegura la causa, la flecha 0, no solo el resultado). Nada que exigir al TDD aquí.
- Menor, sin acción: el límite del barrido es holgado, no ajustado; vale como guarda del límite de la 078, no como medida fina.

## Para la principal
- Pasar TD-155 a cerrada en el registro (pagada en `e0cbfbcb`).
- Anotar en la especificación la excepción de M2 a la regla 2 (decidida por el usuario).
- Batería: no ejecutada por el revisor; cito el verde de la ficha (9086 + 2213, lentas de Geometry 27, SimCli `b8dd4e089ab7259d`).

Veredicto: APROBADA
Hallazgos abiertos: 0
