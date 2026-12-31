# Historia 015: Poner una compuerta con un clic

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (013 y 014)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: un clic sobre una acequia construida o del plano deja una compuerta en la cara más cercana.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, regla 33.
**Pruebas**: CE-32, CE-33 y CE-34 (la herramienta no cambia la apertura).
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0016; aprobados.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ToolPlan` y `PlanHistory` guardan trazos; no hay sitio para una compuerta.
- `DitchPlanController` arma el plano a partir de los trazos.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CE-32: clic sobre una cara, compuerta abierta a través; segundo clic, «la cara ya tiene compuerta»; clic sobre un lado sin canal, de borde y cerrada; lejos, «aquí no hay acequia». Un clic rechazado no cambia el plano.
- [ ] CE-33: confirmar envía un comando. Descartar la acequia del plano descarta sus compuertas.
- [ ] Deshacer quita la última compuerta y rehacer la devuelve.
- [ ] CE-34: ningún clic de la herramienta cambia la apertura de una compuerta construida.
- [ ] La subherramienta deja de estar apagada, y cambiar entre Acequia y Compuerta no borra el plano (viene de la 014).

## Archivos
Producción: 5 (≤ 5).
- `src/Presentation/Tools/PlannedGates.cs` (nuevo)
- `src/Presentation/Tools/ToolPlan.cs`
- `src/Presentation/Tools/PlanHistory.cs`
- `src/Presentation/Tools/DitchPlanController.cs`
- `src/Presentation/Tools/ToolSelector.cs`
Tests: `tests/Presentation.Tests/Tools/GatePlanControllerTests.cs`.

## Fuera de alcance
- Usarla en el valle con el ratón: [040](historia-040-la-compuerta-con-el-raton.md). Verla construida: [016](historia-016-la-compuerta-se-ve-en-el-valle.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 013 y 014.
- **Desbloquea**: 040.
- **En serie con**: 015g a 015i y 015e de obras.

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
