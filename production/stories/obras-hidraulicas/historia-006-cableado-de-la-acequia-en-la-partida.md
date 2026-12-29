# Historia 006: Cableado: la acequia montada en la partida (raíz, hash, guardado y soak corto)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), práctica 4 de épica (cableado pronto)
> **Estado**: En curso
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
- [ ] `SessionDitches.Mount` (nuevo, como `SessionRoads`) monta el registro (004) en los estados de la partida (hash y guardado) y el manejador (005) con los lectores de la rejilla y de los caminos; `SessionCommands` registra el comando y su codec. Test antes (aserción que falla: en una partida de prueba, enviar `BuildDitchCommand` da «tipo de comando desconocido»).
- [ ] En el valle de la semilla 1, una acequia estrecha de unos 30 m que arranca en una celda del río: en el paso siguiente sus caras tienen fila en la rejilla y la entrada del agua lleva sus `ChannelEdits` (CA-02); las cotas no cambian (CA-01). Test de `Session` con `[Trait("Category", "Slow")]` si pasa de 10 s.
- [ ] Guardar y cargar con esa acequia da el mismo hash y la cadena reconstruida cuadra con la rejilla (CA-24, parte de la acequia).
- [ ] `SessionLoad.Register` registra la tabla `ditch_types`, junto a `road_types`: sin ella, toda partida con acequias se rechaza al cargar por contenido ausente. Test antes: el de guardar y cargar de arriba, por la carga completa de la partida, falla por ese motivo.
- [ ] Canales de la rejilla que no son de ninguna acequia: con las dos partes montadas, se decide si la carga los trata como guardado corrupto `[PREGUNTA: recomendada: sí, en la partida; la rejilla suelta los sigue admitiendo, porque así los ponen los tests del agua]`.
- [ ] Sin acequias, el hash no cambia: punto del día 1 12:00 (`b51f042d117a7f13`) y **soak corto** (`--seed 1 --days 10`) igual a la línea base, si ya existe `baseline-s1-d10.json`; si no, se anota y lo pasa la principal en la tanda `[PREGUNTA: aplicada la recomendada: SimCli no gana una opción para trazar acequias; la acequia se prueba con el test de `Session`, y el soak demuestra que sin acequias nada cambia]`.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Session/SessionDitches.cs (nuevo)
- src/Simulation/Session/GameSession.cs (una línea de montaje)
- src/Simulation/Session/SessionCommands.cs (codec y tipo)
- src/Simulation/Session/SessionLoad.cs (registro de `ditch_types`)
Tests: `tests/Simulation.Tests/Session/` (el del valle y el de ida y vuelta).

## Fuera de alcance
- Que el agua corra por la acequia (009) y la GPU (011, 012): en el juego la GPU rechaza los canales hasta la 012 (ver 002), así que esta historia no se prueba en Godot.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro archivos.

## Qué cambia en el hash, la huella y el soak
Sin acequias, nada (se comprueba con el punto del día 1 y el soak corto). Con acequias, el hash incluye el registro y las filas de caras.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
