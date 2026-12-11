# Historia 009: Traspasos indivisibles entre almacenamiento, tránsito y obra

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/recursos-y-materiales-009-traspasos-indivisibles
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 6d, 8, 9 y 14; Estados
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-11c, CA-17c, CA-17d, CA-17e, CA-17h, CA-18d, CA-18e
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, aprobado)
**Resumen del ADR**: cada traspaso, entrada o salida es una sola operación atómica de recursos, aplicada en la fase 1; si ya no es posible, se rechaza sin cambios.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se aplica entero o nada; instante solo en tipos `ITimedCommand`.
- Prohibido: aplicar un comando en el paso en que se emite.
- Límite: —

## Criterios de aceptación
- [ ] CA-17d y CA-17e: recorrido reservada → tránsito → obra → consumida, y cancelación de obra, con las cuentas exactas.
- [ ] CA-17c y CA-17h: reservas y compromisos viajan; cancelados en viaje, llegan libres.
- [ ] CA-11c: lo recuperado entra en el almacenamiento declarado o como montón.
- [ ] CA-18d y CA-18e: lo nuevo nace en su sitio, en tránsito directo o hacia el almacenamiento declarado.
- [ ] CA-REC009-5: un traspaso imposible al aplicarse se rechaza sin cambios y el emisor lo sabe.
- [ ] Determinismo: orden total.
- [ ] Rendimiento: sin impacto sin traspasos.

## Notas de implementación
- Transporte y obras son emisores falsos en los tests.

## Fuera de alcance
- Celda libre (historia 013). Recorrido y coste del transporte: logística.

## Archivos
- src/Simulation/Resources/TransferCommands.cs
- src/Simulation/Resources/TransferHandlers.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Recursos/TransferTests.cs
- tests/Simulation.Tests/Recursos/NewResourceBirthTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TransferTests"`: Con error 9, Superado 1 (los comandos de traspaso no tienen manejador; `Recovered_…` ya pasaba con `resources.enter`/`enter_loose`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md; production/stories/recursos-y-materiales/historia-008-reservas.md; production/stories/recursos-y-materiales/historia-012-montones-como-sitios.md
- Desbloquea: historia 010; logística

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
