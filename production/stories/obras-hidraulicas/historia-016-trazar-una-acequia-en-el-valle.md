# Historia 016: Trazar una acequia en el valle: dibujarla, confirmarla y que exista

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 31 y 32
> **Estado**: Partida (2026-12-31) en 016a a 016g; no se ejecuta
> **Capa**: Presentación
> **Tipo**: Visual
> **Última actualización**: 2026-12-31 (r1242: partida, con los archivos contados en `cbe7fc801`)

## Por qué se parte
Tocaba al menos 7 archivos. Al contar de nuevo salen además tres cosas que la ficha no veía:
- **El eslabón de las publicaciones.** Cada herramienta con plano recibe las publicaciones y declara su región a través de una clase propia (`TerrainToolFeed`). La de acequias no existe; sin ella el plano nunca se evalúa.
- **El tipo de acequia.** `Game` no puede nombrar `DitchType` (`ArchitectureTests`): los datos tienen que salir de `BaseGameContent`.
- **Las curvas.** `ToolSelector.PlanModes` admite una sola herramienta; una segunda le quitaría los modos a la de caminos.

## Piezas
| Id | Historia | Archivos | Depende de |
|---|---|---|---|
| 016a | [Trazar y confirmar con el botón](historia-016a-trazar-y-confirmar-una-acequia.md) | 5 | 031, 032 |
| 016b | [El plano dice qué se puede excavar](historia-016b-el-plano-de-acequias-dibujado.md) | 4 | 016a |
| 016c | [El fantasma, recortado en la orilla](historia-016c-fantasma-de-la-acequia-recortado.md) | 5 | 016b |
| 016d | [Botones de ancho, hondo, toma y pendiente](historia-016d-botones-de-tamano-toma-y-pendiente.md) | 5 | 016a |
| 016e | [Botón «A nivel»](historia-016e-boton-a-nivel.md) | 5 | 015h, 016d |
| 016f | [Acequias en curva](historia-016f-acequias-en-curva.md) | 5 | 016c |
| 016g | [Jugar las acequias en el valle](historia-016g-jugar-las-acequias-en-el-valle.md) | 0 | 015e, 015g, 015h, 015i, 016b a 016f, 017i |

La 016a basta para ver la acequia construida (017f). Lo que esperaba «la 016» sin más (la compuerta, AR1) espera a la 016b.

## A dónde va cada criterio
| Criterio de la 016 | Pieza |
|---|---|
| Cableado: clic, doble clic, Intro, confirmar, deshacer, rehacer, descartar, Esc y clic derecho | 016a |
| El panel muestra el estado del plano de acequias y sus botones van a él | 016a |
| Un plano pendiente de otra herramienta no se toca (CA-03d) | 016a |
| Dibujo del plano con su clase, texto junto al cursor, sin rejilla, visible a 40 m | 016b |
| Fantasma recortado en la orilla o partido en dos | 016c |
| Botones de ancho, hondo, toma y pendiente | 016d |
| Botón «A nivel»; sin flecha ni «invertir sentido» | 016e |
| La franja sigue la curva | 016f |
| Coste del agua en el valle real; cruce de una rambla poco profunda; del río a un campo más alto; continuar una acequia; tomar del río; desaguar | 016g |

## Preguntas recogidas de la 015 y la 015f
| Origen | Pregunta | Dónde queda |
|---|---|---|
| 015f | Al cambiar el ancho dentro de una zanja y salir, la toma elegida se queda en el trozo de dentro | 016g, jugándolo |
| 015 | Texto del plano que no cambia nada: «El plano no excava ninguna acequia nueva» | 016b, se lee en la captura |
| 015 | Si al revalidar cambian las caras, no se envía aunque la clase sea la misma | 016b, se ve el aviso |
| 015 | Escribir los valores con el teclado (CE-14) | 016d, fuera de alcance; sin historia |
| 015 | Nota `tramo_bajo_agua` | 016b, fuera de alcance; sin historia |
| 015 | Retirar una orden en cola en pausa (CE-91) | 016b, fuera de alcance; sin historia |
| 015d | La toma solo vuelve a seguir al hondo con sus propios botones | 016d, se prueba con los botones |
