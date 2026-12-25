# Historia 054: El solver de GPU queda inválido si falla al empezar un paso

> **Épica**: hidrología · **Estado**: Lista (tras la 052, que parte `GpuWaterSolver.cs`; la 052 ya se puede repartir: obras-hidráulicas 002 está en `main`) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A21 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-488 y TD-489
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada) · **ADR**: ADR-0001, ADR-0002 (aprobados)
> **Cambia la simulación**: no (solo tras un fallo del dispositivo).

## Defecto comprobado en el código
`WaterGpu/GpuWaterSolver.cs:133-160`: `BeginStep` despacha las fuentes (`_sources.Apply`) y después aplica las cotas y empieza el núcleo sin capturar errores. Si algo falla ahí, el solver no queda inválido (`Advance` sí lo hace) y el agua ya se ha tomado sin paso.

## Criterios de aceptación
- [ ] CA-H054-1: con un fallo forzado después de despachar las fuentes, la llamada siguiente lanza «invalid» en vez de seguir. Hoy falla: sigue. Se prueba en `tests/WaterGpu.Harness`; el arnés necesita una forma de forzar el fallo.
- [ ] CA-H054-2: tras `Load`, el solver vuelve a funcionar.
- [ ] CA-H054-3: los rechazos previos a despachar (lluvia de otra región, zanjas, celda fuera del mapa) no lo invalidan.
- [ ] CA-H054-4 (TD-489): con un fallo forzado justo después de despachar las fuentes en un paso con `ElevationEdits`, tras `Load` el lecho de la GPU tiene las cotas nuevas: el terreno las conserva y la entrada ya se consumió. Hoy falla: las cotas se aplican después de las fuentes y se pierden.

## TD-489: qué no se hace
El lecho sigue al terreno (`CpuWaterSolver.ApplyEdits`), que conserva el cambio aunque el paso falle: `Load` **no** deshace las cotas. La gemela no cambia: las aplica al correr el primer subpaso, sin nada que pueda fallar antes.

## Archivos (1)
`WaterGpu/GpuWaterSolver.cs` (aplicar las cotas antes de despachar las fuentes, o dentro de la misma protección). Si forzar el fallo pide otro archivo de producción, son 2.

## Dependencias
052 integrada. La 046b y la 053 también son de hidrología: comprobar solapes al repartir.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
