# Épica: Geometría compartida del dominio
> **Capa**: Base · **Estado**: Lista · **Historias**: 15 · **Manifiesto**: 2026-12-03c · **Orden**: 9
> **Especificación**: transversal; `interfaz/herramientas-de-trazado` (`especificacion.md` y `extension.md`), `logistica/caminos` y `mundo/terraformacion` (aprobadas) · **Módulo**: geometría y vista previa (`TheGrass.Simulation.Geometry` y `TheGrass.Simulation.Preview`)

## Visión general
Biblioteca pura del dominio que usan por igual los manejadores de comandos y la vista previa: puntos en milímetros (`Mm2`) y alturas en 0,1 mm, predicados enteros exactos y redondeo único (`GeoRound`), trazos de rectas y arcos, ajuste del trazo libre de caminos, muestreo, uniones en forma canónica, resolución a celdas y caras (`GridResolve`), punto del eje más cercano, y el contrato de los evaluadores (`IPlanEvaluator`, `PlanEvaluation` con su huella, interfaces de lectura y `WorldCapture`).

Fuera de esta épica: el fantasma, la consulta en su hilo (`IPreviewExecutor`), las guías y el imán (épica de Presentación de las herramientas); los evaluadores concretos de cada dueño y la red de caminos como estado (épicas de su sistema); el dibujo (ADR-0017).

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0016 | Geometría compartida: D1–D10, identificadores `long` (nota del 2026-12-03) | aprobado |
| ADR-0004 D5, D6, D10 | `double` solo en derivados con operaciones exactas; sin `float` ni trascendentes en decisiones | aprobado |
| ADR-0003 D6, D7 | Planos como comando o lote; huella de confirmación | aprobado |
| ADR-0002 D7, D11 | Hilos; función y escritor del hash de la huella | aprobado |
| ADR-0008 D1, D2, D4 | Celda, caras, trozos e `ITerrainReader` | aprobado |
| ADR-0010 D3, D8 | Lo que lee un evaluador se publica; `ViewInterest` | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-trazado-001 | Fantasma: mismo cálculo determinista que la simulación | ✅ ADR-0016 D1, D6 (coste sin medir: criterio 4) |
| TR-trazado-003 | Uniones robustas en milímetros enteros, con batería de tests | ✅ ADR-0016 D2, D4 |
| TR-trazado-004 | Posiciones cuantizadas una sola vez y en una dirección | ✅ ADR-0016 D2 |
| TR-trazado-009 | E1 (celdas) y E2 (caras) con el mismo cálculo | ✅ ADR-0016 D5 (⛔ la parte de E2, en revisión; ver Bloqueos) |
| TR-trazado-010 | Vista previa pura, motivos estables, versión del estado (parte de dominio: evaluador y huella) | ✅ ADR-0016 D7, D8 |
| TR-trazado-012 | Ajuste del trazo libre con radio mínimo | ✅ ADR-0016 D3 (⛔ el trazo libre de acequias, en revisión) |
| TR-cam-008 | Red, muestreo, geometría del paso y pilares | ✅ parcial ADR-0016 D3, D4, D10; ❌ uso del paso en el coste de ruta (ADR-0014 sin escribir) |

TR-terra-011 (resto, plano incremental, ADR-0016 D9) se cierra en la épica de terraformación. TR-trazado-007 (dibujo del fantasma, ADR-0017 sin escribir) es de Presentación.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Puntos en milímetros y redondeo](../stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md) | Lógica | Lista | 0016, 0004 |
| 002 | [Predicados exactos](../stories/geometria-compartida/historia-002-predicados-exactos.md) | Lógica | Lista | 0016 |
| 003 | [Trazos de rectas y arcos](../stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md) | Lógica | Lista | 0016 |
| 004 | [Modos de curva](../stories/geometria-compartida/historia-004-modos-de-curva.md) | Lógica | Lista | 0016 |
| 005 | [Muestreo de arcos](../stories/geometria-compartida/historia-005-muestreo-de-arcos.md) | Lógica | Lista | 0016 |
| 006 | [Ajuste del trazo libre de caminos](../stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md) | Lógica | Lista | 0016 |
| 007 | [Celdas de una forma (E1)](../stories/geometria-compartida/historia-007-celdas-de-una-forma-e1.md) | Lógica | Lista | 0016, 0008 |
| 008 | [Supercubierta y huella de camino](../stories/geometria-compartida/historia-008-supercubierta-y-huella-de-camino.md) | Lógica | Lista | 0016 |
| 009 | [Punto del eje más cercano](../stories/geometria-compartida/historia-009-punto-del-eje-mas-cercano.md) | Lógica | Lista | 0016 |
| 010 | [Unión de un nodo](../stories/geometria-compartida/historia-010-union-de-un-nodo.md) | Lógica | Lista | 0016 |
| 011 | [Uniones compuestas y límites](../stories/geometria-compartida/historia-011-uniones-compuestas-y-limites.md) | Lógica | Lista | 0016 |
| 012 | [Cota de las uniones](../stories/geometria-compartida/historia-012-cota-de-las-uniones.md) | Lógica | Lista | 0016 |
| 013 | [Evaluador, evaluación y huella](../stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md) | Integración | Lista | 0016, 0003 |
| 014 | [Acequias: caras, trazo libre y uniones](../stories/geometria-compartida/historia-014-acequias-caras-y-uniones.md) | Lógica | Bloqueada (ADR-0020) | 0016, 0020 |
| 015 | [Captura y lectores](../stories/geometria-compartida/historia-015-captura-y-lectores.md) | Integración | Bloqueada (rejilla del terreno) | 0016, 0010 |

Sin historia (límite de 15): primitivas del paso y su coste de ruta (ADR-0014); índice espacial a escala de la red (ADR-0015); enganche de caminos sin imán (`separacion_nodos_min_m`, reutilizar paralelos), que aplica el evaluador de caminos en su épica; esquina en diagonal de E2 (ADR-0020); coste del fantasma y de la consulta (criterios 4 y 5, herramienta de caminos).

La decisión del usuario del 2026-12-03 (trazado libre de acequias, `extension.md` regla 32) cierra la revisión que cita «Bloqueos»; lo pendiente es ADR-0020.

## Bloqueos
- **Bloqueado (revisión del usuario en curso, ADR-0016 E2 y D5, ADR-0020):** trazado libre de acequias, cadena de caras E2, modo de esquina en diagonal, lista de caras del comando de acequias (D3) y las uniones camino–acequia y acequia–acequia que dependen de las caras (D4). `[PREGUNTA: aplicada la recomendada: se bloquea todo lo que toca acequias; E1, la supercubierta, la diagonal del paso (D10) y el ajuste libre de caminos no esperan a esa revisión]`
- **Bloqueado (ADR-0020, sin escribir):** esquina en diagonal de E2, hoy apagada; el spike S-7 quedó parcial (TR-trazado-009).
- **Bloqueado (ADR-0014, sin escribir):** primitivas del paso y su uso en el coste de ruta (TR-cam-008; D10 dice «a confirmar en ADR-0014»). El SP-6 (`docs/30-investigacion/spike-rutas.md`, PARCIAL) las confirma con 8 vecinos, pero deja `[PREGUNTA]` la diagonal junto a una celda ocupada sin muro. `[PREGUNTA: aplicada la recomendada: la historia de las primitivas del paso nace bloqueada hasta aprobar ADR-0014]`
- **Bloqueado (ADR-0015, sin escribir):** índice espacial por trozo a escala para las consultas sobre la red; el SP-6 aporta a ADR-0015, no lo decide.
- **Bloqueado (ADR-0017, sin escribir):** dibujo del fantasma, del plano y de los caminos (TR-trazado-007).
- **Dependencia de Núcleo:** `WorldCapture` y los lectores de la captura necesitan la rejilla del terreno (`ITerrainReader`, ADR-0008), cuya épica no está creada; esas historias nacen bloqueadas. `[PREGUNTA: aplicada la recomendada: el contrato de lectura y los lectores de captura se quedan en esta épica y esperan a la rejilla]`
- **Sin medir:** coste del fantasma y de la consulta (criterios 4 y 5 de ADR-0016); se miden en la primera historia de la herramienta de caminos (Presentación).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación 1 (con lectores de prueba), 2, 3 y 6 de ADR-0016 verificados con test; vectores dorados del muestreo y del ajuste
- Test de arquitectura: sin `float` ni trascendentes en `Simulation.Geometry`; evaluadores solo con interfaces de lectura
- /soak-test sin regresiones si la épica toca la simulación
