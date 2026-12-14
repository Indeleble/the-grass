# Historia 013: La red de caminos publicada para la vista

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a montaje 019)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114. La vista previa (ADR-0016 D7) evalúa contra lo publicado, y hoy nadie publica la red de caminos; también la necesita el dibujo de los caminos construidos (ADR-0017 D7).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1, 11 y 16; `logistica/caminos` (aprobada), estados
**Requisitos**: TR-trazado-010, TR-cam-004
**ADR**: ADR-0010 (aprobado), nota del 2026-12-02: la red de caminos con sus piezas se publica como objeto inmutable por referencia (forma B), en milímetros; ADR-0016 (aprobado) D8: lo que un evaluador lee debe estar publicado; ADR-0029 (aprobado): la raíz registra el publicador.
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: `RoadNetwork` y su lector (`IRoadNetworkReader`: nodos, tramos, ejes en `Mm2`, tramos cerca de un rectángulo) existen en `src/Simulation/Roads/`; `src/Simulation/Publication/` no tiene nada de caminos. La red entra en la raíz con montaje 019.

## Criterios de aceptación
- [ ] CA-H013-1: tras un paso que cambia la red, la publicación lleva una red nueva, inmutable, con sus nodos, tramos (eje en `Mm2`, ancho, tipo, estado) y lo que la red guarde de sus piezas (polígonos de tramos y uniones, ADR-0016 D4); sin cambios, la publicación reutiliza la misma referencia.
- [ ] CA-H013-2: la red publicada ofrece las mismas consultas de lectura que `IRoadNetworkReader` (nodo, tramo, eje, tramos cerca de un rectángulo) y da los mismos resultados que la red del estado en ese paso (test con una red de varios caminos y uniones).
- [ ] CA-H013-3: el hash de un día es el mismo con y sin el publicador; la red publicada no se guarda ni se registra.
- [ ] CA-H013-4: el tipo publicado vive en `TheGrass.Simulation.Publication`, para que `Presentation` y `Game` lo lean sin ampliar la prueba de arquitectura.

`[PREGUNTA: aplicada la recomendada: si la red aún no guarda los polígonos de las uniones, se publica lo que guarda y los polígonos entran con la historia de caminos que los calcule; no se calculan aquí]`

## Archivos
- src/Simulation/Publication/PublishedRoadNetwork.cs (nuevo)
- src/Simulation/Roads/RoadNetworkPublisher.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs (lo crea montaje 019; aquí se registra el publicador)
- tests/Simulation.Tests/Roads/RoadNetworkPublisherTests.cs (nuevo)

## Fuera de alcance
La tabla de caras con canal (acequias); la columna de la región de la herramienta (014); dibujar los caminos.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: montaje 019 (caminos en la raíz).
- Desbloquea: 015, y el dibujo de los caminos construidos (sin historia: ver la épica).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
