# Historia 017a: El selector de herramientas en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a render 018 y 019)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-017a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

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

## Dependencias
- Depende de: 010 (hecha); render 018 (entrada) y 019 (escena del valle, o la parte de su partición que cree `ValleyView.cs`).
- Desbloquea: 017b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
