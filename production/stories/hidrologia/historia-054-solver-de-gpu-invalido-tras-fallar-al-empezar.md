# Historia 054: El solver de GPU queda inválido si falla al empezar un paso

> **Épica**: hidrología · **Estado**: Bloqueada (por la 052, que parte `GpuWaterSolver.cs` y no está integrada) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A21 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-488
> **Especificación**: `docs/10-sistemas/mundo/agua/hidrologia/especificacion.md` (aprobada) · **ADR**: ADR-0001, ADR-0002 (aprobados)
> **Cambia la simulación**: no (solo tras un fallo del dispositivo).

## Defecto comprobado en el código
`WaterGpu/GpuWaterSolver.cs:133-160`: `BeginStep` despacha las fuentes (`_sources.Apply`) y después aplica las cotas y empieza el núcleo sin capturar errores. Si algo falla ahí, el solver no queda inválido (`Advance` sí lo hace) y el agua ya se ha tomado sin paso.

## Criterios de aceptación
- [ ] CA-H054-1: con un fallo forzado después de despachar las fuentes, la llamada siguiente lanza «invalid» en vez de seguir. Hoy falla: sigue. Se prueba en `tests/WaterGpu.Harness`; el arnés necesita una forma de forzar el fallo.
- [ ] CA-H054-2: tras `Load`, el solver vuelve a funcionar.
- [ ] CA-H054-3: los rechazos previos a despachar (lluvia de otra región, zanjas, celda fuera del mapa) no lo invalidan.

## Punto de la tanda que NO se sostiene (se quita)
- **TD-489**: el lecho de la gemela sigue al terreno (`CpuWaterSolver.cs:283-288`), que conserva el cambio aunque el paso falle. Deshacerlo en `Load` desajustaría solver y terreno.

## Archivos (1)
`WaterGpu/GpuWaterSolver.cs`. Si forzar el fallo pide otro archivo de producción, son 2.

## Dependencias
052 integrada. La 046b y la 053 también son de hidrología: comprobar solapes al repartir.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
