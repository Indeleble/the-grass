# Historia 056: El subpaso de humedad, repartido entre hilos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r767-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Origen**: hallazgos 1 (medio) y 2 (menor) de la revisión previa r768 de `sesion/r767-humedad` (`previa-r767-humedad.md`), sobre la [032a](historia-032a-humedad-subpaso-normal.md) y la [032b](historia-032b-humedad-tormenta-y-percolacion.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F2, F4, F7
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D7, D12; ADR-0002 (aprobado), D6
**Resumen del ADR**: el resultado no depende de los hilos; las particiones salen del mapa.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H056-1: la infiltración de la lámina y la evaporación libre se reparten por filas del mapa con `IPartitionRunner` y dan lo mismo en cualquier orden y con 1 y 16 hilos, también con cobertura y orilla.
- [ ] CA-H056-2: la cobertura de la orilla se lee de la lámina con la que empieza la pasada: dos celdas iguales que se dan sombra evaporan lo mismo.
- [ ] CA-H056-3: el lateral prepara su copia por filas y calcula H una vez por celda, con el mismo resultado que antes.
- [ ] CA-H056-4: `SoilBucket` no guarda nada por celda.
- [ ] CA-H056-5: medido a 4 km con 16 hilos, el subpaso de humedad no pasa de 40 ms, ni con el 3 % del mapa con agua ni inundado. Si pasa, decide el usuario.

## Archivos
- src/Simulation/Water/Infiltration.cs
- src/Simulation/Water/OpenWaterEvaporation.cs
- src/Simulation/Water/LateralMoisture.cs
- src/Simulation/Water/SoilBucket.cs
- src/Simulation/Water/SoilStep.cs
- Test: `InfiltrationTests`, `OpenWaterEvaporationTests`, `LateralMoistureTests`, `SoilBucketTests`, `SoilStepTests`

## Fuera de alcance
- La pasada de la tormenta (cumple su presupuesto en un hilo). Hallazgos 3 a 6: van en las fichas 032a y 032b.

## Dependencias
- Depende de: 032a, 032b.
- Desbloquea: 033a.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SoilBucketTests|FullyQualifiedName~InfiltrationTests|FullyQualifiedName~OpenWaterEvap|FullyQualifiedName~LateralMoistureTests|FullyQualifiedName~SoilStepTests" -m:1` con solo las firmas: 4 fallan, 70 pasan.
- `Run_ReadsTheShoreOfTheSheetAtItsStart`: `Assert.Equal() Failure: Expected: 210696, Actual: 237238`.
- `Sheet_SharedOutByRows_…`: `Assert.Equal() Failure: Expected: 20, Actual: 0` (ninguna pasada repartida).
- `Run_SharedOutByRows_…`: `Assert.NotEmpty() Failure: Collection was empty`.
- `ABucket_KeepsNothingPerCell`: `Assert.True() Failure: Actual: False`.
