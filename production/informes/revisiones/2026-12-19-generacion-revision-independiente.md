# Revisión independiente: generación del mapa (historias 001-029)

Sesión de solo lectura `r358-revision-generacion`, 2026-12-19. Decisión del usuario del 2026-12-19 (revisar lo anterior a la norma, por módulos y por riesgo); regla 1 de «Revisión independiente y agentes especialistas» (`.claude/rules/sesiones.md`). Es la primera revisión independiente del módulo.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/MapGeneration`: sin hallazgos.
- Última batería: `production/informes/baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS, 1878 + 9474). No he compilado ni pasado tests (hay dos sesiones compilando).
- No repito lo ya registrado: el diagnóstico de garantías del 2026-12-12 (cerrado por 023-029), la propuesta de formas naturales (030-033, aparcada) ni la deuda TD-333, TD-349 a TD-355, TD-392 a TD-399, TD-418 a TD-425 y TD-440 (la carga no comprueba versión del generador ni hash del valle). `hallazgos-abiertos.md` no tiene nada de este módulo.

## Qué he leído
- Todo `src/Simulation/MapGeneration` salvo `MapGenerationData` y `Substrate`, que solo he mirado por encima (tipos y validación de 002-003).
- Montaje: `Session/SessionValley.cs`, `Session/SessionCreationSteps.cs`, `Session/SessionLoad.cs` y `World/Terrain/TerrainGrid.cs` (copia al recibir). Datos: `data/world/map_generation/*` (esquema).
- Especificación (reglas 1-10, F1-F4, casos límite) y `pruebas.md` entero. Tests: `ValleyGuaranteeTests`, `ValleySeeds`, `ValleyHashTests`, `ValleyGuarantees.Valley.cs` y nombres de `FinishingTests`, `ReliefNoiseTests` y `StaticWaterMapTests`.

## Lo que resiste
- **Azar:** un propósito por fase (`mapgen.*`) y claves sin choques dentro de cada uno: eje (0-5), cauce (onda, 0-2), meandros y ramblas (índice, 0-2), ruido (octava, nodo), afloramientos (tesela, 0-3; el de inicio con `ulong.MaxValue`), plantas (celda, 0-2). Sin `System.Random`, `Dictionary` ni `HashSet` recorridos con efecto (`Taken` y la zona solo se consultan).
- **Determinismo y hilos:** el relieve es función pura de cada trozo; `Parallel.For` solo escribe celdas propias y el registro se ordena por celda. `ValleyProjection` resuelve los empates hacia aguas arriba en cualquier ventana, así que la proyección no depende del trozo. El drenaje usa prioridades únicas (altura, celda) y da lo mismo con cualquier `PriorityQueue`. `OrderBy` estable, `MinBy` con desempate por fila y columna, Meijster en enteros exactos.
- **Flotantes entre equipos:** solo `+ - * /`, `DetMath.Sqrt/Sin/Cos` (siempre en su dominio de 0 a una vuelta), `Floor`, `Ceiling`, `Round` y una raíz cúbica de Newton propia. Cada paso a unidades enteras pasa por `ToInt64Checked`.
- **Orden de los datos:** las tablas de contenido se numeran por el ordinal de su ID de texto (`ContentTable.cs:21`), así que el orden de carga de un mod no cambia qué especie se elige.
- **Remate:** el drenaje cumple la regla 5.2 tal como está escrita: cada celda rellenada queda un escalón de `pendiente_drenaje_min_grados` sobre la que la alcanza; las que no están en una depresión no se tocan. El registro reproduce exactamente las alturas, que `ChunkRegeneration` rehace (afloramiento y drenaje como deltas; el recorte lo recalcula el propio trozo).
- **Entrega:** `TerrainGrid` copia los arreglos recibidos (`TerrainGrid.cs:42-46`): la terraformación no puede tocar el contenido del `GeneratedMap` ya hasheado.
- **Semillas en los tests:** las garantías no se prueban solo con `valle-1`: la suite pasa 2 semillas + 10 difíciles + 4 con las pendientes extremas + 4 con el canal hondo; el barrido de 100 (`Explicit`) consta en las fichas 028 y 029 con datos base y pendientes 0,0002 y 0,005.

## Hallazgos

### M1 — Medio: las garantías nunca se comprueban con datos fuera de los base, salvo la pendiente del cauce y el canal hondo
- **Dónde:** `tests/Simulation.Tests/MapGeneration/ValleyGuaranteeTests.cs:14-57`: todos los casos parten de `MapTestData.Base`. Solo varían `pendiente_cauce_min` (0,0002 y 0,005) y la sección del cauce (CA-27). CA-23 (matriz de extremos) no tiene test, y su historia, la 022, está bloqueada por SimCli y la vista, aunque esta parte no los necesita.
- **Escenario:** un mod de datos con `niveles_terraza` = 1 o 3, `ramblas_laterales` = 12, `meandros_abandonados` = 5, `radio_inicio_llano_m` = 150, `ancho_rambla_max_m` o `profundidad_rambla_m` en su máximo pasa la validación y genera sin que ningún test haya pasado la función de garantías sobre ese valle. Los cuatro defectos de generador de 2026-12-12 a 2026-12-16 (024, 025, 028 y el CA-12d de ~50 semillas con 0,005) salieron justo así: con datos base todo pasaba. La regla «el generador nunca falla con datos que pasan la validación» y los mods de datos son una promesa del diseño sin red. `StartZoneTests.cs:202` y `LandformTests.cs:31,141` cambian esos datos, pero miran una sola garantía.
- **Historia sugerida (generación 034, «matriz de extremos reducida», 0 archivos de producción):** una `Theory` `Slow` con un caso por parámetro de la tabla en su mínimo y su máximo (el resto en base), 2 semillas por caso (una normal y una difícil), que pase `ValleyGuarantees.Violations`. La matriz completa con 10 semillas, `Explicit`. Si sale un fallo, se abre su historia de arreglo. Admite m6, m7 y m8 como criterios.

### Menores
- **m1** `StartPoint.cs:80`: si ninguna celda de la ventana de ±10 cabe, devuelve sin avisar la celda ancla, que puede no cumplir CA-09a ni F3. Con V2 no debería pasar, pero nadie lo comprueba.
- **m2** El paso de muestreo de las polilíneas está escrito a mano como 2 m (`ValleyAxis.cs:14`, `RiverChannel.cs:15`, `AbandonedMeanders.cs:26`), y lo mismo `CubicCentimetresPerUnit = 400` (`Outcrops.cs:25`), en vez de derivarse de `GridResolve.CellSizeMm`. Si cambia la celda, se desajustan sin error.
- **m3** Constantes de ajuste que cambian la salida y no recoge la deuda TD-397, TD-398 ni TD-425: `DryStreams.cs:21-38` (`MostOverBedM` 0,3, `DepthRecovery` 0,1, `ScarpReachM` 0,25, `MouthSlopeShare` 0,9), `WadiSection.cs:18-25` (`LeastScarpDepthShare` 0,38, `CrossSlopeMargin` 1,1 «medido») y `ChunkRelief.cs:34,71`. ADR-0009 D14 no las nombra.
- **m4** `ChunkRegeneration.cs:7,42-44`: el trozo rehecho no trae estratos ni marcas de roca (ADR-0009 D8 habla del trozo entero) y no lo usa ningún código de producción. Su test solo recorre `valle-1` (`ValleyHashTests.cs:91`).
- **m5** Entrega incompleta: `SessionCreationSteps.cs:52-57` descarta `valley.Map` y `InitialTerrain` no lleva el punto de inicio ni el rellano, las formas del valle y su nivel, las plantas, las polilíneas ni el registro de correcciones. Todo eso entra en el hash, pero la partida no lo recibe (especificación, «Datos que expone la generación»; hidrología F6, cámara, vegetación). No está en la deuda.
- **m6** CA-05c y CA-05f («en todo el valle», «cualquier punto del borde superior») se comprueban solo en 5 perpendiculares por orilla y la del inicio (`ValleyGuarantees.Valley.cs:23`). CA-05d sí recorre todas las celdas.
- **m7** El hash de referencia (`ValleyHashTests.cs:31-38`) solo fija `valle-1` y `valle-2` con datos base. La versión del generador se sube a mano, así que un cambio que solo altere valles con otros datos o con otras semillas pasa sin subirla. Con TD-440 abierta, un guardado regeneraría otro valle sin aviso.
- **m8** El invariante «toda celda del cauce tiene dos vecinas de cauce» (`IsInChannel` hace una sola pasada, `ChunkRelief.cs:99-108`) solo se prueba en `valle-1` (`StaticWaterMapTests.cs:48`). Ya está anotado en la ficha 029; lo repito para agruparlo.
- **m9** Memoria a 8 km (aparcado, D19): el remate tiene a la vez tres copias `int[]` de alturas y una de formas (`MapFinishing.cs:75-81`) más una `PriorityQueue` con todas las celdas (`Drainage.cs:46`, unos 16 B por celda): ~0,5 GB de pico con 16 M celdas. Además, `SideCellsOf` y el número de trozos (`ChunkRelief.cs:111`, `:209`) truncan si el lado no es múltiplo de 32 m; hoy el esquema fija 4000.
- **m10** Faltas sin diagnóstico: `Outcrops.cs:44-60` coloca menos afloramientos que `wanted` si se acaban los candidatos, y `PricklyPearStand.cs:34-47` menos que `nopalera_plantas_min` si no hay celdas. Hoy solo lo detectan CA-08b y CA-11o sobre las semillas de prueba.

**Nota para 030 (no es hallazgo):** el tallado (`DryStreams.cs:88`) y la máscara del ruido (`NoiseMask.cs:65`) miden las ramblas por el segmento recto cabeza-boca. La 030 tiene que cambiar los dos a la vez, o la rampa del ruido dejará de seguir a la rambla.

## Recomendación sobre los menores
- **Pasar como criterios a la historia de M1:** m6 (perpendiculares cada 100 m en las semillas de la suite), m7 (un hash de referencia con un conjunto de datos extremos y otro con una semilla difícil) y m8 (el invariante sobre las 10 semillas difíciles). Son solo tests.
- **Agrupar en una historia de limpieza de generación (≤ 4 archivos: `StartPoint.cs`, `ValleyAxis.cs`, `RiverChannel.cs`, `AbandonedMeanders.cs`, con `Outcrops.cs` si cabe):** m1 (que la búsqueda amplíe la ventana hasta encontrar celda, con un test con datos al límite de V2) y m2 (derivar el paso de la celda). Sube `GeneratorVersion` solo si cambia la salida, y con los datos base no debería.
- **Registrar en la deuda con disparador:** m5 (disparador: la primera historia que lea el punto de inicio, las plantas o las formas: cámara, vegetación o F6 de hidrología) y m4 (disparador: la carga por trozos de ADR-0012, o quitarlo si se decide regenerar siempre el valle entero).
- **Descartar, con motivo:**
  - m3: son tolerancias de la rejilla al servicio de las garantías, no números de diseño. Llevadas a `data/`, un mod podría romper CA-05d o CA-12d. Basta nombrarlas en ADR-0009 D14 como técnicas internas la próxima vez que se toque.
  - m9: no aplica mientras D19 (8 km) siga aparcado; se reabre con él.
  - m10: la especificación prohíbe que el generador falle, y V24 no puede saber cuántas celdas tendrá cada semilla. Lo cubren los barridos de semillas y la matriz de M1.

## Veredicto por submódulo
| Submódulo | Historias `Hecha` afectadas | Veredicto |
|---|---|---|
| Esqueleto: eje, cauce, ramblas, meandros, charca y punto de inicio | 007, 009, 010, 024, 025, 027, 028, 029 | CON SUGERENCIAS (m1, m2, m8) |
| Relieve por trozos, perfil, ruido y máscara | 008, 011, 026 | SÓLIDO |
| Remate: drenaje, afloramientos, roca y registro | 012, 013 | SÓLIDO (m10) |
| Estratos y mapa estático del agua | 001, 014, 015 | SÓLIDO |
| Vegetación de arranque, nopalera, ribera y dispersas | 004, 016, 017 | SÓLIDO (m10) |
| Entrega, hash, trozo suelto y volcado a la rejilla | 018, 020 | CON SUGERENCIAS (m4, m5, m7) |
| Datos, restricciones, semilla y fases | 002, 003, 005, 006 | SÓLIDO (leído por encima) |
| Garantías sobre semillas y comprobaciones | 019, 023 | CON DEFECTOS (M1, de cobertura; m6) |
| Asentamiento en la creación | 021a, 021b | No revisado: es montaje de hidrología (la r354 revisó el asentamiento) |

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1 (M1 medio) y 10 menores con recomendación; ningún serio.

## Para la principal
- Registrar M1 en `hallazgos-abiertos.md` y escribir la historia 034 (`Lista`, solo tests) con m6, m7 y m8 como criterios. No bloquea 030-033, pero conviene que vaya antes que la 032 (línea base de formas naturales), porque la matriz es la red de esas historias.
- Añadir m4 y m5 a `deuda-tecnica.md` con sus disparadores; escribir la historia de limpieza m1 + m2.
