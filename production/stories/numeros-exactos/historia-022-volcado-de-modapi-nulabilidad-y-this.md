# Historia 022: El volcado de `ModApi` ve la nulabilidad que falta y `this`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-022
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: criterios de ADR-0021 D6
**Requisitos**: TR-mods-006
**ADR**: ADR-0021 — ModApi y mods (estado: aprobado), D6
**Resumen del ADR**: la superficie pública de `ModApi` está en una lista dorada y cada cambio sube la versión.
**Versión del ADR**: 2026-12-03
**Ensamblado**: tests (y la versión de `ModApi` si cambia el volcado)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: toda diferencia de contrato se ve en el volcado.
- Prohibido: cambiar la superficie pública de `ModApi`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] TD-115: el volcado distingue la nulabilidad en la lista de bases y en las restricciones de tipo, los atributos de análisis de nulos y el `this` de los métodos de extensión.

## Notas de implementación
- Si cambian líneas de la lista dorada solo por el formato, subir PARCHE.

## Archivos
- tests/Simulation.Tests/Arquitectura/ModApiSurface.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt
- src/ModApi/ModApi.csproj
- src/ModApi/ModApiInfo.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ModApiSurfaceAnnotationTests"`: 6 fallan, 1 pasa (`…BaseClassAndInterfaces` con `System.String`, el control sin nulos).
```
Describe_TellsNullabilityApartInTheBaseClassAndInterfaces(System.String?) — Assert.Contains() Failure: Item not found in collection
Describe_MarksNullableArgumentsOfBaseInterfaces — Assert.Contains() Failure: Item not found in collection
Describe_ListsNullAnalysisAttributesOfParametersAndResults — Actual: "…System.Boolean TryFind(out System.String? found)"  (falta [NotNullWhen(True)])
Describe_MarksTheReceiverOfExtensionMethods — Actual: "…System.Boolean IsBlank(System.String? text)"  (faltan el atributo y this)
Describe_ListsNullAnalysisAttributesOfFieldsAndProperties — Actual: "…field System.String Loose"  (falta [MaybeNull])
Describe_TellsNullabilityApartInTypeConstraints — Actual: "…ISurfaceMarker`1[System.String]>(TItem item)"  (esperado String?)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-021-deuda-del-volcado-de-modapi.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
