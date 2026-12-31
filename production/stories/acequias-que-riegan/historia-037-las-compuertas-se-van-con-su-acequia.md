# Historia 037: Las compuertas se van con su acequia

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1 y AR2
> **Estado**: Bloqueada (007 y la 053 de obras)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1245: decisiones del usuario; r1243: creada)

## Contexto
**Origen**: al quitar una acequia no puede quedar una compuerta suelta.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 6, Estados y caso 8.
**Pruebas**: CA-35.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D6), ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- Quitar una acequia no existe todavía: es la 053 de obras, `Lista`.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-35: al quitar una acequia desaparecen sus compuertas, a través y de borde, en el mismo paso.
- [ ] Una compuerta de otra acequia que comparte celda no se toca.
- [ ] La cara de borde se cierra para el agua en el paso siguiente, con balance exacto.
- [ ] Guardar y cargar después da el mismo hash.

## Archivos
Producción: 2 (≤ 5).
- `src/Simulation/HydraulicWorks/RemoveDitchHandler.cs` (lo crea la 053 de obras)
- `src/Simulation/Session/SessionDitches.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/GatesGoWithTheirDitchTests.cs`.

## Fuera de alcance
- Quitar solo la compuerta, sin tocar la acequia: [043](historia-043-quitar-una-compuerta.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada sin compuertas.

## Dependencias
- **Depende de**: 007 y la 053 de obras.
- **Desbloquea**: —.
- **En serie con**: 043 (`SessionDitches.cs`); `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
