# Historia 010: Cuenta de conservación (F4) como instrumentación de prueba

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-010-cuenta-de-conservacion-f4
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 6 y F4
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-12
**Requisitos**: TR-recur-006
**ADR**: N/A — TR-recur-006 sin ADR; (confirmado por el usuario, 2026-12-05: instrumentación de prueba sin ADR nuevo, como dice la épica). Rigen ADR-0004 (D3) y ADR-0003 (D6)
**Resumen del ADR**: N/A
**Versión del ADR**: N/A
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cantidades exactas; SimCli con `--seed`.
- Prohibido: coste en partida; estado nuevo que cambie el hash.
- Límite: —

## Criterios de aceptación
- [ ] CA-12: 10 000 comandos aleatorios con semilla fija: F4 cuadra por recurso y variante al final de cada fase, 0 ≤ reservable ≤ libre ≤ E y R + C ≤ q en cada almacenamiento.
- [ ] CA-REC010-2: una violación introducida a propósito la detecta nombrando recurso, variante y tipo.
- [ ] CA-REC010-3: con la instrumentación desactivada, el hash es el mismo y no se acumula nada.
- [ ] Determinismo: semilla fija.
- [ ] Rendimiento: coste cero en partida.

## Notas de implementación
- La instrumentación observa los traspasos; no es estado.

## Fuera de alcance
- El término P de procesos: épica de procesos.

## Archivos
- src/Simulation/Resources/IResourceAudit.cs
- src/Simulation/Resources/ConservationAudit.cs
- src/Simulation/Resources/TransferHandlers.cs
- tests/Simulation.Tests/Recursos/ConservationRandomTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story): 2026-12-11, 2 fallos y 1 en verde de 3: `ConservationAudit.Check` lanza `NotImplementedException` (CA-REC010-3 ya pasa: sin implementación no se acumula nada).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-009-traspasos-indivisibles.md; production/stories/azar-determinista/historia-002-azar-por-clave.md
- Desbloquea: soak de los sistemas que mueven recursos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
