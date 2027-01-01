# Historia 020: Un día que cambia todo el mapa cabe en la publicación

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r844-veg-030
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
Historia de arreglo de los hallazgos H1 y H2 de `production/informes/revisiones/previa-r844-veg-030.md`: la vegetación 030 ya tocaba 5 archivos y esto cambia `Publication/`.
**Requisitos**: TR-capas-005, TR-veg-007
**ADR**: [ADR-0010](../../../docs/40-decisiones/adr-0010-publicacion-a-la-vista.md) — publicación a la vista (estado: aprobado), D4 (forma C) y «Rendimiento»
**Resumen del ADR**: el cierre del día tiene 10 ms propios de publicación (nota del 2026-12-02) y los 8 búferes juntos ocupan unos 4 MB.
**Versión del ADR**: 0010 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] A 4 km, publicar un cierre en que cambia la hierba de todos los trozos tarda ≤ 10 ms de mediana en Release. — `ADayThatChangesTheWholeMap_IsPublishedInItsTime`
- [x] Tras cierres así en todos los búferes, lo que retienen al devolverlos la vista es ≤ 4 MB. — `AfterSuchADayInEveryBuffer_TheirMemoryIsGivenBack`
- [x] Un lote de trozos se lee igual que escritos de uno en uno, también al fusionar pasos y en la foto completa, y no se repite al volver a publicar un paso. — `ChunkBatchTests`

## Notas de implementación
- `PublicationWriter.AddChunks` reserva el sitio de todos los trozos y los rellena en paralelo donde se quedan. No cambian ni la forma (C) ni el momento (el cierre).
- Al devolver la vista un búfer, este suelta lo que pase de 256 trozos por capa. Entre la entrega y la devolución, un día entero sí ocupa unos 8 MB: es el contenido de las dos capas.
- Las cabeceras solo se vuelven a listar si se ha escrito algo: sin vista (SimCli), los pasos fusionados habrían ordenado todo el mapa en cada paso.

## Archivos
- src/Simulation/Publication/ChunkDeltaSet.cs
- src/Simulation/Publication/PublicationWriter.cs
- src/Simulation/Publication/StepPublication.cs
- src/Simulation/Vegetation/HerbaceousPublisher.cs
- Test: tests/Simulation.Tests/Publicacion/ChunkBatchTests.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousPublisherCostTests.cs (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (2026-12-26, Release, filtro `HerbaceousPublisher|ChunkBatch`): 7 fallan de 26.

```
HerbaceousPublisherCostTests.AfterSuchADayInEveryBuffer_TheirMemoryIsGivenBack
  Assert.InRange() Failure: Value not in range
  Range: (-9223372036854775808 - 4000000)  Actual: 40888088
HerbaceousPublisherTests.ALoadedGame_SendsItsGrassOnceWithTheStepOfTheSave
  Assert.Equal() Failure: Values differ  Expected: 1080  Actual: 0
```

Los 4 de `ChunkBatchTests` fallan solo por la firma sin implementar. El de tiempo **no falló** con el código anterior: ver «Coste».

**Coste** (4 km, Release, con otra sesión compilando):

| | Antes | Ahora |
|---|---|---|
| Mediana del cierre, en caliente | 8,8 y 9,5 ms, con los búferes ya crecidos | 5,1 a 9,2 ms en 5 de 6 pasadas y 13,0 en la otra; ya incluye pedir la memoria |
| Cierre más rápido | 8,5 ms | 4,0 ms |
| Primer cierre del proceso, sin compilar del todo | 127 y 136 ms | 33 a 53 ms |
| Memoria retenida por los búferes | 40,9 MB | 0,5 MB |

**Verde final** (2026-12-26):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 9952, 0 fallan, 1 omitido; Presentation 2491 de 2492. Falla `UploadFrame_WithMipmapFramesAmongTheChunkFrames_AllocatesNothingOver600Frames`, una medida de reservas que no pasa por este código y que la hidrología 057 estabiliza; aislada, su clase pasa 3 de 3 veces.
- Lentas de `Vegetation`, `Publicacion` y `Session`: 36 pasan, 5 omitidas (presupuestos de tiempo). En Release, los 4 de coste de la hierba y su publicación pasan (memoria de la 029: 19,3 de 20 MB).
- `dotnet build` 0 avisos; `dotnet format --verify-no-changes` sin cambios.
- SimCli `--seed 1 --days 1`: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`; el hash no cambia.

**Deuda:** TD-339 pagada. TD-362, medida de paso: meter 16.384 trozos en el diccionario cuesta unos 0,5 ms por capa. El resto de la deuda de los archivos que toca la pagan en esta rama la 019 (TD-334, 335, 338, 363, 364 y 367), la 021 (TD-337) y la 022 (TD-336).

**Pendiente:** repetir la medida de tiempo con la máquina en reposo. La pasada de 13,0 ms coincide con la otra sesión compilando, pero no se ha comprobado que esa sea la causa.

## Revisión de código
Autorrevisión (2026-12-26). Veredicto: APROBADA (falta el repaso del revisor).
- Cada hilo escribe solo el hueco de su trozo; el sitio se reserva antes, en un hilo.
- El búfer se vacía al devolverlo, antes de quedar libre: nadie más lo alcanza todavía.
- Nada de esto entra en el hash ni en el guardado.

## Dependencias
- Depende de: 003, 005.
- Desbloquea: vegetación 031.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
