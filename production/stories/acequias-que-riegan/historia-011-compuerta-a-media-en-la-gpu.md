# Historia 011: Compuerta a media en la tarjeta gráfica

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1
> **Estado**: Bloqueada (006 y 010)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el juego calcula el agua en la GPU: hasta aquí, la media está cerrada al jugador.
**Especificación**: `agua/obras-hidraulicas` (aprobada), F2.
**Pruebas**: CA-11 (las tres posiciones) y CA-47, comparada con la gemela.
**Requisitos**: TR-ohid-003, TR-agua-015.
**ADR**: ADR-0020 (D3, notas de S-7d y S-7e); aprobados.
**Ensamblados**: Simulation, WaterGpu · **APIs de Godot**: las que ya usa `WaterGpu`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `GpuChannelRecords.ThrowIfUnsupported` rechaza la media. El bit «extendida» de las marcas de trozo va siempre a 0 y no hay registro extendido.
- D3 ya prevé ese registro (techo y pérdida); el conducto usará el mismo, más la celda de destino.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Las escenas de la 010 dan en la GPU el mismo resultado que en la gemela, con la tolerancia que ya usa el arnés, y balance exacto.
- [ ] La media deja de rechazarse en la orden de la 006 y vale desde el paso siguiente.
- [ ] Un trozo sin caras a media ni conductos no lleva el bit «extendida» y ejecuta el mismo camino de antes.
- [ ] Cambiar una compuerta de abierta a media y volver no deja registros sueltos.
- [ ] Coste del paso del agua con 200 acequias y ninguna a media: igual que antes, dentro del ruido (se anota).

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/Water/GpuChannelRecords.cs`
- `src/WaterGpu/GpuWaterChannels.cs`
- `src/WaterGpu/water_ditch.glsl`
- `src/WaterGpu/water_step.glsl`
- `src/Simulation/HydraulicWorks/SetGateOpeningHandler.cs` (lo crea la 006)
Tests: `tests/Simulation.Tests/Water/GpuChannelRecordsTests.cs` y una escena nueva en `tests/WaterGpu.Harness/`.

## Fuera de alcance
- La celda de destino del conducto: [022](historia-022-conducto-en-la-gpu.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
La gemela no cambia. Sin compuertas a media, el mismo hash.

## Dependencias
- **Depende de**: 006 y 010.
- **Desbloquea**: 017 y 022.
- **En serie con**: 012a de obras (sombreador del paso).

## Evidencias
- **Tipo**: Integración · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
