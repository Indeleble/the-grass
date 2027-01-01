# Historia 013: Las compuertas del plano se comprueban antes de confirmar

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (004, 005 y 012)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: el plano tiene que decir lo mismo que dirá la orden, también con compuertas.
**Especificación**: `agua/obras-hidraulicas` (aprobada), extensión, reglas 33 y 28.
**Pruebas**: CE-32 y CE-33.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0016 (D8), ADR-0020; aprobados.
**Ensamblados**: Simulation, Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchPlanEvaluator` evalúa trazos contra `WorldCapture`, que no trae compuertas.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] Un plano con acequia y compuerta da **un** solo comando con las dos (CE-33).
- [ ] Un plano solo con compuertas sobre una acequia construida da un comando sin trazos.
- [ ] Si la acequia del plano no se puede trazar, sus compuertas tampoco van en el comando.
- [ ] Los motivos son los de la 004, y el manejador acepta todo lo que la vista previa da por bueno.

## Archivos
Producción: 3 (≤ 5).
- `src/Simulation/Preview/DitchPlanEvaluator.cs`
- `src/Simulation/Preview/WorldCapture.cs`
- `src/Presentation/Tools/CaptureBuilder.cs`
Tests: `tests/Simulation.Tests/Preview/GatePlanTests.cs`.

## Fuera de alcance
- El clic: [015](historia-015-poner-una-compuerta-en-el-plano.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 004, 005 y 012.
- **Desbloquea**: 015.
- **En serie con**: 015g a 015i y 015e de obras (mismo evaluador).

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
