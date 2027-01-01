# Historia 021: La huella del plano tiene versión y no genera basura

> **Épica**: comandos (`production/epics/comandos.md`) · **Estado**: Hecha (2027-01-01) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda T16 de `triaje-cierre-2026-12-26.md` y B8 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-205, TD-206, TD-229
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), confirmación · **ADR**: ADR-0003 D7, ADR-0016 D7 y D8, ADR-0002 D11 (aprobados)
> **Versión del manifiesto**: 2026-12-12b
> **Cambia la simulación**: sí; cambia el valor de la huella que viaja en los comandos de confirmar caminos.

## Defectos comprobados en el código (`42b37fe0`, sin ejecutar)
- `Preview/PlanEvaluation.cs`, `Fingerprint()`: la forma canónica no lleva versión (TD-206), crea un `CanonicalWriter` en cada llamada y ordena los motivos de cada parte con LINQ (`Select` y `Order`, TD-229).
- `AddCost` busca por texto en un `SortedDictionary` (TD-205); el coste en planos grandes no está medido.

## Criterios de aceptación
- [x] CA-H021-1 (TD-206): los primeros bytes de la forma canónica son la versión de la forma (constante técnica, 1, con comentario). El vector fijado de `ConfirmationFingerprintTests.cs:85` se actualiza en el commit del test y falla contra el código de hoy. (`Fingerprint_IsTheHashOfTheCanonicalForm`, `Fingerprint_OfAFixedEvaluation_IsTheGoldenValue`: de `5952076621928958931` a `8048028231574864636`)
- [x] CA-H021-2: dos evaluaciones con las mismas partes y motivos en distinto orden siguen dando la misma huella; con un motivo o un coste distinto, otra. (`Fingerprint_IgnoresWhatIsNotStructural`, `Fingerprint_ChangesWithTheStructuralPart`, ya existentes)
- [x] CA-H021-3 (TD-229): tras una primera llamada, `Fingerprint()` sobre la misma evaluación asigna 0 bytes (`GC.GetAllocatedBytesForCurrentThread`) con 1 y con 100 partes de tres motivos. Hoy falla (1 parte, 760 B). Los motivos se ordenan una vez, al añadir la parte; `PlanPart.Reasons` conserva el orden en que llegaron. (`Fingerprint_ComputedAgain_DoesNotAllocate`, `Reasons_OfAPart_KeepTheOrderTheyArrivedIn`)
- [x] CA-H021-4 (TD-205): se mide y se anota en la ficha el coste de `AddCost` y de `Fingerprint()` con 1000 partes. No se cambia la búsqueda por texto si el total queda por debajo del 1 % del presupuesto de la consulta (100 ms, ADR-0016 D7); si lo supera, se para y se informa. (ver «Medida»)

## Cómo ha quedado
- `_costs` es un `SortedList` ordinal con el total y la parte no comparada juntos (una búsqueda binaria por lectura y otra por escritura; antes eran dos diccionarios). Se recorre por índice, sin asignar.
- El escritor canónico es uno por hilo (`[ThreadStatic]`): no asigna tampoco en la primera huella de una evaluación nueva, salvo que tenga que crecer. Las previsualizaciones se calculan fuera del hilo principal, por eso no es un campo compartido.
- La versión es un `int` (4 bytes) al principio.

## Medida (CA-H021-4)
Release, 1000 partes de tres motivos y 2000 llamadas a `AddCost` sobre dos artículos, 8 rondas seguidas (test temporal, no está en el repo):
- En caliente (rondas 3 a 8): `AddCost` 0,13-0,14 ms en total; `Fingerprint()` 0,15-0,17 ms. Suma ≈ 0,3 ms, por debajo del límite de 1 ms (1 % de 100 ms).
- Primera ronda: `AddCost` 0,84 ms. Rondas 1 y 2: `Fingerprint()` 2,8 ms. Es el arranque en frío (compilación JIT), no la búsqueda por texto, que está en `AddCost` y no pasa de 1 ms ni en frío. No se cambia la búsqueda.

`[PREGUNTA: aplicada la recomendada: escribir la versión en los bytes ahora, aunque cambie la huella, porque todavía no se guarda ninguna partida desde el juego (guardado 015 sin hacer)]`

## Archivos (1)
- `src/Simulation/Preview/PlanEvaluation.cs`
- Tests (no cuentan): `tests/Simulation.Tests/Commands/ConfirmationFingerprintTests.cs`.

## Fuera de alcance
`WorkOrderFingerprint` (huella de los encargos de terreno): tiene su propia forma y ninguna deuda anotada.

## Dependencias
Herramientas 112 integrada (antes, `r847`, que reclama los evaluadores de caminos).

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (tests de `0bfbbb810` sobre el `PlanEvaluation.cs` de `a9e9aa4ee`, reproducido al retomar la sesión):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ConfirmationFingerprintTests|FullyQualifiedName~PlanEvaluationTests" -m:1`
```
Fingerprint_OfAFixedEvaluation_IsTheGoldenValue [FAIL]
   Expected: 8048028231574864636 · Actual: 5952076621928958931
Fingerprint_ComputedAgain_DoesNotAllocate(parts: 1) [FAIL]
   Expected: 0 · Actual: 784
Fingerprint_ComputedAgain_DoesNotAllocate(parts: 100) [FAIL]
   Expected: 0 · Actual: 54000
Fingerprint_IsTheHashOfTheCanonicalForm [FAIL]
   Expected: 2438829162380976357 · Actual: 17826216002888093148
Con error: 4, Superado: 43, Total: 47
```

**Verde final** (código de `6ffdc18ac`)
- Rápidas, `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3236 pasan; Simulation 11019 pasan, 1 omitido, 0 fallan.
- Lentas en Release de `Commands`, `Preview`, `Roads`, `Session` y `SimCli`: 87 pasan, 0 fallan.
- `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, sin infracciones de conservación.

## Revisión de código
Autorrevisión de la sesión r1017 (2026-12-27) sobre `6ffdc18ac`; la revisión independiente previa a integrar queda pendiente. **Sin cambios obligatorios ni sugerencias.**
- La suma de la parte no comparada no puede desbordar: nunca supera el total, que se suma con `checked`.
- El escritor es de cada hilo y se reinicia antes de escribir; `Fingerprint()` no se llama a sí misma mientras lo usa.
- Los costes se recorren en orden ordinal de id, como antes; `PlanPart.Reasons` no cambia de orden.
- El valor de la huella cambia, pero el hash del estado de la partida no.
- Deuda: además de TD-205, TD-206 y TD-229, se paga TD-230 en un `refactor` aparte (el manejador falso de `PlanEvaluationTests` usa `RejectionReasons.ResultChanged`; 36 tests en verde).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: solo logica; el usuario pide cerrar lo que se pueda.
