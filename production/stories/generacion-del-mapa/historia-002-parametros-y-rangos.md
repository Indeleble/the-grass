# Historia 002: Parámetros de generación y sus rangos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/cadena-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), «Parámetros»
**Pruebas**: `pruebas.md` de generación, CA-21
**Requisitos**: TR-mapa-006, TR-mapa-008
**ADR**: ADR-0009 D14 (aprobado); ADR-0007 (aprobado)
**Resumen del ADR**: los parámetros de diseño van con los nombres de la especificación y los técnicos de forma (`tec_*`) en un bloque aparte, en datos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content y Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: balance en `data/`, con unidad en el nombre y en inglés.
- Prohibido: valores de diseño en el código.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] CA-21: cada parámetro de la tabla, fuera de su rango seguro, se rechaza nombrándolo.
- [ ] Los valores propuestos de la tabla cargan como registro tipado, incluido el bloque técnico.
- [ ] El registro entra en la forma canónica del hash de datos.

## Notas de implementación
- Archivo `data/world/map_generation/map_generation.jsonc`; claves en inglés según ADR-0026.
- No se duplican los parámetros de otros dueños (`espesor_capa_m`, los de caminos, `dias_max_asentamiento`).

## Fuera de alcance
- Historia 003: restricciones entre parámetros.

## Archivos
- data/world/map_generation/map_generation.jsonc
- data/world/map_generation/map_generation.schema.json
- src/Content/MapGenerationBinding.cs
- src/Simulation/MapGeneration/MapGenerationData.cs
- tests/Simulation.Tests/Content/MapGenerationDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~MapGenerationDataTests"` → `Con error: 339, Superado: 1, Total: 340`. El que pasa es `Binding_Names_AreTheEnglishOnes` (los nombres son constantes de la firma). Motivo de los demás, p. ej.:
```
MapGenerationDataTests.BaseData_TechnicalShape_HasTheValuesOfTheAdr
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Content.MapGenerationBinding.get_Parameters()
MapGenerationDataTests.ContentHash_TheSameValues_IsTheSame
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.MapGeneration.MapGenerationData.WriteCanonical(ContentHashWriter writer)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna
- Desbloquea: historias 003, 006 y siguientes

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
