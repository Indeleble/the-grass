# Revisión previa: r825-muro-050b (terraformación 050b y 047)

Revisor: `r829-previa-r825`, solo lectura. Diff `main...sesion/r825-muro-050b` hasta `4aa308e0`. Primera pasada el 2026-12-25 (hasta `e97e5edf`, cinco menores); repaso el 2026-12-26 de los 7 commits nuevos, con la 047.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

Sin hallazgos serios ni medios. Los cinco anteriores están cerrados. Queda uno menor, nuevo, de la 047.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas.
- `dotnet test tests/Simulation.Tests` filtrado a `World.Terraforming`, `Session`, `Saving` y `Guardado`, sin filtro de categoría: 1519 en verde, 0 fallos. No he pasado la solución entera ni SimCli: para eso cito las fichas.
- `git merge-tree` con `main`: sin conflictos.

## Hallazgo abierto
1. **Menor. Un muro de madera sin parar retiene la piedra de los muros de piedra parados.** `CommittedEarth.cs:234` (`AwaitingWalls`) devuelve todos los muros sin material, y `ReleaseStalledEarth.cs:140` exige que estén todos parados para soltar la piedra.
   - Escenario: un encargo con un muro de piedra parado más de `stall_alert_days` y un muro de madera sin reserva que no lo está. La orden no libera la piedra, que ningún otro encargo puede usar.
   - La especificación (regla 4) compromete la piedra «con los muros **de piedra**» y la libera «de la misma forma» que la tierra con sus rellenos. CA-H047-1 dice «todos los muros del grupo», y la sesión lo tomó a la letra; manda la especificación.
   - Alcance: latente (nadie emite el comando) y pasajero (retiene, no pierde material). `ReleaseIfUnwanted` usa la misma lista, pero ahí no he visto que tenga efecto: un muro de madera no compromete piedra (`Cut_OfAnOrderWithAWoodWall_KeepsNoStone`).
   - Arreglo: que la piedra mire solo los muros cuyo material es piedra, con su test antes. El manejador necesita `TerraformingParameters`: toca `ReleaseStalledEarth.cs` y `Session/SessionTerraforming.cs`, dentro de los límites de la 047. Alternativa: descartarlo aquí con motivo escrito por la principal.

## Los cinco anteriores
1. **`WorkOrders.cs`:** partido en `Batches`, `OpenSteps` y `ServiceOrder` (`ed6cc168`, commit de refactor). Es código movido sin cambios; el archivo queda en 311 líneas.
2. **Sección sin largo:** `LengthMm` es `required` en las dos secciones; test antes (`2026593b`, `140be88a`). Los tres tests que lo olvidaban lo dan.
3. **Nombres del test de bytes:** `PinnedSavedBytes` y `The_saved_bytes_have_not_changed`.
4. **`using System`:** puesto.
5. **Ficha 050b:** cuenta los bytes mal fijados, los archivos, el test de cada criterio y la deuda.

## La 047
- Orden correcto: refactor de nombres (`1ceae816`), test (`521d6204`), implementación (`0df5fa14`). El fallo inicial anota aserciones.
- Tierra y piedra se liberan por separado, cada una solo si los que la esperan están parados; con un corte pendiente, ninguna. Pedidos ordenados por id: determinista.
- Muros y rellenos no pasan a `Underwater` (`SegmentState.cs:43`), así que ninguno queda fuera de la lista de espera por el agua.
- El comando conserva nombre, versión y bytes; el glosario está al día.

## Lo pedido en especial (vale lo de la primera pasada)
- **Guardado versión 2 y lectura de la 1:** correctos. Un largo ≤ 0 lanza antes de restaurar; la 1 mide por orientación, como reservaba `main`; los bytes fijados son de la versión 1.
- **Hash fijado:** `2317444176730949288` → `8304791397642363678`, solo por el largo añadido. Día 1 12:00 sin cambios según la ficha (`85950f9b58720786`): sin soak propio.
- **Más de 400 líneas:** `Walls.cs` (410) y `WorkOrders.Saving.cs` (411) se aceptan: ninguna clase de `Walls.cs` pasa de 300, y el resto de `Saving` son dos clases pequeñas.
- **Clase `WorkOrders`:** los parciales ordenan los archivos, no achican la clase, que sigue muy por encima de 300 líneas. La acepto como excepción justificada: es la dueña única de la tabla de encargos y los parciales comparten sus columnas privadas. Corrige lo que dije antes: partir en parciales no cumple por sí solo el umbral.
- **Archivos de producción:** la 050b son 6 más los 3 parciales del arreglo; la 047 toca dos ya contados. Se acepta.

## Para la principal
- `deuda-tecnica.md`: cerrar TD-482, TD-459, TD-505 y TD-510; TD-509 es obsoleta (leído el código, `Cancel` llama a `ReleaseIfUnwanted` sobre todo el grupo).
- TD-503 y TD-511 salen por carpeta; la rama no toca sus archivos.
- Épica: las filas 050b y 047 pasan a `Implementada`. Ficha 025: TD-459 ya está pagada.
