# Historia 002: Datos de desplazamiento, uso y pasarela

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: main (sesión admin, sin rama de historia)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), Parámetros
**Pruebas**: `pruebas.md` (en borrador), CA-20
**Requisitos**: TR-cam-009
**ADR**: ADR-0007 (aprobado); ADR-0014 (aprobado), D2
**Resumen del ADR**: los factores del coste del paso salen de `data/`; la tabla de Tobler es derivada.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `x-flow` en tasas y duraciones.
- Prohibido: constantes universales de Tobler en datos.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] Un archivo carga los factores de superficie por sustrato y sendero, barro (`exceso_barro_mm`, `dias_secado_barro`, `factor_barro`), vadeo, `histeresis_agua_m`, uso y sendero (`decaimiento_uso_dia`, umbrales, factor e infiltración del sendero), `freno_veg_max`, pasarela (alturas, pilares, madera y horas), `separacion_nodos_min_m` y `ajuste_terreno_max_m`.
- [ ] CA-20: `umbral_borrado_sendero` ≥ `umbral_sendero` e `histeresis_agua_m` ≥ `profundidad_vadeable_max_m` se rechazan nombrándolo.
- [ ] Los parámetros ya presentes en `limits.jsonc` no se duplican.

## Notas de implementación
- `velocidad_base_m_s` es de colonos/transporte: no entra aquí.
- Los nombres en inglés van al glosario (informe).

## No cuadra con el código existente (anotado por r4-base, 2026-12-11)
- No implementada: depende de la 001 (no hecha) y registrar `movement.jsonc` exige tocar `tools/SimCli/Program.cs`, `tests/Simulation.Tests/Content/DataFolderTests.cs` y `tests/Simulation.Tests/Time/WorldTimeDataTests.cs` (cargadores de toda `data/`), fuera de lo reclamado. Añadirlos a «Archivos» (con ellos, 6 sin contar tests si el binding y el validador son dos archivos más).

## Fuera de alcance
- Los límites de las uniones (ya en `junctions.jsonc`, completar solo si falta alguno: se anota).

## Archivos
- data/logistics/roads/movement.jsonc
- data/logistics/roads/movement.schema.json
- src/Content/RoadMovementBinding.cs
- src/Content/RoadMovementValidator.cs
- tools/SimCli/Program.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs
- tests/Simulation.Tests/Content/RoadMovementDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadMovementDataTests"`: 14 tests, los 14 en error.
```
System.IO.FileNotFoundException : Could not find file '...\data\logistics\roads\movement.jsonc'.
System.NotImplementedException : The method or operation is not implemented.
Con error: 14, Superado: 0, Total: 14
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-001-tipos-de-camino-en-datos.md
- Desbloquea: historias 009, 012, 014, 015 y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
