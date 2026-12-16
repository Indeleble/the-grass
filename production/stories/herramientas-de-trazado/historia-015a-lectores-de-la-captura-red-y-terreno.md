# Historia 015a: Los lectores de la captura: red y terreno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 013a)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-015a
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: primera mitad de la [015](historia-015-captura-del-mundo-para-un-plano-de-caminos.md) (D114, vista previa).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5; «Se valida la física, no el agua del momento»
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 (`WorldCapture`: trozos copiados y referencias a los objetos publicados; lleva el paso) y D8 (los lectores de la captura viven en `TheGrass.Simulation.Preview` y se prueban contra los del estado).
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-16)**: `IWorldReaders` pide `IRoadNetworkReader` e `ITerrainReader`; `RoadStateReaders` no ofrece `Water` (queda en `null`); la columna de la región se publica por trozo (014b); la red publicada la da 013a. No hay lectores sobre lo publicado.

## Criterios de aceptación
- [ ] CA-H015a-1: `WorldCapture` es inmutable, lleva el paso de la publicación de la que sale, los trozos de relieve y columna que recibe y la referencia a la red publicada.
- [ ] CA-H015a-2: el lector de red de la captura da los mismos nodos, tramos (con tipo y estado), ejes y tramos cerca de un rectángulo que la red del estado en ese paso.
- [ ] CA-H015a-3: el lector de terreno de la captura da la misma cota del suelo y la misma columna (capa superior, rellenos de abajo arriba y fondo) que el lector del estado en cada celda de los trozos capturados.
- [ ] CA-H015a-4: leer una celda de un trozo que no está en la captura lanza un error que nombra el trozo; nunca devuelve un valor por defecto.
- [ ] CA-H015a-5: los lectores de la captura no ofrecen agua (`IWorldReaders.Water` es `null`, igual que en `RoadStateReaders`).

`[PREGUNTA: aplicada la recomendada: la captura no lleva la profundidad del agua de hoy. La réplica de Presentation solo tiene el techo de agua por trozo y ninguna regla de un plano de caminos lee el agua (caminos, regla 9); la nota de agua se limita a la cota del suelo. Publicar la profundidad por celda queda para la historia que dibuje o explique el agua en la vista previa]`
`[PREGUNTA: aplicada la recomendada: los miembros de ITerrainReader que un plano de caminos no usa y que no se publican (canales, ocupantes, entidades) lanzan NotSupportedException en el lector de la captura, en vez de publicar más capas ahora]`

## Archivos
Producción: 4.
- src/Simulation/Preview/WorldCapture.cs (nuevo)
- src/Simulation/Preview/CaptureReaders.cs (nuevo: `IWorldReaders` sobre la captura)
- src/Simulation/Preview/CaptureRoadReader.cs (nuevo)
- src/Simulation/Preview/CaptureTerrainReader.cs (nuevo)
- tests/Simulation.Tests/Preview/CaptureReadersTests.cs (nuevo; no cuenta)

## Fuera de alcance
El lector de movimiento de tierras, montar la captura desde la réplica y declarar la región (015b); planos de terreno, muros y acequias.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 013a; 014b (hecha). No espera a 013b ni a montaje 019.
- Desbloquea: 015b y 021b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Lectores nuevos; el hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
