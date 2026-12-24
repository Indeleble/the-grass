# Historia 012: La vegetación corre en la partida

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-012-cableado-minimo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 12, 24 y 26; «Casos límite» (guardado)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-14 (muerte por edad), CA-35
**Requisitos**: TR-veg-005, TR-veg-006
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
- [ ] Una partida nueva tiene en su tabla exactamente las plantas de `valley.Map`, en su celda, con su especie y en el orden de la generación.
- [ ] CA-H040M-1 (montaje 040), en su parte de plantas: la partida las recibe por la raíz al crear y las conserva al cargar.
- [ ] CA-35: guardar a mitad de año, cargar y simular un año da el mismo hash que no parar. Los tests de carga que ya existen siguen en verde.
- [ ] Un guardado sin la sección de plantas se rechaza con su mensaje (013).
- [ ] Un proceso diario suma los días naturales a la edad y, al llegar a la edad máxima, la planta pasa a muerta en pie (CA-14, sin existencias). No mira la humedad.
- [ ] La lista dorada de orden incluye el proceso en la fase diaria, después de los de hidrología que cierran el día.
- [ ] El hash total incluye la tabla de plantas; con la misma semilla, dos ejecuciones dan el mismo hash (CA-01).
- [ ] Soak corto (`--seed 1 --days 10`), dos veces, con el mismo hash. La línea base cambia y se renueva con OK del usuario.
- [ ] Rendimiento: con las plantas de una semilla de 4 km (unas 3.300), el proceso ≤ 1 ms por día `[PREGUNTA: aplicada la recomendada]`.

## Notas de implementación
- Cableado pronto (práctica 4). Cadencia `DayClose`: los estados del agua son diferidos y se leen los del día anterior (ADR-0002 D5).
- El guardado de la tabla ya existe (013): `SessionStates.RequireSavable` no deja montar una partida con un estado del hash que no se pueda guardar. Aquí se da de alta la tabla `species` en `SessionLoad`, sin la cual ninguna partida con plantas cargaría.
- Se monta como los caminos: `SessionVegetation` expone sus estados, sus procesos y un `Handle(queue)` vacío, y `GameSession` los añade. Así la 014, la 016b y la 029 no tocan `SessionStates.cs` ni `SessionProcesses.cs`.
- `GameSession.PurposeIds` incluye los propósitos de la 011.
- Montaje 040 queda absorbida en lo que toca a las plantas; lo dice la principal en su ficha.
- `vegetation` sigue entre los sistemas ausentes hasta que se sustituyan sus neutros; se anota en la ficha qué falta.

## Fuera de alcance
- Humedad, vigor y crecimiento (024).

## Archivos
> Al retomarla se recuentan: `SessionVegetation.cs` y `VegetationDayProcess.cs` ya existirán, creados por la 029 para la hierba.

- src/Simulation/Session/SessionVegetation.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionLoad.cs
- src/Simulation/Vegetation/VegetationDayProcess.cs (nuevo)
- Test: tests/Simulation.Tests/Session/SessionVegetationTests.cs (nuevo) y ProcessOrderGoldenTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 011, 013.
- Desbloquea: 014, 016b, 024, 029.
- Conflictos: `GameSession.cs` con r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
