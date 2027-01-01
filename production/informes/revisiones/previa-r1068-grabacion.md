# Revisión previa: r1068-grabacion (montaje 044-047)

> Primera revisión: `r1069-previa-r1068`, 2026-12-28, sobre `450fddf6a` · Repaso: `r1071-repaso-r1068`, 2026-12-28, solo `450fddf6a..86aafadc5` y el parche de la 045

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-28, commits de texto sobre `86aafadc5`): los hallazgos 6 y 7 quedan cerrados como piden. Lo que sigue es el repaso anterior.

El código está listo: los cinco hallazgos quedan cerrados y no veo defectos nuevos en `src/`. Faltan dos correcciones de texto en fichas (6 y 7). Caben en la vía corta: no hay que recompilar ni pedir otra revisión independiente.

## Abiertos
6. **[MENOR] La historia que recoge TD-315 pide algo que su plan no puede cumplir.** `production/stories/comandos/historia-022-…-en-su-propia-clase.md`, CA-H022C-1.
   - **Escenario**: exige que ninguna de las dos clases pase de 300 líneas entre todos sus archivos. `CommandQueue.cs` ya tiene 376 y `CommandQueueSaving.cs`, 218. Sacar solo la lectura (unas 110) deja la cola en unas 480. La sesión que la haga tendrá que parar o salirse del alcance.
   - **Arreglo**: cambiar el límite por uno alcanzable (por ejemplo, que en la cola no quede lectura ni comprobación de guardados), o ampliar qué se extrae y recontar los archivos.
7. **[MENOR] Las deudas pagadas de la cola no constan en ninguna ficha de la rama con su evidencia.** `historia-044-archivo-de-grabacion-de-partida.md`, «Paga» y «Evidencias».
   - «Paga» nombra TD-257, TD-258 y TD-260. Faltan TD-159, 173, 174, 175, 177, 185, 227 y 254, que solo están en los mensajes de commit (la 037 nombra TD-174). Tampoco está el fallo inicial de los tests de `ddb120438`.
   - `8bc425ee3` mide el coste por comando (TD-176) y el test dice «written down for the story», pero la cifra no está escrita en ningún sitio.
   - **Arreglo**: completar «Paga», anotar el fallo inicial con su aserción y la cifra, diciendo en qué condiciones se midió. Si no se conserva, decirlo y dejar la medida para la tanda C6.

## Cerrados
| Hallazgo | Comprobado |
|---|---|
| 1. Parche en CRLF | Con los atributos de la rama, el parche sale de Git sin ningún CR (con los de antes, 400) y `git apply --check` lo acepta en los 4 archivos. `tools/SimCli` es igual en `main`. |
| 2. Diferencia falsa | `OrderResult.Unknown` marca la orden sin resultado. `DifferencesIn` no la cuenta, salvo que falte en la repetición, y `WithoutResultCount` la suma. El parche escribe `without_result=`. En los manejadores que he mirado, un rechazo siempre lleva motivo, pero ningún tipo lo obliga. |
| 3. Aviso inexacto y tardío | Motivos separados (`RecordingFailure`, `WaterLogFailure`) y cada uno se avisa una vez, en el fotograma en que aparece. |
| 4. Error al cerrar | La tarea convierte cualquier excepción en `Failure`, y la grabación se cierra en un `finally`. |
| 5. Cuenta del calendario | `Calendar.DayOf` comparte la cuenta con `DateAt`; `GameSession.DayOf` ya no existe. |

Cada arreglo de comportamiento (2, 3 y 4) tiene su test en un commit anterior y su fallo inicial en la ficha.

## Deuda
- **Pagada; la principal la cierra al integrar**:
  - TD-257 y TD-258, ya vistas en la primera revisión.
  - TD-173: un test de arquitectura fija quién pide un sink dentro de `Simulation`; fuera de ahí nadie usa la cola.
  - TD-174: `RequireHandlers` al montar la partida.
  - TD-175: la cola rota dice qué la rompió.
  - TD-227: la creación ya no vacía el buzón del jugador.
  - TD-159, TD-177, TD-185 y TD-254: solo tests.
  - TD-260: la ida y vuelta de una orden con array se compara por los bytes del códec, y `LoggedOrder` avisa de que la igualdad es por referencia. El test pasó a la primera; la ficha lo dice.
- **TD-471**: se paga al aplicar el parche.
- **Con historia `Lista`**: TD-186 en comandos 023 (3 o 4 archivos, fuera de la cola); TD-315 en comandos 022, tras el hallazgo 6.
- **No se puede ahora**:
  - TD-176: el triaje la pone en la tanda C6, que exige la máquina en reposo. Sigue abierta hasta tener la cifra escrita.
  - TD-255 y TD-256 (sin transporte), TD-437 y TD-445 (decisión del usuario), TD-535 (sin capas de mods), TD-452 (hidrologia-036).
  - TD-259: ya la recoge comandos 020 (CA-H020-3). Corrige a la primera revisión, que pedía reescribir su disparador.

## Para la principal
- **Comandos 020** hay que ajustarla al integrar. TD-257 y TD-258 ya están pagadas: CA-H020-1 y CA-H020-2 se solapan con lo hecho aquí, y CA-H020-2 pide un error donde ahora hay una lista de diferencias.
- **Índices**: comandos 022 y 023 no están en la tabla de `production/epics/comandos.md`. CA-H037-2 de montaje 037 ya está hecha.
- **Parche de la 045**: aplicarlo después de integrar la rama, que trae `.gitattributes`.

## Qué se ha comprobado y qué no
- **En el repaso**: lectura del diff completo, el parche con `git apply --check`, `comprobar-historia.ps1 -Rama` (7 fichas, sin problemas), `comprobar-deuda.ps1 -Rama`, fusión con `main` sin conflictos y árbol de la rama limpio.
- **No he compilado ni pasado tests**, por encargo. El parche nuevo no lo ha probado ningún revisor. Son de la ficha 044: rápidas (Simulation 11110, 1 omitida; Presentation 3482), lentas de lo tocado (465) y el hash del día 1 12:00, `d0dd847bbbbb5eac`.
- **De la primera revisión, sobre `450fddf6a`**: 84/84 en Simulation, 85/85 en Presentation y 3/3 con el parche de entonces. Grabar no cambia el hash ni frena el fotograma.
- **Sin probar por nadie**: el juego con ventana y GPU, y el aviso con un disco que se llena a mitad de partida.

Límites aceptados, ya en la ficha 045: el juego calcula el agua en GPU y SimCli en CPU, así que el hash con río no se compara. El día para `--days` se saca de la última línea de `.water.log`.
