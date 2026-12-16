# Historia 015: Datos de franjas y velocidades y su validación

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Sesión**: normal
> **Rama**: la de la sesión que la retome
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11 (latencia) y «Parámetros»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-30, CA-31, CA-32, CA-35, CA-35b, CA-35c, CA-56, CA-21e
**Requisitos**: TR-tiempo-010, TR-tiempo-015
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D9 (excepción de tramos largos); ADR-0007 (D11, datos de presentación); ADR-0011; ADR-0026 (nombres en inglés); ADR-0029 D1 y D8
**Resumen del ADR**: `max_step_real_s` se valida solo en velocidades ≥ 1x; los datos de presentación se cargan con el mismo cargador y quedan fuera del hash.
**Ensamblado**: Content, Game (una clase sin motor) y Presentation (un nombre)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: `max_step_real_s` solo a ≥ 1x; comparaciones exactas.
- Prohibido: recortar valores fuera de rango; valores de diseño en código.
- Límite: sin presupuesto propio.

## Estado comprobado en `main` (2026-12-14)
| Pieza | Estado |
|---|---|
| `TimeSettings` y `TimeSettingsValidator` (`src/Presentation/Time/`), con sus tests | **Hecho** (CA-30, 31, 32, 35, 35b, 35c y 21e) |
| Franjas en datos: `data/game/time/day_bands.jsonc`, su esquema, `DayBandsBinding` y sus reglas | **Hecho** (montaje 003). No se repiten en otro archivo |
| Velocidades y demás parámetros de presentación en `data/` | **Falta** |
| Entregar franjas y parámetros a `Presentation` como `TimeSettings` y validarlos al arrancar | **Falta** |

## Criterios de aceptación
- [x] CA-30 y CA-31: franjas con un solo defecto (suma, solape, duración mínima, sin peso 1, peso fuera de 0,02–1, límites no múltiplos) se rechazan nombrando franja o parámetro.
- [x] CA-32 y CA-35b: `speeds` (cinco, crecientes, 0,1–100, con el 1) y el máximo de F4 frente a `max_steps_per_s`, exacto.
- [x] CA-35, CA-35c y CA-21e: rangos y latencia acotada solo a ≥ 1x, con fronteras exactas.
- [x] CA-H015-1: `data/game/time/presentation.jsonc` (con su esquema) se carga como tabla de presentación: fuera del `ContentSet` y de su hash. Los valores, los de «Parámetros» de la especificación.
- [x] CA-H015-2: `BaseGameContent` entrega a quien la pida la carga con sus datos de presentación; `TimeSettingsBootstrap` reúne esa tabla y `day_bands` en un `TimeSettings` y lo pasa por `TimeSettingsValidator` con `world_step_s` y `max_steps_per_s`. Con el `data/` real no hay errores.
- [x] CA-H015-3: un valor inválido en una copia de `data/` hace fallar la carga del arranque nombrando el parámetro; todos los errores en una pasada. Los decimales se leen exactos desde el texto, con como mucho 3 cifras.
- [x] CA-H015-4: el validador nombra las franjas `day_bands`, la clave de `data/` (hoy dice `day_slots`).

## Notas de implementación
- Valores de la especificación (comprobarlos contra «Parámetros» antes de escribirlos):
  ```
  day_real_s 600 · slot_min_real_s 1 · max_step_real_s 1 · speeds 0.1, 0.25, 1, 5, 50
  auto_pause_by_default true · auto_pause_cooldown_days 2 · resume_guard_ms 500 · guard_notice_s 2
  real_speed_window_s 3 · real_speed_show_frac 0.9 · real_speed_hide_frac 0.95 · balance_tolerance_frac 0.02
  ```
- La tabla de presentación tiene una sola entrada con su `id`, porque los archivos de parámetros (`ParameterBinding`) entran en el hash y las tablas de presentación no.
- Los campos que acaban en `_s` y `_days` declaran `x-flow: false`; los decimales, su `x-class` (lo exige `DataFolderTests`).
- `[PREGUNTA: aplicada la recomendada]`: los rangos seguros siguen como constantes del validador; el esquema solo fija la forma.
- `Presentation` no puede referenciar `Content` (ADR-0027 D7): la copia de tipos va en `Game`, sin tipos del motor, como `PoEntryMapper`, y `tests/Presentation.Tests` la compila enlazada.
- SimCli carga por `BaseGameContent`: no hay que tocarlo. No valida las velocidades; las valida quien las usa.

## Fuera de alcance
- Pantalla de datos no válidos (CA-35d). Usar `TimeSettings` en la partida: herramientas-de-trazado 007 (`HostedGame`).

## Archivos
1. data/game/time/presentation.jsonc (nuevo)
2. data/game/time/presentation.schema.json (nuevo)
3. src/Content/TimePresentationBinding.cs (nuevo)
4. src/Content/BaseGameContent.cs
5. src/Game/TimeSettingsBootstrap.cs (nuevo)
6. src/Presentation/Time/TimeSettingsValidator.cs (solo CA-H015-4)

Tests (no cuentan): tests/Presentation.Tests/Time/TimeSettingsBootstrapTests.cs (nuevo), tests/Presentation.Tests/Time/TimeSettingsValidatorTests.cs y tests/Presentation.Tests/Presentation.Tests.csproj.

`BaseGameContent.cs` lo tocan también render 006a, 006b, 015a y 015b: no van a la vez.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema y las validaciones cruzadas, en verde.
**Fallo inicial** (parte hecha, 2026-12-11): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TimeSettingsValidatorTests"` → 78 de 78 con error (`NotImplementedException` en `TimeSettingsValidator.Validate`).
**Verde final** (parte hecha): `--filter "FullyQualifiedName~Presentation.Tests.Time"` → 133 correctas.
**Fallo inicial y verde final de lo que queda** (2026-12-14, sesión r167-reloj):
- Fallo inicial (`0dff0101`): `--filter "FullyQualifiedName~Presentation.Tests.Time.TimeSettings"` → 12 con error: 6 de `TimeSettingsBootstrapTests` (`NotImplementedException` o falta `presentation.jsonc`) y 6 de `TimeSettingsValidatorTests` (dice `day_slots`, se espera `day_bands`).
- Verde final (`9f53b9a6`): `Presentation.Tests.Time` → 280 correctas. Rápidas: Presentation 1369 y Simulation 7770 correctas. Ha hecho falta añadir la tabla a la lista de bindings de `tests/Simulation.Tests/Time/WorldTimeDataTests.cs` (la ruta se reclamó en la sesión).
- Esquema: `presentation.schema.json` versión 1, nuevo, sin migración. Valores de balance: los de «Parámetros», sin cambios.

## Revisión de código
Fecha: 2026-12-11 · Veredicto de la parte hecha: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `src/Presentation/Time/{TimeSettings,TimeSettingsValidator}.cs`
1. Mensajes sin archivo ni línea: el validador recibe valores ya tipados. — Consecuencia: un modder no ve la línea del dato erróneo. — Propuesta: resolverlo al escribir `TimeSettingsBootstrap` (decir al menos el archivo) o anotarlo como deuda.

Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: TimePresentationBinding, BaseGameContent, TimeSettingsBootstrap, TimeSettingsValidator, data/game/time/presentation.*
1. `Load` y `LoadWithPresentation` repetían cómo se construye el cargador. — Consecuencia: una lista nueva podía acabar en uno y no en el otro. — Propuesta: arreglado en el commit de refactor siguiente.
2. Los errores de tiempo ya nombran el archivo y el parámetro (`ContentLoadException`, como el resto de la carga), pero no la línea. — Consecuencia: un modder busca la clave a mano en un archivo corto. — Propuesta: deuda (disparador: pantalla de datos no válidos, CA-35d).

## Dependencias
- Depende de: historia 014 de esta épica, registro-de-contenido 012 y montaje 003 y 004 (todas en `main`).
- Desbloquea: historia 016 de esta épica y herramientas-de-trazado 007.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia: datos de presentación, fuera del hash.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
