# Revisión previa: sesion/r1105-acequia-agua (obras-hidraulicas 007 y 008)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1107-revision-agua (solo lectura, Opus) · **Diff**: `main...sesion/r1105-acequia-agua` (`871503903`..`1bebe3fd0`, 7 commits, 6 archivos de producción)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Primera ronda: CON DEFECTOS, 6 hallazgos (abajo, como se escribieron). Los seis están corregidos en la rama.

## Repaso de los arreglos (2026-12-29, `1bebe3fd0..54992ef75`, 4 commits)
| Hallazgo | Comprobado |
|---|---|
| 1 | Corregido: `ForgetFlowsWithoutARow` corre solo en la primera entrada tras `Load` y limpia los dos estados. Tiene test del escenario con los hashes. |
| 2 | Corregido: `PutChannel` borra y vuelve a crear la fila si la apertura es 0. El test mira los dos estados y que la otra cara conserve su caudal. |
| 3 | Corregido: criterio propio en la 011, `WaterState.cs` en su lista (5 archivos) y dependencia de la 008. |
| 4 | Corregido: teorías de bloque corrupto, de caudal imposible y de sección cortada. `-0` se rechaza. |
| 5 | Corregido: `LoadedEdits`, en commit `refactor` aparte; no queda ningún uso del nombre viejo. |
| 6 | Corregido: sección de revisión en las dos fichas, y redondeo y tope en el criterio de la 007. |

- **Sin defectos nuevos.** `ThrowIfRounded` compara ahora por bits también en la lámina: no rechaza guardados buenos, porque `SetFlow` conserva el signo de un `-0`.
- **Filtro**: premisas, `comprobar-historia.ps1`, `validar-docs.ps1` y `git diff --check` limpios; deuda, las mismas tres CARPETA. El commit de test va antes que el del arreglo.
- **Pruebas**: 57 en verde de `WaterChannelFlowTests`, `WaterSavingTests` y `ChannelEditsInputTests` (Debug, binarios ya compilados de la rama). La batería y el hash del día 1 no se han repetido: los cita la ficha de la 008.

## Filtro sin modelo (primera ronda)
- `comprobar-premisas.ps1`, `validar-docs.ps1`, `comprobar-superficie-modapi.ps1` y `git diff --check`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: solo CARPETA (TD-434, TD-452, TD-485); ningún disparador se cumple.
- `comprobar-historia.ps1 -Rama`: avisa en las dos fichas (hallazgo 6). El test va antes que la implementación en ambas.
- La batería no se ha repetido: la cita la ficha de la 008.

## Hallazgos de la primera ronda (todos cerrados)
1. **[MEDIO, latente] Tras cargar, el agua conserva el canal de una cara que ya no tiene fila, y el hash diverge.**
   - **Dónde**: `CpuWaterSolver.cs:353-368` (`ApplyEdits`) con `WaterProcesses.cs`, `WaterChannelEdits.Every`.
   - **Qué pasa**: la primera entrada tras cargar lleva solo las filas que existen, nunca bajas. Antes daba igual, porque el solver cargaba sin canales. Desde la 008 el estado guardado trae las suyas, y las que sobran no se borran nunca.
   - **Escenario reproducido**: canal puesto, 2 pasos, fila quitada entre dos pasos, guardar, cargar y dar 1 paso. La partida seguida queda con 0 canales (hash `3767625510258611324`) y la cargada con 1 (`5677524126915454796`). Al cargar, los hashes eran iguales.
   - **Alcance**: hoy no ocurre en el juego. Con la fila quitada por un comando en la fase 1 (ADR-0008 D7), los dos hashes coinciden; también probado. Queda para ediciones fuera de esa fase, que la 002 admite y prueba, y para un guardado con agua y rejilla incoherentes, que hoy se acepta en silencio.
   - **Arreglo**: en la primera entrada tras `Load`, que trae la tabla entera, quitar de `_current` y `_next` las filas que no vengan en ella. Test antes: el escenario de arriba.
2. **[MENOR] Cerrar una compuerta no pone a 0 el caudal de canal, y el destino anotado no lo recoge.**
   - **Dónde**: `CpuWaterSolver.cs:353-358`; ficha 008, «Decisiones».
   - **Qué pasa**: ADR-0020 D1 dice que `apply_edits` **debe** hacerlo al pasar la apertura a 0. La ficha lo deja «para la 009», pero la 009 excluye las compuertas. Solo lo nombra la fila OH7 de la épica, sin historia.
   - **Arreglo**: con `OpeningPermille == 0`, poner a 0 el caudal y el resto de la cara en los dos estados, con su test. Son unas líneas donde ya se crea la fila. Corregir la frase de la ficha.
3. **[MENOR, para la principal] La 011 no recoge el caudal de canal en `CopyTo`/`LoadFrom`.**
   - **Dónde**: `WaterState.cs` (`CopyTo`, `LoadFrom`), `GpuWaterSolver.cs` (`Load`, `ExportState`); ficha 011.
   - **Qué pasa**: la 008 lo deja a la 011, que solo lo cita en «Origen»: ningún criterio pide subirlo, exportarlo ni guardarlo, y `WaterState.cs` no está en sus archivos. Sin eso, una partida con acequias guardada desde la GPU pierde el caudal. Hoy no pasa: la GPU rechaza los canales.
   - **Arreglo**: un criterio en la 011 (ida y vuelta de `Load` y `ExportState` con caudal y resto de canal) y `WaterState.cs` en su lista. Serían 5 archivos.
4. **[MENOR] Los rechazos de un bloque de canales corrupto no tienen test.**
   - **Dónde**: `WaterSaving.cs`, `ReadChannels`.
   - **Qué pasa**: cuenta 0, cara repetida, desordenada o fuera del mapa, caudal que no es de precisión simple y resto de una unidad o más: ninguna rama se prueba. Las equivalentes de la lámina sí (`WaterSavingTests.cs:149-182`). `TruncatedSection` tampoco pasa por el bloque, porque su mundo no tiene canales.
   - **Además**: un caudal guardado como `-0` se acepta y se normaliza a `0`, así que el estado cargado no coincide con lo guardado. El juego nunca lo escribe; conviene rechazarlo como los demás.
   - **Arreglo**: una teoría con esos casos y otra de sección cortada con un canal.
5. **[MENOR] `LoadedBedEdits` sigue con un nombre que ya no dice lo que guarda.**
   - **Dónde**: `WaterProcesses.cs:48`.
   - **Qué pasa**: la revisión de la 002 (sugerencia 2) dejó el cambio a `LoadedEdits` para «cuando una historia toque `WaterSaving.cs`». La 008 lo toca: disparador cumplido.
   - **Arreglo**: renombrar en un commit `refactor` aparte. Sería el quinto archivo de producción de la 008.
6. **[MENOR] Fichas incompletas.**
   - Falta `## Revisión de código` en la 007 y en la 008; `integrar.ps1` no las deja pasar sin ella.
   - El segundo criterio de la 007 da la capacidad sin decir el redondeo hacia arriba ni el tope en la cota. La decisión es buena y está en «Decisiones»; falta remitir a ella desde el criterio, porque la 012 copiará esa cuenta en la GPU.

## Criterios contra tests
| Historia | Resultado |
|---|---|
| 007: fondo y superficie, borde, unión, compuerta cerrada | Cumple, con un test por caso |
| 007: `DitchLevel` | Cumple: fronteras, capacidad no entera, monotonía y cota máxima |
| 007: marca a ≤ 2 celdas y reconstruido = incremental | Cumple. El test solo baraja canales; las cotas mezcladas las cubre la prueba de abajo |
| 008: estado disperso, `-0`, NaN e infinito, borrado de fila | Cumple |
| 008: hash y guardado con 0, 1 y 50 canales; guardado de `main` | Cumple, también los rechazos (tras el arreglo del hallazgo 4) |
| 008: exención de `float` | Cumple: no se añade ningún tipo a la lista |

## Prueba añadida por el revisor
Programa desechable, fuera del repo, contra las DLL de Release de la rama:
- **Zanjas, marcas y filas del estado** frente a una reconstrucción independiente: 150 semillas, 40 pasos con canales y cotas mezclados, 40.800 comprobaciones, 0 diferencias.
- **`DitchLevel`**: 3 millones de casos junto a la capacidad y en todo el rango de cotas, con superficies de hasta 6 m²: 0 fallos de monotonía, fondo o continuidad.

## Lo comprobado sin hallazgo
- **Hash sin canales**: `WriteChannels` no escribe nada, así que la sección queda byte a byte como la de `main`.
- **Marcador −1 sin subir la versión**: válido. El siguiente paso nunca es negativo y un juego anterior rechaza la sección con error. ADR-0012 D10 no promete compatibilidad en esta fase.
- **Dos estados del subpaso**: `_current` y `_next` reciben las mismas altas y bajas, y al cargar parten iguales. La 009 tendrá que escribir el canal en `_next`.
- **Orden**: las filas van por índice de cara y el diccionario de `DitchCells` solo se consulta. No hay azar ni reloj.
- **Coste sin canales**: `UpdateBed` sale enseguida y el paso no lee nada nuevo.
- **Cuatro decisiones de la 007** (redondeo, cota de la cara, rehacer con `ElevationEdit`, marca en diagonal): coherentes con ADR-0020 D1 y D3.
