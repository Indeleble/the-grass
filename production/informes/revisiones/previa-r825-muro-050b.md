# Revisión previa: r825-muro-050b (terraformación 050b y 047)

Revisor: `r829-previa-r825`, solo lectura. Diff `main...sesion/r825-muro-050b` hasta `42576e10`. Primera pasada el 2026-12-25 (cinco menores); repasos el 2026-12-26: la 047 (un menor), su arreglo y el del menor que quedaba.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los siete hallazgos están cerrados y el último arreglo no abre ninguno.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas.
- `dotnet test tests/Simulation.Tests`, filtro `World.Terraforming` y `Session`, `-m:1`: 1150 en verde, lentas incluidas (la ficha dice 1151; sin fallos ni omitidos).
- No he pasado la solución entera ni SimCli: la ficha de la 047 da 9741 + 2492 rápidas en verde y el hash del día 1 sin cambios en `ea6c2787`.
- `git merge-tree` con `main`: sin conflictos.

## El último arreglo (`a74ac4f1` test, `ea6c2787`)
- `ReleaseIfUnwanted`, `WantedStone` y la liberación por atasco usan el mismo `CommittedEarth.AwaitingStoneWalls`: un muro de madera ya no retiene la piedra (regla 4). No queda ningún recuento de piedra que mire muros de otro material.
- `TerraformingParameters` llega a todos los llamantes (aplicar, reservar, cancelar, encargo terminado); el cancelador con cierres usa los de `EarthReservations`.
- La tierra no cambia: `LiveOrdersOfGroup` solo separa el filtro de encargos que ya hacía `LiveSegmentsOfGroup`.
- Tests antes que el arreglo; cubren reservar, aplicar (las dos filas) y cancelar un encargo de un lote.
- Archivos de producción de la 047: seis (con los tres que añade este arreglo), en el límite.

## Lo pedido en especial (sin cambios desde la pasada anterior)
- **Guardado versión 2 y lectura de la 1:** correctos. Un largo ≤ 0 lanza antes de restaurar; la 1 mide cada sección por la orientación de su muro; el test lee bytes fijados de la versión 1.
- **Hash fijado:** `2317444176730949288` → `8304791397642363678`, solo por el largo añadido.
- **Más de 400 líneas:** se acepta. `Walls.cs` (410) y `WorkOrders.Saving.cs` (411) ya pasaban en `main`, ninguna de sus clases pasa de 300 y el umbral es orientativo y sin confirmar (`tech-debt`, `[PREGUNTA]`).
- **Clase `WorkOrders`:** pasa de 300 líneas sumando los parciales; se acepta por lo mismo y por ser la dueña única de la tabla de encargos.

## Para la principal
- `deuda-tecnica.md`: cerrar TD-482, TD-459, TD-505 y TD-510; TD-509 es obsoleta (`Cancel` llama a `ReleaseIfUnwanted`).
- TD-503 y TD-511 salen por carpeta; la rama no toca sus archivos.
- Épica: las filas 050b y 047 pasan a `Implementada` al integrar. Ficha 025: TD-459 ya está pagada.
- La cabecera de la ficha 047 dice aún «Cambia la simulación: solo al emitir el comando»: CA-H047-4 cambia también reservar, aplicar y cancelar (lo dicen bien su criterio y sus evidencias). No lo cuento como hallazgo; conviene tenerlo presente al decidir el soak de la tanda.
