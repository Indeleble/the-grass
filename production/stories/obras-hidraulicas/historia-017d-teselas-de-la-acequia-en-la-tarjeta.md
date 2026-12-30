# Historia 017d: Las teselas de la acequia llegan a la tarjeta

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1130-teselas-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: ninguna propia: es el paso previo a CA-41.
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game

### Qué hay hoy (leído en el código, `5ab0ee280`)
- `DugTileTextures` ya hace todo lo necesario, pero con los nombres `dug_*` fijos. `ITerrainView` es un único `IDugFieldTarget` y `Terrain3DView.ShareDug` copia esos uniformes a la lámina.

## Criterios de aceptación
- [x] La vista ofrece un segundo destino de teselas, el de las acequias, con sus propias capas, topes y uniformes `ditch_*`. El doble de `TerrainUploaderTests` se amplía. — `ITerrainView.Ditches`, `TerrainBuildSource.Ditches`; `TerrainBuildSourceTests.ADitchSource_…` y `ASourceWithDitches_…`; prueba en Godot.
- [x] Los uniformes de la acequia se pueden dar a otro material, como `ShareDug`: los pide la cinta de agua (017h). — `ShareDitches`; prueba en Godot.
- [x] Sin acequias, el juego se ve igual: 0 píxeles distintos en `DugTrial`. — 11 capturas idénticas byte a byte.
- [x] Al reconstruir el terreno, las texturas viejas se liberan (`Dispose`). — `Terrain3DView.Build`; sin test (no hay motor en los tests) y sin medir la memoria liberada.
- [x] Si las teselas no caben, el aviso las nombra como `ditch` y no quita sitio a las zanjas. — prueba en Godot con tope 1: `ditch field: 1 tiles did not fit…` y la tesela de zanja entra.

## Archivos
Producción: 5 (≤ 5).
- src/Game/Terrain/DugTileTextures.cs (prefijo de los uniformes)
- src/Game/Terrain/Terrain3DView.Tiles.cs (nuevo: las teselas, sacadas en un refactor)
- src/Game/Terrain/TerrainBuildSource.cs
- src/Game/Terrain/ITerrainView.cs
- src/Game/Terrain/Terrain3DView.cs (de 455 a 406 líneas)

## Fuera de alcance
- Leer los uniformes en el sombreador (017e).

## Dependencias
- Depende de: 017b y 017c.
- Desbloquea: 017e y 017h.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: tests en verde y capturas iguales.
**Fallo inicial**: `dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~Presentation.Tests.Terrain"`, con firmas:
- `ADitchSource_TakesTheFieldAndTheCapsFromTheDataOfTheDitches`: `System.NotImplementedException` en `TerrainDitchSource.From`. 30 pasan, 1 falla.
**Verde final** (2026-12-29):
- `dotnet build TheGrass.sln -m:1`: 0 avisos; `dotnet format --verify-no-changes` sin cambios.
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: 3.732 de Presentation y 11.634 de Simulation (1 omitido), 0 fallos. Sin lentas: solo cambia `src/Game`, que ninguna cubre.
**Capturas** (2026-12-29): `DugTrial -- --dug-shots`, antes y después: las 11 vistas idénticas byte a byte. No se guardan.
**Prueba en Godot** (2026-12-29, con `DugTrial` cambiado y sin commit): construir dos veces con los datos de las acequias, `ShareDitches` a un material con los 9 uniformes, error con un uniforme que no existe, escribir, rechazar y quitar teselas; sin errores del motor. Hecha antes de quitar un `using`.

**Desviaciones y decisiones propias**:
- El destino es una propiedad, `Ditches`, que sigue a la vista tras reconstruir. `[PREGUNTA: aplicada la recomendada]`
- `ShareDug` ya no lee los valores del material del terreno: los da el propio campo, igual que `ShareDitches` (el terreno aún no declara los `ditch_*`, hasta 017e).
- Las acequias no tienen color propio; llevan `ditch_ray_steps_max` y `ditch_ray_advance_max_m` para la 017e. `[PREGUNTA: aplicada la recomendada: la 017e usa el color de las zanjas]`
- Con los datos de la 017b, las 512 capas de 129 × 129 ocupan unos 68 MB en la tarjeta desde que se construye con acequias (nadie lo hace todavía). Lo mide la 017i; el tope está en `data/`.

## Revisión de código
Autorrevisión de la sesión sobre `main...HEAD` (con `tools/comprobar-antes-de-revisar.ps1`). No sustituye a la revisión antes de integrar; la rama es dibujo, así que puede hacerla la principal.
- Solo `src/Game`, presentación; sin valores de diseño nuevos en el código.
- Hallazgos abiertos: ninguno.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
