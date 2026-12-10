# Historia 001: Catálogo de sustratos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/cadena-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), regla 6
**Pruebas**: `docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md`, casos CA-11k y CA-11m
**Requisitos**: TR-mapa-006
**ADR**: ADR-0007 — Datos y convenciones (aprobado); ADR-0021 (aprobado)
**Resumen del ADR**: el contenido va en JSONC con esquema e IDs de texto estables, y los mods lo amplían.
**Versión del ADR**: la de su «Última verificación»
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contenido en `data/` con esquema, en inglés.
- Prohibido: decidir «roca» por el nombre del sustrato.
- Límite: como mucho 256 sustratos, mods incluidos.

## Criterios de aceptación
- [ ] CA-11m: cada sustrato declara `type` (`soil` o `rock`) y las cinco propiedades hidráulicas; si falta una, se rechaza nombrando el sustrato y la propiedad.
- [ ] CA-11k: un `granito` de tipo roca se trata como roca y una `marga` de tipo tierra como tierra; un sustrato sin tipo se rechaza.
- [ ] Los cinco del proyecto (roca, grava, arena, limo, arcilla) cargan con sus IDs en inglés.
- [ ] Con 257 sustratos la carga falla.

## Notas de implementación
- [PREGUNTA: aplicada la recomendada] Ruta `data/world/substrates/substrates.jsonc`. Los valores hidráulicos salen de las especificaciones de suelo e hidrología; lo que no tenga valor allí se pregunta, no se inventa.

## Fuera de alcance
- Usar las propiedades hidráulicas (suelo e hidrología).

## Archivos
- data/world/substrates/substrates.jsonc
- data/world/substrates/substrates.schema.json
- src/Content/SubstrateBinding.cs
- src/Simulation/MapGeneration/Substrate.cs
- tests/Simulation.Tests/Content/SubstrateDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SubstrateDataTests"` → `Con error: 50, Superado: 1, Total: 51`. El que pasa es `Binding_Names_AreTheEnglishOnes` (constantes de la firma). Motivo:
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Content.SubstrateBinding.get_Table()
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna
- Desbloquea: historias 003 y 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
