# Historia 017: Tabla de reservas con liberación explícita

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Bloqueada — las historias 009 (importación) y 011 (índice por clave) de esta épica no están hechas
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/entidades-017-tabla-de-reservas
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recoleccion/especificacion.md` (estado: aprobado), regla 6
**Pruebas**: criterios de validación 5 y 6 de ADR-0015 (la parte del mecanismo)
**Requisitos**: TR-rec-002 y TR-min-003 (solo el mecanismo; sus reglas, en la épica de cada sistema)
**ADR**: ADR-0015 (estado: aprobado), D3 y D8; ADR-0006 (estado: aprobado); ADR-0012 (estado: aprobado), D1
**Resumen del ADR**: una reserva es estado (hash y guardado) en la tabla del sistema dueño de lo reservado: titular (tipo, id), objetivo, cantidad (0 = exclusiva) y paso de concesión. Se libera solo por una causa de una lista cerrada, no caduca, y sus índices por objetivo y por titular son derivados.
**Versión del ADR**: ADR-0015 2026-12-07 · ADR-0006 2026-12-01 · ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reservas en la tabla de su dueño, con hash y guardado y causas de liberación cerradas.
- Prohibido: reservas que caducan; escribir la tabla de reservas de otro; reparar huérfanas fuera de un test.
- Límite: 0 bytes gestionados por paso en régimen estable.

## Criterios de aceptación
- [ ] CA-E017-1: GIVEN una tabla de reservas WHEN se conceden reservas THEN cada una tiene id creciente no reutilizado y por objetivo se sabe si está libre y cuánto hay reservado (suma en `long`); conceder sobre un objetivo con reserva exclusiva, o una exclusiva sobre un objetivo con reservas, se rechaza sin cambiar la tabla; cantidad negativa lanza `ArgumentOutOfRangeException`.
- [ ] CA-E017-2: cada causa de `ReleaseCause` (`Completed`, `Cancelled`, `TargetGone`, `TargetNotEligible`, `HolderGone`, `HolderReassigned`) libera la reserva y la saca de los dos índices; liberar una que no existe lanza `InvalidOperationException`.
- [ ] CA-E017-3: GIVEN secuencias aleatorias (semilla fija) THEN los índices por objetivo y por titular son iguales a los construidos desde cero, y no queda ninguna reserva cuyo titular ya no la cite en el modelo de prueba («sin huérfanas»).
- [ ] CA-E017-4: exportar, importar y volver a exportar da los mismos bytes, contador de ids incluido; seguir tras importar concede los mismos ids que sin guardar.
- [ ] Valor de `default`: `default(EntityRef)` y `default(ReservationId)` significan «ninguno»; un id negativo lanza `ArgumentOutOfRangeException`.
- [ ] Determinismo: peticiones del mismo paso resueltas una a una en orden de clave dan el mismo resultado en cualquier orden de registro.

## Notas de implementación
- Las reservas entre sistemas llegan por comando (ADR-0015 D3): el comando es de la épica del dueño; las de existencias ya son `production/stories/recursos-y-materiales/historia-008-reservas.md`, que no cambia.
- `[PREGUNTA: aplicada la recomendada: `EntityRef` es (ordinal del tipo de entidad, id) y el ordinal lo pasa quien la crea; el registro de tipos llega con el primer consumidor]`
- `[PREGUNTA: aplicada la recomendada: rechazo sin excepción al conceder sobre lo ya reservado; excepción solo en errores de programación]`

## Fuera de alcance
- Reservas de recursos, de plantas, de celdas y de sitio apartado (cada dueño).

## Archivos
- src/Simulation/Indexing/EntityRef.cs
- src/Simulation/Indexing/Reservation.cs
- src/Simulation/Indexing/ReservationTable.cs
- tests/Simulation.Tests/Indexing/ReservationTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Indexing/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-009-importacion-y-continuidad.md; production/stories/entidades/historia-011-indices-espaciales-y-reservas.md
- Desbloquea: reservas de recolección y minería (épicas sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
