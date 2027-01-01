# Historia 046: Sombras y suelo más baratos en la GPU

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Visual (rendimiento) · **Estimación**: S
> **Rama**: sesion/r1123-gpu-barato · **Última actualización**: 2026-12-29
> **Origen**: S4 y C1 de [optimización de GPU](../../../docs/30-investigacion/optimizacion-gpu-2026-12-29.md) y su [medida M0](../../informes/evidencias/optimizacion-gpu/medida-m0-2026-12-29.md)
> **Especificación**: `docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md` (aprobada) · **ADR**: ADR-0017 (aprobado), D11 y nota del 2026-12-29; ADR-0019 (aprobado), D5 (4 cascadas); ADR-0007 (aprobado), D11 (datos de presentación)
> **Ensamblados**: Content, Game

## Criterios de aceptación
- [x] **CA-H046-1** (S4, decisión del usuario del 2026-12-29). El número de cascadas (1, 2 o 4) y el lado del atlas (1024 a 8192, potencia de dos) de las sombras del sol se leen de `data/game/terrain_view/`. El juego trae 4 y 2048. Un valor que falta o que el motor no conoce se rechaza nombrándolo; un archivo de la versión 5 se migra; el hash del contenido no cambia.
- [x] **CA-H046-2** (C1). Con una sola textura blanca, el sombreador del terreno no acumula los materiales de Terrain3D. Cambian como mucho 6 píxeles de dos millones, en 1 nivel `[PREGUNTA: aplicada la recomendada: se acepta]`.
- [x] **CA-H046-3** (C1 es temporal). Un test falla si el suelo recibe otra textura mientras el atajo sigue puesto, y dice qué quitar.
- [x] **CA-H046-4**. Peor vista del valle ≤ 1,5 ms de GPU, con el medidor de M0.
- [ ] Capturas revisadas por el usuario (ver «Qué mirar»).

## C1 es temporal: cuándo se quita
Al llegar la primera textura real del suelo (texturas por sustrato). Ese día falla `PlainGroundTests` y hay que:
1. quitar `#define PLAIN_GROUND` de `terrain_surface.gdshader` y la rama que abre en `fragment()`;
2. borrar `PlainGroundTests.cs`;
3. volver a medir: regresan, como poco, los 0,25–0,42 ms que ahorra.

Las texturas por sustrato no tienen todavía historia ni fila en ninguna épica; el test no depende de ello.

## Archivos (6 de producción)
- `data/game/terrain_view/terrain_view.jsonc` y `terrain_view.schema.json` (versión 6)
- `src/Content/TerrainViewBinding.cs`
- `src/Game/Valley/ValleyView.cs`
- `src/Game/Terrain/terrain_surface.gdshader`
- `src/Game/Terrain/Terrain3DView.cs` (solo un comentario)

## Fuera de alcance
- Distancia de sombra ligada a la cámara: LE3 de `luz-y-entorno`. Sigue en los 100 m del motor.
- S1 (rayo barato en las sombras): aparcada por M0. Sombras sin cascadas del terreno: spike SH.

## Evidencias
**Fallo inicial** (`test(render-046)`, con las firmas ya compilando): 16 de 132 tests de `TerrainView` y 1 de 10 de `PlainGround`.
- `BaseData_TerrainView_HasFourCascadesInAnAtlasOf2048`: `Expected: SunShadowView { Cascades = 4, AtlasSidePx = 2048 }`, `Actual: SunShadowView { Cascades = 0, AtlasSidePx = 0 }`.
- `Load_SunShadowTheEngineDoesNotKnow_IsRejectedNamingIt`: `Assert.Throws() Failure: No exception was thrown`.
- `TheShaderOfTheGround_SkipsTheMaterialsWhileTheTextureIsPlain`: `Assert.Matches() Failure: Pattern not found in value`.

**Verde final** (2026-12-29): `dotnet build TheGrass.sln -m:1` sin warnings y `dotnet format --verify-no-changes` limpio. Rápidas: 11577 de simulación pasan (1 omitida) y 3687 de presentación. Lentas de `Content` en Release: 381 pasan.

**Medida** (ms de GPU del fotograma menos el vacío; mediana de 3 pasadas de 120 fotogramas; 1920 × 1080, sin vsync, RTX 4070 portátil, sin otra compilación). «Antes» es el mismo juego con el atlas a 4096 y sin `PLAIN_GROUND`.

| Vista | Antes | Solo S4 | Solo C1 | **Después** |
|---|---|---|---|---|
| 150 m sin zanjas | 1,283 | 1,257 | 0,932 | **0,903** |
| 150 m con zanjas | 1,412 | 1,316 | 0,989 | **0,948** |
| Junto al cruce | 1,837 | 1,387 | 1,572 | **1,037** |
| Rasante | 1,568 | 1,273 | 1,326 | **1,029** |
| Río a 30 m | 1,303 | 1,118 | 0,984 | **0,851** |

Sin acequias. Al repetir «después», la diferencia es de 0,01 ms como mucho. Datos y medidor (nodo temporal, ya retirado): `production/informes/evidencias/optimizacion-gpu/datos-046-2026-12-29.txt` y `medidor-046.cs.txt`.

**Imagen, antes y después** (píxeles que cambian más de 8 niveles; todos vienen de S4):

| Sol | 150 m (las dos) | Junto al cruce | Rasante | Río a 30 m |
|---|---|---|---|---|
| 29° (el del juego) | 0 | 0,32 % | 0,003 % | 0 |
| 5° | 0 | 0,59 % | 0,02 % | 0,87 % |

C1 sola cambia entre 1 y 6 píxeles, en 1 nivel, en las diez comparaciones. Lo que dibuja el juego al arrancar es idéntico (0 píxeles) a 4 cascadas y 2048 puestos a mano: los datos llegan al motor.

### Qué mirar
- [046-antes-despues.png](../../informes/evidencias/optimizacion-gpu/046-antes-despues.png) (izquierda antes, derecha después): junto al cruce y rasante con el sol del juego; junto al cruce y río con el sol a 5°.
- [046-rio-sol-5-detalle.png](../../informes/evidencias/optimizacion-gpu/046-rio-sol-5-detalle.png): con el sol a 5°, la sombra de la orilla sobre el río sale más blanda y algo más estrecha. Hoy el sol del juego está fijo a 29° y ahí el río no cambia; importará cuando el sol se mueva (LE3).

## Decisiones propias
- Los dos valores van en `terrain_view` y no en una tabla de luz nueva, que pediría más archivos. Cuando `luz-y-entorno` tenga la suya (LE3), pueden mudarse. `[PREGUNTA: aplicada la recomendada]`
- El atajo se elige con `#define` y conserva el código de Terrain3D: quitarlo es borrar, no reescribir.

## Deuda
`comprobar-deuda.ps1`: ninguna EXACTA. Sin deuda nueva; lo temporal de C1 lo vigila `PlainGroundTests`.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación. Sin lentas de `SimCli` ni `Session`, según `.claude/rules/sesiones.md`.

## Revisión de código
Pendiente: la hace la principal antes de integrar. La sesión iba sin subagentes, así que tampoco ha pasado `godot-shaders-specialist`, que las reglas piden para sombreadores.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Capturas hechas con el medidor; falta el usuario.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas; decisiones menores sin recopilar
