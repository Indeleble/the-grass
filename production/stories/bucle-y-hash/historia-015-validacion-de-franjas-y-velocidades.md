# Historia 015: Datos de franjas y velocidades y su validación

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11 (latencia) y «Parámetros»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-30, CA-31, CA-32, CA-35, CA-35b, CA-35c, CA-56, CA-21e
**Requisitos**: TR-tiempo-010, TR-tiempo-015
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D9 (excepción de tramos largos); ADR-0007; ADR-0011
**Resumen del ADR**: `paso_real_max_s` se valida solo en velocidades ≥ 1x; los datos de presentación se cargan con el mismo cargador.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: `paso_real_max_s` solo a ≥ 1x; comparaciones exactas.
- Prohibido: recortar valores fuera de rango; valores de diseño en código.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-30 y CA-31: franjas con un solo defecto (suma, solape, duración mínima, sin peso 1, peso fuera de 0,02–1, límites no múltiplos) se rechazan nombrando franja o parámetro.
- [ ] CA-32 y CA-35b: `velocidades` (cinco, crecientes, 0,1–100, con el 1) y el máximo de F4 frente a `pasos_por_s_max`, exacto.
- [ ] CA-35, CA-35c y CA-21e: rangos y latencia acotada solo a ≥ 1x, con fronteras exactas.
- [ ] Parseo: horas `"hh:mm"` como en la historia 004; un decimal con más de 3 cifras se rechaza; todos los errores en una pasada.

## Notas de implementación
- De la 004 (2026-12-05): la validación del máximo de F4 contra `pasos_por_s_max` necesita las franjas y no se hizo allí; comprobar que esta historia la recoge.
- CA-56 y la frase «la validación comprueba la latencia en todas las velocidades» de la regla 11 quedan superadas por la excepción de tramos largos (ADR-0002 D9): a 0,1x y 0,25x no se valida. La corrección de CA-56 y de la regla 11 está aplicada (2026-12-05).
- CA-32 se lee con cinco velocidades (nota de `pruebas.md`).

## Fuera de alcance
- Pantalla de datos no válidos (CA-35d, Presentación de interfaz).

## Archivos
- data/partida/tiempo/presentacion.jsonc
- data/esquemas/partida-tiempo-presentacion.schema.json
- src/Presentation/Time/TimeSettings.cs
- src/Presentation/Time/TimeSettingsValidator.cs
- tests/Presentation.Tests/Time/TimeSettingsValidatorTests.cs

*Rutas de datos y esquema: las que fije registro-de-contenido 012.*

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema y las validaciones cruzadas, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TimeSettingsValidatorTests"` → 78 de 78 con error (`NotImplementedException` en `TimeSettingsValidator.Validate`).
**Verde final** (lo rellena /dev-story): `--filter "FullyQualifiedName~Presentation.Tests.Time"` → 133 correctas.

## Estado a 2026-12-11 (sesión r3-tiempo): falta el dato y su enlace
Hecho: `TimeSettings` y `TimeSettingsValidator` (CA-30, 31, 32, 35, 35b, 35c y 21e; decimales a milésimas; todos los errores en una pasada).

**No hecho:** el archivo de `data/`, su esquema, su enlace de carga y el parseo desde texto. Un `.jsonc` nuevo en `data/` sin enlace hace fallar toda carga (`ContentLoader.Unclaimed`), así que exige a la vez tocar `src/Content/` (enlace como tabla de presentación, `TableBinding.Presentation`, fuera del hash), `tools/SimCli/Program.cs` y `tests/Simulation.Tests/Content/DataFolderTests.cs`: nada de ello está reclamado por la sesión y SimCli no se podía cambiar. Para la principal (rutas en inglés, ADR-0026): `data/game/time/presentation.jsonc` y su esquema, con estos valores de la especificación:

```
day_real_s 600 · slot_min_real_s 1 · max_step_real_s 1 · speeds 0.1, 0.25, 1, 5, 50
day_slots 22:00-06:00 0.06 · 06:00-07:30 1 · 07:30-12:00 0.6 · 12:00-13:30 1 · 13:30-17:00 0.6 · 17:00-22:00 1
auto_pause_by_default true · auto_pause_cooldown_days 2 · resume_guard_ms 500 · guard_notice_s 2
real_speed_window_s 3 · real_speed_show_frac 0.9 · real_speed_hide_frac 0.95 · balance_tolerance_frac 0.02
```

Decisiones propias:
- Los rangos seguros de la especificación están como constantes del validador (`[PREGUNTA: aplicada la recomendada]`: cuando exista el esquema, decidir si se quedan en los dos sitios).
- `balance_tolerance_frac` se valida aquí porque está en la tabla de CA-35c, aunque no lo use la presentación.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `src/Presentation/Time/{TimeSettings,TimeSettingsValidator}.cs`
1. Mensajes sin archivo ni línea: el validador recibe valores ya tipados. — Consecuencia: un modder no ve la línea del dato erróneo. — Propuesta: deuda (disparador: al escribir el enlace de carga).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-014-duraciones-reales-y-franjas.md; production/stories/registro-de-contenido/historia-012-datos-de-presentacion.md
- Desbloquea: historia 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
