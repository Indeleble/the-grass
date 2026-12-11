# Historia 011: Guardado por trozos editados

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r2-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D10; `docs/40-decisiones/adr-0012-guardado-y-carga.md`, D1 y D5
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-mapa-005 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado); ADR-0008 (aprobado)
**Resumen del ADR**: se guarda la altura completa de los trozos editados y las capas dispersas enteras; al cargar se regenera el valle y se sobrescriben esos trozos.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: semilla + trozos editados enteros + capas dispersas; la lista de trozos editados se guarda y no entra en el hash.
- Prohibido: guardar la base de la columna o la referencia de F3.
- Límite: la copia para guardar solo copia, no serializa tablas grandes en el hilo de la simulación.

## Criterios de aceptación
- [ ] GIVEN una rejilla editada WHEN se exporta y se importa sobre el mismo terreno inicial THEN el hash es igual que sin guardar.
- [ ] GIVEN un solo trozo editado WHEN se exporta THEN solo va la altura de ese trozo; un terreno sin ediciones exporta cero trozos.
- [ ] GIVEN el contenido cargado con los sustratos en otro orden WHEN se importa THEN el resultado es el mismo; un ID que falta, un índice de trozo fuera de rango o filas desordenadas lanzan `InvalidDataException`.
- [ ] GIVEN una copia tomada con `CaptureForSave` WHEN la rejilla cambia después THEN la copia escribe el estado de antes.
- [ ] Rendimiento: medir copia y exportación con el 5 % de los trozos editados a 4 km.

## Notas de implementación
- `ISavableState`: `ExportState` se aparta de `WriteState` porque no escribe la altura de los trozos sin editar y sí la lista de editados.
- Los derivados se reconstruyen en `RebuildDerived`, no al importar.
- El terreno inicial lo entrega quien regenera el valle (generación del mapa); en los tests, uno fijo.

## Fuera de alcance
- Filtro F y compresión (contenedor del archivo, épica de guardado), instantánea opcional de ADR-0012 D6 y la propia regeneración.

## Archivos
- src/Simulation/World/Terrain/TerrainGridSaving.cs
- src/Simulation/World/Terrain/EditedChunks.cs
- src/Simulation/World/Terrain/TerrainGridSnapshot.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- tests/Simulation.Tests/World/Terrain/TerrainSavingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter FullyQualifiedName~TerrainSavingTests`, solo con firmas:
```
Con error!  - Con error: 24, Superado: 0, Total: 24
System.NotImplementedException : The method or operation is not implemented.  (ExportState, ImportState, CaptureForSave)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 010
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
