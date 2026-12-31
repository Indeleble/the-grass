# Historia 053-2: La ficha de la acequia, con «Quitar»

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Bloqueada (053, 017f y herramientas-de-trazado 020)
> **Capa**: Presentación
> **Tipo**: UI (con lógica en Presentation)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1242: creada)

## Contexto
**Origen**: segunda parte de la [053](historia-053-quitar-una-acequia.md). La especificación dice que una acequia se quita desde su ficha, no con la herramienta.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Demoler una acequia»); `interfaz/camara-y-controles/especificacion.md` (aprobada): selección con clic, `radio_seleccion_min_px` y «Ficha de lo seleccionado» (un sitio fijo).
**Pruebas**: CA-35 en el juego.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0010, ADR-0011 y ADR-0027, aprobados.
**Ensamblados**: Presentation y Game · **APIs de Godot**: `Control`, `Button`, `Label`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Ninguna obra tiene ficha. La del sitio tiene el modelo (`SiteInspection`) y su pantalla es la herramientas-de-trazado 020, sin hacer: ella fija el sitio y el clic sin herramienta.
- `PublishedDitch` trae lo que hace falta: identificador, ancho, trazo y fondo de cada cara.
- `WallDemolitionController` es el modelo: busca lo más cercano al cursor, envía la orden y dice por qué volvió.

## Criterios de aceptación
- [ ] Test antes (aserción que falla: con el punto a menos del radio, no hay acequia elegida): sin herramienta, el clic elige la acequia más cercana a su trazo dentro del radio de selección; en una unión, siempre la misma.
- [ ] La ficha dice su tipo, su ancho y su largo, y tiene «Quitar» / «Remove». Son datos de hoy: nada de si llevará agua.
- [ ] «Quitar» pide confirmar en la propia ficha; al aceptar envía **una** orden y el botón se desactiva hasta que se aplica. Si vuelve rechazada, la ficha dice el motivo.
- [ ] La ficha se cierra al abrir una herramienta, con «volver», al elegir otra cosa y cuando la acequia deja de existir.
- [ ] La acequia elegida se distingue en el terreno, y no solo por el color.
- [ ] En el juego, con el MCP: tras quitarla deja de verse, su agua queda en el suelo y se puede volver a trazar por el mismo sitio.

### Capturas (las revisa el usuario)
1. La ficha abierta a 1280×720, con la acequia señalada.
2. La confirmación dentro de la ficha.
3. El mismo sitio tras quitarla.

## Archivos
Producción: 5 (≤ 5), contados con la 020 y la 017f hechas; se recuentan antes de pasarla a `Lista`.
- src/Presentation/Tools/DitchCard.cs (nuevo: cuál se elige, qué dice, la orden y su respuesta)
- src/Game/Tools/DitchCardPanel.cs (nuevo: la ficha y la señal en el terreno)
- src/Game/Valley/ValleyView.cs (la cuelga y reparte el clic con la ficha del sitio)
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `tests/Presentation.Tests/Tools/DitchCardTests.cs` (nuevo) y `ArchitectureTests.cs` (la vista puede nombrar la orden nueva).

## Fuera de alcance
- Cambiar el tamaño o la forma de una acequia construida (aplazado en la especificación).
- La apertura de las compuertas (AR1) y una selección general de objetos.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` **Espera a la 020** para no inventar otro sitio ni otro clic. Alternativa si urge: quitar la acequia con Supr desde la herramienta, como los muros en Editar; pero la especificación aprobada dice que no es una acción de la herramienta, y habría que cambiarla.
- `[PREGUNTA: aplicada la recomendada]` Sobre una acequia, el clic abre su ficha y no la del sitio.
- `[PREGUNTA: aplicada la recomendada]` La confirmación va dentro de la ficha y no en un diálogo: `ToolPanelDialog` es del panel de herramientas, que está cerrado.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada (de `data/` solo cambian textos).

## Dependencias
- Depende de: 053, 017f (sin ella no se ve qué se elige) y herramientas-de-trazado 020.
- En serie con: las que toquen `ValleyView.cs` o `tools.po`.

## Evidencias
**Tipo**: UI · **Exigido**: tests de lo que vive en Presentation, con el test antes, y las tres capturas.
**Fallo inicial**:
**Verde final**:
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
