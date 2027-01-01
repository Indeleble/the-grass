# Historia 009: La altura de la hoja llega al agua

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1
> **Estado**: Bloqueada (003, 007 y 008)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: para frenar el agua, el cálculo necesita la altura de la hoja: apertura × el hondo elegido. La fila de la cara no lleva el hondo.
**Especificación**: `agua/obras-hidraulicas` (aprobada), F2.
**Pruebas**: CA-11 (altura de la hoja 0, `apertura_media` × hondo, y sin hoja).
**Requisitos**: TR-ohid-003, TR-agua-015.
**ADR**: ADR-0020 (D1, D3 y D6); aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ChannelFace` lleva la apertura en milésimas. `Ditches` sí guarda el hondo elegido (`DitchProfile.DepthUnits`).
- El puerto de la 003 solo habla de las compuertas de borde: aquí pasa a contar también las que van a través.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Acequia de 0,30 m de hondo: cerrada, hoja a 0; media, 0,15 m; abierta, sin hoja (CA-11).
- [ ] La altura está en unidades de 0,1 mm y sale igual para la gemela y para la GPU, con una sola función.
- [ ] La altura usa el hondo **elegido**, también donde el corte es más profundo porque el terreno sube.
- [ ] La pérdida y la fracción de la 008 llegan a los parámetros del solver.
- [ ] Sin compuertas a media, las ediciones que recibe el agua son las de antes, byte a byte.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/Water/WaterProcesses.cs`
- `src/Simulation/Water/ChannelQuantisation.cs`
- `src/Simulation/Water/WaterSolverParameters.cs`
- `src/Simulation/Water/GateFaces.cs` (nuevo)
- `src/Simulation/Session/SessionWater.cs`
Tests: `tests/Simulation.Tests/Water/GateFacesTests.cs` y `ChannelQuantisationTests.cs`.

## Fuera de alcance
- El caudal bajo la hoja: [010](historia-010-compuerta-a-media-en-la-gemela.md) y [011](historia-011-compuerta-a-media-en-la-gpu.md).

## Preguntas abiertas
- `GateFaces.cs` sustituye a `IEdgeGates.cs` (el puerto se renombra al ampliarse).

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: la media sigue rechazada hasta la 011.

## Dependencias
- **Depende de**: 003, 007 y 008.
- **Desbloquea**: 010.
- **En serie con**: `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
