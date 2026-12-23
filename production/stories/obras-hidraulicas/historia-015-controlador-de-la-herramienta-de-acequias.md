# Historia 015: Controlador de la herramienta de acequias (puntos, tipo, pendiente, confirmar)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 28, 31 y 32
> **Estado**: Bloqueada (001; Lista tras 014, 015a y la 088b de herramientas-de-trazado, que deja el patrón de la herramienta de terreno)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: el jugador traza la acequia «como un camino» (decisión del usuario del 2026-12-03, extensión regla 32; y del 2026-12-23 para la zanja). Esta historia es la lógica comprobable sin Godot; el nodo y el dibujo son de la 016.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (plano propio, un comando atómico), 28 (acciones: colocar punto, terminar trazo, tipo, pendiente), 31 (subherramienta Acequia; tipo y pendiente recordados) y 32; base (aprobada), reglas 1-9.
**Pruebas**: las de la extensión que nombran la acequia y estén en lo jugable mínimo (la sesión las lista al empezar con `tools/contexto-historia.ps1`).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2; ADR-0027 (aprobado), textos en `data/locale/`.
**Ensamblados**: Presentation y datos de idioma · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `ToolKind` tiene `Roads` y `Terrain` (`src/Presentation/Tools/ToolKind.cs:4`); `RoadPlanController` y `RoadRejectionTexts` son el modelo; la 088b y la 088b3 (herramientas-de-trazado) añaden el controlador y los textos del terreno con el mismo patrón, y la 088c deja `RoadToolInput` con la herramienta y las subherramientas en que dibuja.

## Criterios de aceptación
- [ ] `ToolKind.Ditches` y `SubTool.Ditch` `[PREGUNTA: aplicada la recomendada: solo la subherramienta Acequia en lo jugable mínimo; Compuerta, Pozo y Shaduf fuera]`. Test antes (aserción que falla: el selector no ofrece la herramienta de acequias).
- [ ] `DitchPlanController`: plano propio; colocar punto (recto o curva tangente), terminar trazo, confirmar (un solo comando por trazo confirmado `[PREGUNTA: aplicada la recomendada: un comando por acequia, en el mismo paso, como un plano de varias acequias que se rechaza entero si una falla (regla 27)]`), deshacer, rehacer, descartar; evalúa con la 014 en el ejecutor de vista previa de siempre.
- [ ] Tipo (estrecha/ancha, de la tabla de 001) y pendiente (por defecto `default_ditch_slope_m_m`, sube y baja en pasos de `ditch_slope_step_m_m`, rango 0–0,05) recordados entre trazos (regla 31). `ditch_slope_step_m_m` lo deja la historia de datos 015a (`data/game/tools/drawing.jsonc`, su esquema y `DrawingToolBinding`) `[PREGUNTA: aplicada la recomendada: con los parámetros de la herramienta, fuera del hash; partido en 015a porque suma 8 archivos con esta]`; aquí solo se lee.
- [ ] Textos de los motivos de rechazo de la acequia en `data/locale/en/tools.po` y `data/locale/es/tools.po`, con su test de que cada id de `DitchReasons` tiene texto en los dos idiomas.
- [ ] El primer punto es el arranque (aguas arriba): el comando lleva el trazo en el sentido en que se dibujó.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/ToolKind.cs
- src/Presentation/Tools/DitchPlanController.cs (nuevo)
- src/Presentation/Tools/DitchRejectionTexts.cs (nuevo, como `RoadRejectionTexts`)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: `tests/Presentation.Tests/Tools/`. El paso de pendiente (`drawing.jsonc`, esquema y `DrawingToolBinding`) es de la 015a, no de esta.

## Fuera de alcance
- Imán, guías, trazo libre, invertir sentido, fijar solera, empalmar, perfil dibujado (lo de la 014).
- Compuerta, pozo y shaduf.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada (la herramienta envía un comando que ya existe).

## Dependencias
- Depende de: 014 y 015a; herramientas-de-trazado 088b y 088c integradas (patrón y `RoadToolInput`).
- Desbloquea: 016.
- En serie con: historias que toquen `ToolKind.cs` o `tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
