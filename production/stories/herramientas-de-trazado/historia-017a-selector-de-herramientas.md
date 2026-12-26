# Historia 017a: El selector de herramientas en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-017a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: primera mitad de la [017](historia-017-selector-y-panel-de-herramientas.md) (D114).
**Permiso**: carpeta `src/Game/Tools/`, concedido el 2026-12-14 (D115); `ValleyView.cs` está en `src/Game/Valley/` (P-S), concedido el 2026-12-17 (D128).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 7 (marca de plano pendiente en el selector) y Requisitos de interfaz; `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado): `Game` solo dibuja el modelo de `Presentation`; ADR-0027 (aprobado): textos en `data/locale/<lang>/`.
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `CanvasLayer`, `Control`, `Button`

**Comprobado en el código (2026-12-16)**: `ToolSelector` y `ToolPlan` existen en `src/Presentation/Tools/`; no existen `src/Game/Tools/`, `src/Game/Valley/` ni `data/locale/*/tools.po`.

## Criterios de aceptación
- [ ] CA-H017a-1: en el valle se ve un selector con caminos y terreno; pulsar uno activa la herramienta en `ToolSelector` (010) y lo marca.
- [ ] CA-H017a-2: la herramienta que tiene plano pendiente lleva su marca con icono y texto, no solo color.
- [ ] CA-H017a-3: nombres y marca salen de claves `tools.*` en `data/locale/en/tools.po` y `data/locale/es/tools.po` (`tools.selector.roads`, `tools.selector.terrain`, `tools.selector.pending_plan`); ningún texto en el código ni en la escena.
- [ ] CA-H017a-4: captura a 1280×720 revisada por el usuario.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: el selector se cuelga desde ValleyView.cs, que lo instancia dentro de un CanvasLayer «Ui» y le pasa ToolSelector; no se añade a mano en Valley.tscn, porque necesita recibir el modelo. Si render 019 (que otra sesión está partiendo) deja definida otra capa de interfaz, se usa esa]`
- Comparte `ValleyView.cs` con 018a-1, 018b-1, 020 (si lo toca) y render 023: en serie.
- Las teclas de las herramientas entran en `data/game/controls/`; aquí bastan los botones.

## Archivos
Producción: 5.
- src/Game/Tools/ToolSelectorBar.tscn (nuevo)
- src/Game/Tools/ToolSelectorBar.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de render 019)
- data/locale/en/tools.po (nuevo)
- data/locale/es/tools.po (nuevo)

## Fuera de alcance
El panel de la herramienta y su resumen (017b); trazar con el ratón (018a-1 y siguientes).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

**Fallo inicial** (solo lo comprobable sin Godot, CA-H017a-3): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolSelectorTextsTests"` sin los `.po`: falla la aserción `Assert.False(string.IsNullOrWhiteSpace(text))` de `EveryKeyOfTheSelector_HasANonEmptyTextInEachLanguage` (6 casos), p. ej. «'tools.selector.roads' has no text in 'es'.»
**Verde**: `--filter "ToolSelectorTextsTests|NoLiterals|Locale"` en `Presentation.Tests`: 131 correctas.

**Desbloqueo (2026-12-18)**: la 017p (integrada) añadió los diez perfiles de herramienta a `controls.jsonc`; tras `git merge main` el build es limpio, `ToolSelector` se construye con los datos reales en `ValleyView.Start` y el juego arranca («session: created and paused at step 0», sin excepción). Nuevo test de datos de la 017p: `ToolSelectorDataTests`.
**Verde final** (2026-12-18, `main` fusionada): rápidas `Category!=Slow`: Presentation.Tests 1694 y Simulation.Tests 8587, 0 errores; lentas `Category=Slow&FullyQualifiedName~Content`: 371 correctas; `tools/comprobar-premisas.ps1`: sin hallazgos; build sin warnings.
**Capturas (CA-H017a-4): NO tomadas.** El puente del MCP de Godot no respondió en 4 intentos de `run_project` con `attach` (ni con el ejecutable de consola ni con Start-Process; el proyecto sí arranca solo), `run_project` sin `attach` y `render_movie` piden una confirmación que esta sesión sin ventana no puede dar. Faltan `production/informes/capturas/2026-12-18-herramientas-017a-*.png` (una por herramienta seleccionada). **Qué debe mirar el usuario**: (1) selector abajo al centro sin tapar el reloj de arriba a la izquierda; (2) la herramienta activa queda marcada (botón pulsado); (3) la marca de plano pendiente lleva icono (cuadrado ámbar) y texto «Plano pendiente»/«Plan pending», no solo color; (4) los clics fuera de los botones llegan al valle (todos los nodos salvo los botones tienen `mouse_filter` Ignore). **La rueda del ratón no se puede simular: queda como no probada.**

## Revisión de código
Una pasada (2026-12-18, sesión r293, tras el filtro sin modelo: premisas sin hallazgos y batería rápida verde). **Aprobada con menores.**
- Arquitectura: `ToolSelectorBar` solo lee `ToolSelector` (`Active`, `HasPendingPlan`) y le manda `Select`; sin reglas del juego; textos por claves `tools.*`, ninguno en código ni escena; `_Process` sin asignaciones (nodos cacheados en `_Ready`).
- Menor 1: `Attach` suscribe `Pressed` cada vez que se llama; hoy se llama una vez desde `ValleyView.Start`. Si algún día se re-adjunta (partida nueva), duplicaría manejadores.
- Menor 2: el color del icono de la marca (ámbar) está en la escena; es presentación pura, sin valor de diseño.
- Menor 3: sin test de la barra (necesita Godot); solo hay test de claves de texto y de los perfiles de datos. La verificación visual queda en la captura pendiente.
- Sin hallazgos de determinismo, datos ni TDD (el commit `test` va antes del primer `feat`).

## Estado de la sesión r293 (histórico): BLOQUEADA por un 6.º archivo, ya resuelto
`ToolSelector` (010) exige en su constructor los perfiles de entrada `roads_draw`, `roads_edit`, `roads_path`, `roads_footbridge`, `terrain_level`, `terrain_excavate`, `terrain_fill`, `terrain_sloped_plane`, `terrain_terrace` y `terrain_wall`, y `data/game/controls/controls.jsonc` solo declara `no_tool` (su cabecera dice que los contextos de herramientas los añaden los sistemas dueños). Al instanciarlo en `ValleyView.Start` lanza `ArgumentException` («Missing input profiles»), así que el selector nunca se muestra (comprobado en ejecución: el reloj sale, la barra no). Falta añadir esos perfiles (y, si hace falta, sus contextos) a `controls.jsonc`: **6.º archivo de producción**, fuera del alcance de las 5 de la ficha. Nada más falta: escena, script, textos y cableado están hechos y compilan. Pendiente tras el desbloqueo: capturas (CA-H017a-4), `/revisar-codigo`, `Implementada`.
`[PREGUNTA: la recomendada es ampliar esta historia a 6 archivos (controls.jsonc con los 10 perfiles de herramienta, cada uno con los contextos global y camera) o crear una historia 017a-0 de datos; decide el usuario]`

**Decisiones propias**: selector en el borde inferior centrado, para no solapar el reloj de la esquina superior izquierda `[PREGUNTA: aplicada la recomendada]`; icono de la marca = cuadrado de color más el texto «Plano pendiente»/«Plan pending»; `MouseFilter` Ignore en todo salvo los botones; sin clase sin Godot que probar (la lógica es leer `ToolSelector`), por eso el único test es el de claves.

## Dependencias
- Depende de: 010 (hecha); render 018 (Hecha) y 019a (Implementada, integrada: crea `ValleyView.cs`). **Choque**: `ValleyView.cs` y `Valley.tscn` los toca también render 019b-3 (la cámara en pantalla; la 019b está partida en 019b-1 a 019b-4): en serie, 017a después de la 019b-3 o antes, nunca a la vez. Sin choque con la ruta de simulación (otro conjunto de archivos): en paralelo con montaje, caminos y las historias 013b/015/016.
- Desbloquea: 017b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
