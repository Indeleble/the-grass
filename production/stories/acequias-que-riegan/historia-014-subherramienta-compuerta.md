# Historia 014: La subherramienta Compuerta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el jugador necesita elegir «Compuerta» dentro de Acequias.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, regla 33.
**Pruebas**: CE-32 (elegir la subherramienta).
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0016; aprobados.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ToolSelector` solo ofrece `SubTool.Ditch`; cada subherramienta exige un perfil en `controls.jsonc`, y falta si no está.
- `NotMadeYet` ya sirve para enseñar un botón apagado con su motivo.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Acequias ofrece dos subherramientas: Acequia y Compuerta, cada una con su perfil de teclas.
- [ ] Compuerta sale apagada con «todavía no disponible» hasta la 015, y no se puede elegir con su número.
- [ ] Cambiar de subherramienta no borra el plano.
- [ ] El nombre está en inglés y en español.

## Archivos
Producción: 5 (≤ 5).
- `src/Presentation/Tools/ToolKind.cs`
- `src/Presentation/Tools/ToolSelector.cs`
- `data/game/controls/controls.jsonc`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Presentation.Tests/Tools/ToolSelectorTests.cs`.

## Fuera de alcance
- Colocar: [015](historia-015-poner-una-compuerta-en-el-plano.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: 015.
- **En serie con**: 004 (mismos archivos de idioma).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
