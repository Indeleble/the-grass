# Historia 030: El agua corre por la acequia con pared

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR6
> **Estado**: Bloqueada (001 y 029)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: lleva al juego lo que mida la prueba 001, en la gemela y en la tarjeta gráfica.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 3 y 13.
**Pruebas**: CA-61 y CA-43 (correr sobre un muro).
**Requisitos**: TR-agua-015, TR-ohid-001.
**ADR**: ADR-0020 (D1 a D4 y notas del 2026-12-31); aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Con la opción A de la 001 (celdas elevadas) el cálculo no cambia y esta historia solo añade pruebas.
- Con la opción B cambian `DitchCells`, `DitchLevel`, `ChannelFlux` y el sombreador, y esta historia **se parte** en gemela y GPU.
- `DitchOpenEnds` abre las esquinas con terreno más bajo fuera: con pared no debe.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-61: una esquina con pared no desagua; un extremo con pared, sí.
- [ ] La acequia corre sobre un muro de tres celdas y con un giro encima, sin perder agua (CA-43).
- [ ] Los casos y tolerancias de la 001, ahora con el código del juego.
- [ ] La gemela y la GPU dan lo mismo, con la tolerancia del arnés; balance exacto.

## Archivos
Producción: 1 (≤ 5).
- `src/Simulation/Water/DitchOpenEnds.cs`
Tests: `tests/Simulation.Tests/Water/DitchWallWaterTests.cs` y una escena en `tests/WaterGpu.Harness/`.

## Fuera de alcance
- Dibujarla: [032](historia-032-dibujo-de-la-pared.md).

## Preguntas abiertas
- El recuento vale para la opción A.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Sin paredes, el mismo hash.

## Dependencias
- **Depende de**: 001 y 029.
- **Desbloquea**: 032.
- **En serie con**: `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Integración · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
