## Revisión previa: equivalencia entre el solver de GPU y la gemela (`sesion/r79-revision-gpu`, 2026-12-13)

**Alcance.** Historias de hidrología 029, 029b y 029c frente a ADR-0001 (con sus notas), ADR-0012, `agua-nucleo.md` §2–§5, las decisiones D9, D19, D20 y D30 del 2026-12-12 y el código de `src/Simulation/Water/` en `main` (`eabf0487`). Solo lectura: no se ha ejecutado nada ni se ha verificado ninguna API de Godot. No repite los seis puntos de «Qué romperá la versión de GPU» de `codigo-agua-adversaria-2026-12-12.md`, que ya están en los criterios de las historias.

**Veredicto.** Las tres historias **no están listas**. La 029 tiene un bloqueo de acceso al estado (B1). La 029b deja sin dueño las entradas del paso y la salida del río (B2, B3), que son cuentas enteras y no admiten tolerancia. Hay ocho decisiones para el usuario, al final.

### Qué tiene que ser igual bit a bit y qué no
ADR-0001 D11 y su nota del 2026-12-02 **no** piden que la GPU y la gemela den el mismo resultado al simular: entre ellas hay tolerancia. La gemela calcula el caudal en `double` con `DetMath.Pow`; la GPU lo hará en `float32` con su `pow`. Eso no se puede igualar y no hay que intentarlo. La igualdad exacta se exige en cuatro sitios, y las historias los mezclan con la tolerancia:

| Qué | Dónde se exige | Estado en las historias |
|---|---|---|
| E1. El estado va y viene sin cambios: `Load` → `ExportState`, y guardado en un solver y cargado en el otro | ADR-0001 D13.5, ADR-0012 «Determinismo», D20 | Criterio escrito, pero hoy imposible (B1) |
| E2. Las cuentas enteras: extracciones, traslados, aportes, lluvia, salida del río, lo servido y el resumen de un estado dado | ADR-0001 D4, `agua-nucleo` §3 y §8 | Sin criterio exacto (B2, B3, I3) |
| E3. La GPU consigo misma: mismo hash entre pasadas, con el paso repartido y tras guardar y cargar | ADR-0001 D11 | Criterio escrito; faltan reglas (I1, I4, I5) |
| E4. Las dos celdas de una cara mueven el mismo entero | `agua-nucleo` §3 | Bien cubierto en 029b |

Lo que **no** rompe nada: `StormRain`, `RiverInflow` y `RiverBoundary` corren en `Simulation` antes del solver, en enteros, y entregan lo mismo a los dos. Sus restos (`RiverInflow.Remainder`, `RiverBoundary.Remainder`) son estado de las historias 015 y 016, no de la GPU.

---

### Bloqueantes

**B1 — El adaptador no puede leer ni escribir el resto por cara (029).**
- `WaterState.RemainderAt` y `SetRemainder` son `internal`, y `Simulation` solo abre sus internos a los tests. `TheGrass.WaterGpu` no puede cumplir «`Load` seguido de `ExportState` devuelve el mismo `WaterState`: lámina, caudales y resto».
- Tampoco hay acceso en bloque: subir 4 M de celdas y 8 M de caras costaría 20 M de llamadas con comprobación de rango, y `FlowAt` y `SetFlow` pasan por `double`.
- Las constantes del núcleo también son internas (`SurfaceFlux.Gravity`, `UnitDepthMetres`, `DonorShare`, `RemainderScale`, `CubeRootLimit`; `CpuWaterSolver.UnitsPerElevationUnit`). El sombreador tendría que copiarlas a mano y se separarían de la gemela sin que nada avise.
- **Corrección.** Añadir a `Simulation` una superficie pública mínima y meterla en la 029:
  1. Acceso en bloque a `WaterState` (lámina, caudales por sus bits y restos), de lectura y de carga. La exención de `float` ya cubre `WaterState` por nombre.
  2. Un tipo público con los coeficientes del núcleo (por ejemplo `WaterKernelCoefficients`). `Simulation` calcula ahí, en `double`, lo que hoy calcula el constructor de `SurfaceFlux`: Δt del subpaso, factor de fricción, θ y `lamina_minima` en unidades enteras. El adaptador los pasa al sombreador y no deriva ninguno.
- **Efecto en la historia.** La 029 pasa de 6 a 7 u 8 archivos y toca `src/Simulation/Water/`, que no está en su lista. Hay que partirla (una historia previa de `Simulation`, con TDD y `dotnet test`) o aprobar la excepción. → Decisión 1.

**B2 — Las entradas del paso no tienen núcleo, archivo ni criterio en la GPU (029b).**
- `WaterSources.Apply` lee el agua de cada celda al empezar el paso. En la GPU esa agua no está en la CPU sin una lectura bloqueante, así que el reparto tiene que hacerse en un núcleo (`apply_sources` de `agua-nucleo` §3). La lista de archivos de la 029b solo tiene `water_step.glsl`.
- Lo que ese núcleo tiene que copiar exactamente de la gemela:
  1. El reparto por celda: `(long)units * total / requested` con productos de 64 bits y `requested` por encima de 2³² (sonda P9: cinco peticiones de `int.MaxValue`), y las unidades sobrantes una a una en orden canónico.
  2. El orden: primero todas las extracciones, después las descargas de los traslados, después aportes y río, al final la lluvia.
  3. Varios traslados a la misma celda de descarga, y un aporte y una entrada del río en la misma celda: en un núcleo paralelo son dos escrituras a la misma celda. Hace falta suma atómica o una pasada agrupada por destino.
  4. Lo servido vuelve con el resumen del paso (`ServedWithdrawals`, `ServedTransfers`), en el orden de la entrada.
- GLSL no tiene enteros de 64 bits sin una característica opcional del dispositivo (`shaderInt64`), y no está verificado que Godot 4.7.2 la active. → Decisión 4.
- El criterio «GPU frente a gemela en los casos de la 006 con volumen ≤ 1,5·10⁻⁷» no prueba nada de esto: un error de una unidad en el reparto cabe en la tolerancia.
- **Corrección.** Historia propia para las entradas (029d, entre la 029 y la 029b) con criterios exactos:
  1. Con el mismo estado cargado en los dos solvers y un paso en el que no se mueve agua (mapa seco o con películas bajo `lamina_minima`), el estado exportado y lo servido son idénticos bit a bit. Casos: las sondas P2 y P9 y los tests de la 006.
  2. Balance entero exacto: total final = total inicial + aportes + río + lluvia − servido − salida.
  → Decisión 3.

**B3 — La salida del río (D30) no tiene diseño en la GPU, y con la 040 la gemela contará dos veces.**
- `WaterSources.Drain` vacía las celdas de salida tras cada subpaso y acumula `OutflowUnits` en un `long`. En la GPU hace falta: una marca de celda de salida que llega con la entrada de cada paso, vaciar **después** de aplicar los movimientos del subpaso, y un acumulado exacto de 64 bits a lo largo de hasta 865 subpasos. Ninguna de las tres historias lo nombra; la 029b solo cita «casos de la 013» con tolerancia.
- **Defecto que aparece con la 040, tal como está escrita.** Las salidas no cuentan como entradas para activar (`WaterSources.Cells` no las incluye). Hoy da igual: un trozo apagado está seco. Con la 040, un trozo apagado conserva sus películas **en las dos copias**, y `Drain` actúa sobre la copia que se escribe en cada subpaso. Subpaso 1: vacía la película de la copia B y la cuenta. Subpaso 2: la copia A, que nadie reescribió, aún la tiene; la vacía y la cuenta otra vez. `OutflowUnits` sale doblado y el balance deja de cuadrar. En la GPU, que no ejecuta el núcleo en trozos apagados, la película no saldría nunca: los dos solvers diferirían en una cuenta entera.
- **Corrección.**
  1. Los trozos de las celdas de salida se calculan siempre, como los de cualquier entrada, en los dos solvers. En la gemela es añadir `Outlets` a `WaterSources.Cells`; va en la 040, con un test de película sobre una celda de salida. → Decisión 5.
  2. En la GPU, un acumulador de dos palabras de 32 bits por celda de salida, escrito solo por su propia celda (sin atómicas) y sumado en la CPU al leer el resumen.
  3. Criterio nuevo en 029b: `OutflowUnits` cumple el balance entero exacto de B2 en el caso de la 013.

---

### Importantes

**I1 — El resto por cara se cuantiza al pasar por `float32`, aunque el búfer sea entero (D20).**
- D20 fija el almacén: entero de 2⁻³⁰. La cuenta de la gemela es `due = remainder / 2³⁰ + caudal × k` en `double`. Copiada tal cual a `float32`:
  - convertir el resto a `float` pierde hasta 6 de sus 30 bits;
  - la fracción de `due` tiene 24 bits menos los de su parte entera: con 1 m de lámina una cara mueve hasta 10.000 unidades por subpaso y el resto queda en pasos de unos 2⁻¹⁰.
- No se pierde agua (el entero que cruza es el mismo en las dos celdas), pero el resto de la GPU no es el de D20, «sin conversión ni cuantización», y la deuda fina es la que sostiene o rompe el ciclo límite que motivó θ (nota del 2026-12-04).
- **Corrección.** Acarreo entero: separar el movimiento en entero y fracción, pasar solo la fracción a 2⁻³⁰ (exacto en `float`: menos de 24 bits por una potencia de dos), sumarla al resto en `int32` (los dos son menores que 2³⁰: no desborda) y llevar la unidad de acarreo con el redondeo hacia cero de hoy. El resto nunca pasa por coma flotante.
- La regla del manifiesto («cada cambio del núcleo, a la vez en gemela y GPU») obliga a escribir la misma fórmula en `SurfaceFlux.Transport`. Eso **cambia el hash de la gemela** y la línea base del soak (D18: con visto bueno). → Decisión 2.

**I2 — La GPU no puede lanzar excepciones; la gemela sí.**
- La gemela se detiene con `checked` al sumar entradas, con `ToInt32` al mover (ADR-0004 D10), con `SetWater` si el agua es negativa y con `SetFlow` si el caudal es NaN o no cabe. En la GPU un NaN se propaga en silencio, entra en el estado y se guarda.
- La 029b solo contempla el despacho fallido y el dispositivo perdido.
- **Corrección.** `summarize` cuenta las celdas con agua negativa y las caras con caudal no finito; `apply_sources` marca el desbordamiento. Si la cuenta no es cero, el solver queda inválido hasta `Load`, como en la historia 041, con un diagnóstico. Criterio nuevo en 029c. → Decisión 8.

**I3 — El resumen: «dentro de la tolerancia» no basta, y faltan campos (029c).**
- Para un estado dado el resumen es una cuenta entera. Debe ser **idéntico**, no parecido: de `maxDepth` salen los subpasos, y de ahí el hash.
- La 029c solo fija `maxDepth`. Faltan:
  - `volume`: 256 celdas de `int32` no caben en 32 bits; dos palabras en la GPU.
  - `wetCells`.
  - `MaxSurface` (ADR-0017 D12): `bed / 4 + depth`, con el fondo ya editado en ese paso.
  - `ServedWithdrawals`, `ServedTransfers`, `RiverInflowUnits` y `OutflowUnits`.
- **Corrección.** Sustituir el primer criterio de la 029c por: «el resumen del paso k es idéntico, campo a campo, al que da el resumidor de la gemela aplicado a `ExportState()` de ese mismo paso». Atrapa cualquier `float` intermedio sin depender de la dinámica. Necesita que `Simulation` exponga ese cálculo (hoy `WaterChunkSummarizer` es interno): va con la superficie pública de B1.

**I4 — La activación en la GPU: las reglas de la gemela no están en los criterios (029b).**
- La GPU decide qué trozos calcula sin leer de vuelta y sin despacho indirecto. Para que el hash no dependa del reparto del paso (E3) y el guardado continúe igual, tiene que copiar estas reglas de `ActiveChunks` y `CpuWaterSolver`:
  1. Candidatos: solo los trozos activos del tramo anterior con agua, más las entradas, estas solo en el subpaso 0.
  2. Vecindad 3 × 3.
  3. Refresco por el índice del subpaso dentro del paso, y siempre en el 0.
  4. Tras `Load`, todos activos hasta el primer refresco, las dos copias escritas y nada heredado del estado anterior.
  5. Al apagar, caudal y resto a cero en las dos copias (D19, ya escrito).
  6. Rechazar al construir un periodo de activación mayor que el lado del trozo, con el mismo error.
- **Corrección.** Criterio nuevo, equivalente a CA-HID040-2 en la GPU: en las sondas P1 y P5 el hash por paso es el mismo calculando todos los trozos que con activación. Y una nota con las seis reglas.

**I5 — Reglas del sombreador para que la GPU sea igual a sí misma.**
Ninguna está en las historias. Van como notas de implementación de la 029b:
- Diferencias de cota y de superficie en entero antes de pasar a `float`, como `SurfaceFlux.Move`. La superficie absoluta (fondo × 4 + agua) no cabe en los 24 bits de un `float`.
- La comparación con `lamina_minima` en unidades enteras: el mismo umbral de la 040, que llega con los coeficientes de B1.
- Cara seca o tope del donante: resto a 0 y, en la cara seca, caudal a 0, como `Move` y `Transport`.
- Búferes sin filtrado ni normalización (`R32_SINT`, `R32_SFLOAT` o búferes de almacenamiento), para que los bits suban y bajen intactos (E1).
- Fondo en `int32`: `Load` y `apply_edits` rechazan lo que haga desbordar fondo × 4 + agua. La gemela usa `long`.
- La lluvia de otra región se rechaza como en la gemela (`NotSupportedException`).

**I6 — No hay dónde poner las pruebas de la GPU.**
- Las tres historias exigen «prueba con Godot con ventana» y ninguna lista un archivo de prueba ni un arnés. La comparación con la gemela necesita ejecutar los dos solvers en el mismo proceso con ventana y dejar la salida anotada.
- Sin arnés no hay «fallo inicial» que enseñar. Crear la carpeta exige preguntar (`CLAUDE.md`). → Decisión 6.

---

### Menores
- **M1. Subpasos pares (nota de la 029b).** No hace falta redondear: la gemela intercambia las dos copias con cualquier número de subpasos, y la GPU puede hacerlo con dos juegos de enlaces. Redondear en el planificador cambiaría el hash de la gemela. Propuesta: quitar la nota, o dejarla como «solo si la medida lo exige, con decisión del usuario».
- **M2. Umbral de equivalencia.** La 029b exige IoU ≥ 0,998 en todos los casos. Los «Criterios de validación» de ADR-0001 dicen ≥ 0,997 en hidrograma y lluvia, ≥ 0,99 con obstáculo activo y sin umbral en el transitorio tras retirarlo; 0,998 es la cifra medida de D11, no el umbral. → Decisión 7.
- **M3. ADR-0012 no está citado.** La 029 y la 029c implementan su contrato (D2, D9, D13 y el criterio 7: la parada real del guardado con el agua en la GPU). Citarlo, y añadir a las medidas de la 029c los ms de `ExportState` a 4 km.
- **M4. Resumen de los trozos no calculados.** La 040 lo guarda al apagar el trozo. En la GPU es más simple y exacto resumir todos los trozos en cada paso; conviene medirlo antes de copiar la caché. Con I3 el resultado es el mismo por los dos caminos.
- **M5. Tamaño.** Con B1 a B3 e I1 a I4, la 029b (ya L) crece. Aun sacando las entradas a la 029d, conviene revisar su estimación al reescribirla.

---

### Decisiones para el usuario
| N.º | Decisión | Recomendada |
|---|---|---|
| 1 | Cómo accede el adaptador al estado y a las constantes del núcleo (B1) | Superficie pública mínima en `Simulation` (acceso en bloque a `WaterState`, coeficientes del núcleo, resumidor), en una historia previa con TDD. No abrir los internos a `TheGrass.WaterGpu`: vería todo `Simulation` |
| 2 | Resto por cara: acarreo entero en los dos solvers, o dejar la gemela y aceptar la cuantización en la GPU (I1) | Acarreo entero en los dos. Coste: cambia el hash de la gemela y hay que renovar la línea base del soak (D18) |
| 3 | Entradas del paso en la GPU: historia propia 029d o ampliar la 029b (B2) | Historia propia, con criterios enteros exactos |
| 4 | Enteros de 64 bits en el sombreador: emulados con dos palabras de 32, o exigir `shaderInt64` (B2, B3, I3) | Emulados: no añade un requisito de equipo ni depende de lo que active Godot. Verificar con Context7 antes de escribir |
| 5 | Los trozos con celdas de salida se calculan siempre (B3) | Sí, y corregirlo en la 040 antes de implementarla |
| 6 | Dónde vive el arnés de pruebas de la GPU con ventana (I6) | Sin recomendación firme: pide carpeta nueva. Opciones: una escena de prueba en `src/Game` que no entra en la exportación, o un proyecto aparte bajo `tests/` |
| 7 | Umbral de IoU de la 029b: 0,998 o los de ADR-0001 (M2) | Los de ADR-0001, por caso |
| 8 | Qué hace la GPU ante un valor inválido (I2) | Solver inválido hasta `Load`, con diagnóstico, como en la 041 |

### Para la sesión principal
- Reescribir las historias 029, 029b y 029c con lo anterior. Esta sesión no las ha tocado.
- Historia 040: añadir el caso de la película sobre una celda de salida (B3) antes de implementarla.
- `agua-nucleo.md` §3: `apply_sources` y la salida del río no dicen cómo acumulan en 64 bits ni cómo evitan dos escrituras a la misma celda; quitar «(a contrastar)» de lo que quede decidido.
- La nota de la 029 sobre el resto ya recoge D20. La de la 029b, «sustituye a la recomendada de la 029 (múltiplos de 2⁻²⁴)», remite a un texto que ya no existe en la 029.
