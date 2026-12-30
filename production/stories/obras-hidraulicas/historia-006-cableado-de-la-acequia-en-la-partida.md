# Historia 006: Cableado: la acequia montada en la partida (raíz, hash, guardado y soak corto)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), práctica 4 de épica (cableado pronto)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1115-acequia-partida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1109: `SessionLoad.cs`, de la revisión de la 004)

## Contexto
**Origen**: práctica 4 de épica: en el primer tercio de la épica, una historia de cableado mínimo (registro en la raíz, SimCli y soak corto con semilla fija). Con ella, un comando de acequia en una partida real pone sus caras en la rejilla y el agua las recibe por el puerto (002), aunque todavía no corra por ellas (009).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2; caso límite 13 (guardado y carga).
**Pruebas**: CA-02 y CA-24 (parte de la acequia), en la partida.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0029 (aprobado), raíz de composición; ADR-0020 (aprobado), D2; ADR-0012 (aprobado); ADR-0002 (aprobado).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `GameSession` monta los módulos (`src/Simulation/Session/GameSession.cs:94-95`: terraformación y caminos); `SessionCommands` registra codecs, emisores y tipos de comando (`SessionCommands.cs:44`, `:53`, `:73`).
- SimCli (`tools/SimCli/SimCliOptions.cs`) no tiene opciones para poner obras: solo semilla, días, datos, hash por paso, por sistema y sin río.

## Criterios de aceptación
- [x] `SessionDitches.Mount` monta el registro (004) en los estados de la partida (hash y guardado) y el manejador (005) con los lectores de la rejilla, los caminos y los encargos; `SessionCommands` registra el comando y su codec. — `SessionDitchesTests.Build_InAGame_RegistersTheDitchAndDigsItsFaces` y las dos listas de `GameSessionTests`.
- [x] En el valle de la semilla 1, una acequia estrecha de 30 m que arranca en una celda del río: en el paso siguiente sus caras tienen fila en la rejilla y la entrada del agua lleva sus `ChannelEdits` (CA-02); las cotas no cambian (CA-01). — `SessionDitchesValleyTests` (lenta).
- [x] Guardar y cargar con esa acequia da el mismo hash y la cadena reconstruida cuadra con la rejilla (CA-24, parte de la acequia). — `SessionDitchesValleyTests` y `SessionDitchesTests.SavedWithADitch_AndLoadedByTheRoot_GivesTheSameHashAndChain`.
- [x] `SessionLoad.Register` registra la tabla `ditch_types`. Con el montaje hecho y sin esa línea, la carga daba `MissingContent` (ver Evidencias).
- [x] Un canal de la rejilla que no es de ninguna acequia es un guardado corrupto `[PREGUNTA: aplicada la recomendada: sí, en la partida; la rejilla suelta los sigue admitiendo]`. Lo comprueba `Ditches.RebuildDerived`. — `SessionDitchesTests.Load_WithACanalOfNoDitch_IsRefusedAsDamaged`.
- [x] Sin acequias, los demás sistemas no cambian de hash y el total pasa a `53c88b320adbd892` (día 1, 12:00) y `0c6d60f624eafa2c` (24:00). El total cambia porque todo estado montado entra en él aunque esté vacío (ADR-0002 D11) y ahora hay uno más (`ditches`). Comprobado con SimCli antes y después (ver Evidencias). El soak corto no se ha pasado: divergiría de `baseline-s1-d10.json` en todos los puntos por esa sección; la principal renueva las líneas base con el OK del usuario.

## Archivos
Producción: 6 (uno más del tope de 5 de la ficha, dentro de los 6 de `CLAUDE.md`).
- src/Simulation/Session/SessionDitches.cs (nuevo)
- src/Simulation/Session/SessionWorldSystems.cs (monta las acequias tras los caminos; no estaba previsto)
- src/Simulation/Session/GameSession.cs (el manejador)
- src/Simulation/Session/SessionCommands.cs (codec y tipo)
- src/Simulation/Session/SessionLoad.cs (registro de `ditch_types`)
- src/Simulation/HydraulicWorks/Ditches.Saving.cs (canales sin acequia; no estaba previsto)
Tests: `Session/SessionDitchesTests.cs` y `Session/SessionDitchesValleyTests.cs` (nuevos), `Session/GameSessionTests.cs` (listas de órdenes y de estados) y `HydraulicWorks/DitchesTests.cs` (`RoundTrip_GivesTheSameHash` dejaba en la rejilla compartida un canal ajeno al guardado).

## Fuera de alcance
- Que el agua corra por la acequia (009) y la GPU (011, 012): en el juego la GPU rechaza los canales hasta la 012 (ver 002), así que esta historia no se prueba en Godot.

## Deuda
- `comprobar-deuda.ps1 -Archivos`: exactas TD-437, TD-439, TD-440, TD-445, TD-447 y TD-525. Ningún disparador se cumple con esta historia (437 y 445 esperan una decisión del usuario).

## Qué cambia en el hash, la huella y el soak
Sin acequias, solo el total, por la sección vacía `ditches`: día 1 12:00 pasa de `b51f042d117a7f13` a `53c88b320adbd892`, y 24:00 de `6afe0a3b8f8d1725` a `0c6d60f624eafa2c`. Con acequias, el hash incluye el registro y las filas de caras.

## Dependencias
- Depende de: 002, 005.
- **`GameSession.cs` lo reclama r323-montaje-019c-1a (aparcada)**: la principal decide si se cede o si esta historia espera a que se integre.
- Desbloquea: 009 (la prueba en el valle), 013.
- En serie con: cualquier historia que toque `GameSession.cs` o `SessionCommands.cs`.

## Evidencias
**Tipo**: Integración · **Exigido**: tests en verde; el test antes que la implementación; soak corto o su anotación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~SessionDitches|FullyQualifiedName~Build_RegistersTheStatesByTheirWrappers"`):

```
SessionDitchesTests.Build_InAGame_RegistersTheDitchAndDigsItsFaces          System.ArgumentException : Command type 'BuildDitchCommand' is not registered.
SessionDitchesTests.SavedWithADitch_AndLoadedByTheRoot_GivesTheSameHashAndChain   (la misma)
SessionDitchesTests.Load_WithACanalOfNoDitch_IsRefusedAsDamaged             (la misma)
SessionDitchesValleyTests.ADitchFromTheRiver_IsOnTheGridInTheNextStepAndSurvivesASave (la misma)
GameSessionTests.Build_RegistersTheStatesByTheirWrappersAndSavesAtStepZero  Expected: "ditches"  Actual: "game.status"
```
Fallo intermedio, con el montaje hecho y sin registrar `ditch_types`: `Load_WithACanalOfNoDitch_IsRefusedAsDamaged` daba `Expected: Damaged  Actual: MissingContent`.

**Verde final** (2026-12-29):
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: 3677 + 11534 pasan, 0 fallan, 1 omitida.
- Lentas de `Session` y `HydraulicWorks` en Release: 38 pasan, 0 fallan. Las de `SimCli` quedan para la batería de la principal.
- SimCli `--seed 1 --days 1 --per-system`, antes y después: solo se añade `system ditches 6c1cff0459c8bb10` y cambia el total.

## Revisión de código
**Independiente** (r1117-revision-partida, solo lectura, 2026-12-29, diff hasta `ba29231e3`; `production/informes/revisiones/previa-r1115-acequia-partida.md`): sin hallazgos en `src/`; 2 menores, solo de tests. Deuda solucionable pendiente: 0.
1. Ningún test seguía jugando tras cargar una partida con acequia (CA-24, ADR-0002 D11). **Arreglado:** `SavedWithADitch_AndLoadedByTheRoot_GivesTheSameHashAndChain` da 3 pasos a las dos partidas y vuelve a comparar el total.
2. El test del valle ordenaba la acequia en el primer paso, que ya envía todos los canales al agua. **Arreglado:** la partida da un paso antes de la orden.

Los dos tests pasan a la primera (4 de 4 con `SessionDitches`, en Release): no había defecto de código. Falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
