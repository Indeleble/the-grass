# Historia 020: Árboles pendientes y reintento diario

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Bloqueada — ADR-0015 sin escribir (TR-ciclo-004: coste barato del reintento con zona vacía); depende de la 019
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-020-pendientes-y-reintento
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 19 (pendientes), reglas 21 y 23 de casos (5, 23, 25)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-41, CA-42, CA-72, CA-75
**Requisitos**: TR-ciclo-004 (sin ADR aprobado), TR-ciclo-006
**ADR**: ADR-0015 (**sin escribir**); ADR-0012 (estado: aprobado)
**Resumen del ADR**: la lista de pendientes es estado que se guarda; su reintento diario debe ser barato aunque no haya zona.
**Versión del ADR**: ADR-0012 2026-12-02 · ADR-0015 no existe
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reintento en cada paso diario, por id de difunto, hasta plantar; sin respaldo fuera de la zona ni por tiempo; sin aviso; un `plantar` rechazado devuelve al difunto a pendientes.
- Prohibido: plantar fuera de la zona; predicciones.
- Límite: coste del reintento sin zona ≈ O(1); el de ADR-0015 con zona.

## Criterios de aceptación
- [ ] CA-41 y CA-42: GIVEN una zona llena WHEN muere un colono THEN queda en pendientes y no se planta fuera de zona; cuando una celda queda libre el reintento del paso diario lo planta; un `plantar` rechazado por vegetación (carrera) lo devuelve a pendientes y se reintenta en otra celda.
- [ ] CA-72: GIVEN tres pendientes (4, 9 y 12) y dos celdas libres WHEN el jugador delimita una zona con ellas THEN en el paso diario siguiente se plantan el 4 y el 9 y el 12 sigue pendiente; con 1x, 5x y 50x y pausas, resultado y hash idénticos.
- [ ] CA-75: GIVEN una zona con 5 árboles vivos WHEN se borra o reduce THEN los 5 siguen y los difuntos conservan su sitio; la siguiente muerte va a las zonas que queden o a pendientes.

## Notas de implementación
- La lista de pendientes entra en el hash y en el guardado (024).

## Fuera de alcance
- Historia 021: replantar. Zonas: delimitar y solapes.

## Archivos
- src/Simulation/Settlers/Lifecycle/PendingTrees.cs
- src/Simulation/Settlers/Lifecycle/PendingTreesRetry.cs
- tests/Simulation.Tests/Settlers/Lifecycle/PendingTreesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 018, 019; ADR-0015 aprobado
- Desbloquea: 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
