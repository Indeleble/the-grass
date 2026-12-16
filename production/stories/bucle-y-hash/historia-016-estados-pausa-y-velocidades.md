# Historia 016: Estados del planificador: pausa, reanudar y velocidades

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 7 a 9 y «Estados y transiciones»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-05, CA-19, CA-29, CA-44
**Requisitos**: TR-tiempo-015, TR-tiempo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8
**Resumen del ADR**: estados, estado pedido y velocidades son del planificador en presentación; la pausa retira los pasos no empezados.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: el planificador autoriza y pausa; reloj y entrada inyectados.
- Prohibido: escribir en la simulación o tocar la cola.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-19: test parametrizado, una aserción por celda de la tabla de estados (4 estados × 8 entradas).
- [ ] CA-05: en Detenido ninguna entrada cambia estado ni velocidad.
- [ ] CA-29: cambiar de velocidad durante un paso no cambia la duración del paso en curso (a ≥ 1x).
- [ ] CA-44: las teclas emiten Elegir velocidad por índice y las etiquetas salen de `velocidades`; un índice fuera de 0–4 → `ArgumentOutOfRangeException`.

## Notas de implementación
- De la revisión de la 014 (2026-12-05): `Ratio` no tiene aritmética y `Presentation` repite sumas y productos; decidir antes de empezar si los operadores van en `ModApi` (cambia su API pública) o en un auxiliar de `Presentation`.
- El aviso crítico es una entrada del planificador (doble de avisos).
- El valor por defecto del estado es Detenido.

## Fuera de alcance
- Historias 017 (reloj de pasos), 018 y 019 (pausa automática y guarda), 021 (tramos largos).

## Archivos
- src/Presentation/Time/TimeControlState.cs
- src/Presentation/Time/StepPlanner.cs
- tests/Presentation.Tests/Time/TimeControlStateTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `--filter "FullyQualifiedName~TimeControlStateTests"` → 38 con error (`NotImplementedException`) y 4 correctas: las celdas «aviso con la opción desactivada», que no llaman a nada.
**Verde final** (lo rellena /dev-story): `--filter "FullyQualifiedName~Presentation.Tests.Time"` → 175 correctas.

Criterios: CA-19, CA-05, CA-29 y CA-44 con `TimeControlStateTests`.

Decisiones propias:
- CA-29 se prueba con un día de 240 s: sus cifras (0,1807 s) no se recalcularon con el de 600 s.
- Las etiquetas «1x», «2x»… de CA-44 no se escriben en código (ADR-0027): el planificador expone los valores de `speeds` y el texto lo compone la interfaz.
- `Ratio`: `Presentation` sigue sumando y restando en privado; no se añaden operadores a `ModApi` (`[PREGUNTA: aplicada la recomendada]`, no cambiar la API pública). El reloj de pasos usa `TimeSpan`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED (autorrevisión) · Archivos: `src/Presentation/Time/{TimeControlState,StepPlanner}.cs`

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-015-validacion-de-franjas-y-velocidades.md
- Desbloquea: historias 017 y 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
