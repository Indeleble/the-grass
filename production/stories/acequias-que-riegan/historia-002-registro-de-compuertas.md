# Historia 002: Registro de compuertas

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Lista (tras integrar r1238-031-032)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: la compuerta no existe como cosa de la partida: solo hay un número de apertura en la fila de la cara. Hace falta saber qué compuertas hay, de qué acequia son y cómo están.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6 y F2.
**Pruebas**: CA-11 (nace abierta a través y cerrada en el borde), CA-37 (no ocupa celda) y la mitad de estado de CA-35.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D6 y notas de S-7e y del 2026-12-31), ADR-0008, ADR-0017; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `FaceChannelRow` ya guarda `OpeningPermille` y entra en el hash, pero no dice que haya una compuerta ni guarda el hondo elegido, del que sale la altura de la hoja.
- Una compuerta de borde va en una cara **sin** canal: no puede ser una fila de la rejilla, porque bloquearía la columna y contaría como canal de la acequia.
- `Ditches` y `Ditches.Saving.cs` son el modelo de registro con guardado y hash.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Una compuerta puesta a través nace abierta; una de borde, cerrada (CA-11).
- [ ] Cada compuerta guarda su cara, su acequia, si es de borde y su apertura (cerrada, media o abierta). Hay como mucho una por cara.
- [ ] No ocupa celda ni cambia la rejilla de ocupación (CA-37).
- [ ] Al quitar las compuertas de una acequia se van todas las suyas y ninguna otra (la mitad de estado de CA-35).
- [ ] Guardar y cargar deja las mismas compuertas y el mismo hash. La carga rechaza dos compuertas en una cara, una de borde sobre una cara con canal, una a través de una cara sin él y una cuya acequia no existe.
- [ ] Cada compuerta tiene un id propio, que no se reutiliza al quitarla: es con lo que la nombran la 006 y la 043. El guardado y el hash van en orden de id.
- [ ] La carga rechaza también una compuerta a través cuya apertura no cuadra con la de la fila de su cara (cerrada, 0; abierta, 1000): el dato está en los dos sitios, como las bocas de la 040 de obras.

## Archivos
Producción: 4 (≤ 5).
- `src/Simulation/HydraulicWorks/Gate.cs` (nuevo)
- `src/Simulation/HydraulicWorks/Gates.cs` (nuevo)
- `src/Simulation/HydraulicWorks/Gates.Saving.cs` (nuevo)
- `src/Simulation/HydraulicWorks/IGateReader.cs` (nuevo)
Tests: `tests/Simulation.Tests/HydraulicWorks/GatesTests.cs` y `GatesSavingTests.cs`.

## Fuera de alcance
- Montarlo en la partida: [007](historia-007-cableado-de-las-compuertas.md). El agua: [003](historia-003-compuerta-de-borde-en-el-agua.md) y [010](historia-010-compuerta-a-media-en-la-gemela.md). Las órdenes: [005](historia-005-poner-compuertas-con-la-orden-de-construir.md) y [006](historia-006-cambiar-la-apertura.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: el hash sale en orden de id, como en las acequias]`. La ficha pedía que no dependiera del orden de colocación, y eso no cabe con un id por compuerta. El orden de las órdenes ya es fijo (ADR-0003).

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada en la partida hasta que lo monte la 007.

## Dependencias
- **Depende de**: ninguna.
- Al cargar necesita ya restauradas las acequias y la rejilla: su comprobación va en `RebuildDerived`, como en `Ditches.Saving.cs`, y la 007 la monta detrás de las acequias.
- **Desbloquea**: 004, 005, 006 y 007.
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
