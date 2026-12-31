# Historia 015: Controlador de la herramienta de acequias (puntos, tamaño, toma, pendiente, confirmar)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 28, 31 y 32
> **Estado**: Bloqueada (041 y 052)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: ancho, hondo y toma en vez de estrecha y ancha; r685: creada)

## Contexto
**Origen**: el jugador traza la acequia «como un camino» (decisión del usuario del 2026-12-03, extensión regla 32; y del 2026-12-23 para la zanja). Esta historia es la lógica comprobable sin Godot; el nodo y el dibujo son de la 016.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (plano propio, un comando atómico), 28 (acciones: colocar punto, terminar trazo, ancho, hondo, toma, pendiente), 31 (subherramienta Acequia; opciones recordadas) y 32; base (aprobada), reglas 1-9.
**Pruebas**: las de la extensión que nombran la acequia y estén en lo jugable mínimo (la sesión las lista al empezar con `tools/contexto-historia.ps1`).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2; ADR-0027 (aprobado), textos en `data/locale/`.
**Ensamblados**: Presentation y datos de idioma · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `ToolKind` tiene `Roads` y `Terrain` (`src/Presentation/Tools/ToolKind.cs:4`); `RoadPlanController` y `RoadRejectionTexts` son el modelo; la 088b y la 088b3 (herramientas-de-trazado) añaden el controlador y los textos del terreno con el mismo patrón, y la 088c deja `RoadToolInput` con la herramienta y las subherramientas en que dibuja.

## Criterios de aceptación
- [ ] `ToolKind.Ditches` y `SubTool.Ditch` `[PREGUNTA: aplicada la recomendada: solo la subherramienta Acequia en lo jugable mínimo; Compuerta, Pozo y Shaduf fuera]`. Test antes (aserción que falla: el selector no ofrece la herramienta de acequias).
- [ ] `DitchPlanController`: plano propio; colocar punto (recto o curva tangente), terminar trazo, confirmar (un solo comando por plano, que se rechaza entero si un trazo falla: regla 27, historia 052), deshacer, rehacer, descartar; evalúa con la 014 en el ejecutor de vista previa de siempre.
- [ ] **Ancho, hondo, toma y pendiente**, cada uno sube y baja un paso y se para en el límite de su rango; se recuerdan entre trazos (regla 31). Valores de partida, los del tipo `earth` (0,5 m, 0,5 m, toma igual al hondo y pendiente 0); rangos, los del tipo; pasos, los de la 015a, que aquí solo se leen. No hay botones de tipo mientras `data/` traiga uno solo.
- [ ] **Toma**: mientras el jugador no la toca, sigue al hondo. Tocada, se queda donde está aunque cambie el hondo, hasta que se vuelva a igualar `[PREGUNTA: aplicada la recomendada]`.
- [ ] **Rechazo del comando**: el número de motivo lleva el trazo y la causa (historia 052); la herramienta los separa con `DitchReasons.TryRead` y dice qué trazo falla y por qué. Incluye `ditch_faces_mismatch` de un corte que no sale (041): el texto dice que mueva un poco el trazo.
- [ ] Cambiar una opción con un trazo en curso lo reevalúa; los trazos ya terminados del plano no cambian.
- [ ] Un trazo que cruza una zanja o el cauce llega de la 041 como dos acequias: deshacer quita las dos y confirmar manda las dos.
- [ ] Textos de los motivos de rechazo de la acequia en `data/locale/en/tools.po` y `data/locale/es/tools.po`, con su test de que cada id de `DitchReasons` tiene texto en los dos idiomas, también los cuatro nuevos de la 040 (ancho, hondo, toma y boca sin hueco).
- [ ] El primer punto es el arranque (aguas arriba): el comando lleva el trazo en el sentido en que se dibujó.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/ToolKind.cs
- src/Presentation/Tools/DitchPlanController.cs (nuevo)
- src/Presentation/Tools/DitchRejectionTexts.cs (nuevo, como `RoadRejectionTexts`)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: `tests/Presentation.Tests/Tools/`. Los pasos de los botones (`drawing.jsonc`, esquema y `DrawingToolBinding`) son de la 015a, no de esta.

## Fuera de alcance
- Imán, guías, trazo libre, invertir sentido, fijar solera, empalmar, perfil dibujado (lo de la 014).
- Compuerta, pozo y shaduf.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada (la herramienta envía un comando que ya existe).

## Dependencias
- Depende de: 014, 041 y 015a; herramientas-de-trazado 088b y 088c integradas (patrón y `RoadToolInput`).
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
