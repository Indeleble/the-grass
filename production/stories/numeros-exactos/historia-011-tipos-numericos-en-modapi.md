# Historia 011: Test de superficie de `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-numeros-011
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: criterios de ADR-0021 («Criterios de validación» 6, parte de superficie)
**Requisitos**: TR-determinismo-003, TR-determinismo-004 (su parte para mods)
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1, D6, D12; ADR-0004 (estado: aprobado)
**Resumen del ADR**: los tipos numéricos ya nacen en `TheGrass.ModApi.Numerics`; `ModApi` lleva versión semántica (`ModApiInfo.Version`, `0.x` hasta el cargador) y su superficie pública se compara con una lista dorada.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0004 2026-11-30
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo BCL, contratos con versión; todo cambio de la superficie actualiza la lista dorada y la versión.
- Prohibido: referenciar Godot, `Simulation`, `Content`, `Presentation` ni `Game`; duplicar los tipos numéricos en `Simulation`; `float`; JsonSchema.Net u otro paquete externo.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N011-1: GIVEN el ensamblado `TheGrass.ModApi` WHEN se enumeran sus tipos y miembros públicos en orden ordinal THEN coinciden línea a línea con la lista dorada del repositorio.
- [ ] CA-N011-2: GIVEN una superficie de prueba con un miembro añadido, quitado o con la firma cambiada WHEN se compara THEN el test falla y nombra el tipo y el miembro.
- [ ] CA-N011-3: GIVEN `ModApiInfo.Version` THEN es `MAYOR.MENOR.PARCHE` con MAYOR = 0, y la versión del ensamblado es `MAYOR.MENOR.0.0`.
- [ ] CA-N011-4 (sugerencia de `/revisar-codigo` de la historia 013, 2026-12-04): GIVEN el ensamblado `TheGrass.ModApi` WHEN se leen sus referencias THEN no referencia `TheGrass.Simulation`, `TheGrass.Content`, `TheGrass.Presentation` ni `TheGrass.Game` (ADR-0021, pautas); hoy `ReferenciasProhibidasTests` solo prohíbe Godot.
- [ ] Determinismo: el volcado de la superficie no depende del orden de la reflexión.
- [ ] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- La lista dorada nace con los tipos numéricos ya creados (historias 013, 002, 012, 014, 003, 007 a 009); la 014 añade `IComparable<T>` en las cuatro magnitudes y en `Ratio`, y los operadores `< > <= >=` de `Ratio`.
- Desde esta historia, toda historia que cambie la superficie de `ModApi` actualiza `modapi-superficie.txt` y la versión según D6.
- `DetMath.Version` no es la versión de `ModApi`.

## Fuera de alcance
- Compatibilidad F1 y `1.0.0` (cargador, vertical slice: registro-de-contenido 014 y 015).

## Archivos
- src/ModApi/ModApiInfo.cs
- src/ModApi/ModApi.csproj (versión del ensamblado)
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt
- tests/Simulation.Tests/Arquitectura/ReferenciasProhibidasTests.cs (CA-N011-4)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModApiSurfaceTests" --logger "console;verbosity=minimal"` (solo firmas: `ModApiSurface` sin cuerpo y `ModApiInfo.Version = ""`)
```
Con error: 11, Superado: 0, Total: 11
ModApi_SurfaceMatchesTheGoldenList, Describe_* (3), AssertMatches_* (5):
   System.NotImplementedException : The method or operation is not implemented.
Version_IsSemanticWithMajorZero:
   Assert.Matches() Failure: Pattern not found in value — Value: ""
AssemblyVersion_IsMajorMinorOfTheApiVersion:
   ModApiInfo.Version does not parse.
```
CA-N011-4 no tiene fallo inicial: `ReferenciasProhibidasTests` ya prohíbe en `ModApi` los cuatro ensamblados (filas `ReferenciaVetada_SeDetecta` y `Ensamblado_NoReferenciaNadaProhibido`), así que no se ha tocado.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-009-distribuciones.md; historia-003-acumulador-racional.md; historia-002-cantidades-por-magnitud.md
- Desbloquea: production/stories/azar-determinista/historia-008-azar-de-mods.md; production/stories/comandos/historia-015-comandos-en-modapi.md; production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
