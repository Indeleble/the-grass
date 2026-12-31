# Historia 021: El agua pasa por el conducto (gemela)

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Bloqueada (020)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el agua salta de un lado al otro del muro sin pararse en su celda.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13.
**Pruebas**: CA-26.
**Requisitos**: TR-agua-019.
**ADR**: ADR-0020 (D5, forma C3KF; spike S-7g); aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ChannelFlux.Carries` descarta los conductos.
- El enlace une las dos celdas de los lados y salta la del muro: es el primer paso de agua entre celdas que no se tocan.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-26: el embalse se vacía por el conducto; el tiempo hasta la mitad cae en la banda del orificio (44,5–74,2 min en la escena de S-7g, donde se midieron 59).
- [ ] La celda de muro no guarda agua en ningún paso.
- [ ] Con el agua más alta que el techo del conducto, solo pasa la altura del conducto.
- [ ] Balance exacto, ninguna celda negativa, mismo hash con 1 y 16 hilos.
- [ ] El caudal del conducto se guarda y se carga: seguir tras cargar da el mismo hash.
- [ ] Un conducto en el borde de un trozo da lo mismo que en su interior, también al despertar el trozo vecino.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/Water/ConduitFlux.cs` (nuevo)
- `src/Simulation/Water/CpuWaterSolver.cs`
- `src/Simulation/Water/ChannelQuantisation.cs`
- `src/Simulation/Water/WaterProcesses.cs`
- `src/Simulation/Water/WaterSolverParameters.cs`
Tests: `tests/Simulation.Tests/Water/ConduitFluxTests.cs` y `ConduitReservoirTests.cs` (`Slow`).

## Fuera de alcance
- La GPU: [022](historia-022-conducto-en-la-gpu.md).

## Preguntas abiertas
- Si pasar los datos obliga a tocar también `SessionWater.cs`, son 6: la sesión parte los parámetros en una historia previa y avisa.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Sin conductos, el mismo hash.

## Dependencias
- **Depende de**: 020.
- **Desbloquea**: 022 y 023.
- **En serie con**: 010 y la 033 de obras (`CpuWaterSolver.cs`); `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
