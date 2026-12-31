# Historia 022: El conducto en la tarjeta gráfica

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Bloqueada (011 y 021)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: hasta aquí el conducto no se puede ofrecer en el juego.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13.
**Pruebas**: CA-26, comparada con la gemela.
**Requisitos**: TR-agua-019.
**ADR**: ADR-0020 (D3, D5 y nota de S-7d); aprobados.
**Ensamblados**: Simulation, Content, WaterGpu · **APIs de Godot**: las que ya usa `WaterGpu`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- La 011 deja el registro extendido y el bit «extendida»; falta la celda de destino.
- Un enlace a dos celdas exige `activation_period_substeps × 2 ≤ chunk_side_cells`; hoy son 8 × 2 ≤ 16, justo en el límite.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] El embalse de la 021 se vacía en la GPU como en la gemela, con la tolerancia del arnés y balance exacto.
- [ ] Un conducto en el borde de un trozo dormido lo despierta a tiempo: la escena da lo mismo que con todos los trozos despiertos.
- [ ] Cargar datos con `activation_period_substeps × 2 > chunk_side_cells` se rechaza con un mensaje que nombra los dos.
- [ ] Sin conductos, el coste del paso no cambia fuera del ruido (se anota).
- [ ] La herramienta deja de rechazar el conducto.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/Water/GpuChannelRecords.cs`
- `src/WaterGpu/GpuWaterChannels.cs`
- `src/WaterGpu/water_step.glsl`
- `src/Content/WaterCoreBinding.cs`
- `src/Simulation/HydraulicWorks/BuildDitchHandler.cs`
Tests: `tests/Simulation.Tests/Water/GpuChannelRecordsTests.cs` y una escena nueva en `tests/WaterGpu.Harness/`.

## Fuera de alcance
- La vista previa: [024](historia-024-el-plano-dice-como-cruza-el-muro.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Sin conductos, el mismo hash.

## Dependencias
- **Depende de**: 011 y 021.
- **Desbloquea**: 023 y 024.
- **En serie con**: 012a de obras.

## Evidencias
- **Tipo**: Integración · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
