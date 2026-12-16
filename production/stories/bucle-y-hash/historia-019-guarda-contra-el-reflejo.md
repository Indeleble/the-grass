# Historia 019: Guarda contra el reflejo y estado pedido

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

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
**Fallo inicial** (2026-12-11): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Presentation.Tests.Time"` → 45 fallan y 183 pasan (228), con `NotImplementedException` de `ResumeGuard` (el banco de pruebas lo construye) y de `StepPlanner.ChosenSpeed`.
**Verde final** (2026-12-11): el mismo filtro, 228/228.

**Alcance**:
- CA-18d: cubiertos los casos que son acciones de tiempo; (k), (l) y (m) son de controles de la interfaz y quedan para esa épica.
- CA-18g: solo la parte del planificador (estado pedido y velocidad elegida), como pide la historia.
- Archivos tocados además de los previstos: `StepClock.cs` (abre la guarda al publicar y filtra la entrada) y `TimeControlState.cs` (instante, puntero y repetición en `TimeInput`).

**Decisiones**:
- Con `resume_guard_ms` = 0 no hay guarda, tampoco la del fotograma de publicación: CA-18d (i) exige que Espacio en el instante de la pausa reanude. `[PREGUNTA: aplicada la recomendada]`

## Revisión de código
Autorrevisión según `.claude/skills/revisar-codigo/SKILL.md` (2026-12-11). Veredicto: **APROBADA**.
- Arquitectura: todo en `Presentation`, sin Godot, `DateTime` ni `Stopwatch`; los instantes llegan inyectados. Los dos plazos salen de `TimeSettings`.
- TDD: commit de test anterior al de implementación.
- Código limpio: `ResumeGuard` solo decide si una entrada que reanudaría actúa; saber si reanudaría es de `StepClock`, que tiene el estado pedido.
- Excepción justificada: el constructor de `StepClock` pasa de 4 parámetros; son dependencias inyectadas, dos opcionales, y agruparlas no daría un concepto con nombre.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-018-pausa-automatica.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
