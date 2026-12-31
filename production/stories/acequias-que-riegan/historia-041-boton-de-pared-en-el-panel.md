# Historia 041: El botón de pared en el panel

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR6
> **Estado**: Bloqueada (031 y las 015h y 016d de obras)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: la opción existe en la lógica con la 031; falta el botón. Con él, «a nivel» y la pared se pueden juntar por primera vez.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, regla 32 (pared).
**Pruebas**: CE-27 (con pared) y CE-105.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0011, ADR-0016; aprobados.
**Ensamblados**: Simulation (vista previa), Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Los botones de tamaño, toma y pendiente llegan al panel con la 016d de obras.
- «A nivel» lo resuelve `DitchPlanEvaluator` con la 015h de obras: una toma en la primera cara, con el punto más bajo del terreno, y pendiente 0.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] El panel de acequias enseña la pared, apagada al abrir, y la del trazo seleccionado si lo hay.
- [ ] CE-105: a nivel y con pared, el fondo sale de la punta más baja, no de la hondonada; al quitar la pared, vuelve al punto más bajo. Test antes, en la vista previa.
- [ ] A nivel con más de 1 m de pared, el motivo es `ditch_wall_too_high`; con más de 1,5 m de corte, `ditch_too_deep`.
- [ ] El resumen enseña la piedra y la tierra de la pared.
- [ ] Los textos están en los dos idiomas.
- [ ] Captura y revisión del usuario.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/Preview/DitchPlanEvaluator.cs`
- `src/Game/Tools/ToolPanelDitchOptions.cs` (lo crea la 016d de obras)
- `src/Game/Valley/ValleyTools.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorWallTests.cs` y los de textos de `data/locale`; la opción está probada en la 031.

## Fuera de alcance
Nada más.

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- **Depende de**: 031 y las 015h y 016d de obras.
- **Desbloquea**: —.
- **En serie con**: 042 y la 016e de obras (mismos archivos).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
