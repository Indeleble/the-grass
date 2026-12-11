# Historia 008: Reservas y compromisos

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 8 y Estados
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-15, CA-16, CA-17, CA-17b, CA-17f, CA-17g
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, aprobado)
**Resumen del ADR**: un comando es una operación atómica aplicada por su dueño en el orden total de la cola.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: referencias como IDs; cantidades `long`; interfaces de escritura solo en manejadores.
- Prohibido: resolver por el orden de un contenedor.
- Límite: índices a escala, ADR-0015.

## Criterios de aceptación
- [ ] CA-15: todo o nada pide 8 de 7 y recibe 0; parcial recibe 7; la respuesta dice lo concedido.
- [ ] CA-16: dos peticiones en el mismo paso se resuelven por el orden de la cola, igual en dos ejecuciones.
- [ ] CA-17 y CA-17b: cancelar devuelve a libre o comprometido en el mismo sitio; el comprometido pasa a reservado sin pasar por libre.
- [ ] CA-17f: liberar compromiso. CA-17g: no disponible deja reservable 0 sin tocar reservas.
- [ ] Determinismo: orden total de comandos.
- [ ] Rendimiento: sin impacto sin reservas.

## Notas de implementación
- Quién va primero y de qué almacenamiento se toma lo decide el consumidor.
- La reserva entra en hash y guardado.

## Fuera de alcance
- Viajes de lo reservado: historia 009.

## Archivos
- src/Simulation/Resources/Reservations.cs
- src/Simulation/Resources/ReservationCommands.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Recursos/ReservationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Resources.ReservationTests"` con solo las firmas: 16 de 16 fallan con `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-007-existencias-f3.md; épica comandos
- Desbloquea: historia 009

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
