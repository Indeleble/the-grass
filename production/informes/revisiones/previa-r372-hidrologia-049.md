# Revisión previa: r372-hidrologia-049

> **Revisor**: r376-previa-r372 (solo lectura, Opus) · **Fecha**: 2026-12-19 · **Diff**: `main...sesion/r372-hidrologia-049` (77de392a; repaso hasta e4dd07ac)
> **Historia**: `production/stories/hidrologia/historia-049-traslados-repetidos-no-tumban-el-paso.md` · **Origen**: M1 de `2026-12-19-hidrologia-revision-independiente.md`

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/Water/WaterProcesses.cs` (raíz del worktree de r372, en 77de392a): sin hallazgos.
- Batería: último registro `production/informes/baterias/2026-12-19-bateria-b.md` (PASS, de `main`); la rama no se ha compilado aquí (otra sesión compila). Me fío del verde de la ficha.
- Fichero de producción: 1 (`WaterProcesses.cs`); test: 1. Dentro del límite.

## Lo comprobado (sin defecto)
- **Orden canónico, no de llegada.** `Transfers()` (`WaterProcesses.cs:323-326`) ordena con `OrderBy` estable por (origen, sistema, solicitante, destino) y suma los de clave completa igual; `OneDestinationPerKey` (`:157-174`) compara con `kept[^1]`, que es siempre el de menor destino del grupo. Resultado independiente del orden de llegada; el test (a) pide primero el de mayor destino.
- **Tres o más con la misma clave:** al comparar con `kept[^1]` (no con el anterior de la lista) se queda el primero y se rechazan todos los demás. Correcto por lectura (sin test, ver m3).
- **Mismo origen y destino repetidos:** se suman en `Merged` antes del filtro (coherente con «dos peticiones con la misma clave se suman»); no se rechazan.
- **Otro sistema u otro solicitante:** clave distinta, pasan todos (test e). Retirada y traslado con la misma (celda, sistema, solicitante) siguen siendo listas aparte y `WaterSources.Requests` (`WaterSources.cs:249-270`) ya las intercala: no hay nueva vía de excepción.
- **CA-H049-2, el libro:** los traslados nunca tocan el libro (`WaterSimulation.cs:105-106` solo liquida y espera retiradas). En `Close` (`:146`) la tupla se evalúa de izquierda a derecha: el filtro corre antes de `Granted()` y no lo toca; ningún camino del rechazo lanza, así que las devoluciones concedidas llegan como depósito en la misma entrada (test b, que sí habría fallado con `main`: el depósito se perdía al caer `new WaterStepInput`). Las listas se vacían tras calcular `closed`, como antes.
- **`WaterStepInput.cs:57-60`** sigue intacto como última defensa.
- **Guardado y hash:** `WriteState` no cambia y escribe las peticiones pendientes (las dos); al cargar, el cierre reproduce el mismo rechazo. `RejectedTransfers` (`:114`) es solo el diagnóstico del último cierre; perderlo al guardar es aceptable (no es estado). Partida sin peticiones: nada nuevo en el hash, el día 1 no debería cambiar (lo mide la principal).
- **TDD:** firma vacía → test que falla con aserción (`Assert.Null`, `ArgumentException` de `WaterStepInput`) → corrección del test antes del `fix` → `fix`. El prefijo reescrito del primer commit no es hallazgo (nota de la principal).

## Hallazgos

### m1 — Menor: la ficha cita commits que no están en la rama
`historia-049-…md`, «Evidencias»: «Corrección del test (80425b1f…)» y «tras el `fix` fdab3e01». Esos objetos existen sueltos pero ninguna rama los contiene (quedaron fuera al reescribir); en la rama son `5a1628f9` y `f62234aa`. El commit 77de392a arregló solo el del Fallo inicial.
Escenario: quien cierre la historia o audite el TDD busca `fdab3e01` y no lo encuentra en `main` tras integrar.
Arreglo: citarlos por mensaje (como el Fallo inicial) o por los hashes reales.

### m2 — Menor: línea de 185 caracteres en el resumen de `WaterRequests`
`WaterProcesses.cs:98`: el resto del archivo corta a 120 (la 18, de antes, a 121). No lo exige `.editorconfig`, pero rompe el estilo del fichero.
Arreglo: partir la línea tras «(historia 049).».

### m3 — Menor: sin test de tres traslados con la misma clave
El filtro es correcto por lectura, pero ningún test fija que con A < B < C (mismo origen, sistema y solicitante) queda A y se rechazan B y C en orden canónico. Una variante que comparara con «el anterior si fue aceptado» pasaría los cinco tests y dejaría pasar C, que volvería a tumbar el paso en `WaterStepInput`.
Arreglo: un caso en `WaterRepeatedTransferTests` con tres destinos pedidos en desorden.

## Descartado (con motivo)
- `Rejection_DoesNotMoveTheBalance` es casi tautológico (los traslados no tocan el libro): es el test literal de CA-H049-2 y el contenido real lo cubre `Rejection_LeavesTheBalanceAndTheGrantedReturn`. No se pide cambio.

## Fuera del diff (para `hallazgos-abiertos.md`, no cuenta aquí)
- **Menor, preexistente:** `Merged` suma con `checked` (`WaterProcesses.cs:323-339`). Dos peticiones de la misma clave cuya suma pase de `int.MaxValue` lanzan `OverflowException` dentro de `Close` (`:146`) antes de vaciar las listas: el paso cae en cada paso siguiente con las mismas peticiones, y si desborda en `Deposits(...)` ya se ha ejecutado `Granted()`, que vuelve a descontar las devoluciones en cada reintento. Solo con cantidades absurdas (un mod o un error); va contra el espíritu de CA-H049-3 pero no es el alcance de 049.
- **Decisión para el montaje de acequias o riego** (ya en la autorrevisión, punto 1): nadie lee `RejectedTransfers` ni lo servido por posición; un solicitante que pida cada paso los dos destinos dejará sin agua el mayor para siempre, sin saberlo. Debe resolverse en la historia que monte el primer consumidor.

## Repaso (r380-repaso-r372, 2026-12-19)
Diff revisado: `84de24b7`, `d1cad2e6`, `e4dd07ac` (rama hasta e4dd07ac). Sin compilar ni pasar tests.
- **m3: cerrado.** `ThreeDestinations_KeepTheLowest_AndRejectTheOtherTwo` (`WaterRepeatedTransferTests.cs:42-66`) es un `Theory` con tres órdenes de llegada distintos: (0,1,2) canónico, (2,1,0) inverso y (1,2,0) con el del medio primero. Los destinos `At(2,2)` < `At(3,3)` < `At(5,5)` (`At` = z·Side + x) comparten origen, sistema y solicitante. Comprueba la identidad del que pasa (`Transfers == [First]`) y de los dos rechazados, en orden canónico y con su diagnóstico, no solo el recuento. Las dos mutaciones de la ficha son creíbles: con `&& rejected.Count == 0`, C pasaría y `WaterStepInput` lanzaría la misma `ArgumentException … position 1` del Fallo inicial; con el destino invertido, quedaría C y fallaría `Assert.Equal`. El commit es `test` y pasa sin cambios de producción, como corresponde a un test de cobertura.
- **m2: cerrado.** `d1cad2e6` solo parte una línea de comentario XML (`WaterProcesses.cs:98-99`) en dos líneas `///` con el mismo texto. Ningún cambio de código.
- **m1: cerrado.** La ficha cita `5a1628f9`, `f62234aa`, `84de24b7` y `d1cad2e6`. Los cuatro están en `git log main..sesion/r372-hidrologia-049`. Ya no aparecen `80425b1f` ni `fdab3e01`.
- **Ficha honesta.** El Verde final sube de 207 a 210 en Water (el theory añade 3 casos) y de 8690 a 8693 en Simulation; cuadra. La Revisión de código separa la autorrevisión de la independiente y deja el repaso como pendiente. La DoD sigue sin marcar el soak (lo mide la principal) ni la revisión independiente (lo cierra este repaso).
- **Hallazgos nuevos:** ninguno.

## Veredicto
Código correcto y determinista; cierra M1. Los tres menores (m1, m2 y m3) están arreglados en la rama y el repaso no encuentra defectos nuevos. Lo de «Fuera del diff» queda para `hallazgos-abiertos.md`.

Veredicto: APROBADA
Hallazgos abiertos: 0
