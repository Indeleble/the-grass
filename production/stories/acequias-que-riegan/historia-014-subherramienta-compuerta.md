# Historia 014: La subherramienta Compuerta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1243: creada)

## Contexto
**Origen**: el jugador necesita elegir «Compuerta» dentro de Acequias.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, regla 33.
**Pruebas**: ninguna propia; CE-32 es colocar y va en la 015.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0016; aprobados.
**Ensamblados**: Presentation y Game · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ToolSelector` solo ofrece `SubTool.Ditch` y pide un perfil de teclas por subherramienta; si no está, no arranca.
- `ToolPanel` (Game) tiene su propia lista de nombres y **lanza una excepción al abrir la partida** si a una subherramienta le falta el suyo: hay que tocarlo en la misma historia.
- `NotMadeYet` ya sirve para enseñar un botón apagado con su motivo.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Acequias ofrece dos subherramientas, en este orden: Acequia y Compuerta. Las dos usan el perfil `ditches_ditch`.
- [ ] Compuerta sale apagada con «todavía no disponible» hasta la 015, y no se puede elegir con su número.
- [ ] Al abrir Acequias sigue elegida Acequia.
- [ ] El nombre está en inglés y en español.
- [ ] El juego arranca y el panel muestra el botón apagado (con el MCP; captura para el usuario cuando la 016a de obras abra la herramienta).

## Archivos
Producción: 5 (≤ 5).
- `src/Presentation/Tools/ToolKind.cs`
- `src/Presentation/Tools/ToolSelector.cs`
- `src/Game/Tools/ToolPanel.cs` (el nombre)
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Presentation.Tests/Tools/ToolSelectorTests.cs` (el que hoy exige una sola subherramienta cambia).

## Fuera de alcance
- Colocar, y que cambiar de subherramienta no borre el plano: [015](historia-015-poner-una-compuerta-en-el-plano.md). Aquí no se puede probar, porque Compuerta no se deja elegir.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: Compuerta comparte el perfil de teclas de Acequia]`: hoy tendría los mismos contextos. Con perfil propio serían 6 archivos. Se separa cuando tenga una tecla suya.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: 015.
- **En serie con**: 004, 020 y 025 (mismos archivos de idioma).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
