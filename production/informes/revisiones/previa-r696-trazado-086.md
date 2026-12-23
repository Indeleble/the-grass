# Previa de r696-trazado-086 (historia 086, puerto del plano de terreno)

Diff `main...sesion/r696-trazado-086`: 8 archivos, 4 commits (test → feat → fix → docs).

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos (sin Godot en Simulation, sin `DateTime.Now`, `Random` ni `GetHashCode` de sistema).
- Tests filtrados `Terraforming|Preview` (895): 0 fallos. Compila sin errores.

## Revisión
- `TerraformingPlan` es un record con `Equals` y `GetHashCode` propios. Compara los trazos por elemento y trata `default` en ambos. El hash usa un combinador propio, no `System.HashCode`, así que es estable entre procesos (corregido en `8eb7818f`). `Equals` y `GetHashCode` son coherentes.
- `ITerraformingReader` lo implementa `CaptureEarthworksReader`, que delega en `WorkOrderValidation.Evaluate`, la misma regla que el camino de las carreteras. No hay lógica duplicada. `CaptureReaders.Terraforming` lanza `NotSupportedException` si la captura se montó sin parámetros, igual que `Earthworks`.
- La interfaz `IWorldReaders` añade un miembro con implementación por defecto, así que los dobles existentes no se rompen.
- Sin valores de balance en código. La constante 31 del hash lleva su comentario.
- TDD: el commit `test(...)` va antes que `feat(...)`.

## Hallazgos
- Menor, descartado sin cambio: `Form` y `WidthMm` conviven en el record aunque `WidthMm` solo vale para `Line`. Lo documenta el `<param>` y no afecta al comportamiento.

Veredicto: APROBADA
Hallazgos abiertos: 0
