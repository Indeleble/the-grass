# Revisión previa: r825-muro-050b (terraformación 050b)

Revisor: `r829-previa-r825`, 2026-12-25, solo lectura. Diff `main...sesion/r825-muro-050b`, 7 commits (`d78b552a`..`e97e5edf`).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 1

No hay hallazgos serios ni medios: la lógica, el guardado y el hash son correctos. Lo abierto es menor y cabe en la rama.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `World/Terraforming`: sin hallazgos. `comprobar-historia.ps1 -Rama`: sin problemas.
- Tests ya compilados de la rama (`--no-build`; los binarios son posteriores al último commit de código): rápidas de `World.Terraforming`, 908 en verde; rápidas de `Guardado`, `Session` y `Saving`, 614 en verde. No he repetido el build, las lentas, la solución entera ni SimCli: para eso cito la ficha.
- `comprobar-deuda.ps1`: EXACTA TD-459, TD-505, TD-509 y TD-510; CARPETA TD-503 y TD-511 (los archivos de ninguna de las dos se tocan).

## Hallazgos
1. **Menor. `WorkOrders.cs` tiene 512 líneas y la rama le añade 7.** No acepto la excepción: el umbral es por clase (`codigo.md`), aquí la clase pasa de largo (unas 490 líneas en este archivo, más `Saving` y `Roads`), y la regla del 2026-12-24 dice que el tamaño del arreglo no lo convierte en deuda. Es mover código. Propuesta, en un commit `refactor(...)` y con el patrón de `WorkOrders.Roads.cs`: los lotes (`JoinBatch`..`IsKeepingEarth`, `:152-226`), los escalones abiertos (`AddOpenStep`..`ClearOpenSteps`, `:285-340`) y el orden de servicio (`AppendInServiceOrder`..`IsWall`, `:423-478`). Con esto la rama pasa de 6 archivos de producción: la principal decide si va aquí o como historia de arreglo en la misma rama.
2. **Menor. Una sección sin largo se acepta y da un guardado que no se puede cargar.** `PlannedSection.LengthMm` y `WallSection.LengthMm` (`Walls.cs:48`, `:68`) son `init` con 0 por defecto, y `WorkOrders.Create` es público y no lo mira. Escenario: quien construya una `PlannedSection` y olvide el largo guarda un 0, y `LoadSections` (`Walls.cs:281`) rechaza la partida entera. Hoy no ocurre en producción (solo la crea `WallPlan`, y `FaultOfWall` impide partes de 0 mm), pero tres tests ya lo olvidan: `ConfirmWorkOrderFingerprintTests.cs:240`, `EarthworksPublisherTests.cs:69` y `WorkOrderBatchTests.cs:110-111`. Propuesta: `required` en las dos propiedades, para que lo exija el compilador.
3. **Menor. Nombres que ya no son verdad** en `WorkOrdersStableHashTests.cs:25` y `:114`: `SavedBytesOnMain` y `The_saved_bytes_are_those_of_main`. El valor ya no sale de `main`: es el de la versión 2. Renombrar, por ejemplo `PinnedSavedBytes` y `The_saved_bytes_have_not_changed`.
4. **Menor. `System.ArgumentNullException` con el espacio de nombres escrito** en `ReleaseStalledEarth.cs:51` y `:62`, los dos únicos casos de `src/Simulation`. Añadir `using System;`, como tenía el original.
5. **Menor. La ficha no cuenta todo:**
   - los bytes de la versión 1 del commit de test (`d78b552a`) estaban mal: 256 bytes en vez de 260. Se corrigieron dentro del commit de implementación (`b02f4c4c`) sin decirlo;
   - «Archivos» sigue diciendo 5 de producción y son 6;
   - los cuatro criterios siguen sin marcar y sin el test de cada uno;
   - TD-505 dice esperar a «la historia de obras», pero ya tiene historia `Lista`: la 047.

## Lo pedido en especial
- **Guardado, versión 2.** Añade un `int` por sección al final de la sección; la escritura es la misma para guardar, capturar y calcular el hash. Un largo ≤ 0 lanza `InvalidDataException` antes de `Restore`, así que no cambia nada; hay test con 0, -1 y `int.MinValue`.
- **Lectura de la versión 1.** Mide por orientación, que es lo que `main` reservaba con esos muros: lo ya reservado y la demolición siguen cuadrando. He descompuesto la tabla de muros de los bytes fijados: un muro al noreste, celdas 22 y 23, dos secciones sin largo y ningún byte sobrante. Son de la versión 1 y no salen del escritor nuevo. Las versiones 0 y 3 se rechazan.
- **Hash fijado.** `2317444176730949288` pasa a `8304791397642363678`, y el SHA-256 del guardado cambia también. En `WriteRows` lo único que cambia es el largo añadido, y los dos comentarios dicen el porqué. Otro test comprueba que dos largos distintos dan hashes distintos. El punto del día 1 12:00 no cambia según la ficha (`85950f9b58720786`), así que no hace falta soak propio.
- **Archivos de más de 400 líneas:**

| Archivo | Líneas | Clase mayor | Decisión |
|---|---|---|---|
| `Walls.cs` | 410 | `Walls`, 221 | Se acepta: ninguna clase pasa de 300 |
| `WorkOrders.Saving.cs` | 411 | parte de `WorkOrders`, 203 | Se acepta: el resto son dos clases de 75 y 104 |
| `WorkOrders.cs` | 512 | `WorkOrders`, unas 490 | Se parte (hallazgo 1) |

- **Los 6 archivos de producción.** Se acepta. El sexto, `ReleaseStalledEarth.cs`, no lo pide el largo: es TD-510, movido sin cambios de comportamiento y en su propio commit. Está dentro del límite de 6 de `CLAUDE.md` y reclamado.

## Comprobado sin defecto
- El largo llega igual a las tres cuentas: trabajo (`Walls.cs:395`), material y piedra comprometida (`CommittedEarth.cs:62`) y demolición (`WallDemolition.cs:172`). No queda otro cálculo por orientación salvo el muro sin línea y la versión 1.
- Demoler por partes no reparte de nuevo: cada sección conserva su largo.
- TD-459: un encargo bloqueado no empieza ni termina tramos; esperar tierra, volver a pendiente y cancelar siguen permitidos, y son los que usan las reservas y el agua. Test antes que arreglo.
- Orden de commits: test antes que implementación en la 050b y en TD-459; refactor aparte.

## Deuda
- **Solucionable, pendiente (1): TD-505.** La piedra de un muro parado no se libera: `ReleaseStalledEarthHandler` solo admite rellenos. Es de esfuerzo S, está en un archivo que la rama crea y no depende de nada. Propuesta: hacer la 047 en esta misma rama; sus dos archivos ya están tocados y su paso previo (TD-510) está hecho.
- **Pagadas:** TD-482, TD-459 y TD-510 (`CommittedEarth.cs` queda en 316 líneas, con la clase en 228).
- **TD-509: obsoleta.** Leído el código, coincido con la 047: `Cancel` llama a `ReleaseIfUnwanted` sobre todo el grupo del camino, y solo se queda la tierra que otro relleno vivo espera.

## Para la principal
- `deuda-tecnica.md`: cerrar TD-482, TD-459, TD-510 y TD-509. Épica: la fila 050b sigue en `Lista`.
- Ficha 047: TD-510 ya está pagada y `ReleaseStalledEarth.cs` ya existe. Ficha 025: TD-459 ya está pagada.
