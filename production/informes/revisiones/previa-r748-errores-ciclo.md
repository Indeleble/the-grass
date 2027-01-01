# Revisión previa de `sesion/r748-errores-ciclo` (ciclo-de-vida 030, 031 y 032)

Primera revisión: 2026-12-24, sesión `r753-previa-r748`, hasta `1e2c4ff8` · Repaso: 2027-01-01, sesión `r1344-revision-748`, tras traer `main`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 4
Commit revisado: e467c971ebb2d4ec68b63c442810dbd04afa78c6

**Todavía no se puede integrar:** faltan los 4 `using` de abajo. Al quitarlos cambia `tests/`, así que hará falta un repaso corto que ponga la deuda a 0 y actualice el commit revisado.

## Repaso del 2027-01-01 (`1e2c4ff8..e467c971`)
- **Hallazgos 1 y 2: cerrados** en `244863b5d`. CA-H032-3 queda acotado a la carga y la ficha explica el soak; el comentario de `SessionStates.cs:131` son dos frases. La dependencia de la 026 también está corregida en las tres fichas.
- **Fusión de `main` (`a5c6baefc`):** sin resoluciones a mano. Desde entonces `main` solo ha cambiado `production/`, y la rama se fusiona sin conflictos.
- **Publicación, lo único de `main` que afecta a la rama:** ahora exige un solo publicador por tipo de fila, que cada objeto se comparta con su propio tipo y que las capas diarias no pasen por `Publish`. `SettlerPublication` cumple las tres. Retirar el objeto del día anterior sigue siendo seguro: cada publicación conserva su referencia hasta soltarse.
- **Muertes:** `main` no añade oyentes a `SessionStates.Events`; el de las gestaciones sigue en orden de id.
- **Especies:** `poplar` y `tamarisk` siguen en `species.jsonc`, así que `x-ref` los resuelve.
- **Ejecutado aquí sobre `e467c971`:** `comprobar-antes-de-revisar.ps1` (solo avisa de los 4 `using`; tests aflojados: sin indicios; premisas y documentos limpios), `comprobar-historia.ps1` sin problemas, y las rápidas de ciclo de vida, publicación, `LifecycleDeathTests`, `NeedsWearTests` y orden de procesos en Debug: 740 pasan, 0 fallan.
- **No repetido aquí**, tomado de las fichas: rápidas de la solución (12464 en simulación), 452 lentas en Release y el hash con río sin cambios. Después de esas pruebas no ha cambiado código.

### Deuda solucionable pendiente
Son `using` sin uso. Esperan a que `r1330-escalon` libere el reclamo de `tests/Simulation.Tests/*`. El primero lo añade la rama; los otros tres ya estaban en archivos que toca.
1. `tests/Simulation.Tests/Session/LifecycleDeathTests.cs:3` (`TheGrass.Simulation.Commands`)
2. `tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDataTests.cs:2` (`System.Collections.Generic`)
3. `tests/Simulation.Tests/Settlers/Lifecycle/LifecycleDefinitionTests.cs:2` (`System.Collections.Generic`)
4. `tests/Simulation.Tests/Settlers/Lifecycle/LifecycleSubscribersTests.cs:8` (`TheGrass.Simulation.Settlers`)

Lo que sigue es la primera revisión (2026-12-24); sus conclusiones siguen valiendo.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `Settlers/Lifecycle`, `Session` y `Content` de la rama: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: 3 historias, sin problemas. `git diff --check`: limpio.
- Tests: no ejecutados aquí; se toma el verde de las fichas (3488 pasan). La batería completa queda para la integración.
- TDD: cada `feat`/`fix` tiene su `test(...)` antes, con aserción que falla.

## Hallazgos (los dos cerrados)
1. **Menor · `production/stories/ciclo-de-vida/historia-032-carga-coherente-entre-fichas.md:10` y `:20`.** La ficha se contradice. La línea 20 da el soak por «N/A: solo carga» y la 10 marca «sin cambio de hash en partidas sanas», pero el commit `3365f6be` cambia la simulación y «Decisiones propias» reconoce que cambia el hash.
   Escenario: una embarazada muere de sed a mediodía. Entre ese paso y el cierre del día, el hash de `settlers.lifecycle` ya no es el de antes, en una partida sana. Quien cierre en lote leerá que no aplica el soak.
   Arreglo: acotar CA-H032-3 a la carga, y en la línea 20 decir que la simulación cambia y por qué el soak actual no lo ve (abajo).
2. **Menor · `src/Simulation/Session/SessionStates.cs:131`.** El comentario editado queda en una línea de casi 150 caracteres, con la siguiente colgando, y une dos ideas: el orden de los oyentes y el dueño único de la liberación pendiente (montaje-012).
   Arreglo: partirlo en dos frases y ajustar las líneas.

## Decisión de la 032: la gestación se pierde al morir la madre
**Correcta según la especificación.** No hace falta cambiarla.
- Caso 2 (`especificacion.md:333`): si la gestante muere, «la gestación se pierde». La tabla de estados (`:156`) pone la muerte como transición, sin esperar al cierre. `partida/inicio-y-fin` (`:130`) dice que «se pierde con ella». El retraso hasta el cierre era TD-274, no una regla.
- Muerte del padre: `PregnancyTable.SettlerDied` (`PregnancyTable.cs:39`) borra por la clave de la madre, así que la gestación sigue, como piden el caso 2 y CA-35.
- Mismo paso que el parto (caso 4): `BirthEmitter` ya ha quitado la gestación al emitir `give_birth`; la muerte se aplica antes y `GiveBirthHandler` rechaza el parto. Sin cambio.
- Sorteadas para morir (C17): `BirthEmitter` las sigue quitando al cierre. Sin cambio.
- Alcance en el hash: solo entre la muerte y el cierre de ese día. En el cierre, el estado coincide con el de antes, porque `BirthEmitter` borraba la misma fila.
- Determinismo: `LifecycleSubscribers` ordena por id de sistema y cada oyente escribe solo lo suyo.
- Era necesaria: sin ella, «madre viva» rechazaría un guardado sano hecho tras la muerte y antes del cierre.

## Resto de lo comprobado
- **032, pareja recíproca.** Exigirla solo a los vivos es correcto: `PartnerFormation` escribe los dos lados y solo empareja de nuevo a un viudo, así que un vivo siempre es correspondido, también por la ficha congelada de su difunto. `Require` se llama antes de aplicar nada: un rechazo no deja estado a medias.
- **032, NFC (TD-127 a).** Cubre las tres listas y señala la entrada. `InvariantGlobalization` solo aparece en `prototypes/`.
- **031.** `x-ref: species` sustituye a la comprobación que nunca se activaba; `BaseGameContent` carga la tabla y no quedan llamadas con el parámetro retirado.
- **030.** Con las cadencias base se publican las mismas filas y objetos que antes. En `daily`, el objeto se rehace al cambiar el día o una ficha. Una concepción no cambia ninguna ficha, pero ocurre en el cierre y sale como tarde con el día nuevo. Dejar las cadencias fuera del hash de contenido es correcto: solo afectan a la vista.

## Deuda
- **TD-251** (EXACTA por `lifecycle.jsonc`): **sigue en «Espera», no es un hallazgo.** La rama no toca `deprivation_risk_factor` ni las tablas de riesgo, solo un comentario y las cadencias. Su disparador, el soak de ciclo-de-vida 026, no se ha cumplido: la 026 está `Lista` y uno de sus criterios mide justo esa distancia de edades. Las tres fichas dicen «Depende de: ciclo-de-vida 026 (hecha)»; es un error anterior a la rama, sin efecto en el código, que conviene corregir junto con el hallazgo 1.
- **Pagadas por la rama:** TD-127 (a y b), TD-252, TD-274 y TD-380. La principal debe cerrarlas en `deuda-tecnica.md`; en el triaje, TD-127 sale del grupo B19.
- **Tocadas y no pagadas, con destino en el triaje:** TD-381 y TD-382 (B19), TD-192 y TD-275 (C3).

## Para la integración
- El soak de 10 o 30 días no puede ver el cambio de la 032: la línea base declara ausente `founders` y el sistema `settlers.lifecycle` es constante. Se espera el mismo hash; lo que cubre el cambio es `LifecycleDeathTests`.
- Pendiente del usuario (no son hallazgos): las tres decisiones `[PREGUNTA: aplicada la recomendada]` de la 030 y la 032.
- Épica: la tabla (`ciclo-de-vida.md:81-83`) sigue en `Lista`; la actualiza la principal.
