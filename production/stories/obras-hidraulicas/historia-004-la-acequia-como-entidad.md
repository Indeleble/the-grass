# Historia 004: La acequia como entidad: trazo, tipo, pendiente, hash, guardado y cadena reconstruida

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1109-acequia-entidad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1109)

## Contexto
**Origen**: ADR-0020 D2: la acequia guarda su **trazo canónico**, el tipo, la pendiente y las soleras fijadas; la cadena de caras **se deriva** y se comprueba al cargar contra la tabla de caras de la rejilla. Es el estado que la vista leerá para dibujar la zanja siguiendo la curva (013).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 1 (acequia), «Estados y transiciones» (en el MVP sin colonos, nace Operativa), caso límite 13.
**Pruebas**: CA-24 (la parte de la acequia; aperturas y tramos a medias, fuera), CA-42 (un solo trazo).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2 y pautas («reconstruido = incremental»); ADR-0006 (aprobado), tabla de entidades; ADR-0012 (aprobado), guardado por secciones; ADR-0002 (aprobado), hash; ADR-0016 (aprobado), D3 (trazo canónico).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- El trazo canónico es `Stroke` (`src/Simulation/Geometry/Stroke.cs:13`), el mismo de los caminos; su codificación para comandos está en `src/Simulation/Roads/BuildRoadCodecs.cs`.
- La red de caminos es el modelo de un registro con hash y guardado propios (`RoadNetwork.cs`, `RoadNetwork.Saving.cs`).
- `GridResolve.ResolveChannel` da la cadena; `ITerrainReader.TryGetChannel` lee la fila de cada cara.

## Criterios de aceptación
- [ ] `Ditches`: registro de acequias por id estable creciente, cada una con trazo canónico, tipo (ordinal de la tabla de 001), pendiente (`Ratio`) y lista de soleras fijadas (vacía en el MVP y no exigida: campo barato previsto para después de lo jugable mínimo, sin consumidor hoy), y estado `Operational` `[PREGUNTA: aplicada la recomendada: sin estado «En obra» en el MVP (obra al instante); el campo existe para cuando lleguen los colonos]`. Se escribe solo desde el manejador de la 005. Test antes (aserción que falla: tras añadir una acequia, `Count` es 0).
- [ ] Hash: el registro entra en el hash con su orden canónico (por id); dos registros con las mismas acequias añadidas en otro orden de llegada dentro del mismo paso dan el mismo hash.
- [ ] Guardado: sección propia (`ditches` `[PREGUNTA: aplicada la recomendada: nombre de sección en inglés; lo añade la principal al glosario]`); ida y vuelta con el mismo hash (CA-24, parte de la acequia).
- [ ] Al cargar, cada acequia vuelve a resolver su cadena con `GridResolve.ResolveChannel` y se compara con la tabla de caras: cada cara de la cadena tiene fila con el ancho del tipo y el largo `L_k`; si no, la carga falla como guardado corrupto con un diagnóstico en inglés que nombra la acequia y la cara. Test «reconstruido = incremental»: la cadena tras cargar es la misma que dio el manejador.
- [ ] Lector para los demás (`IDitchReader`: acequias por id, su trazo y su tipo) sin dar acceso de escritura.

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/HydraulicWorks/Ditches.cs (nuevo: registro, hash y lector)
- src/Simulation/HydraulicWorks/Ditches.Saving.cs (nuevo: sección y comprobación al cargar)
- src/Simulation/HydraulicWorks/IDitchReader.cs (nuevo)
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchesTests.cs` (nuevo). El montaje en la partida es de la 006.

## Fuera de alcance
- Demoler (CA-35) y estados de obra con colonos.
- Compuertas, conductos y su sitio en el guardado.

## Deuda
- `comprobar-deuda.ps1` en la fase 2 (archivos nuevos).

## Qué cambia en el hash, la huella y el soak
El hash de la partida cambia solo con acequias, y no se monta hasta la 006. Sin soak aquí.

## Dependencias
- Depende de: 001.
- Desbloquea: 005, 013.
- En paralelo con: 002, 003.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchesTests" -m:1`, con firmas vacías: 13 de 13 con error.

```
Add_OneDitch_CountsIt: Assert.Equal() Failure: Expected: 1, Actual: 0
Hash_SameDitchesSentInAnotherOrderWithinAStep_IsTheSame: Expected: 2, Actual: 0
Add_AChainWithAFault_ThrowsAndAddsNothing: Assert.Throws() Failure: No exception was thrown (ArgumentException)
RoundTrip_GivesTheSameHash, Load_*, Hash_ChangesWithADitch: System.NotImplementedException
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Con la 006.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
