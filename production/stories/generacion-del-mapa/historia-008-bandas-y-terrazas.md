# Historia 008: Relieve base: bandas del valle y terrazas

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/generacion-del-mapa-008-bandas-y-terrazas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 3 y 4
**Pruebas**: `pruebas.md` de generación, CA-05a, CA-05b, CA-05c y CA-05f
**Requisitos**: TR-mapa-008, TR-mapa-009
**ADR**: ADR-0009 D1, D4, D6, D9 (aprobado)
**Resumen del ADR**: relieve por trozo puro, por proyección sobre el eje del valle y perfil por bandas; la altura se cuantiza a `int32` al final.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: una fase por trozo no lee otros trozos.
- Prohibido: acumuladores de `double` entre hilos.
- Límite: parte de los 5 s de generación.

## Criterios de aceptación
- [ ] CA-05a y CA-05b: la perpendicular recorre las formas en orden y hay `niveles_terraza` terrazas.
- [ ] CA-05c y CA-05f: borde de cada escarpe y desnivel de cada terraza, ± 1 unidad en el centro de celda.
- [ ] Un trozo calculado solo es igual que dentro de la generación completa.

## Notas de implementación
- Las bandas se miden sobre el eje del valle, no sobre el cauce.

## Fuera de alcance
- Ramblas, meandros, charca (010 y 009) y ruido (011).

## Archivos
- src/Simulation/MapGeneration/ValleyProjection.cs
- src/Simulation/MapGeneration/ValleyProfile.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/ValleyForm.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/ValleyProfileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~ValleyProfileTests` → «Con error: 8, Superado: 0, Total: 8»: las firmas de `ChunkRelief` y `ReliefStep` lanzan `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 007
- Desbloquea: historias 009 y 010

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
