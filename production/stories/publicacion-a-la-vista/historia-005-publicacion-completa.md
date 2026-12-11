# Historia 005: Publicación completa para la carga y el primer fotograma

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/publicacion-a-la-vista-005-publicacion-completa
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0010 (D4 «Carga y primer fotograma»; criterio de validación 7)
**Requisitos**: TR-capas-001
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado)
**Resumen del ADR**: la publicación completa (`FullSnapshot`) va como objeto inmutable aparte, pedido por el interés y construido entre pasos; la réplica se inicia con él y aplica solo trozos posteriores.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee publicaciones inmutables con número de paso.
- Prohibido: publicar cambia estado.
- Límite: la publicación completa no entra en los búferes del conjunto.

## Criterios de aceptación
- [ ] CA-PUB005-1: GIVEN `NeedsFullSnapshot` WHEN la simulación está entre pasos THEN construye un `FullSnapshot` con todos los trozos de las capas replicadas de prueba y su paso de origen.
- [ ] CA-PUB005-2: GIVEN una petición ya atendida WHEN el interés no cambia THEN no se construye otro.
- [ ] CA-PUB005-3: GIVEN un paso posterior que edita un trozo THEN su publicación lleva ese trozo con versión mayor que el paso de origen del `FullSnapshot`.
- [ ] CA-PUB005-4: sus arrays salen del conjunto reutilizable y vuelven cuando la vista lo suelta.
- [ ] Determinismo: pedirlo no cambia el hash.
- [ ] Rendimiento: sin impacto por paso cuando no se pide.

## Notas de implementación
- Cada publicador escribe sus trozos completos con el mismo contrato que los sucios; una publicación completa de avisos (nota de ADR-0010 del 2026-12-03) la cierra la épica de avisos.

## Fuera de alcance
- Historia 012: iniciar la réplica con él.

## Archivos
- src/Simulation/Publication/FullSnapshot.cs
- src/Simulation/Publication/IStatePublisher.cs
- src/Simulation/Publication/PublicationPool.cs
- tests/Simulation.Tests/Publicacion/FullSnapshotTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FullSnapshotTests"` → `Con error: 7, Superado: 2, Total: 9`: `Assert.Single() Failure: The collection was empty`, `Expected: 1 Actual: 0`, `NotImplementedException` en `StandAt`. Los 2 que ya pasan comprueban que un paso no construye nada y que no cambia el cálculo.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md; production/stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md
- Desbloquea: historia 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
