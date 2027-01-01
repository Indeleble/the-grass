# Revisión previa de `sesion/r748-errores-ciclo` (ciclo-de-vida 030, 031 y 032)

Fecha: 2026-12-24 · Revisor: sesión `r753-previa-r748` (solo lectura, sin `dotnet`) · Diff: `main...1e2c4ff8`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2

Los dos son menores y de texto (una ficha y un comentario). En el comportamiento del código no hay defectos.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `Settlers/Lifecycle`, `Session` y `Content` de la rama: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: 3 historias, sin problemas. `git diff --check`: limpio.
- Tests: no ejecutados aquí; se toma el verde de las fichas (3488 pasan). La batería completa queda para la integración.
- TDD: cada `feat`/`fix` tiene su `test(...)` antes, con aserción que falla.

## Hallazgos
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
