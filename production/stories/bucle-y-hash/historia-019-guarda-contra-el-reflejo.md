# Historia 019: Guarda contra el reflejo y estado pedido

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-019-guarda-contra-el-reflejo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 9 (guarda) y «Estados y transiciones»; caso 20
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-18d, CA-18e, CA-18f, CA-18g (parte de planificador)
**Requisitos**: TR-tiempo-015
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8
**Resumen del ADR**: la guarda y el estado pedido son del planificador de presentación.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: cada pulsación se mide con su instante inyectado.
- Prohibido: `DateTime`, `Stopwatch`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-18d: la guarda [t_efecto, t_fin), sus excepciones (fotograma de publicación, atraso, clic, botón de pausa, pausa manual) con una aserción por test.
- [ ] CA-18e: una tecla mantenida solo cuenta la primera pulsación.
- [ ] CA-18f: el texto de la guarda se mantiene al menos `aviso_guarda_visible_s`.
- [ ] CA-18g (estados y velocidad elegida): estado pedido y anulación de acciones dentro de un paso.

## Notas de implementación
- Salidas como estado observable; los textos y botones los pinta la épica de interfaz.

## Fuera de alcance
- Controles en pantalla y capturas.

## Archivos
- src/Presentation/Time/ResumeGuard.cs
- src/Presentation/Time/StepPlanner.cs
- tests/Presentation.Tests/Time/ResumeGuardTests.cs
- tests/Presentation.Tests/Time/RequestedStateTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-018-pausa-automatica.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
