# Historia 014: La columna completa de los trozos de la herramienta abierta

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
> **Estado anterior**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114. El coste de un camino (movimiento de tierras por estrato) necesita la columna de los trozos que toca el plano; la vista solo la tiene si se publica.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4 y 5 (coste y balance de tierra por sustrato)
**Requisitos**: TR-trazado-010
**ADR**: ADR-0010 (aprobado) D8 y nota del 2026-12-02: `ViewInterest` lleva la región de interés de la herramienta abierta y la columna completa se publica solo para esos trozos; no es estado; ADR-0016 (aprobado) D8.
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: `ViewInterest.ToolRegionChunks` existe (`src/Simulation/Publication/ViewInterest.cs`) pero nadie lo lee: la columna de esos trozos no se publica.

**Hallazgo de /dev-story (2026-12-15, r186-columna)**: con las rutas de esta ficha no se puede cumplir. Comprobado contra main:
- `PublishContext` (`IStatePublisher.cs`) no lleva el `ViewInterest`; `PublisherRegistry.Write` lo lee pero no se lo pasa a los publicadores. `TerrainPublisher` no puede saber la región.
- `PublicationWriter.AddChunk` descarta los trozos con `StateOnly` (publicación en pausa, `PublishBetweenSteps`), así que CA-H014-3 (región nueva publicada en pausa sin ejecutar paso) exige un camino de escritura de trozos de región en ese modo, y que `PublicationPool`/`StepPublication` los entreguen aunque no sean de un paso.
- Faltan por reclamar: `src/Simulation/Publication/IStatePublisher.cs`, `PublisherRegistry.cs`, `PublicationWriter.cs` y probablemente `PublicationPool.cs`/`StepPublication.cs`. Con `ColumnChunkSet.cs` y `TerrainPublisher.cs` son 6-7 archivos de `src/`: hay que decidir si cabe o se parte (014a: la región llega al publicador y el modo en pausa; 014b: la columna).
- Formato de la columna `[PREGUNTA]`: los trozos son de 256 valores fijos y la pila de rellenos es de largo variable. Propuesta: capas por trozo para capa superior (sustrato, grosor), fondo (sustrato, cota) y número de rellenos, más una capa de relleno por profundidad (`ColumnFill` unmanaged: sustrato, grosor, `HasSoil`), publicando tantas profundidades como el máximo del trozo. Falta confirmar los ids de capa (la vista los fija en `TerrainViewLayers`, fuera de las rutas).

## Criterios de aceptación
- [ ] CA-H014-1: GIVEN una vista que declara los trozos 3 y 4 como región de la herramienta WHEN termina un paso THEN la publicación lleva la columna completa de esos dos trozos y de ningún otro.
- [ ] CA-H014-2: si la columna de un trozo de la región no cambió desde la última publicación, se reutiliza (por versión de trozo, ADR-0010 forma C); si la región se vacía, se deja de publicar.
- [ ] CA-H014-3: una región nueva se publica en el paso siguiente; en pausa, con la publicación de estar en su paso (`StandAt`), sin ejecutar ningún paso.
- [ ] CA-H014-4: el hash es el mismo con y sin región; la región no se guarda ni se registra.

## Archivos
- src/Simulation/Publication/ColumnChunkSet.cs (nuevo) `[PREGUNTA: aplicada la recomendada: el nombre y el sitio los ajusta /dev-story al tipo de capa por trozo que ya exista]`
- src/Simulation/World/Terrain/TerrainPublisher.cs (existe)
- tests/Simulation.Tests/Publication/ToolRegionColumnTests.cs (nuevo)

## Fuera de alcance
Calcular la región (lo hace la herramienta en 015, a partir del plano y un margen).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: los de sus dos mitades: `d8274d36` (014a, faltaban `ToolRegionChunks` y `AddRegionChunk`) y `571c7c7c` (014b, faltaban las capas de columna y `ColumnFill`). · **Verde final**: implementada por 014a (`db3aadb2`) y 014b (`04878960`), integradas en `3a506c71`; batería completa del 2026-12-16 sobre `b12ea44a`, PASS (Presentation 1439/1439, Simulation 8893/8893; `production/informes/baterias/2026-12-16-bateria.md`).

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ficha índice; el código es el de [014a](historia-014a-la-region-llega-al-publicador.md) y [014b](historia-014b-columna-por-trozo-de-la-region.md)
Revisión del módulo en una pasada (r203), tras el filtro sin modelo. 014a: APPROVED. 014b: APPROVED WITH SUGGESTIONS; la única sugerencia (columna no reenviada al reabrir la herramienta entre dos publicaciones) está escrita en la 014b con su disparador.

## Dependencias
- Depende de: nada pendiente (publicación del terreno, render 001, hecha).
- Desbloquea: 015.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
