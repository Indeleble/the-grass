# Historia 047: El índice de la red no copia los ejes ni mira todo el rectángulo

> **Épica**: caminos (`production/epics/caminos.md`) · **MVP**: no (coste; nada visible cambia)
> **Arreglo de**: TD-166 y TD-167 (geometria-compartida 017)
> **Estado**: Lista (calidad-de-codigo 024a)
> **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: disparador cumplido (la red de caminos como estado ya existe). `NetworkChunkIndex` prueba, por cada cuerda del eje, todos los trozos del rectángulo que la envuelve, y guarda una copia del eje que `RoadNetwork` ya tiene en su columna de ejes.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada; sin comportamiento nuevo) · **ADR**: ADR-0015 D1 y ADR-0016 D10 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H047-1: para cada cuerda, el índice solo prueba los trozos cercanos a ella fila a fila (o columna a columna), no todo el rectángulo. Con una diagonal de esquina a esquina en un mapa de N × N trozos, los trozos probados no pasan de 4 × (N + N); se observa con un contador interno.
- [ ] CA-H047-2: los trozos que resultan son los mismos que hoy, también con cuerdas por bordes y esquinas: test con semilla fija que compara con la comprobación de todo el rectángulo, escrita en el test.
- [ ] CA-H047-3: `Add` y `Replace` guardan la memoria del eje recibido, sin copiarla; su documentación dice que quien la entrega no la cambia después. `ChangingTheBufferThatWasAdded_DoesNotChangeTheIndex` se sustituye por el test de este criterio (cambio de contrato buscado: `RoadNetwork` nunca modifica un eje guardado).
- [ ] CA-H047-4: sin cambio de estado: SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-02, con la ruta que deja la 024a), 1 de producción (`src/Simulation/`):
- Roads/NetworkChunkIndex.cs

`Roads/RoadNetwork.cs` y `Roads/RoadNetwork.Saving.cs` ya entregan un eje propio que no cambian: no se tocan.

## Fuera de alcance
La memoria que reserva `CandidatesNear` (TD-165, cerrada: ningún código del juego la llama).

## Dependencias
Depende de: calidad-de-codigo 024a (mueve el archivo de `Geometry/` a `Roads/`).
Desbloquea: nada.

## Evidencias
**Exigido**: los tests de CA-H047-1 a 3 y el hash.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
