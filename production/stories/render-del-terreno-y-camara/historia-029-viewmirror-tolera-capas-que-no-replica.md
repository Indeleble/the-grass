# Historia 029: `ViewMirror` tolera capas que no replica

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r242-render-029
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Era una propuesta suelta de la [019a](historia-019a-valle-en-pantalla.md). En cuanto se abre una región de herramienta o de ficha, la misma publicación que lee el valle trae trozos de capas que su réplica no tiene (columna, ocupación, uso y barro), y hoy `ViewMirror.Apply` lanza con el primero.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), reglas 3 a 5
**Requisitos**: TR-render-002, TR-trazado-010
**ADR**: ADR-0010 (estado: aprobado), D4; ADR-0011 (estado: aprobado)
**Versión del ADR**: ADR-0010 2026-12-01 · ADR-0011 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-17)**: `ViewMirror.cs:55-58` lanza `InvalidOperationException` con un trozo de una capa que no está en `_layers`; su resumen XML (`:25`) lo promete. `ChunkVersion` (`:49`) lanza al preguntar por una capa que no replica, y eso no cambia.

## Criterios de aceptación
- [x] CA-H029-1: dada una réplica de `Relief` y `Substrate` y una publicación con trozos de esas dos y de una tercera capa, `Apply` copia las dos y no lanza. — `TheReplicatedLayersAreCopiedBesideOneThatIsNotReplicated`
- [x] CA-H029-2: `ChunkApplied` no se levanta para la capa que no se replica. — `ALayerThatIsNotReplicatedRaisesNoChunkApplied`
- [x] CA-H029-3: lo mismo si la capa ajena viene dentro de un `FullSnapshot`, y `_originStep` queda igual que sin ella. — `AFullSnapshotSetsTheSameOriginWithOrWithoutALayerThatIsNotReplicated`
- [x] CA-H029-4: `ChunkVersion` de una capa que no se replica sigue lanzando `ArgumentOutOfRangeException`. — `TheVersionOfALayerThatIsNotReplicatedIsStillRejectedAfterItsChunksArrive`
- [x] CA-H029-5: el test actual que espera la excepción en `Apply`, si existe, se sustituye por CA-H029-1 en el commit de test. — `AChunkOfALayerThatIsNotReplicatedIsADefect` sustituido en fdf3ed3d

`[PREGUNTA: aplicada la recomendada: se ignora toda capa no replicada, sin lista de capas permitidas; un olvido al montar una réplica se sigue viendo, porque ChunkVersion lanza]`

## Archivos
- src/Presentation/View/ViewMirror.cs

1 archivo de producción. Test, que no cuenta: `tests/Presentation.Tests/View/ViewMirrorTests.cs`.

## Fuera de alcance
- Replicar ninguna capa nueva (herramientas 015b-3 y 021b-2).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ViewMirrorTests"`, con `ViewMirror.cs` sin tocar. 4 fallan, 15 pasan (el caso `withForeignLayer: False` es el control y pasa). Fallan en la aserción `Assert.Null(Record.Exception(() => mirror.Apply(...)))`:
- `TheReplicatedLayersAreCopiedBesideOneThatIsNotReplicated`
- `ALayerThatIsNotReplicatedRaisesNoChunkApplied`
- `AFullSnapshotSetsTheSameOriginWithOrWithoutALayerThatIsNotReplicated(withForeignLayer: True)`
- `TheVersionOfALayerThatIsNotReplicatedIsStillRejectedAfterItsChunksArrive`

```
Assert.Null() Failure: Value is not null
Expected: null
Actual:   System.InvalidOperationException: Layer 9 is published but not replicated.
```

**Verde final** (lo rellena /dev-story): con b591e3e0, `dotnet test tests/Presentation.Tests --filter "Category!=Slow"`: 1481 pasan, 0 fallan. `dotnet format TheGrass.sln --verify-no-changes` sobre los dos archivos: sin cambios. `tools/comprobar-premisas.ps1`: sin hallazgos. Sin soak: no cambia la simulación ni el hash. La batería completa queda para la principal.

## Dependencias
- Depende de: ninguna.
- Desbloquea: [023c](historia-023c-caminos-de-la-partida-en-el-valle.md) y, en herramientas-de-trazado, 015b-3, 018b-1 y 021a.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED · Archivos: `ViewMirror.cs`, `ViewMirrorTests.cs`
Una pasada, en la sesión r242. Sin cambios obligatorios ni sugerencias.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
