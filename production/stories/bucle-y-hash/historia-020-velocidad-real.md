# Historia 020: Velocidad real e indicador

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11; caso 7
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-21, CA-21b, CA-21c, CA-21d
**Requisitos**: TR-tiempo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8
**Resumen del ADR**: la velocidad real es del planificador de presentación; no se guarda ni cambia el estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: reloj inyectado; umbrales de `data/`.
- Prohibido: `DateTime`, `Stopwatch`; meterla en la simulación.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-21 (indicador): con el coste inflado, la velocidad real publicada es 25 ± 1 a 50x y se muestra.
- [ ] CA-21b: histéresis de los umbrales y como mucho dos cambios de texto por segundo.
- [ ] CA-21c: a 1x sin sobrecarga vale 1 ± 0,02 con ventanas de 1, 3 y 10 s, también al cambiar de franja.
- [ ] CA-21d: la ventana empieza de cero al cambiar el estado efectivo y no con una acción anulada.

## Notas de implementación
- Se mide en tiempo de mundo continuo, nunca contando pasos enteros; nunca supera la efectiva.

## Fuera de alcance
- El indicador en pantalla (interfaz).

## Archivos
- src/Presentation/Time/RealSpeedMeter.cs
- src/Presentation/Time/StepPlanner.cs
- tests/Presentation.Tests/Time/RealSpeedMeterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-11): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RealSpeedMeterTests"` → 15/15 fallan con `NotImplementedException`.
**Verde final** (2026-12-11): `--filter "FullyQualifiedName~Presentation.Tests.Time"` → 243/243. Durante la implementación se corrigió el montaje de CA-21d (f, g): con ventana de 3 s el indicador ya se había ocultado; usa una de 10 s.

**Alcance**:
- Archivos: `RealSpeedMeter.cs`, `StepPlanner.cs` (duración de un paso sin empezarlo) y, además de los previstos, `RealSpeedIndicator.cs` (umbrales y ritmo del texto) y `StepClock.cs` (tiempo de mundo avanzado y debido).
- El anfitrión llama a `Sample` después de cada `Frame`, en el mismo instante.
- CA-21 comprueba con el doble que no se salta ningún paso; la igualdad de hash con una ejecución sin coste inflado es de la historia 022.

**Decisiones**:
- El medio segundo entre cambios de texto es un requisito de interfaz, no un dato de balance: constante con comentario.

## Revisión de código
Autorrevisión según `.claude/skills/revisar-codigo/SKILL.md` (2026-12-11). Veredicto: **APROBADA CON SUGERENCIAS**.
- Arquitectura: todo en `Presentation`, sin Godot, `DateTime` ni `Stopwatch`; nada escribe en la simulación. Ventana y umbrales salen de `TimeSettings`.
- TDD: commit de test anterior al de implementación.
- Determinismo: los `double` solo miden para la pantalla; no deciden qué pasos se ejecutan.
- Código limpio: medir (`RealSpeedMeter`) y decidir qué se enseña (`RealSpeedIndicator`) van separados.
- Sugerencia: `Publish` suma toda la ventana en cada fotograma (unas 600 entradas con 10 s). Disparador: si el perfil del bucle en `Game` lo muestra, llevar sumas acumuladas.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-017-reloj-de-pasos-y-tope.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
