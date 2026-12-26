# Revisión previa: r838-veg-029 (`main...sesion/r838-veg-029`, `b8cf67b5`)

> **Fecha**: 2026-12-26 · **Sesión**: r839 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª
> **Historias**: vegetación 029 (la hierba en la partida) y montaje 041 (los sistemas del terreno salen del constructor)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

Ninguno de los tres da hoy un resultado erróneo en la partida. El guardado, la carga, el hash y el orden en el paso están bien. Lo que falta cabe en la rama.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores. Árbol limpio; se fusiona con `main` sin conflictos.
- Tests: **no los he ejecutado** (dos sesiones compilando). Según la ficha: rápidas 2492 y 9878, 1 omitido, 0 fallan; 34 lentas de `Session` y `Vegetation` pasan.

## Hallazgos

### H1 (medio): la hierba no mira el puerto de edificios que la partida ya tiene
- **Dónde:** `src/Simulation/Session/SessionVegetation.cs:82-91` no rellena `FreeCellSources.Buildings`. El puerto existe: `SessionPorts.StockpileObstacles` (`SessionPorts.cs:49`), que responde `Building`, `Storage` y `Footbridge` por celda, y `SessionTerraforming.cs:62,79` ya lo lee.
- **Escenario:** un anfitrión da un `StockpileObstacles` real con un edificio en una celda de limo junto al agua. Los acopios la respetan, pero `FreeCells.IsFree` dice que está libre y le crece hierba (contra la regla 18). Nada avisa: `Buildings` es opcional, y ese es el riesgo que nombra el propio criterio de la 029.
- **Sin destino:** el comentario de `SessionVegetation.cs:81` manda edificios y tableros a montaje 031a, pero la 031a solo recoge los tableros (`IRoadDecks`). La ficha 029 (l. 107) dice que los edificios «no tienen dueño», sin historia que los recoja.
- **Arreglo:** en `SessionVegetation`, adaptar el puerto a `IRoadObstacleReader`: `Building` y `Storage` ocupan; `Footbridge` no, porque bajo el tablero crece hierba. Con el neutro (`AbsentStockpileObstacles`), dejar `null` para no pagar una llamada por celda. Se pregunta desde varios hilos: decirlo en `IStockpileObstacles`. Test antes, con un doble y los tres casos. Corregir el comentario y la ficha.

### H2 (menor): cuatro `using` sin uso (y un nombre completo que pide el suyo)
Pasada única por los 13 archivos `.cs` que quedan en la rama, cruzando cada `using` con los tipos y las extensiones de su espacio de nombres:
- `src/Simulation/Session/SessionVegetation.cs:1`: `System`.
- `tests/Simulation.Tests/Session/SessionVegetationTests.cs:2`: `System.Collections.Generic`.
- `tests/Simulation.Tests/Session/GameSessionTests.cs:3`: `System.Collections.Immutable` (ya estaba).
- `tests/Simulation.Tests/Session/GameSessionTests.cs:8`: `TheGrass.Simulation.Hashing` (ya estaba).
- Al revés: `HerbaceousSavingTests.cs`, en `NoContext`, escribe `System.Collections.Generic.IReadOnlyList` entero en vez de poner el `using`.

Los otros diez archivos están limpios. Es una lectura con script, sin compilar: lo confirma el build tras quitarlos.

### H3 (menor): lo que queda de TD-521 no tiene destino seguro
- **Dónde:** `src/Simulation/Session/SessionTerraforming.cs:39-88`. El constructor sigue por encima del umbral de unas 30 líneas (`codigo.md`), y la 041 toca ese archivo.
- **Por qué cuenta:** la 041 dice que el resto lo recogen la 037 y la 019c-1a, pero ninguna de las dos fichas cita TD-521 ni tiene un criterio para ello. Al cerrar la 041 se perdería.
- **Arreglo:** partir ese constructor en la rama, en un commit `refactor(...)` aparte (el archivo ya está reclamado; hash igual). `AbsentPorts.cs` (325 líneas) está reclamado por r323 y no se puede ahora: añadir un criterio que cite TD-521 a la 019c-1a, que ya lo cambia.
- El constructor de `GameSession` baja de 87 a 66 líneas. Sigue sobre el umbral, pero es la secuencia numerada de ADR-0029 D3: basta con justificar la excepción en la ficha 041.

## Lo que se pidió mirar en especial
- **Guardado y carga:** la captura copia las tres capas; el guardado escribe los mismos bytes que el hash. La carga comprueba versión, número de celdas y rangos, y no cambia nada si falla. Un guardado sin la sección se rechaza por su nombre.
- **Seguir tras cargar:** el día siguiente lee `CellWaterStates`, que se guarda con el agua. La cercanía se recalcula entera cada día y el suelo por trozo se relee la primera vez, así que nada derivado cambia el resultado.
- **Hash:** una sección nueva, `vegetation.herbaceous`, con recuento delante. `OrganicMatterTally` queda fuera; es correcto mientras nadie lo lea.
- **Orden en el paso:** `terrain.changes` cierra la fase 1, `vegetation.terrain_changes` vacía en la 2 y `vegetation.daily` corre en la 3. No depende del orden de registro. `water.cell_states` corre R pasos después: la hierba lee los estados del día anterior, como fija ADR-0002 D5.
- **Montaje 041:** mismos procesos y estados, montados en el mismo orden que antes; los manejadores y publicadores no cambian. `SubstratesOf` hace lo mismo que la copia que sustituye en caminos.
- **Otras deudas EXACTA** (`GameSession.cs`): TD-437, TD-445 y TD-446 siguen en espera. Sus disparadores no se cumplen: no hay mods de código, ni avisos, ni quien construya la cabecera al guardar.

## Lo que queda apuntado (no se puede cerrar en la rama)
| Qué | Por qué | Destino |
|---|---|---|
| Soak de 10 días y línea base | Los pasa la principal, con OK del usuario | Cierre de la 029 |
| Hierba bajo el tablero de una pasarela | Falta `IRoadDecks` (caminos 010d-1) | Montaje 031a, ya en sus criterios |
| `AbsentPorts.cs`, 325 líneas (TD-521) | Reclamado por r323 | Montaje 019c-1a, con el criterio de H3 |
| Lo que la hierba entrega al suelo ni se guarda ni entra en el hash | `[PREGUNTA]` del usuario; no hay sistema de suelo ni épica | La principal lo añade a «Después del MVP» de la épica de vegetación (l. 167) |
| Topes de 20 ms y 20 MB | `[PREGUNTA: aplicada la recomendada]` | Cierre de la 029 |

## Para la principal
- La regla 24 de la especificación aprobada dice «Vegetación no tiene procesos por paso», y la 029 añade uno porque la regla 21 pide vaciar la celda «en ese paso». El código cumple la 21 y su ficha; hay que ajustar la frase de la 24 con el OK del usuario.
- Tras integrar, el punto del día 1 12:00 de `sesiones.md` pasa de `85950f9b58720786` a `1622e6deff71784a` (cifra de la ficha).
