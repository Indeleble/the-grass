# Historia 021: Replantar y sitio funerario

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Bloqueada — ADR-0015 sin escribir (TR-ciclo-004 y TR-ciclo-008); depende de 019 y 020
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/ciclo-de-vida-021-replantar-y-sitio-funerario
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 18, 21 y 22, casos 7 y 8
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-43, CA-44, CA-45, CA-46
**Requisitos**: TR-ciclo-004 (sin ADR aprobado), TR-ciclo-008 (sin ADR aprobado), TR-ciclo-007
**ADR**: ADR-0015 (**sin escribir**); ADR-0003 (estado: aprobado)
**Resumen del ADR**: la orden del jugador entra en el registro de órdenes y se valida al aplicarse; el sitio funerario sigue el estado del árbol de vegetación.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0015 no existe
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el sitio funerario guarda celda e id del árbol; su estado (vivo, muerto en pie, tocón, desaparecido) es el de vegetación; «replantar» solo vale si el árbol no vive y el difunto es de la colonia; `plantar` con la misma etiqueta; sin celda candidata, el difunto pasa a pendiente y la orden no se pierde.
- Prohibido: contador, bonus o parámetro de «bosque funerario»; talar el tocón; marca de interfaz.
- Límite: el de ADR-0015.

## Criterios de aceptación
- [ ] CA-43: GIVEN el árbol de un difunto que vegetación pasa a muerto en pie, tocón y desaparecido WHEN se consulta el sitio THEN el estado sigue a vegetación y la ficha conserva celda e id del árbol.
- [ ] CA-44 y CA-45: GIVEN un árbol muerto o tocón y una zona con celdas libres WHEN el jugador ordena «replantar» THEN la orden se aplica, entra en el registro, se emite `plantar` con la misma etiqueta y el sitio apunta al nuevo árbol; con el árbol vivo, o sobre un colono que no es un difunto de la colonia o un árbol no funerario, se rechaza sin cambiar nada (aviso agrupado de órdenes rechazadas de tiempo).
- [ ] CA-46: GIVEN 20 árboles funerarios vivos WHEN se consulta el estado del sistema THEN no existe contador, bonus ni parámetro de «bosque funerario».

## Notas de implementación
- La orden del jugador se define en `ModApi`/comandos del jugador con el buzón de órdenes (comandos 007 y 008); el botón es de Presentación (CA-69).

## Fuera de alcance
- Interfaz y capturas (CA-66, CA-69, CA-77): Presentación.

## Archivos
- src/Simulation/Settlers/Lifecycle/ReplantOrder.cs
- src/Simulation/Settlers/Lifecycle/FuneralSiteRecord.cs
- tests/Simulation.Tests/Settlers/Lifecycle/ReplantTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 019, 020; `production/stories/comandos/` (007, 008); ADR-0015 aprobado
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
