# Revisión previa: r1401-guardado-018 (guardado-y-carga 018, 020 y 021)

> Revisión independiente de solo lectura, sesión `r1403-revision-guardado`, 2027-01-02. Diff `main...sesion/r1401-guardado-018` (10 commits).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: bd8458580ee91117cad4b38a214d630a1b05f27c

Los tres hallazgos de la primera ronda están cerrados. Queda uno menor, de orden de campos, que aparece al cruzar la rama con la tabla de ADR-0012 D3 que ya está en `main`. La deuda solucionable es ese mismo hallazgo.

## Hallazgo abierto
4. **[MENOR] El orden de la cabecera ya no es el de la tabla que cita.** `SaveHeaderCodec.cs:117` y `HandWrittenHeader.cs:32`.
   - Los dos comentarios dicen que el orden de los campos es el de la tabla de ADR-0012 D3. El código escribe el río y los sistemas ausentes **antes** de `terreno_autonomo`; la fila nueva de la tabla (`1111aa3a6`) está **después**.
   - Escenario: quien escriba un lector a partir de la tabla leerá el río como `terreno_autonomo` y rechazará un guardado bueno. El juego no falla: escribe y lee en el mismo orden.
   - Arreglo recomendado: la principal sube esa fila una posición en el ADR (documento aprobado: con el sí del usuario). La rama no cambia. Alternativa: mover los dos campos detrás de `terreno_autonomo` en `WriteBody`, `ReadBody` y `HandWrittenHeader`.

## Hallazgos cerrados
1. **[MEDIO] Retardo del agua imposible**: cerrado en `c9e3d82af`. `RangeError` rechaza `WaterDelaySteps` y `SubstepsPerNaturalDay` ≤ 0 al escribir y al leer; `ClockRefusal` construye `DeferredDayState`, con la misma regla que la partida, y un retardo de un día o más da `Damaged`. Tests en los dos sentidos y de carga con 1440 (el límite) y 5000.
2. **[MENOR] Bytes de más en la cabecera**: cerrado en `c9e3d82af` con `AtEnd` y su test.
3. **[MENOR] Hash del mundo vivo en dos ayudas de test**: cerrado en `8a3e09426`. No queda ningún pie con `World.ComputeHash()` en `Guardado` ni en `Session`, y hay un caso sobre `GameSession` en los dos modos, que compara el total y el de cada sistema.

## Lo que se pidió mirar
- **Formato 2**: escritura y lectura en el mismo orden; la lista de ausentes se ordena al escribir. La versión se mira después del hash y antes del cuerpo, así que un archivo de la versión 1 da `OlderVersionUnsupported` sin intentar leerlo. No hace falta lector de la 1: ADR-0012 D10 no promete compatibilidad antes del vertical slice.
- **Archivos corruptos**: los cuatro rangos se comprueban en los dos sentidos y antes de escribir nada. Una sección con un byte de más se rechaza por su nombre antes de `RebuildDerived`. Ningún `ImportState` actual deja bytes sin leer.
- **Hash de la misma copia**: en `Background`, sección y hash salen del mismo `ISaveSnapshot`; en `Frozen`, del estado vivo con el mundo parado. La combinación del total está una sola vez (`StateHasher.Combine`) y conserva los bytes de antes.
- **Tests aflojados**: ninguno; el script no da indicios y lo he leído a mano. Los cambios en tests existentes son legítimos:
  - `ReadHeader_RejectsAnotherChunkSide` y el de otro lado de mapa escriben la cabecera a mano porque `Write` ya la rechaza; conservan sus aserciones.
  - El caso `2` pasa a `FormatVersion + 1`, que es lo que quería decir.
  - `BackgroundSave_CopiesOnTheSimulationThread…` espera dos escrituras, ambas en el hilo de quien llama, como preveía la ficha.

## Comprobaciones
Pasadas por mí en un clon temporal, fuera del worktree:
- `Guardado`, `SessionLoad`, `SessionContinuity`, `SessionCreation`, `ModSaveHook` y `Hashing` en Debug, con sus lentas: los únicos fallos son 4 casos de mis sondas (hallazgos 1 y 2). `Architecture`: en verde.
- SimCli Release, `--seed 1 --days 1`, con río: 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, los de referencia.
- `comprobar-premisas`, `comprobar-historia` y `comprobar-tests-aflojados`: sin avisos. Test antes que implementación en las tres, con fallo inicial por aserción.
- No he repetido la batería rápida entera ni la búsqueda de `using` sin uso: constan en la ficha 021. La rama se fusiona con `main` sin conflictos.

Repaso (`f5b6167a3..bd8458580`), en otro clon temporal:
- Las mismas carpetas de tests, más `Architecture`, con sus lentas, en Debug: 1077 superados, 0 fallos.
- SimCli Release, `--seed 1 --days 1`, con río: 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, los de referencia.
- `comprobar-antes-de-revisar`: 0 `using` sin uso en los archivos de la rama, tests sin aflojar, sin recorridos sin orden. Su único aviso, ficha anterior al último código, es por `bd8458580`, que solo quita un `using`: las evidencias siguen valiendo.
- Test antes que arreglo (`f458eefe2`). La rama se fusiona con `main` sin conflictos. La batería rápida entera no la he repetido: consta en la ficha 018.

## Apuntado, no se puede cerrar en la rama
- **ADR-0012 D3**: su tabla ya recoge en `main` el río y los sistemas ausentes; solo falta el orden (hallazgo 4).
- **Río al cargar**: `SessionRequest.River` vale `true` por defecto y la carga no aplica la cabecera, así que una partida sin río cargada dice que lo tiene. Lo recoge la 023 (CA-H023g-3); conviene que ese criterio compruebe también `session.River`.
- **Mods en `Frozen`**: `Save` se llama dos veces, para la sección y para el hash. Un mod que falle solo en la segunda dejaría un archivo que no carga. Ya era así y exige un mod no determinista; no cuenta como hallazgo.
- **Deudas EXACTAS** TD-437, TD-445, TD-486 y TD-526: de acuerdo con la ficha, ningún disparador cumplido. Al integrar se cierran TD-372, TD-373 y TD-403.

## Repaso corto de la principal (2027-01-02)
Hallazgo 4 (orden de la fila en ADR-0012 D3) corregido en `main`, con el sí del usuario. La rama no cambia desde el commit revisado.
