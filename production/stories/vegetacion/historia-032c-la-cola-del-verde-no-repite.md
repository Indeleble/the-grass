# Historia 032c: La carga inicial del verde sube una sola vez

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1012-veg032
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
Historia de arreglo: hallazgo 2 de `production/informes/revisiones/previa-r1012-veg032.md`. La construcción del terreno (032) ya pinta todo el verde de la réplica, pero la cola de la 031 había marcado todos los trozos con la instantánea completa y los volvía a subir (unos 489 fotogramas a 4 km).

**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado), D3
**Ensamblado**: Presentation

## Criterios de aceptación
- [x] Tras construir el terreno con la instantánea completa, la cola del verde no tiene trabajo pendiente ni sube nada. — `Frame_WithTheWholeSnapshot_LeavesNoGrassWaiting`, `Frame_BeforeTheTerrainIsBuilt_UploadsNoGreenery`
- [x] Un trozo que cambia después de construir sí sube, con las dos hierbas. — `Frame_AGrassChunkThatChangesAfterTheBuild_GoesUp`
- [x] El relieve sigue subiendo en su fotograma aunque haya verde esperando. — `Frame_AReliefChunkWithGreenStillPending_GoesUpInTheSameFrame`

## Fuera de alcance
- Dar la fuente de verdor al juego y medir la subida: 032b. La vista que reciba `ValleyConsumers.Greenery` tiene que recibir también `TerrainBuildSource.Greenery`, o el verde inicial no se pinta.

## Archivos
- src/Presentation/View/GreeneryFeed.cs (`Clear`)
- src/Presentation/View/ValleyTerrainFeed.cs
- Test: tests/Presentation.Tests/View/GreeneryFeedTests.cs

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~GreeneryFeedTests" -m:1` (commit `9a089f3f8`): 3 de 16 fallan por aserción. Entre ellas:

```
Frame_WithTheWholeSnapshot_LeavesNoGrassWaiting
   Assert.Equal() Failure: Collections differ
   Expected: ["snapshot", "terrain 0"]
   Actual:   ["snapshot", "terrain 0", "greenery 4"]
```

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3207 pasan; Simulation 11005 pasan y 1 omitido; 0 fallan. Build sin warnings y `dotnet format --verify-no-changes` limpio. Sin cambios en `src/Simulation`, `src/Content` ni `data/`: sin lentas, hash ni soak.

## Revisión de código
Autorrevisión de `1b1ec3b7d` (2026-12-27); falta el repaso del revisor independiente.
- `Clear` sigue la forma de `TerrainUploadPump.Clear` (planificador nuevo). Reserva memoria una vez, al construir, no por fotograma.
- No se pierde ningún cambio: aplicar la publicación, construir y vaciar van en la misma llamada de `Frame`.
- La suscripción sigue antes de la instantánea; el comentario dice ahora por qué.

## Dependencias
- Depende de: 031, 032.
- Desbloquea: 032b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo; la hierba en grava se revisa aparte (032b queda abierta)
