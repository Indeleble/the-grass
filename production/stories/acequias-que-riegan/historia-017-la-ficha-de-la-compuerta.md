# Historia 017: La ficha de la compuerta: cerrada, media y abierta

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (006, 011, 016, 043 y la 053-2 de obras)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: abrir y cerrar no es de la herramienta: se hace desde la ficha.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6 y Requisitos de interfaz; extensión, regla 33.
**Pruebas**: CE-34.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0011, ADR-0003; aprobados.
**Ensamblados**: Presentation, Game · **APIs de Godot**: las de nodos y mallas

### Qué hay hoy (leído en el código, `cbe7fc801`)
- No hay ninguna ficha de obra hidráulica en la interfaz. La primera será la de la acequia (053-2 de obras): esta copia su forma y su reparto del clic.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Sin herramienta activa, un clic en una compuerta abre su ficha con las tres posiciones y la actual marcada.
- [ ] Elegir otra envía **un** comando `gates.set_opening`; la marcada cambia cuando se publica, no antes.
- [ ] En una cara de conducto la media sale apagada (regla 13).
- [ ] «Quitar» / «Remove» envía **un** comando `gates.remove` y la acequia sigue igual. Si vuelve rechazado, la ficha dice el motivo.
- [ ] Se cierra con Esc y con un clic fuera. Si la compuerta desaparece, la ficha se cierra sola.
- [ ] Captura y revisión del usuario.

## Archivos
Producción: 5 (≤ 5).
- `src/Presentation/Tools/GateCardController.cs` (nuevo)
- `src/Game/Tools/GateCardPanel.cs` (nuevo)
- `src/Game/Valley/ValleyView.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Presentation.Tests/Tools/GateCardControllerTests.cs`.

## Fuera de alcance
- Demoler la acequia desde su ficha: la 053-2 de obras.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: «Quitar» actúa sin confirmar, porque volver a ponerla es un clic]`.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 006, 011, 016, 043 y la 053-2 de obras.
- **Desbloquea**: —.
- **En serie con**: 004 y 014 (archivos de idioma).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
