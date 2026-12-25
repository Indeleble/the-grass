# Historia 056: El subpaso de humedad, repartido entre hilos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-25)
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
- [x] CA-H056-1: la infiltración de la lámina y la evaporación libre se reparten por filas del mapa con `IPartitionRunner` y dan lo mismo en cualquier orden y con 1 y 16 hilos, también con cobertura y orilla. — `Sheet_SharedOutByRows_…`, `Run_SharedOutByRows_…`.
- [x] CA-H056-2: la cobertura de la orilla se lee de la lámina con la que empieza la pasada: dos celdas iguales que se dan sombra evaporan lo mismo. — `Run_ReadsTheShoreOfTheSheetAtItsStart`.
- [x] CA-H056-3: el lateral prepara su copia por filas y calcula H una vez por celda, con el mismo resultado que antes. — `TheResult_IsTheSameInAnyOrderAndWith1Or16Threads` y el hash del banco.
- [x] CA-H056-4: `SoilBucket` no guarda nada por celda. — `ABucket_KeepsNothingPerCell`.
- [x] CA-H056-5: medido a 4 km con 16 hilos, el subpaso de humedad no pasa de 40 ms, ni con el 3 % del mapa con agua ni inundado. Si pasa, decide el usuario. — Medido abajo: cumplen las medianas.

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

**Verde final**: el mismo filtro, en verde.
- Batería única de la rama: rápidas de la solución, 9.391 de simulación (1 omitido) y 2.408 de presentación, 0 fallan; lentas de `Water` 21 y de `Session` 30, 0 fallan; `dotnet format` sin cambios.
- SimCli `--seed 1 --days 1`: 12:00 `85950f9b58720786` y 24:00 `6a4b46b6f363a794`, los de antes: la partida no monta el suelo hasta la 033a, así que no hace falta soak.

**Presupuesto** (2.048 × 2.048 celdas, 16 hilos, Release, en caliente, sin otra compilación en marcha; banco temporal con humedad inicial aleatoria, desfavorable para el lateral; no guardado). Coste añadido por el subpaso, con 20 subpasos por ejecución; «ahora» son 3 ejecuciones:

| Mapa | Antes (1 ejecución), mediana | Ahora, mediana | Ahora, p90 |
|---|---|---|---|
| 3 % con agua | 47,7 ms | 36,4-37,7 ms | 39,1-40,9 ms |
| Inundado | 62,3 ms | 29,8-33,5 ms | 36,1-37,1 ms |

- El hash de lámina, suelo y restos tras 60 pasos es el mismo antes y después en los dos casos.
- **Margen escaso** con el 3 %: el p90 roza los 40 ms y alguna vez los pasa. Lo que queda es sobre todo el lateral (unos 19 ms); infiltración 0,5-2,5, evaporación libre 0,4-1,9, cubo 5,3.
- **Decidido** (usuario, 2026-12-25): vale cumplirlo normalmente (mediana).

**Decisiones propias**:
- La evaporación lee primero las orillas de todo el mapa y luego seca, en dos pasadas; sin cobertura, la primera no corre ni reserva memoria.
- `PercolatedAt` se quita; `SoilBucket.Run` devuelve la suma del mapa.
- El lateral deja de copiar el agua del suelo y guarda por celda lámina, H, lo que cede y lo que admite cada cara: 32 MB más que antes a 4 km, los mismos que deja de reservar el cubo.

## Revisión de código
Fecha: 2026-12-24 · Autorrevisión de la sesión `r767-humedad` (falta el repaso del revisor r768) · Filtro previo: `comprobar-premisas.ps1` sin hallazgos · Veredicto: APPROVED WITH SUGGESTIONS
1. `SoilStep.cs` llega a 310 líneas, sobre el umbral orientativo de 300 — Consecuencia: ninguna de comportamiento — Propuesta: descartada; las líneas de más son la validación de la entrada.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el hash de la partida.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario pide cerrarlas (2026-12-25); sin parte visible
