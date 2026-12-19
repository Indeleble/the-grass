# Revisión previa: r362-terraformacion-043

> **Revisor**: sesión r366-previa-r362 (solo lectura, Opus) · **Fecha**: 2026-12-19 · **Rama**: `sesion/r362-terraformacion-043` (e30cb9fd..381181f9) · **Historia**: `production/stories/terraformacion/historia-043-cierre-cuenta-solo-tierra-reservable.md` · **Origen**: H2 de `2026-12-19-terraformacion-revision-independiente.md`
> **Repaso**: sesión r371-repaso-r362 (solo lectura, Opus) · 2026-12-19 · commits `256c39ba`, `f4018992`, `82db893e` y merge `ca554255`. Sin compilar ni pasar tests: la ficha da la mutación y el verde.

## Filtro sin modelo
- Premisas: buscadas a mano en el diff de `src/` (el script no leyó la copia temporal): ni `DateTime`, ni `Random`, ni `GetHashCode`, ni Godot. El repaso solo añade un comentario en `src/`.
- Batería: último registro `production/informes/baterias/2026-12-19-bateria-b.md` (PASS, de `main`). La ficha da las rápidas en verde (8678), la lenta de `World` 1/1 y `CancelClosingTests` 21/21 tras el arreglo.

## Comprobado sin defecto (primera pasada)
- `AvailableEarthCm3` (`EarthReservations.cs:82-90`) suma `CandidatesFor`, la misma lista que `Reserve` (`:60-62`); `SourcesNear` no tiene radio, así que el origen `(0, 0)` no cambia el conjunto. Se trunca por candidato como `Reserve`. Solo la llama `CancelWorkOrderHandler.cs:110`. El hash solo cambia en partidas con cancelación. El test del resto de 399 cm³ cubre CA-H043-1 sin invadir la 045. El commit `test` va antes que el `fix`.

## Hallazgos de la primera pasada

### M1 (medio) · CERRADO · El test de cruce no comprobaba la mitad de CA-H043-2
- Era `CancelClosingTests.cs:190-191`: una aserción sobre `WaitingForEarth` que no podía fallar (`SegmentState.cs:38` lo prohíbe en un tramo de cierre).
- Arreglo `256c39ba`: tras `Cancel` y el escalón `NoEarth`, el test aplica los `Cut` del cierre, exige `Reserve(fill) == 1` y una reserva presente para cada `Fill`, los aplica y espera `WorkOrderState.Cancelled` (`CancelClosingTests.cs:190-205` de la rama).
- **¿Prueba CA-H043-2?** Sí. Llegar a `Cancelled` tras aplicar solo los tramos del cierre demuestra que nada queda `Closing` esperando que el acopio se seque. `Apply` exige `Applied`, así que un tramo bloqueado (vaciado pendiente o sin tierra) haría fallar el test. Cada relleno tiene reserva antes de aplicarse.
- **¿Discrimina la regresión del escenario de M1?** Sí. Si el plan contara tierra mojada para un borde, planearía más relleno del que dan los cortes del cierre. Ese relleno no reservaría tierra (`Reserve` 0 ≠ 1) y el encargo no llegaría a `Cancelled`. El razonamiento: hay un escalón `NoEarth` porque los cortes no cubren todos los bordes, así que un relleno de más no tiene tierra seca.
- **Mutación de la ficha**: con la suma antigua falla `Assert.Contains(... NoEarth)` (`:189`). Es la aserción correcta para esa mutación: la suma antigua cuenta la tierra mojada como disponible y no deja el borde abierto, justo el defecto H2. La ficha dice con honestidad que el test no llega a `Reserve`/`Cancelled`.
- **Por qué cambió `1aceeefd`**: la explicación (82db893e) acierta en lo esencial. El cierre tiene siempre el talud de corte de la fila 0, sí crea rellenos y no acaba hasta aplicarlos, así que «`Cancelled` al instante y sin `Fill`» era falso con el arreglo. Ver la observación o1.

### m1 (menor) · CERRADO · Comentario de `AvailableEarthCm3`
- `f4018992`, `EarthReservations.cs:82-83`: «whole units of the stockpiles that are sources (never a wet one), including what the cuts of its order keep in them». Coincide con el código: solo tierra (`materials.EarthId`), truncado por candidato a unidades de 400 cm³, solo los `SourcesNear` (que filtran los mojados) y lo comprometido solo si está en una fuente. Es exacto.

## Repaso: observaciones (descartadas, no abren hallazgo)
- **o1 (menor, descartado)**: la ficha dice que las aserciones antiguas «describían el comportamiento previo». No es exacto. Eran la expectativa escrita en el test (e30cb9fd) antes del `fix`, y tampoco las cumplía la suma antigua, que planeaba rellenos y dejaba el encargo `Closing`. Se descarta porque la razón de fondo es correcta y el test nuevo la comprueba. No cambia ningún criterio ni evidencia.
- **o2 (menor, descartado)**: el mensaje de `256c39ba` dice «falla con la suma antigua: Reserve 0 en vez de 1», pero la mutación de la ficha falla antes, en `Assert.Contains`. Nada registra ese fallo de `Reserve`. Se descarta porque la evidencia válida es la de la ficha, que es coherente, y reescribir el historial está prohibido en una sesión en paralelo. La discriminación de `Reserve` se razona arriba.
- **Merge `ca554255`**: el diff `main...rama` sigue en 4 archivos (ficha, `EarthReservations.cs` y dos tests). El merge no trae nada fuera del alcance.
- **Defectos nuevos**: ninguno. El bucle de `Fill` puede quedar vacío si el cierre no planea rellenos. Eso es aceptable según CA-H043-2 (borde abierto y encargo terminado) y en este escenario no ocurre, porque el cierre sí crea rellenos.

## Pendiente que no es hallazgo
- Hash con SimCli: lo mide la principal en la tanda. Solo cambia en partidas con cancelación.

Veredicto: APROBADA
Hallazgos abiertos: 0
