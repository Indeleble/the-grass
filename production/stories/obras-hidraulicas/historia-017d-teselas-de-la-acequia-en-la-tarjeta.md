# Historia 017d: Las teselas de la acequia llegan a la tarjeta

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso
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
- [ ] La vista ofrece un segundo destino de teselas, el de las acequias, con sus propias capas, topes y uniformes `ditch_*`. El doble de `TerrainUploaderTests` se amplía.
- [ ] Los uniformes de la acequia se pueden dar a otro material, como `ShareDug`: los pide la cinta de agua (017h).
- [ ] Sin acequias, el juego se ve igual: 0 píxeles distintos en `DugTrial`.
- [ ] Al reconstruir el terreno, las texturas viejas se liberan (`Dispose`).
- [ ] Si las teselas no caben, el aviso las nombra como `ditch` y no quita sitio a las zanjas.

## Archivos
Producción: 4 (≤ 5).
- src/Game/Terrain/DugTileTextures.cs (prefijo de los uniformes)
- src/Game/Terrain/TerrainBuildSource.cs
- src/Game/Terrain/ITerrainView.cs
- src/Game/Terrain/Terrain3DView.cs (455 líneas: si crece, se saca lo de teselas en un commit de refactor)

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
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
