# Revisión previa: r1196-un-comando (obras 052)

> Sesión `r1199-revisar-052`, solo lectura · 2026-12-30 · diff `main...sesion/r1196-un-comando` (`216d1ae43`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-antes-de-revisar.ps1` (using, premisas, deuda, ficha, documentos): 0 avisos.
- Tests repetidos en `216d1ae43`: `BuildDitchTests`, `DitchPlanEvaluatorTests`, `SessionDitch*`, `CommandRules*` y `CommandTypeRegistry*`, 200 superados. Las rápidas enteras y el hash del día 1 los cita la ficha; no se han repetido.
- El commit `test` (`57513af72`) va antes que el `feat` (`faeec5563`).

## Hallazgos
1. **[SERIO] Una lista sin inicializar dentro de un trazo pasa el control al emitir y rompe la cola al aplicar.**
   - **Dónde**: `src/Simulation/HydraulicWorks/BuildDitchCommands.cs`, `FlawOf(in DitchTraceOrder)`.
   - **Causa**: `CommandTypeRegistry.RejectingUnsetArrays` solo mira los campos del propio comando. En la versión 2, `Pins` y `Faces` lo eran y se rechazaban solos; ahora están dentro de `DitchTraceOrder` y nadie los mira. `Points` y `Primitives` sí caen, porque `Stroke` no admite un trazo vacío.
   - **Escenario**: un mod, un sistema o la herramienta emite un trazo con `Pins` o `Faces` en `default`. `Emit` lo acepta. En el paso siguiente, `CanBeResolved` (`trace.Pins is not ([] …)`) o `CheckChain` (`trace.Faces.SequenceEqual`) lanza dentro de `Validate`. `CommandQueue.ApplySent` guarda el fallo y la cola no sigue: se para la partida, y no solo la llamada del emisor. Si se guarda antes de ese paso, falla el códec (`trace.Pins.Length`).
   - **Es una regresión de la rama**: en `main` el mismo error da `ArgumentException` al emitir.
   - **Arreglo**: rechazar en `FlawOf(trace)` las cuatro listas sin inicializar, como `BuildRoads.FlawOf` (`BuildRoadCommands.cs:71`, «an array of a section is unset»). Antes, en rojo: `Emit` con `Pins = default` y con `Faces = default`, en el primer trazo y en el segundo. Hoy no lanza.

2. **[MEDIO] El número `trazo × 1000 + motivo` no se puede leer: falta la vuelta.**
   - **Dónde**: `src/Simulation/HydraulicWorks/DitchReasons.cs`, `CodeOf` y `CodesPerTrace` (privada).
   - **Frente a los ADR**: ADR-0011 no fija números; solo pone las causas de rechazo en la presentación. Quien manda es ADR-0003 D5: «ID estable declarado por el dueño; el texto lo pone la presentación». El número es estable y el primer trazo conserva el suyo, pero 1007 no es un id declarado: es un id y un puesto juntos, y solo el dueño sabe separarlos.
   - **Quién lo lee hoy**: nadie lo interpreta. El registro de órdenes lo guarda y lo compara entero, y SimCli lo imprime: los dos bien. `RejectionCounters` no usa el motivo.
   - **Quién lo leerá**:
     - La 015 (`DitchRejectionTexts`, como `RoadRejectionTexts`) compara por igualdad: del segundo trazo en adelante saldría siempre el texto general. Sus criterios no hablan del trazo, y la ficha de la 052 solo dice «lo hará quien muestre el rechazo».
     - `ModCommandBridge.ReasonIdOf` busca el número exacto en una tabla y lanza si no está. Hoy la tabla está vacía y falla con cualquier motivo (TD-437, montaje 043), así que no es un fallo nuevo; pero ninguna tabla finita cubre estos números, y la 043 tendría que descubrirlo.
   - **Arreglo en la rama**: en `DitchReasons`, la función inversa (`ReasonCode` → id y trazo; nada si el número no es suyo, como 0, los negativos comunes o 1020), con test de ida y vuelta de todos los ids en los trazos 0, 1 y 2.
   - **Para la principal** (fichas fuera de la rama): añadir a la 015 «el rechazo dice el motivo y marca el trazo, con la inversa de `DitchReasons`», y a montaje 043 «los motivos de `ditches.build` se leen con esa inversa, no con una tabla por número».

3. **[MENOR] El error de un trazo mal formado no dice cuál es.**
   - **Dónde**: `BuildDitchCommands.cs`, bucle de `FlawOf(in BuildDitchCommand)`.
   - **Escenario**: un mod manda doce trazos y el séptimo tiene un tipo negativo; lee «its type is out of range», sin puesto. El criterio de la historia (decir qué trazo es) se cumple al rechazar, pero no aquí.
   - **Arreglo**: anteponer el puesto al texto; se comprueba en `Emit_ASecondTraceThatIsNoStroke_Throws`. Va con el arreglo del 1.

## Comprobado y sin defecto
- **Atomicidad**: `Work` examina todos los trazos y pregunta a `CanApply` por cada uno antes de tocar nada; solo escribe en listas locales. `Apply` lo repite sobre el mismo estado, justo después de `Validate`.
  - Colocar un canal no cambia cotas, y `ReasonToRefuseChannels` no mira los demás canales: aceptar cada edición por separado equivale a aceptarlas seguidas.
  - Lo que `Ditches.Add` podría rechazar (tipo, tamaño, pendiente, cadena, soleras) ya lo ha comprobado `DitchSurvey`. El id solo se gasta en `Add`, así que un rechazo no mueve el contador. `AssertRejected` compara el hash de `Ditches` y los canales de la rejilla.
- **Lista vacía o mal formada → excepción al emitir**: es la regla común (ADR-0003 D2, `CommandTypeRegistry.CheckShape`). Igual en `roads.build` («it has no sections»), `roads.delete_segments`, `resources.remove_storage`, `terraforming.confirm`, `terraforming.reserve_earth`, `terraforming.release_stalled_earth` y el acopio. La cola no guarda nada ni gasta secuencia, y para un mod es un fallo de su llamada, como en los demás.
- **Trazos que comparten cara**: `TakenFaces` da `Channel` antes que la ocupación, el mismo orden que `DitchFaceUse`. Vista previa y manejador coinciden.
- **Evaluador**: sin comando si el plano está vacío o falla un trazo; una lista por plano, en el orden dibujado.
- **Desbordamiento de `trazo × 1000`**: exigiría más de dos millones de trazos válidos en una orden; no se cuenta.

## Casos parecidos (barrido de una vez)
Listas anidadas en otros comandos, que tampoco ve `RejectingUnsetArrays`:

| Comando | Lista anidada | Quién la comprueba |
|---|---|---|
| `roads.build` | `BuildRoadSection.Points`, `Primitives` | `BuildRoads.FlawOf` |
| `terraforming.confirm` | `WallLine.Cells`; `ExcavationShape.Axis`, `Pieces` | `FaultOfWall`; `IsWellFormed` |
| `resources.*` | `LotVariant.Discrete`, `Continuous` | `CheckAmount` y `LotVariantCodec.FlawOf` |
| `ditches.build` | `DitchTraceOrder.Pins`, `Faces` | **nadie: hallazgo 1** |

Número de motivo compuesto: solo lo usa `DitchReasons`.

## Límites de esta revisión
El hallazgo 1 sale de leer el código; no se ha reproducido con un test, porque esta sesión no escribe fuentes. Para la principal, al integrar: la fila 052 de la épica sigue en «Lista» con 4 archivos (son 5).

## Repaso de los arreglos (`r1201-repaso-052`, 2026-12-30)
Solo `4c44373a2`..`bf020f632`. La primera pasada dio CON DEFECTOS, con 3 hallazgos abiertos; los tres quedan cerrados:
1. **[SERIO] Cerrado.** `FlawOf(in DitchTraceOrder)` rechaza las cuatro listas sin inicializar antes de mirar nada más. `Emit_ATraceWithAnUnsetArray_ThrowsNamingTheTrace` lo prueba al emitir, con cada lista y en los trazos 0 y 1.
2. **[MEDIO] Cerrado en la rama.** `DitchReasons.TryRead` es la inversa de `CodeOf`. Ida y vuelta de todos los ids en los trazos 0, 1 y 2; no da nada con 0, negativos, 20, 1000, 1020 ni los extremos de `int`. Las notas para la 015 y montaje 043 siguen siendo de la principal.
3. **[MENOR] Cerrado.** El error empieza por `trace <n>:`, contado desde 0 como en el número de motivo. Se ha hecho lo mismo en `roads.build` (`section <n>:`), con su test; solo cambia el texto del error, no lo que se acepta, y nadie más usaba los textos antiguos.

Sin hallazgos nuevos. El commit `test` va antes que el `fix` y la ficha recoge el fallo inicial con aserciones. Tests repetidos en `bf020f632` (`BuildDitchTests`, `BuildRoadTests`, `DitchPlanEvaluatorTests`, `SessionDitch*`, `CommandTypeRegistry*`): 246 superados, 0 fallos. Las rápidas enteras y el hash del día 1 los cita la ficha; no se han repetido.
