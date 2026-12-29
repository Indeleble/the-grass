# Revisión previa: sesion/r1109-acequia-entidad (obras-hidraulicas 004)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1111-revision-entidad (solo lectura, Opus) · **Diff**: `main...sesion/r1109-acequia-entidad` (`53ab74a77`..`b45146816`, 6 commits, 5 archivos de producción)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 0 (aparte de los seis hallazgos)

El registro, el hash, la ida y vuelta y la cadena reconstruida funcionan. Los defectos están en lo que la carga acepta o rechaza. Ninguno se da hoy en el juego: el registro no se monta hasta la 006.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `validar-docs.ps1`, `comprobar-superficie-modapi.ps1` y `git diff --check`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: 32 avisos, todos CARPETA y ninguno EXACTA; por su descripción, ninguno lo dispara esta rama.
- `comprobar-historia.ps1 -Rama`: falta `## Revisión de código` (hallazgo 5). El test va antes que la implementación en las dos vueltas.
- La batería no se ha repetido: la cita la ficha. No se ha pasado el análisis de `using` sin uso, que compila la solución.

## Hallazgos
1. **[MEDIO] Si cambia en `data/` el ancho de un tipo, ninguna partida con acequias de ese tipo se puede cargar.**
   - **Dónde**: `Ditches.Saving.cs`, `RebuildDerived` y `RequireCanals`.
   - **Qué pasa**: compara el ancho guardado en la rejilla con el del tipo de hoy. ADR-0012 D12 dice que, si los datos difieren, se entra igual y rigen los valores nuevos, y `ModSetCheck.AcceptData` deja al jugador aceptarlo.
   - **Escenario**: `narrow` pasa de 50 a 60 cm en una actualización o en un mod. El jugador acepta los datos nuevos y la carga termina en «guardado dañado».
   - **Origen**: lo pide el criterio 4 de la ficha («fila con el ancho del tipo»). ADR-0020 D2 solo pide comprobar la cadena contra la tabla de caras.
   - **Arreglo recomendado**: exigir el largo `L_k` y que todas las caras de la acequia tengan el mismo ancho, sin compararlo con el tipo. Ajustar el criterio 4 con su `[PREGUNTA: aplicada la recomendada …]`. Test antes: cargar con otro ancho de tipo funciona; una sola cara con otro ancho sigue fallando.
2. **[MENOR] La carga acepta dos acequias que comparten cara.**
   - **Dónde**: `Ditches.Saving.cs`, `RebuildDerived` y `AnyFace`.
   - **Qué pasa**: `AnyFace` da toda cara por libre y nadie comprueba que cada cara sea de una sola acequia. La especificación lo prohíbe (caso límite 14). El comentario de `AnyFace` («no face can be in its way») no vale en este caso.
   - **Escenario reproducido**: dos acequias con el mismo trazo sobre los mismos canales; se guardan y se cargan las dos sin error.
   - **Arreglo**: llevar en `RebuildDerived` el conjunto de caras ya tomadas y fallar nombrando la acequia y la cara. Test antes.
3. **[MENOR] Se admite una acequia sin ninguna cara.**
   - **Dónde**: `Ditches.cs`, `Add`; `Ditches.Saving.cs`, `ChainOf`; ficha 005.
   - **Qué pasa**: un trazo que no sale de su celda da una cadena vacía sin fallo (`ChannelFault.None`). `Add` y la carga la aceptan: queda en el estado y en el hash una acequia sin canal, sin agua y sin caras que mostrar. La 005 no tiene criterio que lo rechace.
   - **Escenario reproducido**: trazo de (5100, 5100) a (5900, 5900) mm: `Count` 1 y `FacesOf` vacío, también tras cargar.
   - **Arreglo**: `Add` lanza `ArgumentException` y la carga falla con una cadena vacía, con un test de cada uno. Añadir a la 005 el rechazo con su id de `DitchReasons`.
4. **[MENOR] Las soleras fijadas no se validan.**
   - **Dónde**: `Ditches.cs`, `Add` y `Copy`; `Ditches.Saving.cs`, `ReadDitch`.
   - **Qué pasa**: `PinnedBed.Face` es un lugar de la cadena, y se acepta uno fuera de ella, negativo o repetido. Tampoco se fija el orden: la misma acequia con las soleras en otro orden da otro hash.
   - **Escenario reproducido**: soleras en los lugares 999, −4 y 999; se guardan y se cargan las tres.
   - **Arreglo**: exigir lugares crecientes y dentro de la cadena. En `Add`, con `ArgumentException`. En la carga, el orden en `ReadDitch` y el límite en `RebuildDerived`, donde ya hay cadena. Test antes.
5. **[MENOR] Ficha incompleta.** Falta `## Revisión de código`; `comprobar-historia.ps1` falla sin ella y `integrar.ps1` no deja pasar la historia.
6. **[MENOR, ficha de la 006] La 006 no cuenta con `SessionLoad.cs`.**
   - **Dónde**: `SessionLoad.cs:184`, junto a `road_types`; ficha 006, «Archivos».
   - **Qué pasa**: sin registrar `ditch_types` en `Register`, toda partida con acequias se rechaza por contenido ausente. Ese archivo no está en la lista de la 006 ni lo nombra ningún criterio. Lo descubriría su test de guardar y cargar, pero el archivo quedaría sin reclamar.
   - **Arreglo**: añadirlo a la 006 (4 archivos de producción). Es un texto: lo hace esta rama si la principal le cede la ficha, o la principal al integrar.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| 1. Registro, id creciente, estado `Operational` | Cumple. Faltan las guardas de los hallazgos 3 y 4 |
| 2. Hash por id y orden de llegada | Cumple para dos mods. El test pasa por la cola de comandos real |
| 3. Sección `ditches`, ida y vuelta | Cumple. El tipo se guarda por su id de texto y tiene test con la tabla en otro orden |
| 4. Cadena reconstruida y comprobada | Cumple lo escrito; lo escrito choca con ADR-0012 D12 (hallazgo 1) |
| 5. Lector sin escritura | Cumple: `IDitchReader` solo lee y `Add` es `internal` |

## Pruebas del revisor
- **Tests ya compilados de la rama** (Debug, sin compilar): 38 en verde con el filtro `DitchesTests` o `RoadNetworkSav`.
- **Programa desechable fuera del repo**, contra las DLL de Debug de la rama:
  - los escenarios de los hallazgos 2, 3 y 4, reproducidos;
  - 2.000 partidas con trazos al azar de 1 a 3 partes, rectas y arcos: 5.254 acequias guardadas y cargadas, con los mismos bytes y la misma cadena en todas.
- Los hallazgos 1 y 6 salen de leer el código; no se han ejecutado.

## Lo comprobado sin hallazgo
- **Refactor de `StrokeState`**: mismos campos, en el mismo orden, y mismos mensajes de error en caminos. El guardado de caminos no cambia.
- **Orden de carga**: `ditches` reconstruye antes que el terreno, pero solo lee las filas de caras, que el terreno deja listas en `ImportState`.
- **Guardado cortado o con cuentas enormes**: `ReadCount` limita la reserva a los bytes que quedan.
- **Pendiente sin reducir en el guardado**: se normaliza al leer y `WorldLoader` la rechaza al comparar el hash total.
- **Tipo ausente**: el error de `ImportState` se convierte en «falta contenido», como en caminos.
- **Carga fallida**: `ImportState` no toca nada hasta haberlo leído todo.
- **Decisiones propias de la ficha**: coherentes con ADR-0020 D2. Los 5 parámetros de `Add` son aceptables: son los campos de la entidad y la cadena.

## Lo que queda apuntado y no se puede hacer aquí
- **Canales de la rejilla sin acequia**: la carga no los detecta. Hoy no se puede exigir, porque la rejilla admite canales que no vienen de una acequia (así los ponen los tests del agua). Destino: la 006, que monta las dos partes; conviene que decida si son un guardado corrupto.
- **Glosario**: añadir `ditches` como sección del guardado. Lo hace la principal.
