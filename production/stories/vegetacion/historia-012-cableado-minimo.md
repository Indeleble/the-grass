# Historia 012: La vegetación corre en la partida

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-012-cableado-minimo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 12, 24 y 26
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-14 (muerte por edad)
**Requisitos**: TR-veg-005
**ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado); [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado)
**Resumen del ADR**: 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos; 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids.
**Versión del ADR**: 0029 = 2026-12-12, 0002 = 2026-12-01, 0006 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `GameSession` monta la vegetación con sus plantas; SimCli y el juego usan esa misma raíz.
- [ ] Un proceso diario suma los días naturales a la edad y, al llegar a la edad máxima, la planta pasa a muerta en pie (CA-14, sin existencias). No mira la humedad.
- [ ] La lista dorada de orden incluye el proceso en la fase diaria, después de los de hidrología que cierran el día.
- [ ] El hash total incluye la tabla de plantas; con la misma semilla, dos ejecuciones dan el mismo hash (CA-01).
- [ ] Soak corto (`--seed 1 --days 10`), dos veces, con el mismo hash. La línea base cambia y se renueva con OK del usuario.
- [ ] Rendimiento: con las plantas de una semilla de 4 km (unas 3.300), el proceso ≤ 1 ms por día `[PREGUNTA: aplicada la recomendada]`.

## Notas de implementación
- Cableado pronto (práctica 4). Cadencia `DayClose`: los estados del agua son diferidos y se leen los del día anterior (ADR-0002 D5).
- No se integra sola: va en la misma rama que la 013, para que ninguna partida guardada pierda sus plantas.
- `vegetation` sigue entre los sistemas ausentes hasta que se sustituyan sus neutros; se anota en la ficha qué falta.

## Fuera de alcance
- Humedad, vigor y crecimiento (024).

## Archivos
- src/Simulation/Session/SessionVegetation.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/SessionProcesses.cs
- src/Simulation/Vegetation/VegetationDayProcess.cs (nuevo)
- Test: tests/Simulation.Tests/Session/SessionVegetationTests.cs (nuevo) y ProcessOrderGoldenTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 011.
- Desbloquea: 013, 016.
- Conflictos: `GameSession.cs` con r323; `SessionStates.cs` con r748.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
