# Historia 027: Validadores de parámetros y reglas condicionales de la raíz

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-cargador-b
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-003, TR-datos-006
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0002 (estado: aprobado), D1
**Resumen del ADR**: validación al arrancar con todos los errores juntos; el paso de mundo se valida en `data/`.
**Versión del ADR**: ADR-0007 2026-11-30; ADR-0002 2026-12-01
**Ensamblado**: Content, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún dato no válido llega a `Simulation` sin error de datos.
- Prohibido: la misma regla escrita en dos sitios.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-122: un archivo de parámetros lleva sus validadores consigo: quien carga no puede olvidarlos. La regla «el paso divide 1.800 s» está escrita en un solo sitio.
- [ ] TD-119: una regla de la lista escrita bajo `if`, `anyOf`, `oneOf`, `not` o `dependentSchemas` en la raíz de un esquema de tabla se señala como error del esquema, y un test lo comprueba sobre los esquemas de `data/`.

## Fuera de alcance
- Aplicar esas reglas condicionales a las capas.

## Archivos
- src/Content/ParameterBinding.cs
- src/Content/WorldTimeBinding.cs
- src/Content/ContentLoader.cs
- src/Content/LayerTableSchema.cs
- src/Content/ErrorMessages.cs
- src/Simulation/Time/Calendar.cs
- tests/Simulation.Tests/Datos/

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test TheGrass.sln --filter "FullyQualifiedName~Datos|FullyQualifiedName~Time"` → 34 fallan, 777 pasan (solo con firmas).

```
CalendarTests.IsWorldStep_… / FallsOnAStep_…                      System.NotImplementedException
ParameterLoadingTests.Load_ValidatorCarriedByTheBinding_…         System.NotImplementedException
ParameterLoadingTests.LoadWithMods_ModThatBreaksACheckOfABinding_… System.NotImplementedException
WorldTimeDataTests (sin dar el validador al cargador): paso 7 o 128 → Assert.Throws() Failure: No exception was thrown
WorldTimeDataTests hora "06:00\n" sin el validador                → excepción de Calendar/tipado, fuera de la lista de errores
LayerValidationTests.TryBuild_ListRuleUnderARootCondition_…       Assert.False() Failure
ContentLoaderLayerTests.Load_ListRuleUnderARootCondition_…        Assert.Throws() Failure: No exception was thrown
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-026-ocultos-mensajes-y-nombres-de-parametros.md
- Desbloquea: bucle-y-hash 012 (SimCli)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
