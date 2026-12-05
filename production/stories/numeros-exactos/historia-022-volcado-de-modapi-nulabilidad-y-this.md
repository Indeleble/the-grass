# Historia 022: El volcado de `ModApi` ve la nulabilidad que falta y `this`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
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
- [x] TD-115: el volcado distingue la nulabilidad en la lista de bases y en las restricciones de tipo, los atributos de análisis de nulos y el `this` de los métodos de extensión. — `ModApiSurfaceAnnotationTests`

## Notas de implementación
- Si cambian líneas de la lista dorada solo por el formato, subir PARCHE.

## Archivos
- tests/Simulation.Tests/Arquitectura/ModApiSurface.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceMetadata.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfacePromises.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceAnnotationTests.cs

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
`dotnet test TheGrass.sln`: 2404 (Simulation) + 55 (Presentation) pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` limpio.

## Desviaciones
- Implementada por la propia sesión, sin agente programador (ahorro de tokens).
- No consta un `/story-readiness` previo.
- Dos líneas esperadas del primer commit de test estaban mal: `[AllowNull]` y `[MaybeNull]` de una propiedad constan en el accesor, no en la propiedad. Corregidas en commit aparte antes del `feat`.

## Decisiones propias
- Formato: atributos entre corchetes sin el sufijo `Attribute`, en orden ordinal, delante del elemento; `this ` tras los atributos del primer parámetro (`ModApiSurface.cs`, `ModApiSurfacePromises.cs`).
- Lista cerrada: los once atributos de análisis de nulos de `System.Diagnostics.CodeAnalysis` (`ModApiSurfacePromises.cs`).
- La nulabilidad de interfaces y restricciones se lee de los metadatos del ensamblado: reflexión no la expone (`ModApiSurfaceMetadata.cs`).
- Una interfaz que solo llega por la clase base se escribe sin marcas; consta en la línea de la base (`ModApiSurface.cs`).
- Sin cambios en la lista dorada: no se sube la versión de `ModApi`.
- Añadido tras la revisión, fuera de TD-115: la restricción `unmanaged` se escribe como tal y no como `struct` (test antes que arreglo).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-021-deuda-del-volcado-de-modapi.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 1 de 1 (aplazados: ninguno) · **Desviaciones**: sin `/story-readiness` previo; implementada sin agente programador; archivos distintos de los previstos; arreglo de `unmanaged` fuera de TD-115; dos líneas esperadas corregidas antes del `feat` (todas aceptadas por el usuario o anotadas arriba) · **Evidencias**: `ModApiSurfaceAnnotationTests`; build sin warnings, 2404 + 55 tests en verde y formato limpio al cierre; soak N/A (solo cambian tests)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencia sobre el tamaño de `ModApiSurface.cs`: descartada) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
Las seis de «Decisiones propias» (formato de atributos y `this`, lista cerrada de once atributos, lectura desde metadatos, interfaces heredadas sin marcas, sin subir la versión de `ModApi`, `unmanaged`) · se quedan, 2026-12-05
