# Historia 050: La cara de un muro oblicuo, en el pedido y en el plano

> **Épica**: terraformacion · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: TD-482 (`production/informes/deuda-tecnica.md`), tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 9 y 9a, F5 · **ADR**: ADR-0016 (aprobado)

## Decisión del usuario (2026-12-24)
Un muro trazado en oblicuo (la presa): **«Que siga la línea que se dibuja»**. La cara, el material y el trabajo corresponden a la línea, no a 8 direcciones.

## Problema
La cara de cada celda de muro sale de una de las 8 orientaciones (`Walls.cs`, `StepGeometry.LengthMm(facing)`): mide 2 m o 2,828 m, y en oblicuo no coincide con la línea.

## Diseño (técnico)
- `WallLine` gana `int? LengthMm`: el largo del tramo recto dibujado, en mm enteros (lo calcula quien crea el comando desde la línea; en la 088d, `FreeWallLines`).
- Con `n` celdas, el segmento `k` mide `⌊L·(k+1)/n⌋ − ⌊L·k/n⌋` mm: la suma es `L` exacta (mismo reparto que ADR-0020, D2, para las caras de acequia). El reparto cuenta las `n` celdas de la línea, lleven o no segmento (D101).
- Sin `LengthMm` (pedido sin línea dibujada) se mide como hoy, por orientación. Los dos lados que se miran para el desnivel y el apoyo siguen saliendo de la orientación: no cambian.
- `PlannedSection` gana el largo como propiedad `init`, sin cambiar su deconstrucción.
- El códec del comando sube de versión (7); las versiones anteriores se leen sin largo.

## Criterios de aceptación
Cifras de `data/`; los tests no las escriben.
- [ ] CA-H050-1: un muro libre recto en oblicuo (30°) con `LengthMm` = `L`: la suma de las caras es `L` × altura y el material y el trabajo del plano salen de ella. Fallo inicial: la aserción del material, que hoy sale de 2 m o 2,828 m por celda.
- [ ] CA-H050-2: `L` que no divide exacto entre `n`: las longitudes difieren como mucho en 1 mm y suman `L`.
- [ ] CA-H050-3: sin `LengthMm`, el plano es el de hoy (los tests existentes de muros no cambian).
- [ ] CA-H050-4: el comando ida y vuelta conserva `LengthMm`; un pedido de la versión 6 se lee sin él; `LengthMm` ≤ 0 se rechaza con la forma del comando.

## Archivos
Producción: 3 (≤ 5), recontados contra `82291af3` (r776).
- `src/Simulation/World/Terraforming/Walls.cs` (`WallLine`, `PlannedSection`, cara de cada segmento)
- `src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs` (escritura y lectura del largo)
- `src/Simulation/World/Terraforming/ConfirmWorkOrder.cs` (ahí se declara `Version: 6` del comando, que pasa a 7; y `CheckWalls` rechaza `LengthMm` ≤ 0)

No espera a nada. Va antes de la 050b y de la 088d.

## Fuera de alcance
El muro ya levantado (subida al estado, demolición y piedra comprometida): [050b](historia-050b-el-muro-levantado-conserva-su-largo.md), que va justo detrás y **antes de cerrar la 088d3**. Hasta la 050b, demoler o contar la piedra de un muro oblicuo sigue midiendo por orientación. El largo por tramo al ampliar torciendo (épica muros-editables).

## Deuda
TD-482: se paga entre esta y la 050b.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (SimCli no confirma encargos: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
