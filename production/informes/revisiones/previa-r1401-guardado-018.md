# Revisión previa: r1401-guardado-018 (guardado-y-carga 018, 020 y 021)

> Revisión independiente de solo lectura, sesión `r1403-revision-guardado`, 2027-01-02. Diff `main...sesion/r1401-guardado-018` (10 commits).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3
Commit revisado: f5b6167a3b5eac011df023216b2cbc1eacd12f19

Las tres historias cumplen sus criterios. Lo abierto son huecos de la misma clase que la 018 cierra, y dos tests que siguen el patrón que la 020 corrige. La deuda solucionable son esos mismos tres hallazgos.

## Hallazgos
1. **[MEDIO] Una cabecera íntegra con un retardo del agua imposible hace saltar la carga en vez de darla por dañada.** `SaveHeaderCodec.cs:183` (`RangeError`), `SessionLoad.cs:46` y `:176`.
   - `WaterDelaySteps` no se valida, ni al escribir ni al leer, y pasa directo a `DeferredDelaySteps`. Comprobado con una sonda sobre `SessionLoad.Load`: con −1, 0 y 5000 sale `ArgumentOutOfRangeException` sin capturar; con 8 carga. ADR-0012 D14 pide rechazar la carga.
   - Ya pasaba en `main`, pero es la clase de fallo que la 018 cierra, y el comentario nuevo «what is written can always be read» no se cumple: `Write` también acepta esos valores.
   - Arreglo: `WaterDelaySteps` ≤ 0 en `RangeError`. El límite superior (menor que los pasos de un día) depende del calendario: se comprueba en `ClockRefusal`, que ya convierte ese error en «dañado». De paso, `SubstepsPerNaturalDay` ≤ 0 en `RangeError`; hoy no lo lee nadie (TD-439). Un caso de test por campo y sentido, y uno de carga con 5000.
2. **[MENOR] Una cabecera con bytes de más se acepta.** `SaveHeaderCodec.cs:173-179`.
   - Comprobado: un byte añadido al final del cuerpo, con longitud y hash recalculados, se lee sin error. Las secciones ya lo rechazan desde esta rama; la cabecera no, aunque el título de la 018 habla de las dos.
   - Arreglo: comprobar `reader.AtEnd` tras `terreno_autonomo` y lanzar `InvalidDataException`, con su test. `AtEnd` ya existe.
3. **[MENOR] Dos ayudas de test siguen tomando el hash del mundo vivo.** `SessionContinuityTests.cs:254` y `FinishedGameSaveTests.cs:98`.
   - Escriben el pie con `World.ComputeHash()`, que es lo que la 020 quita. Por eso ningún test compara el hash del guardado con el de una partida con los sistemas reales: los nuevos usan `FakeWorld`.
   - Arreglo: `sections.Hash` y `state.Hash`. Además, el caso de `Save_CarriesTheHashOfItsBoundary` sobre una `GameSession`, en los dos modos. Mi sonda (3 colonos, 30 pasos) pasa en ambos, así que es cobertura, no un fallo.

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

## Apuntado, no se puede cerrar en la rama
- **ADR-0012 D3**: su tabla no tiene el río ni los sistemas ausentes, y el comentario de `WriteBody` remite a ella. Es un documento aprobado: la principal lo lleva al usuario, junto con la `[PREGUNTA]` de la 021.
- **Río al cargar**: `SessionRequest.River` vale `true` por defecto y la carga no aplica la cabecera, así que una partida sin río cargada dice que lo tiene. Lo recoge la 023 (CA-H023g-3); conviene que ese criterio compruebe también `session.River`.
- **Mods en `Frozen`**: `Save` se llama dos veces, para la sección y para el hash. Un mod que falle solo en la segunda dejaría un archivo que no carga. Ya era así y exige un mod no determinista; no cuenta como hallazgo.
- **Deudas EXACTAS** TD-437, TD-445, TD-486 y TD-526: de acuerdo con la ficha, ningún disparador cumplido. Al integrar se cierran TD-372, TD-373 y TD-403.
