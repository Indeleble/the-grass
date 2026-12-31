# Historia 003: La compuerta de borde deja salir el agua

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR2
> **Estado**: Lista (tras integrar r1238-031-032)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: es lo que permite regar a manta: abrir el lado de una acequia y que el agua salga al campo.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6 (compuerta de borde).
**Pruebas**: CA-64; CA-11 (cerrada no pasa agua).
**Requisitos**: TR-ohid-003, TR-agua-015.
**ADR**: ADR-0020 (nota del 2026-12-31); aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchOpenEnds` ya abre caras sin canal en los extremos, pero solo si el terreno de fuera está **por debajo** del fondo. En CA-64 el campo está más alto (9,80 frente a 9,50).
- `WaterChannelEdits` (en `WaterProcesses.cs`) es el único sitio por el que los canales llegan al agua, igual para la gemela y para la GPU. Una cara cerrada ya se entiende en los dos.
- `WaterChannelEdits` solo busca caras abiertas si ha cambiado un canal o una celda: el puerto tiene que decir también qué compuertas han cambiado, y todas al cargar.
- La cara abierta corta la orilla. Si su umbral fuera el fondo de la acequia con el campo más alto, el cálculo contaría como paso una altura de agua que está bajo tierra.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-64 en la gemela: solera a 9,50, orilla a 10,00, campo a 9,80. Compuerta abierta y agua a 9,90: sale agua y el balance es exacto. Con el agua a 9,70 no sale. Cerrada, no sale en ninguno de los dos casos.
- [ ] El umbral de la cara es el mayor entre el fondo de la acequia y el terreno del campo: con el agua a 9,90 pasan 0,10 m de altura, no 0,40.
- [ ] Con el campo por debajo del fondo, abierta da el mismo caudal que un extremo abierto.
- [ ] En una cara que ya estaría abierta por ser extremo o esquina manda la compuerta: cerrada, no sale.
- [ ] Abrir, cerrar y quitar valen desde el paso siguiente. Cambiar una compuerta solo envía al agua su cara. Tras una carga se envían todas las abiertas.
- [ ] La misma escena da en `GpuChannelRecords` una cara abierta normal, sin registro extendido, y ninguna excepción.

## Archivos
Producción: 3 (≤ 5).
- `src/Simulation/Water/IEdgeGates.cs` (nuevo)
- `src/Simulation/Water/DitchOpenEnds.cs`
- `src/Simulation/Water/WaterProcesses.cs`
Tests: `tests/Simulation.Tests/Water/EdgeGateTests.cs`, `WaterChannelEditsTests.cs` y `GpuChannelRecordsTests.cs` (caso nuevo). El puerto se prueba con un doble.

## Fuera de alcance
- Quién implementa el puerto en la partida: [007](historia-007-cableado-de-las-compuertas.md).
- La posición media de una compuerta de borde: [010](historia-010-compuerta-a-media-en-la-gemela.md).
- Ver el agua salir en la GPU dentro del juego: [016](historia-016-la-compuerta-se-ve-en-el-valle.md).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: el umbral es el mayor entre el fondo y el terreno del campo]`. La especificación dice «a la altura del fondo de la acequia», pero pensando en un campo más bajo.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada mientras no haya compuertas: sin ellas, las mismas ediciones de hoy (criterio implícito en los tests existentes).

## Dependencias
- **Depende de**: ninguna (el puerto va primero, con doble).
- **Desbloquea**: 007 y 009.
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
