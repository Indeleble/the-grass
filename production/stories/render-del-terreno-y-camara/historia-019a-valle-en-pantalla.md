# Historia 019a: El valle en pantalla

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a la 027, a la remedición del p99 de la 017 y a que el usuario confirme el permiso P-S)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019a-valle-en-pantalla
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte 1 de 3 de la [019](historia-019-escena-del-valle.md) y primer hito visible: se abre el juego y se ve el terreno del valle generado. Sin controles de cámara todavía (019b).

**Condición previa**: `[PREGUNTA]` permiso para la carpeta nueva `src/Game/Valley/`, **pendiente de confirmar por el usuario**.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): ningún caso se cierra aquí
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D1, D2 con su nota del 2026-12-16 y D3; ADR-0010 (estado: aprobado), D4; ADR-0019 (estado: aprobado), lo mínimo de luz; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: `Game` compone: datos → `Presentation`, publicaciones → réplica → terreno. `Game` no carga `data/` con lista propia ni construye el mundo.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16) · ADR-0010 2026-12-01
**Ensamblado**: Game y Presentation
**APIs de Godot**: `Camera3D`, `DirectionalLight3D`, `WorldEnvironment`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: terreno solo a través de `ITerrainView`; toda publicación tomada se devuelve con `Release`.
- Prohibido: reglas en `Game`; retener una publicación tras `Release`.
- Límite: construcción de la vista ≤ 5 s.

## Criterios de aceptación
- [ ] **CA-H019a-0 (previo: antes del primer commit de la historia).** Se remide el p99 de `TerrainUploader.UploadFrame` de la 017 con la máquina en reposo (sin otras sesiones, compilaciones ni Godot abiertos), en una escena temporal que no se versiona y que no depende de esta historia: mapa de 2.000 celdas, 32 trozos por fotograma en 2 regiones y 32 trozos del borde este, tres pasadas de 600 fotogramas alternadas con el control de 2.048. Se anotan p50 y p99 de cada pasada en `production/informes/capturas/`. Pasa si la mediana de los tres p99 es ≤ 2 ms en las dos series. Si no pasa, la historia no empieza: se avisa, porque lo que falta es perfilar la 017. `[PREGUNTA: aplicada la recomendada: mediana de los p99 de tres pasadas, compilación Debug como las medidas anteriores]`
- [ ] CA-H019a-1: `HostedGame` expone el contenido cargado (el `LoadedContent` con el que se creó la partida, datos de presentación incluidos), sin volver a leer `data/`. Test en `HostedGameTests`, antes que la implementación.
- [ ] CA-H019a-2: dada una `ISimulationView` con la publicación entera de una partida, `ValleyTerrainFeed` deja la réplica con las capas `Relief` y `Substrate` completas, avisa una vez de que ya se puede construir el terreno y devuelve con `Release` cada publicación tomada, también las que traen capas que no replica. Tests con doble, antes que la implementación.
- [ ] CA-H019a-3: dado un paso posterior que cambia un trozo de relieve, la réplica lo recoge y el trozo llega a `TerrainUploader` por `ViewMirror.ChunkApplied`. Test.
- [ ] CA-H019a-4: `TerrainUploader.UploadSnapshot` se llama una vez, tras aplicar el `FullSnapshot` y antes del primer `UploadFrame` (contrato del punto 2 de la revisión inicial de la 017). Test del orden en `Presentation`.
- [ ] CA-H019a-5: al arrancar el proyecto se abre `Valley.tscn` y, cuando `SessionHost.Game` existe, se ve el relieve del valle generado entero, iluminado, con una cámara fija. Antes de que exista la partida la ventana responde. Captura con la semilla anotada.
- [ ] CA-H019a-6: el arranque y el cierre de la ventana acaban con código 0 y `session: released`, sin errores nuevos en la salida (anotado).
- [ ] CA-H019a-7: capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- Puerto primero: `ValleyTerrainFeed` vive en `Presentation` (sin Godot, con test) y `ValleyView` solo lo llama una vez por fotograma.
- Los datos de presentación salen de `BaseGameContent` a través de lo que expone `HostedGame`; la partida, de `SessionHost`.
- La cámara es fija y se encuadra a partir del tamaño del mapa (valor técnico, con comentario). La 019b la sustituye por la de `Presentation`.
- La luz es provisional; la épica de luz y ciclo es aparte.
- El material sigue siendo el liso de la 016. Los colores por sustrato son de la [028a](historia-028a-paleta-y-puerto-de-colores-por-sustrato.md) y la [028b](historia-028b-pintar-los-colores-por-sustrato.md).
- Comprobar al empezar de dónde sale el `TerrainHeightLayout` (tamaño del mapa y lado de celda) y qué capas trae la publicación entera: `ViewMirror` lanza ante una capa que no replica. Si hace falta un sexto archivo de producción, parar y partir.

## Fuera de alcance
- Controles y marca del pivote (019b), medidas de fotograma (019c), `cull_margin` (019b), colores, faldón, niebla, agua, caminos, plantas, interfaz.

## Archivos
- src/Game/HostedGame.cs
- src/Presentation/View/ValleyTerrainFeed.cs (nuevo)
- src/Game/Valley/ValleyView.cs (nuevo)
- src/Game/Valley/Valley.tscn (nuevo)
- src/Game/project.godot

5 archivos de producción. Tests, que no cuentan: `tests/Presentation.Tests/View/ValleyTerrainFeedTests.cs` y `tests/Presentation.Tests/Hosting/HostedGameTests.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: tests xUnit antes que la implementación para CA-H019a-1 a 4; capturas con godot-mcp-runtime y revisión del usuario; informe de la medida de CA-H019a-0.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [027](historia-027-media-celda-del-terreno.md) (media celda en el sombreador: antes que esta) y de la **remedición del p99 de la [017](historia-017-subida-por-fotograma.md) con la máquina en reposo** (punto A de su revisión r207; es CA-H019a-0).
- Ya disponibles: 015b, 016 y 017 de esta épica, y montaje 004 y 013.
- Desbloquea: [019b](historia-019b-camara-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
