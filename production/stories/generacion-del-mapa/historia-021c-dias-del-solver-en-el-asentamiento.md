# Historia 021c: Días del solver en el asentamiento

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada — espera a la 021b; no existe ningún `IWaterSettlingDay` real; suelo y acuífero no están montados en la raíz; y el número de días está sin medir con ventana (ADR-0009 D13). Detrás del primer hito visible
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: —
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), regla 9; `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 16
**Pruebas**: `pruebas.md` de generación (en borrador), CA-19c
**Requisitos**: TR-mapa-002, TR-agua-010
**ADR** (aprobados): ADR-0001 D12; ADR-0009 D13; ADR-0024 D3 y D6
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Qué entrega
Después del método no explícito (021a), el paso de la creación (021b) corre `WaterSettlingRun.Run`, que ya existe, con un día real: un día de juego entero del solver, con caudal de primavera sin pico ni tormentas y sin avanzar el calendario ni el contador de pasos.

## Criterios de aceptación
- [ ] **CA-19c**: con un doble de `IWaterSettlingDay` cuyo volumen de cierre cambia cada día más que los dos umbrales, el paso llama a `SimulateDay` exactamente `max_settlement_days` veces, informa de que no convergió, **no falla** y la creación entrega la partida.
- [ ] Con un doble que se estabiliza, para al completar `stable_settlement_days` días estables seguidos, sin llegar al máximo.
- [ ] Con el día real, sobre un mapa pequeño a mano: la partida se entrega en el paso 0, con la fecha inicial y `NextStep` del agua igual que sin días de asentamiento, y sin consumir el resto ni las tiradas de `RiverInflow`.
- [ ] D60 se evalúa **después** del último día, con la foto del agua final, y una sola vez.
- [ ] CA-19a, CA-19b y CA-28 de la 021a siguen en verde.

## Qué falta para que pase a Lista
1. **Medir con ventana** cuántos días caben en los 50 s y fijar el dato (ADR-0009 D13 y criterio de validación 5). Hoy `data/` solo tiene `max_settlement_days` = 365, el tope de convergencia; la estimación del ADR es ~1,4 s por día en GPU.
2. **Escribir el día real** (hallazgo 1 de la revisión de hidrología 010), con los tests de CA-21a, c y f de hidrología sobre un mapa.
3. **Decidir el suelo y el acuífero**: la regla 16 los simula durante el asentamiento y la raíz no los monta todavía. O espera a la historia que los monte, o se hace primero solo con agua superficial.
4. **Contar los archivos** contra el código de entonces (≤5) y partirla si hace falta.

## Hash y soak
Cambia otra vez el hash de `water` desde el paso 0 en toda partida nueva con río: segunda renovación de la línea base, con OK del usuario.

## Fuera de alcance
- El bucle y su convergencia (hidrología 010, hecha). Nivel de crecida (hidrología 028). CA-24 (generación 022).

## Archivos
Sin contar: se cuentan al desbloquearla.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [021b](historia-021b-paso-de-asentamiento-en-la-creacion.md); montaje del suelo y el acuífero (según el punto 3); medida con ventana.
- Desbloquea: la medida por fases de CA-24 (generación 022).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
