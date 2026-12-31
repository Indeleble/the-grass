# Historia 042: El tipo de acequia en el panel

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR7
> **Estado**: Bloqueada (035 y la 016d de obras)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: la opción existe en la lógica con la 035; falta elegirla en el panel.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, regla 32 (tipo).
**Pruebas**: CA-68, desde el panel.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0011, ADR-0016; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Los botones de la acequia llegan al panel con la 016d de obras.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] El panel enseña los tipos que traiga `data/`, y nada si hay uno solo.
- [ ] El resumen enseña la piedra del revestimiento.
- [ ] Captura y revisión del usuario.

## Archivos
Producción: 4 (≤ 5).
- `src/Game/Tools/ToolPanelDitchOptions.cs` (lo crea la 016d de obras)
- `src/Game/Valley/ValleyTools.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: los de textos de `data/locale`; la lógica está probada en la 035.

## Fuera de alcance
Nada más.

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 035 y la 016d de obras.
- **Desbloquea**: —.
- **En serie con**: 041 (mismos archivos).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
