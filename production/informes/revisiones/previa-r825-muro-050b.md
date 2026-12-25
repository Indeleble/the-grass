# Revisión previa: r825-muro-050b (terraformación 050b y 047)

Revisor: `r829-previa-r825`, solo lectura. Diff `main...sesion/r825-muro-050b` hasta `a6de32c0`. Primera pasada el 2026-12-25 (cinco menores); repasos el 2026-12-26: la 047 (un menor) y su arreglo.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Sin hallazgos serios ni medios. Los seis anteriores están cerrados. Queda uno menor, que la propia ficha de la 047 reconoce y deja sin arreglar: es solucionable y está en un archivo que la rama toca.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~World.Terraforming" -m:1`: 918 en verde, lentas incluidas.
- No he pasado la solución entera, `Session` ni SimCli en este repaso: la ficha de la 047 da 9737 + 2492 rápidas en verde en `cf18744d`.
- `git merge-tree` con `main`: sin conflictos. Árbol de la rama limpio.

## Hallazgo abierto
1. **Menor. Un muro de madera pendiente retiene la piedra comprometida que ningún muro de piedra pide ya.** `CommittedEarth.cs:196` (`ReleaseIfUnwanted`) solo libera la piedra si `AwaitingWalls` está vacío, y esa lista cuenta muros de cualquier material.
   - Escenario (por lectura, sin test): un encargo con cortes en roca, un muro de piedra y otro de madera. La piedra queda comprometida en un acopio que después se inunda. El muro de piedra reserva de piedra libre de otro acopio (la especificación salta los que tienen agua). Ya no queda muro de piedra sin material, pero el de madera sigue sin madera: la piedra del primer acopio sigue comprometida y ningún otro encargo puede usarla cuando baje el agua.
   - La especificación (regla 4, «Piedra comprometida») la compromete solo con los muros **de piedra** sin material; lo que pasa de lo que piden queda libre.
   - Ya estaba en `main`. Aun así entra: «Antes de integrar, todo lo solucionable», punto 1.
   - Arreglo: que la condición de la piedra mire solo los muros de piedra, reutilizando `AwaitingStoneWalls` (`ReleaseStalledEarth.cs:165`) desde `CommittedEarth`, con su test antes. Necesita `TerraformingParameters` en los que llaman a `ReleaseIfUnwanted` (`ApplySegmentHandler`, `CancelWorkOrderHandler`, `ReserveEarth`, `ReleaseEndedOrderHandler`, `SessionTerraforming`). Si pasa de 5 archivos, historia de arreglo en la misma rama (punto 3).

## Los anteriores, cerrados
- **El sexto (madera que retenía la piedra al soltar por atasco):** `802bd999` (test) y `cf18744d`. La liberación por atasco mira solo los muros de piedra; las dos filas del test cubren madera parada y piedra parada. CA-H047-1 y 2 de la ficha dicen ya «muros de piedra».
- **Los cinco primeros:** `WorkOrders.cs` partido en tres parciales en commit de refactor; `LengthMm` `required` con test antes; nombres del test de bytes; `using System`; ficha 050b.

## Lo pedido en especial
- **Guardado versión 2 y lectura de la 1:** correctos. Un largo ≤ 0 lanza antes de restaurar; la 1 mide cada sección por la orientación de su muro; el test lee bytes fijados de la versión 1.
- **Hash fijado:** `2317444176730949288` → `8304791397642363678`, solo por el largo añadido. Día 1 12:00 sin cambios según la ficha (`85950f9b58720786`): sin soak propio.
- **Más de 400 líneas:** se acepta. `Walls.cs` (410) y `WorkOrders.Saving.cs` (411) ya pasaban en `main` (401 y 409), ninguna de sus clases pasa de 300 y el umbral del proyecto es orientativo y sin confirmar (`tech-debt`, `[PREGUNTA]`). No lo cuento como deuda.
- **Clase `WorkOrders`:** sigue por encima de 300 líneas sumando los parciales. Se acepta por lo mismo y porque es la dueña única de la tabla de encargos.
- **Archivos de producción:** 050b, 6 más los 3 parciales del arreglo; 047, tres (`ReleaseStalledEarth`, `CommittedEarth`, `SessionTerraforming`). Dentro del límite por historia.

## Deuda solucionable pendiente
- El hallazgo 1. Se puede arreglar ahora: no falta sistema, decisión ni medida.

## Para la principal
- `deuda-tecnica.md`: cerrar TD-482, TD-459, TD-505 y TD-510; TD-509 es obsoleta (`Cancel` llama a `ReleaseIfUnwanted`).
- TD-503 y TD-511 salen por carpeta; la rama no toca sus archivos.
- Épica: las filas 050b y 047 pasan a `Implementada` al integrar. Ficha 025: TD-459 ya está pagada.
