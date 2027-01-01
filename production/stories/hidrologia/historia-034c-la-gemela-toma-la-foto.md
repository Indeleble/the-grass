# Historia 034c: La gemela toma la foto de H

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la 034a (2 archivos de producción contados contra `4366270e`, sesión r781)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-034c-foto-de-la-gemela
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [034](historia-034-foto-de-la-humedad.md), sacada de la 034a: las capas viven en `SoilStep`, no en `CpuWaterSolver`.
**ADR**: ADR-0013 (aprobado), D2, D8 · **Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] H de cada celda es 100 × W / W_max en la escala de la 034a, redondeada hacia abajo: celda seca 0, llena 10.000.
- [ ] Pedida en el paso q y esperada tras avanzar más pasos, es la de q y no el estado vivo.
- [ ] Trae las sumas de percolación por trozo hasta q y las pone a cero, igual que `TakePercolation`.
- [ ] Pedirla sin suelo recibido lanza, sin quedarse esperando.
- [ ] Sin foto pedida el paso no reserva memoria ni recorre celdas.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: ≤ 15 ms a 4 km con 16 hilos, una vez al día]`. Se anota.

## Archivos
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/SoilStep.cs
- Test: tests/Simulation.Tests/Water/TwinHumidityPhotoTests.cs (nuevo)

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 034a. Desbloquea: 034b, 039b (paridad).
- Conflictos: `CpuWaterSolver.cs` y `SoilStep.cs` con 035.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado.
