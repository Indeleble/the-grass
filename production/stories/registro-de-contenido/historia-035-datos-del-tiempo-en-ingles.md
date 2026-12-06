# Historia 035: Datos del tiempo en inglés (ADR-0026 M-4)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado): parámetros `paso_mundo_s`, `pasos_por_s_max`, `dias_por_estacion`, `hora_inicio_h`
**Pruebas**: criterios de ADR-0026 (4) y ADR-0002 D1
**Requisitos**: TR-idioma-001, TR-datos-004
**ADR**: ADR-0026 (estado: aprobado); ADR-0002 (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: R2: carpeta `data/partida/tiempo/` → `data/game/time/`; archivos `time.jsonc` y `time.schema.json`; claves `world_step_s`, `max_steps_per_s`, `days_per_season`, `start_time_h`; conjunto y `x-owner` `time`; validador `time.step`.
**Versión del ADR**: 2026-12-06
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: nombres de datos en inglés, la unidad al final; una unidad de tiempo al final lleva su marca de flujo.
- Prohibido: valores de balance en el código; claves en español.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC035-1: `data/game/time/time.jsonc` y `time.schema.json` existen con las claves nuevas y los mismos valores; `data/partida/` desaparece. — `WorldTimeDataTests`, `DataFolderTests`
- [ ] CA-RC035-2: `WorldTimeBinding` lee las claves nuevas, se llama `time` y su validador es `time.step`. — `ParameterLoadingTests`, `WorldTimeDataTests`
- [ ] CA-RC035-3: `max_steps_per_s` acaba en unidad de tiempo, así que su esquema declara `x-flow: true` (tasa); la carpeta sigue validando. — `DataFolderTests`
- [ ] CA-RC035-4: los valores cargados son los de antes (60, 2400, 15, 06:00). — `WorldTimeDataTests`
- [ ] CA-RC035-5: se anota si el nombre del conjunto entra en el hash de datos (`ContentHashWriter`). — comprobación y nota

## Notas de implementación
- ADR-0026 pone `max_steps_per_s`; la regla de la historia 029 (campo acabado en `_s` declara su marca) lo obliga a llevar `x-flow`.
- Hash de datos: ver «Decisiones propias» (se comprueba en `ContentHashWriter`).

## Archivos
- data/game/time/time.jsonc (movido)
- data/game/time/time.schema.json (movido)
- src/Content/WorldTimeBinding.cs
- src/Content/SchemaConventions.cs (comentario)
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs, Datos/DataFolderTests.cs, Datos/ParameterLoadingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: test de esquema y de carga, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- Excepción P4: sin migración. El hash de datos real no está fijado en ningún test.
- Soak: no aplica si no cambia el comportamiento de `Simulation`.

## Dependencias
- Depende de: 034
- Desbloquea: 036a

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
