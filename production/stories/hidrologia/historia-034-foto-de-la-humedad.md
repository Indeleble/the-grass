# Historia 034: Publicación de la foto de H

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-034-foto-de-humedad
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: criterios de ADR-0013 (D2, D8)
**Requisitos**: TR-agua-005, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D8; ADR-0010 (aprobado), D5
**Resumen del ADR**: una vez al día, pedida en el paso p − R_h, llega la foto de H (`uint16` por celda, con su paso de origen); la leen por referencia suelo, vegetación y cultivos en el cierre y es el mismo objeto que se publica como capa Humedad. Los aportes posteriores van en una capa dispersa que es estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] La foto se pide en p − R_h, tiene ese paso de origen y el cierre de p la usa; un doble de solver que la entrega tarde no cambia el hash (se espera).
- [ ] Ningún consumidor recibe una foto de otro paso ni el estado vivo del solver.
- [ ] La vista de riego es foto más aportes al suelo posteriores; la capa dispersa entra en el hash y en el guardado y se vacía al llegar la foto siguiente.
- [ ] La capa diaria publicada es el mismo objeto que leen los sistemas, sin copia.

## Fuera de alcance
- La capa Humedad en pantalla. La lectura asíncrona de GPU (039).

## Archivos
- src/Simulation/Water/HumiditySnapshot.cs (nuevo)
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterPublication.cs
- tests/Simulation.Tests/Water/HumiditySnapshotTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 033; publicacion-a-la-vista 004.
- Desbloquea: 039; caminos 015 (deja de usar su doble).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
