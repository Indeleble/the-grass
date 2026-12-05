# Historia 029: Marca obligatoria de tasa o duración

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-cargador-c
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 (unidades) y ADR-0004 D4
**Requisitos**: TR-datos-004
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: la unidad va en el nombre del campo y las cantidades se convierten desde el texto.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún campo con unidad de tiempo se interpreta sin que el esquema diga qué es.
- Prohibido: deducir del nombre si es tasa o duración.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC029-1 (decisión 9, 2026-12-05): un campo cuyo nombre termina en una unidad de tiempo declara en su esquema si es duración o tasa; si no lo declara, es un error del esquema.
- [ ] CA-RC029-2: leer como duración un campo marcado como tasa, o al revés, falla con un motivo claro.
- [ ] CA-RC029-3: el esquema de `data/partida/tiempo/` lleva la marca y la carpeta `data/` sigue validando.

## Notas de implementación
- El nombre de la marca no lo fija ningún ADR: aplicar la recomendada y marcar `[PREGUNTA]`. La regla para `.claude/rules/data.md` la escribe la principal.

## Archivos
- src/Content/SchemaConventions.cs
- src/Content/QuantityConverter.cs
- src/Content/SchemaTree.cs
- src/Content/ErrorMessages.cs
- data/partida/tiempo/tiempo.schema.json
- tests/Simulation.Tests/Datos/

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TimeMarkTests|FullyQualifiedName~DataFolderTests|FullyQualifiedName~BaseData_WorldStep"` → 27 fallan, 16 pasan (casos frontera y `DataFolderTests`). Firmas vacías: `JsoncDocument.DescribeWith` y `QuantityConverter.TryRate` lanzan `NotImplementedException`.
```
Check_TimeFieldWithoutMark_IsAnError(name: "espera_s") [FAIL]  Expected: ["a.schema.json:1 [espera_s] falta «x-flujo» en un c"···]  Actual: []
Check_TimeFieldMarkedBothWays_IsAnError [FAIL]  Expected: 1  Actual: 0
TryDuration_FieldMarkedAsARate_ThrowsSayingSo, Load_ParameterMarkedAsARate_FailsWhenReadAsADuration [FAIL]  Expected: typeof(System.ArgumentException)
BaseData_WorldStep_IsMarkedAsADuration [FAIL]  System.NotImplementedException (JsoncDocument.DescribeWith)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-028-referencias-entre-esquemas.md
- Desbloquea: los primeros esquemas con tasas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
