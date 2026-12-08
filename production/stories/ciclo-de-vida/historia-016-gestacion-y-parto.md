# Historia 016: Gestación y parto (emitir `give_birth`)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 15 (fin) y 16, estados «Gestación (por pareja)», casos 2 a 4
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-31, CA-35, CA-80 (parte de parto)
**Requisitos**: TR-ciclo-007, TR-ciclo-002
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: los comandos se emiten en un paso y se aplican en la fase 1 del siguiente, con origen y secuencia; los días naturales se miden con reloj exacto.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el parto cae en el primer cierre de día cuyo contador alcanza el fin de la gestación; un solo hijo; `give_birth(child, father, mother, contador)` con el `contador_nacimiento` del cierre que lo emite; la madre es la gestante y el padre, el hombre de la pareja al concebir; posparto de la gestante.
- Prohibido: mellizos; efecto sobre trabajo o necesidades durante la gestación; emitir `nacer` de una gestante sorteada para morir ese día.
- Límite: O(gestaciones) por paso diario.

## Criterios de aceptación
- [ ] CA-31: GIVEN una concepción en el cierre del día D (contador c) WHEN pasan los días THEN no hay parto en el cierre de D + 45 (c + 273,9375) y se emite `give_birth` en el de D + 46 (c + 280,025), con un solo hijo, el padre y la madre y el `contador_nacimiento` de ese cierre.
- [ ] CA-35: GIVEN una gestante que muere durante la gestación WHEN llega la fecha de parto THEN no nace nadie y la pareja queda viuda; si muere el otro miembro, la gestación sigue y nace el hijo con sus dos padres conocidos.
- [ ] CA-80 (parte de parto): GIVEN una gestante sorteada para morir el día d y otra pareja con parto el mismo día THEN la primera no emite `give_birth` (la gestación se pierde) y la segunda sí.

## Notas de implementación
- La gestación es estado por pareja (fecha de parto y gestante), con sus campos en la tabla de fichas o una tabla hija (ADR-0006); se guarda en 024.
- El identificador del hijo no se asigna al emitir, sino al aplicar (017).

## Fuera de alcance
- Historia 017: la creación del hijo. Historia 024: guardar la gestación.

## Archivos
- src/Simulation/Settlers/Lifecycle/PregnancyTable.cs
- src/Simulation/Settlers/Lifecycle/BirthEmitter.cs
- src/Simulation/Settlers/Lifecycle/GiveBirthCommand.cs
- tests/Simulation.Tests/Settlers/Lifecycle/PregnancyTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~PregnancyTests`, con solo las firmas: `Con error: 20, Superado: 0, Total: 20`. Todos por `System.NotImplementedException` (`GiveBirthCommand.get_Declaration`, `CheckShape`, `PregnancyTable.Lose`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 009, 010, 015
- Desbloquea: 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
