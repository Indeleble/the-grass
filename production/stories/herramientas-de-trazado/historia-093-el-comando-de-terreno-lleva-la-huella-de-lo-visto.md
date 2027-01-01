# Historia 093: El dueño del terreno comprueba la huella de lo que el jugador vio

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-25)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r731-terreno-093
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r731: implementada; evidencias y revisión propia)

## Contexto
**Origen**: TD-462. `terraforming.confirm` no lleva huella, y ADR-0003 D7 y ADR-0016 D7 la piden: el dueño recalcula al aplicar y, si no coincide, rechaza entero con «el resultado ha cambiado».
**Reparto**: esta historia es el lado del dueño (función, comando, códec y manejador). La 093b hace que la consulta calcule la huella en el hilo de trabajo y que `CommandOf` la lleve. TD-462 queda pagada con las dos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4 (confirmar y revalidar: clase, código de motivo y coste necesario, trabajo y material; las existencias no cuentan); `mundo/terraformacion` (aprobada), regla 16 (jugador, mods y modo de validación mandan el mismo comando).
**Requisitos**: TR-trazado-002, TR-trazado-010.
**ADR**: ADR-0003 (aprobado), D7 y D11; ADR-0016 (aprobado), D7 («Confirmar») y D8.
**Resumen del ADR**: el comando sale con la huella (hash de 64 bits con el escritor del estado) y el dueño la recalcula con la misma función sobre el estado real.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `3a6dfe3d`)
- `ConfirmWorkOrderCommand(Area, Walls, Batch)`, versión 5, sin huella (`ConfirmWorkOrder.cs:12-27`).
- `ConfirmWorkOrderHandler.Validate` solo comprueba que el encargo sea construible (`ConfirmWorkOrderHandler.cs:12-16`): si el terreno cambió entre la captura y la aplicación y sigue siendo construible, se aplica con otro resultado, sin avisar.
- La revalidación de la herramienta (088b) se hace sobre la publicación más reciente, que va por detrás del paso en que se aplica: no cubre esa ventana (ADR-0016, opción 1 de D7: «lo cubre la huella»).
- Caminos ya lo hace: `BuildRoadHandler.cs:34-39` y `BuildRoadCodecs.cs:32-50`.
- El dueño no puede usar `PlanEvaluation.Fingerprint()`: el comando lleva celdas resueltas, no trazos. La huella se calcula sobre `WorkOrderEvaluation`, que dan igual el estado (`WorkOrderValidation`) y la captura (`CaptureEarthworksReader.cs:43-44`).
- El trabajo de un corte incluye preparar los acopios automáticos previstos (`WorkOrderValidation.cs:347`, `:368-369`), que depende del sitio libre en los acopios.

## Reglas que fija esta historia
- **Una sola función** `WorkOrderFingerprint.Of(evaluaciones, terreno, sustratos)`, usada por el manejador (sobre el estado) y por la consulta de la 093b (sobre la captura). Escribe con `CanonicalWriter`, por cada parte y en orden:
  - código de motivo;
  - trabajo en ms, sin la preparación de acopios;
  - celdas de la huella, con su recuento;
  - volúmenes de corte por sustrato (número, no id de texto) y de roca, y de relleno, con `SegmentVolumes.Of` segmento a segmento y sumados. Cubre el material de ADR-0016 D8: el trabajo cuenta todo corte como tierra y no distingue el reparto;
  - por muro: material y, por sección, celda, base y coronación.
- **La preparación de acopios no cuenta** `[PREGUNTA: aplicada la recomendada: depende de las existencias (sitio libre en los acopios) y la regla 4 dice que no cuentan; para eso `WorkOrderEvaluation` da aparte esa parte del trabajo. La comparación de la vista (087, `PlanEvaluation`) la sigue contando: cambiarla sería otra historia]`.
- **La huella es opcional en el comando** (`default` = no nace de una vista previa): entonces solo se valida el estado, como hoy `[PREGUNTA: aplicada la recomendada: mods, modo de validación y tests no tienen vista previa (regla 16). Es distinto de caminos, que la exige]`.
- Una huella válida que no coincide se rechaza entera con `RejectionReasons.ResultChanged`, y manda sobre el motivo de no construible (mismo orden que en caminos).

## Criterios de aceptación
Tests en `ConfirmWorkOrderFingerprintTests` salvo que se diga otro.

- [x] Test antes que la implementación (aserción que falla: el comando se acepta): con un comando que lleva `WorkOrderFingerprint.Of` de la evaluación vista, si antes de aplicarlo cambia la cota de una celda de la zanja de modo que el encargo sigue siendo construible con otro trabajo, se rechaza con `ResultChanged` y no se crea ningún encargo. (`Confirm_TheGroundOfTheTrenchChangedSinceItWasSeen_IsRejectedAsResultChanged`)
- [x] Material: si cambia solo el sustrato o la roca de una columna de la zanja (mismas celdas, cotas y trabajo), se rechaza con `ResultChanged`. (`Confirm_OnlyTheMaterialOfAColumnChanged_IsRejectedAsResultChanged`)
- [x] Huella de celdas: un talud más o menos con el mismo trabajo da otro valor (test directo con dos evaluaciones construidas a mano); un motivo distinto, también; y un muro de otro material o coronación, también. (`Of_ABatterCellMoreOrLessWithTheSameWork_IsAnotherValue`, `Of_AnotherReason_IsAnotherValue`, `Of_AWallOfAnotherMaterialOrCrown_IsAnotherValue`)
- [x] Acopios: si entre la evaluación y la aplicación cambia solo el número de acopios automáticos previstos, se acepta. (`Confirm_OnlyTheForecastOfAutomaticStockpilesChanged_IsAccepted`)
- [x] Sin cambios entre la evaluación y la aplicación: se acepta. Un cambio del terreno fuera de la huella del encargo no lo rechaza. (`Confirm_NothingChanged_IsAccepted`, `Confirm_TheGroundChangedOutsideTheFootprint_IsAccepted`)
- [x] Un comando sin huella (`default`) se comporta como hoy; los tests existentes de confirmación siguen en verde sin ponerla. (`Confirm_WithoutAFingerprint_OnlyTheStateIsChecked`; batería de `Terraforming`)
- [x] Lote: la huella se calcula sobre las evaluaciones de todas las partes en orden (`WorkOrderBatch.EvaluateAll`); un cambio en la segunda parte rechaza el lote entero. (`Confirm_ABatchWhoseSecondPartChanged_IsRejectedWhole`, `Confirm_ABatchAsItWasSeen_IsAccepted`)
- [x] Códec versión 6: la huella va al final (validez y valor); ida y vuelta da el mismo comando; los bytes de las versiones 1 a 5 se siguen leyendo, sin huella. (`Codec_*`; versiones 1 a 4 en `ConfirmWorkOrderTests`, `WallTests` y `WorkOrderBatchTests`)

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/World/Terraforming/WorkOrderFingerprint.cs (nuevo)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`Fingerprint` en el comando; versión 6)
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (`WorkOrderEvaluation` da aparte la preparación de acopios)

Tests: `tests/Simulation.Tests/World/Terraforming/ConfirmWorkOrderFingerprintTests.cs` (nuevo) y los que escriben a mano los bytes o la versión de `terraforming.confirm` (`ConfirmWorkOrderTests`, `WallTests`, `WorkOrderBatchTests`). Se pasan también las lentas de `Terraforming`.

## Fuera de alcance
- Calcular la huella en la consulta y ponerla en `CommandOf` (093b).
- La revalidación en la herramienta (088b) y el texto del rechazo: `RoadRejectionTexts.StatusOf` ya traduce `ResultChanged`.
- Exigir la huella a las órdenes de origen Jugador.
- La demolición de muros y la cancelación.

## Deuda
- Paga **TD-462** junto con la 093b. `comprobar-deuda.ps1` se pasa al empezar con estos 5 archivos.

## Qué cambia en el hash, la huella, el guardado y el soak
- **Guardado y registro de órdenes:** `terraforming.confirm` pasa a la versión 6 (un byte de validez y 8 de valor al final). Lo guardado con versiones anteriores se lee sin huella.
- **Hash:** el estado no gana campos. Cambian los bytes de un comando pendiente o registrado; `SimCli` no envía este comando hoy, así que el punto del día 1 12:00 debe quedar igual (comprobarlo).
- **Huella de confirmación:** nueva para terreno; la de `PlanEvaluation` (la que compara la vista) no cambia.
- **Soak:** toca la partida solo al confirmar; basta el punto del día 1 12:00 con hash igual (`sesiones.md`, «Soak más rápido»).

## Dependencias
- Depende de: 087 y 088d0 (integradas).
- Desbloquea: 093b.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: reproducido el 2026-12-24, al reanudar, con `src/` puesto como en el commit de tests `0ebb61f9` (`git checkout 0ebb61f9 -- src`, restaurado después; sin tocar el historial). `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ConfirmWorkOrderFingerprintTests"`: **10 fallan, 7 pasan** de 17. Los que pasan son los de aceptación y los de «sin huella», que describen lo que ya se hacía. Líneas del fallo:
```
Confirm_TheGroundOfTheTrenchChangedSinceItWasSeen_IsRejectedAsResultChanged [FAIL]
  Assert.False() Failure  Expected: False  Actual: True          (el comando se acepta)
Confirm_ABatchWhoseSecondPartChanged_IsRejectedWhole [FAIL]
  Assert.False() Failure  Expected: False  Actual: True
Confirm_AStaleFingerprintOfAnOrderThatCannotBeBuiltAnyMore_IsResultChanged [FAIL]
  Expected: ReasonCode { Id = -1 }  Actual: ReasonCode { Id = 4 }
Codec_WritesAndReadsBackTheFingerprint [FAIL]
  Expected: PlanFingerprint { Value = 18446744073709551614, IsValid = True }  Actual: { Value = 0, IsValid = False }
Of_AnotherReason_IsAnotherValue [FAIL]
  Assert.NotEqual() Failure  Expected: Not { Value = 0 }  Actual: { Value = 0 }
```
**Verde final** (2026-12-24, sobre `11251a2c`):
- `dotnet build`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Terraforming"` (lentas incluidas): 903 pasan, 0 fallan.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2332 pasan; Simulation 9303 pasan, 1 omitido, 0 fallan.
- `SimCli --seed 1 --days 1` (Release): día 1 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`, `data_hash` `3a7cf57c…`, sin infracciones de conservación. Son los valores posteriores al cambio de caudal (`production/informes/diagnosticos/caudal-r710-2026-12-23.md`): la historia no cambia el hash.
- `tools/comprobar-premisas.ps1`: sin hallazgos.

**Deuda** (`comprobar-deuda.ps1 -Rama`): EXACTA TD-462, que queda pagada cuando entre la 093b. CARPETA TD-459, 482, 483, 503, 505, 508, 509, 510 y 511: ningún disparador cumplido (no se tocan estados de tramos, muros, taludes, comprometido ni vaciado; en la previsión de acopios solo se expone la suma ya calculada).

**Archivos reales**: los 5 de «## Archivos», `docs/20-arquitectura/glosario-de-identificadores.md` (versión 6 del comando, reclamado), `ConfirmWorkOrderFingerprintTests.cs` (nuevo) y `ConfirmWorkOrderTests.cs` (versión 6). `WallTests` y `WorkOrderBatchTests` no cambian: escriben versiones antiguas, que se siguen leyendo.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1, ver «Qué cambia en el hash».)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado. (Revisión propia abajo; falta la independiente antes de integrar.)

## Revisión de código
2026-12-24, propia de la sesión (no sustituye a la revisión independiente previa a integrar). Filtro sin modelo y baterías: ver «Verde final». Diff `85ef7aed..11251a2c`. **Sin defectos serios ni medios.**

- Arquitectura y determinismo: solo `Simulation`, sin Godot. La huella se escribe en orden estable (partes en orden del comando, celdas ya ordenadas, sustratos en `SortedDictionary`).
- El manejador evalúa con la huella antes que el motivo de no construible, como caminos. Un encargo no construible no tiene tramos, así que no se piden volúmenes de celdas fuera del mapa.
- Códec: versión 6 con validez y valor al final; las anteriores se leen sin huella.
- Menor, descartado: `WorkOrderValidation.cs` pasa de las 300 líneas orientativas; ya las pasaba y la historia añade unas 13.
- Menor, descartado: el ajuste de la versión 5 → 6 en `ConfirmWorkOrderTests` va en el commit `feat`, no en el `test`.
- Nota, no es defecto de esta historia: los tramos de vaciado (trabajo 0) no entran en la huella. Un acopio que aparezca dentro de la huella del encargo entre la vista y la aplicación no lo rechaza. Es coherente con la lista de «Reglas que fija esta historia» y con que las existencias no cuentan (regla 4).

**Decisiones aplicadas** (ya escritas en la ficha): `[PREGUNTA: aplicada la recomendada]` la preparación de acopios no cuenta en la huella; la huella es opcional en el comando.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre; el usuario dice Cierra (2026-12-25)
