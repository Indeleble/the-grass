# Retrospectiva: épica Terraformación

**Periodo**: 2026-12-11 (épica creada) a 2026-12-16 (cierre en lote y recorte) · **Generada**: 2026-12-16, sesión r214 · **Veredicto**: COMPLETE

## Datos disponibles

| Fuente | Estado |
|---|---|
| Épica (`production/epics/terraformacion.md`) e historias (`production/stories/terraformacion/`) | ENCONTRADO |
| Evidencias y revisiones en las fichas | ENCONTRADO (leídas por encabezados y lo necesario) |
| `git log` | ENCONTRADO |
| Registro de baterías | ENCONTRADO (batería); soak de esta épica: AUSENTE |
| `production/informes/bugs/` | AUSENTE |
| Tiempo real por historia | AUSENTE |
| Retrospectivas anteriores | AUSENTE (esta es la primera) |

## Cifras

| Métrica | Plan | Real | Diferencia |
|---|---|---|---|
| Historias (`/scope-check` del 2026-12-16, antes del recorte) | 24 | 67 | +43 (+179 %, FAIL) |
| Historias en la épica tras el recorte | 24 | 57 (47 hechas, 6 listas, 4 bloqueadas) | +33 |
| Aplazadas a `muros-editables` | — | 10 | — |
| Añadidas a mitad | — | por partición (010, 011, 012, 012b, 013, 014, 016, 019) y por diseño nuevo (muros editables: 14 historias, el mayor crecimiento) | — |
| Bugs abiertos/cerrados | — | NOT ASSESSED — SIN DATOS en `bugs/`; 5 defectos hallados por la revisión retroactiva, 5 arreglados (r205) | — |
| Commits sin fusiones que tocan el módulo o sus tests | — | 145 | — |

## Cumplimiento del flujo

| Historias | Test antes que la implementación | `/revisar-codigo` | `/soak-test` | Captura | ≤ 6 archivos |
|---|---|---|---|---|---|
| 39 cerradas en el primer lote (`111a7cab`): 001 a 012b-3, 013b, 014a-1 a 014a-3, 014c, 015, 016a a 016c-3, 026 a 029, 036 | Sí, 39/39 (commit `test` previo en el historial) | Sí, en general autorrevisión de la propia sesión (la 007 tuvo además revisión independiente, r84) | No | No aplica | No recontado; hay particiones por la regla y una excepción aprobada (D63, 012-2) |
| 4 cerradas en el segundo lote (`f18a8b95`): 013, 013a, 019-2, 020 | Sí, 4/4 | Retroactiva (r201), sin defecto que bloqueara | No | No aplica | No recontado |
| 4 cerradas en el tercer lote (`da479980`): 013c, 017, 019-1, 019-3 | Sí, 4/4, y también en sus arreglos | Retroactiva (r201): **5 defectos**; arreglados por r205 y revisados de nuevo | No | No aplica | No recontado |

- **TDD: 47/47.** Se ha comprobado el orden de commits de las ramas ya integradas, no se ha reejecutado ningún rojo. La calidad del rojo no es uniforme: 013b y 013c fallaban porque no compilaba, y 016a, 016b-1 y 016b-2 contra esqueletos con `NotImplemented`. Eso prueba el orden, pero no que cada aserción fallara por la razón esperada.
- **Revisión:** existió, pero 8 historias llegaron al cierre sin una revisión válida y la retroactiva encontró defectos en 4 de ellas, todas con build y tests en verde.
- **Soak: no se pasó en ninguna historia.** Se anotó como desviación (decisión del 2026-12-04: SimCli no montaba el sistema). La historia 023 (balances, determinismo y soak) sigue en Lista y depende del cableado de ADR-0029. Las 47 están cerradas sin ese punto de la definición de hecho.
- **Batería completa:** en verde el 2026-12-16 (`2026-12-16-bateria-b.md`, commit 41d9ed06: 8909 de Simulation y 1462 de Presentation), una sola vez para todo lo integrado, según «Cierre de historias».

## Lo que fue bien

- **Ritmo.** De la 001 (12-12) a la última historia cerrada en cinco días, con 47 historias hechas.
- **La regla de los 6 archivos paró a tiempo.** 010, 010b, 010b-2, 011, 011b, 012, 012b, 014a, 016b y 016c se bloquearon o se partieron en lugar de crecer dentro de una rama.
- **Separar el cálculo del cableado** funcionó en las piezas difíciles: los cierres entraron como cálculo puro (016a), después estado (016b-1), cancelación (016b-2), tierra (016b-3) y vaciado (016c-1 a 3).
- **Las preguntas de física y de reparto salieron a decisiones con número.** D122 (reparto de celdas de cierre) se arregló con su test antes; D124 (cierre sobre acopio sin sitio) dio un comportamiento cerrado antes de la 016c-3; D126 queda como historia pequeña en vez de colarse en la 013c.
- **El cierre en lote** cerró 47 historias en tres commits citando registros de batería, sin repetir 26 minutos de batería por historia.

## Lo que fue mal

1. **El alcance casi se triplicó (+179 %) y se midió al final.** Tres causas del sistema:
   - *Estimación por criterio y no por archivos:* la mayoría de las historias M y L que tocaban estado, reservas o muros no cabían en 6 archivos. Las particiones se descubrían al lanzar la sesión, con el contexto ya gastado.
   - *Diseño nuevo dentro de una épica abierta:* la edición, el apilado y el muro libre (D82 a D102) generaron 14 historias. Nacieron de decisiones razonables, pero ninguna pasó por la pregunta «¿esta épica o la siguiente?».
   - *Dependencias cruzadas descubiertas tarde:* caminos (partición de la 014, 014a-3, 014c, 014b-1 a 4) y vegetación (024, sin historias de la que depender).
2. **Verde no equivalía a correcto en los casos compuestos.** Los 5 defectos eran interacciones entre reglas: roca de la pila sobre limo y pared quitada entera (013c), tierra comprometida de un cierre abandonado bajo agua (017), secciones de muro tras un vaciado (019-1) y relleno que solo aterriza contra el muro de otra parte del lote (019-3). Cada historia probaba su regla; nadie probaba el cruce.
3. **Se implementó sobre reglas que aún se movían.** La 028 cambió lo ya implementado (D94, D95), la 017 se escribió antes que sus dependencias de hidrología y D126 deja CA-86a sin cumplir en mapas generados. `pruebas.md` sigue en estado borrador con 47 historias hechas contra él.
4. **El cableado quedó al final.** Procesos y comandos existen y están probados, pero no registrados en una composición real (por ejemplo `terraforming.release_ended_order`). Es la misma causa que impide el soak: hay mucha superficie «hecha» que nunca ha corrido en una partida.
5. **El índice de la épica se desincroniza a mano.** La 024 «sale de esta épica» pero sigue contada entre sus 57 historias y en sus 4 bloqueadas; la ficha índice 016c sigue llamando `Implementada` a 016c-1 y 016c-2, ya `Hecha`.

## Bloqueos

| Bloqueo | Duración | Cómo se resolvió | Cómo evitarlo |
|---|---|---|---|
| Historias que no cabían en 6 archivos (10 o más) | Horas cada una, casi siempre en el mismo día | Partición por el usuario o la principal (D51, D52, D54, D57, D61, D67, D73 y posteriores) | Contar archivos con el código delante antes de lanzar (acción 1) |
| Ciclo caminos 010 → terraformación 014 → caminos 011 | Resuelto en planificación (12-12), con restos hasta el 12-16 (014b) | Partir la 014 en puerto (014a) y consumo (014b) | Sacar primero la historia del puerto entre dos épicas (acción 6) |
| Vegetación sin historias | Abierto | La 024 sale de la épica | No crear historias cuyo productor no tiene épica |
| Raíz de composición (ADR-0029) sin cablear | Abierto | Pendiente; bloquea la 023 y con ella el soak | Acción 4 |

## Estimación

`NOT ASSESSED — SIN DATOS` para estimado frente a real: las fichas registran talla (S/M/L) y no tiempo ni archivos finales. Lo que sí se ve es que la talla no predecía la partición: se partieron historias de varias tallas, y la 016c, estimada S, acabó en tres historias.

## Deuda técnica

- `TODO`/`FIXME`/`HACK` en `src/Simulation/World/Terraforming/`: 0. Tendencia: NOT ASSESSED (sin medida anterior).
- `production/informes/deuda-tecnica.md` tiene 24 líneas que mencionan terraformación (no es un recuento de entradas abiertas).
- Con consecuencia conocida y sin test: `WorkOrders.GiveUpBattersOver` puede dejar material reservado para siempre (revisión de la 017, punto 3).

## Acciones anteriores

No hay retrospectiva anterior.

## Mejoras del proceso

Son propuestas al usuario y a la principal; desde esta sesión no se aplica ninguna.

1. Un `/scope-check` por disparador, no por intuición: el de hoy habría dado FAIL bastante antes.
2. Cerrar por lotes pequeños durante la épica: la revisión retroactiva encontró los defectos cuando ya había historias construidas encima.
3. Lo mecánico del índice (recuentos y estados) a un script, en línea con «scripts antes que modelos».

## Resumen

Fue bien en ejecución (47 historias en cinco días, TDD 47/47) y mal en control del alcance (+179 %) y en integración real (sin cableado y sin soak). Lo más importante que hay que cambiar: llevar una rebanada cableada y con soak al principio de la épica, y obligar a que el diseño nuevo que aparezca a mitad vaya por defecto a otra épica.

## Acciones para las siguientes épicas

| # | Acción | Responsable | Prioridad | Cuándo |
|---|---|---|---|---|
| 1 | Antes de dar una historia por `Lista`, listar los archivos de producción que tocará mirando el código actual; si salen más de 5, partirla ahí y no en la sesión de desarrollo. | producer / principal | Alta | `/create-stories` y `/story-readiness` |
| 2 | Congelar el número de historias al empezar la épica: pasar `/scope-check` al llegar a +25 %, y el diseño nuevo va por defecto a otra épica aplazada (como `muros-editables`), no a la abierta. | principal; decide el usuario | Alta | Desde la próxima épica |
| 3 | Revisión por módulo cada 8-10 historias `Implementada` de la épica, sin esperar al tope global de 20, y ninguna historia se construye sobre otra con defecto de revisión abierto. | principal / lead-programmer | Alta | Durante la épica |
| 4 | Poner en el primer tercio de cada épica de simulación una historia de cableado mínimo (registro en la raíz, SimCli y soak corto con semilla fija); para terraformación, adelantar lo necesario de ADR-0029 y la 023 antes de darla por terminada. | producer; technical-director para ADR-0029 | Alta | Siguiente épica y cierre de esta |
| 5 | En cada módulo con estado compartido (reservas, muros, cierres, lotes), incluir una historia de tests de cruce: cancelar + agua, lote + muro, vaciado + reserva. Empezar por reproducir con test `GiveUpBattersOver` (revisión de la 017). | qa-tester | Media | Antes de la 022 (guardado) |
| 6 | Cuando dos épicas se necesitan mutuamente, la primera historia que se escribe es el puerto entre ambas (interfaz y dobles), separada de quien lo consume, como acabó siendo 014a/014b. | technical-director / producer | Media | `/create-epics` |
| 7 | En TDD, dejar primero firmas que compilen y anotar en **Fallo inicial** la aserción que falla; «no compila» no cuenta por sí solo como fallo por la razón esperada. | dev-story; comprobable en `comprobar-historia.ps1` | Media | Desde la próxima historia |
| 8 | Un script que regenere desde las fichas los recuentos y estados de la tabla de la épica y avise de índices desfasados (hoy: la 024 contada dentro y la ficha índice 016c). | principal (`tools/`) | Baja | Siguiente cierre en lote |
