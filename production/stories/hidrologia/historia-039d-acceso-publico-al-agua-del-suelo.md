# Historia 039d: Acceso público al agua del suelo para el solver de GPU

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista (2026-12-25, sesión r781: 3 archivos de producción contados contra `4366270e`). En serie con 033a (`WaterState.cs`). Va antes de la 039a
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-039d-acceso-al-suelo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
`WaterGpu` es otro ensamblado y no ve lo que necesita: `WaterState.PercolationByChunk` es `internal`, `SoilWater` no deja escribir restos ni leer el exceso de la tormenta, y `BucketTables` no entrega sus tablas. Como la 042 (D39): acceso público mínimo, sin abrir `internal`.
**ADR**: ADR-0001 (aprobado); ADR-0013 (aprobado), D5, D10 · **Ensamblado**: Simulation

## Criterios de aceptación
- [ ] Desde el proyecto de tests sin usar miembros internos (comprobado por reflexión: los miembros son `public`) se copian en bloque, una llamada por búfer, agua, restos, exceso y lluvia pendiente del suelo, y las sumas de percolación por trozo, y se construye un estado con todo ello.
- [ ] Copiar fuera y volver a construir da un estado igual campo a campo.
- [ ] Un búfer de otra longitud lanza sin cambiar nada.
- [ ] `BucketTables` entrega φ y ψ de solo lectura, con `EntryCount` entradas, iguales a las que usa la gemela.
- [ ] Ningún cambio de hash ni de guardado.

## Archivos
- src/Simulation/Water/SoilWater.cs
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/BucketTables.cs
- Test: tests/Simulation.Tests/Water/SoilPublicAccessTests.cs (nuevo)

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 032b (hecha). Desbloquea: 039a, 039b.
- Conflictos: `WaterState.cs` con hidrología 033a. No comparte archivos con hidrología 033e ni 037, vegetación 034 ni render 042.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado.
