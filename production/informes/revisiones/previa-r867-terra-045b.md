# Revisión previa: r867-terra-045b (`main...sesion/r867-terra-045b`, `69002be0`)

> **Fecha**: 2026-12-26 · **Sesión**: r869 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 3.ª, sobre `c6e444bb..69002be0`
> **Historias**: terraformación 045b (umbral del agua y carga de muros) y 049 (el corte de roca va antes que el muro que espera su piedra)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H1 a H4 están cerrados. El repaso de H3 y H4 no trae hallazgos nuevos.

## Filtro sin modelo (worktree de la rama)
- `comprobar-premisas.ps1`, sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas.
- `comprobar-deuda.ps1 -Rama`: solo dos avisos de CARPETA (TD-503 y TD-511), sobre archivos que la rama no toca.
- `git merge-tree` con `main`: sin conflictos.
- Build, tests y formato: **no los he ejecutado**. La ficha da 964 de terraformación y 12 695 rápidas, 0 con error.

## Cerrados
- **H1 y H2** (carga de muros; muros con piedra antes del corte): cerrados en la 2.ª pasada.
- **H3 (coste cuadrático del orden de servicio): cerrado.** `RowsByBatch` reúne los lotes en una pasada y cada encargo o lote lee solo sus filas; `Segments.Of` va por índice de dueño. El coste es lineal. El test cuenta filas leídas (entre 1 y 8 por encargo).
- **H4 (muros por delante de los vaciados): cerrado.** `AppendFirstOfGroup` sirve primero los vaciados del encargo o del lote e `IsServedAhead` los excluye del resto. Tests con encargo suelto y con lote, con y sin muro que espera.

## Orden de resultado frente a `c6e444bb`
- **Encargo suelto sin muros que esperen:** vaciados y después el resto por id. Los de definición ya eran los primeros por id. Los de cierre pasan por delante de los tramos originales, que al cerrar ya están terminados o cancelados (`CancelWorkOrderHandler.Cancel`), y ya iban antes que los taludes: entre los tramos vivos el orden no cambia.
- **Encargo suelto con muro que espera:** vaciados, muros con piedra, cortes que dan roca, muros que esperan y resto. Solo cambian de sitio los vaciados (H4).
- **Lote:** se sirve donde está su primer encargo; delante van ahora los vaciados de todos sus encargos, también los de cierre, y lo demás conserva el orden relativo. Es la corrección de H4.
- **Sin repetidos ni ausencias:** cada vaciado sale en el grupo, antes de que se recorra ninguna de sus filas, y cada muro o corte adelantado se excluye del resto. `feedsWall` designa cortes, así que no repite un vaciado.
- **Llamadores:** `UnderwaterProcess` y `ValidationModeExecutor` solo notan el cambio de los vaciados. `StandingWalls.Finished` puede listar en otro orden los muros de un lote; las consultas de `StandingWalls` no dependen de ese orden y la lista publicada sigue siendo determinista.

## Comprobado, sin hallazgo
- **Determinismo:** `members` y `holding` solo se consultan por clave; las filas de cada lote se guardan en el orden de la tabla. `_ordersRead` no entra en el estado ni en el guardado.
- **TDD:** `6d1c7301` antes de `d2d77982` y `d6bda0a9` antes de `09ebaf1f`; los fallos anotados son de aserción. H3 y H4 van en commits aparte.
- **Ficha 049:** fallos iniciales, verde final y recuento de archivos (3) al día.

## Apuntado, no solucionable en esta rama
- `SegmentOrder` no pone al final los tramos de conexión con el agua (regla 3, punto 4): falta saber qué tramos lo son. Destino: terraformación 018 (`Lista`), que ya tiene `SegmentOrder.cs` entre sus archivos y CA-26, CA-39 y CA-40a.

## Para la principal
- H4 cambia la simulación en los lotes con vaciados (la ficha 049 ya lo dice): comprobar el punto de control del soak al integrar.
- Al integrar: cerrar TD-457 en `deuda-tecnica.md`, y M2 y M3 (r353) en `hallazgos-abiertos.md`; poner la 045b y la 049 al día en la tabla de la épica.
