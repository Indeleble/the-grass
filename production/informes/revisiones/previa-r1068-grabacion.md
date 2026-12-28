# Revisión previa: r1068-grabacion (montaje 044-047)

> Sesión `r1069-previa-r1068`, solo lectura, 2026-12-28 · Diff `main...sesion/r1068-grabacion` (`450fddf6a`) y `historia-045-propuesta.patch`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 7

La base es buena: grabar no toca la simulación ni la frena. Fallan el parche, que no se aplica como dice la ficha, y la repetición de una partida cortada en plena orden, que da una diferencia falsa.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `comprobar-historia.ps1 -Rama` (4 fichas) y `validar-docs.ps1`: sin problemas. Árbol de la rama limpio; test antes que implementación.
- Tests en mi worktree sobre `450fddf6a`, en Debug: 84/84 (grabación, agua, `OrderLog`, `WaterProcessesTests`), 85/85 en Presentation (`HostedRecording`, `HostedGame`, arquitectura) y, con el parche aplicado, 3/3 de `SimCliRecordingTests`.
- **Sin repetir**: el hash del día 1 con río y los tiempos de búsqueda (8 y 77 ms) son los de las fichas. No he pasado la búsqueda de `using` sin uso ni la batería. Nadie ha probado el juego con ventana y GPU.

## Hallazgos
1. **[MEDIO] El parche de la 045 no se aplica con la orden de la ficha.** `historia-045-simcli-repite-una-grabacion.md`, «Propuesta lista para aplicar».
   - **Escenario** (reproducido): `.gitattributes` no cubre `*.patch` y `core.autocrlf` es `true`. Al sacar la rama, Git deja el parche en CRLF y `tools/SimCli/*.cs` en LF: `git apply` responde «patch does not apply» en los tres archivos. En el worktree de la sesión funciona porque allí se escribió en LF. En `main` pasará lo mismo al integrar.
   - **Arreglo**: `*.patch text eol=lf` en `.gitattributes`. El contenido es correcto: el blob en LF se aplica, compila y pasa sus tests.
2. **[MEDIO] Una partida cortada entre las dos escrituras de una orden da una diferencia falsa.** `CommandQueue.cs:163`, `OrderLogReplay.cs:69-81`.
   - **Escenario** (reproducido con un test temporal): el juego se cuelga o se mata mientras el dueño aplica la orden, o el disco falla en la segunda escritura. Queda solo el primer bloque, con el resultado vacío (`Applied=false`, motivo 0). Si al repetir la orden se aplica, sale `recorded=rejected:0 replayed=applied:0`: parece una divergencia justo en la orden sospechosa.
   - `Replay_OfAnOrderWithoutItsResult_StillGivesIt` no lo ve: solo mira `LeftCount`.
   - **Arreglo**: distinguir «sin resultado» de «rechazada». Un rechazo con `ReasonCode.None` no debería existir, así que puede servir de marca, con nombre propio. `DifferencesIn` no la cuenta y el resumen de SimCli dice cuántas órdenes quedaron sin resultado (cambia el parche). Test: grabar una orden, quitar el último bloque, repetir y esperar cero diferencias.
3. **[MENOR] El aviso de fallo es inexacto y llega tarde.** `SessionHost.cs`, `WarnIfTheRecordingFailed`; `HostedGame.RecordingFailure`.
   - Si solo falla el archivo del agua, dice «the game is not recorded» aunque las órdenes sí se graban.
   - Si el disco se llena a mitad de partida, solo se avisa al salir; si el juego se cae, nunca.
   - **Arreglo**: separar los dos motivos y avisar una vez, en el fotograma en que aparecen.
4. **[MENOR] Un error inesperado en la búsqueda de agua sale al cerrar el juego.** `WaterDiagnosticsLog.cs`, `Search` y `Dispose`; `HostedGame.Dispose`.
   - **Escenario** (por lectura): si `_isolated.In` lanza, por ejemplo sin memoria al crecer la pila con el mapa inundado, nadie lo ve hasta `GetResult()` en `Dispose`. Ahí la excepción salta el cierre de la grabación y, en `_ExitTree`, `ReleaseTheWater` y `SettleTheWater`, que evita la caída de TD-514.
   - **Arreglo**: que la tarea convierta su error en `Failure`, y cerrar la grabación en un `finally`.
5. **[MENOR] `GameSession.DayOf` repite la cuenta del calendario.** `GameSession.cs:219`: copia `SecondsPerDay` y la fórmula de `Calendar.DateAt`. Debe ser un método de `Calendar`.

## Lo que más importaba
| Pregunta | Resultado |
|---|---|
| ¿Cambia el hash o el orden? | No. El grabador y el diagnóstico solo leen, no son estado y no piden láminas. Los tests comparan el hash con y sin ellos. |
| ¿Tirones por fotograma? | No los veo. El hilo de la simulación escribe dos bloques por orden y una línea cada 60 pasos. La búsqueda va en otro hilo y se salta si la anterior no ha acabado. Cada lámina es un array nuevo (CPU y GPU), así que leerla fuera es seguro. |
| ¿Un fallo de disco tumba el juego? | No: carpeta inservible y escritura fallida están capturadas y probadas. Queda el hallazgo 4, que no es de disco. |
| ¿Sirve para repetir una partida cortada? | Sí: cada bloque sale sin búfer, un final cortado se descarta y la orden que rompe el juego ya está escrita. Queda el hallazgo 2. |

Límites aceptados, ya en la ficha 045: el juego calcula el agua en GPU y SimCli en CPU, así que el hash con río no se compara. La grabación no dice cuándo acabó la partida: el día para `--days` se saca de la última línea de `.water.log`.

## Deuda
**Pagada**: TD-257 y TD-258 (la principal las cierra al integrar); TD-471, al aplicar el parche.

**Pendiente (7)**: son EXACTA en `CommandQueue.cs`, que la rama toca, y su disparador parece cumplido. Las fichas no las nombran. No he comprobado si alguna ya está resuelta de hecho; si lo está, se cierra.
- **TD-175** (S): se paga en la rama, son pocas líneas.
- **TD-173, TD-174, TD-176, TD-186 y TD-227** (S): sus disparadores eran comandos 006 y 009, estado-de-la-partida 004 (las tres `Hecha`) y el montaje de la cola. Pagarlas si caben, o una historia `Lista`.
- **TD-315** (M, «la próxima historia que toque la cola»): historia `Lista` propia, por tamaño.

**No se puede ahora**: TD-255 y TD-256 (sin transporte), TD-437 y TD-445 (decisión del usuario), TD-535 (sin capas de mods), TD-452 (la recoge hidrologia-036, `Lista`). **TD-259** se activa con la 045: en SimCli nadie más da órdenes; la principal reescribe su disparador al aplicar el parche.

## Para el repaso
Los hallazgos 1 a 5 caben en la rama; el 2 cambia también el parche. Hace falta repasar solo esos cambios y el destino de las 7 deudas.
