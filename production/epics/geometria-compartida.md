# Épica: Geometría compartida del dominio
> **Capa**: Base · **Estado**: Lista · **Historias**: 23 (16 hechas, 6 implementadas sin cerrar, 1 bloqueadas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-07 · **Orden**: 9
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
| ADR-0020 D1, D2 | Acequia de trazado libre: resolución a caras con largo `T/n` | aprobado |
| ADR-0014 D2 | Vecindad de 8, muros y coste del paso | aprobado |
| ADR-0015 D1 | Índice por trozo para las consultas sobre la red | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-trazado-001 | Fantasma: mismo cálculo determinista que la simulación | ✅ ADR-0016 D1, D6 (coste sin medir: criterio 4) |
| TR-trazado-003 | Uniones robustas en milímetros enteros, con batería de tests | ✅ ADR-0016 D2, D4 |
| TR-trazado-004 | Posiciones cuantizadas una sola vez y en una dirección | ✅ ADR-0016 D2 |
| TR-trazado-009 | E1 (celdas) y E2 (caras) con el mismo cálculo | ✅ ADR-0016 D5, ADR-0020 D2 |
| TR-trazado-010 | Vista previa pura, motivos estables, versión del estado (parte de dominio: evaluador y huella) | ✅ ADR-0016 D7, D8 |
| TR-trazado-012 | Ajuste del trazo libre con radio mínimo | ✅ ADR-0016 D3, ADR-0020 D2 |
| TR-cam-008 | Red, muestreo, geometría del paso y pilares | ✅ ADR-0016 D3, D4, D10; uso del paso en el coste de ruta, ADR-0014 D2 |

TR-terra-011 (resto, plano incremental, ADR-0016 D9) se cierra en la épica de terraformación. TR-trazado-007 (dibujo del fantasma, ADR-0017, aprobado) es de Presentación.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Puntos en milímetros y redondeo](../stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md) | Lógica | Hecha | 0016, 0004 |
| 002 | [Predicados exactos](../stories/geometria-compartida/historia-002-predicados-exactos.md) | Lógica | Hecha | 0016 |
| 003 | [Trazos de rectas y arcos](../stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md) | Lógica | Hecha | 0016 |
| 004 | [Modos de curva](../stories/geometria-compartida/historia-004-modos-de-curva.md) | Lógica | Hecha | 0016 |
| 005 | [Muestreo de arcos](../stories/geometria-compartida/historia-005-muestreo-de-arcos.md) | Lógica | Hecha | 0016 |
| 006 | [Ajuste del trazo libre de caminos](../stories/geometria-compartida/historia-006-ajuste-del-trazo-libre-de-caminos.md) | Lógica | Hecha | 0016 |
| 007 | [Celdas de una forma (E1)](../stories/geometria-compartida/historia-007-celdas-de-una-forma-e1.md) | Lógica | Hecha | 0016, 0008 |
| 008 | [Supercubierta y huella de camino](../stories/geometria-compartida/historia-008-supercubierta-y-huella-de-camino.md) | Lógica | Hecha | 0016 |
| 009 | [Punto del eje más cercano](../stories/geometria-compartida/historia-009-punto-del-eje-mas-cercano.md) | Lógica | Hecha | 0016 |
| 010 | [Unión de un nodo](../stories/geometria-compartida/historia-010-union-de-un-nodo.md) | Lógica | Hecha | 0016 |
| 011 | [Uniones compuestas y límites](../stories/geometria-compartida/historia-011-uniones-compuestas-y-limites.md) | Lógica | Hecha | 0016 |
| 012 | [Cota de las uniones](../stories/geometria-compartida/historia-012-cota-de-las-uniones.md) | Lógica | Hecha | 0016 |
| 013 | [Evaluador, evaluación y huella](../stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md) | Integración | Hecha | 0016, 0003 |
| 014 | [Acequias: del trazo a las caras](../stories/geometria-compartida/historia-014-acequias-caras-y-uniones.md) | Lógica | Hecha | 0016, 0020 |
| 015 | [Captura y lectores](../stories/geometria-compartida/historia-015-captura-y-lectores.md) | Integración | Bloqueada (rejilla del terreno) | 0016, 0010 |
| 016 | [Primitivas del paso y su coste](../stories/geometria-compartida/historia-016-primitivas-del-paso-y-su-coste.md) | Lógica | Hecha | 0014, 0016 |
| 017 | [Índice por trozo de la red](../stories/geometria-compartida/historia-017-indice-por-trozo-de-la-red.md) | Lógica | Hecha | 0015, 0016, 0008 |
| 018 | [La tira absorbida casa con la unión del otro extremo (TD-245)](../stories/geometria-compartida/historia-018-tira-absorbida-y-union-del-otro-extremo.md) | Lógica | Hecha | 0016 |
| 019 | [Una sola cota en los vértices compartidos (TD-305)](../stories/geometria-compartida/historia-019-cota-unica-en-vertices-compartidos.md) | Lógica | Hecha | 0016, 0004 |
| 020 | [Pie exacto sobre cuerdas largas](../stories/geometria-compartida/historia-020-pie-exacto-en-cuerdas-largas.md) | Lógica | Hecha | 0016, 0004 |
| 021 | [Ida y vuelta al final del trazo libre](../stories/geometria-compartida/historia-021-ida-y-vuelta-al-final-del-trazo.md) | Lógica | Hecha | 0016 |
| 022 | [Regla de la esquina en acequias](../stories/geometria-compartida/historia-022-regla-de-la-esquina-en-acequias.md) | Lógica | Hecha | 0016, 0020 |
| 023 | [Redondeo y error de la curva de uniones](../stories/geometria-compartida/historia-023-redondeo-y-error-de-la-curva-de-uniones.md) | Datos | Hecha | 0016, 0007 |
| 024 | [El lado de la celda lo da la rejilla](../stories/geometria-compartida/historia-024-el-lado-de-la-celda-lo-da-la-rejilla.md) | Lógica | Lista | 0008 |
| 025 | [Una curva imposible no tiene solución y los límites negativos se rechazan](../stories/geometria-compartida/historia-025-curvas-imposibles-y-limites-sin-validar.md) | Lógica | Lista | 0016 |
| 026 | [Las cotas de las tiras de unión sirven para una malla](../stories/geometria-compartida/historia-026-cotas-de-las-tiras-de-union.md) | Lógica | Bloqueada (malla de caminos, sin historia) | 0016 |
| 027 | [Partir el constructor de uniones](../stories/geometria-compartida/historia-027-partir-el-constructor-de-uniones.md) | Lógica | Implementada | 0016 |
| 028 | [El límite de ángulo no muestrea arcos](../stories/geometria-compartida/historia-028-el-limite-de-angulo-no-muestrea-arcos.md) | Lógica | Lista | 0016 |
| 029 | [Partir las uniones compuestas y sus cotas](../stories/geometria-compartida/historia-029-partir-las-uniones-compuestas-y-sus-cotas.md) | Lógica | Lista | 0016 |
| 030 | [Medir el coste de las uniones](../stories/geometria-compartida/historia-030-medir-el-coste-de-las-uniones.md) | Lógica | Lista | 0016 |
| 031 | [Partir `LooseEnds.cs`](../stories/geometria-compartida/historia-031-partir-los-cabos-sueltos.md) | Lógica | Implementada | 0016 |
| 032 | [La plataforma cubre un tramo interior curvo (TD-242)](../stories/geometria-compartida/historia-032-la-plataforma-cubre-un-tramo-interior-curvo.md) | Lógica | Lista | 0016 |

Sin historia: enganche de caminos sin imán (`separacion_nodos_min_m`, reutilizar paralelos), que aplica el evaluador de caminos en su épica; compuertas (su historia es de obras hidráulicas; S-7e hecho); coste del fantasma y de la consulta (criterios 4 y 5, herramienta de caminos).

## Bloqueos
- **Desbloqueada (S-7d, 2026-12-03):** la historia de acequias (014). La carga de estrés de 2.000 acequias cuesta +2,9 % con TFx (≤ 10 %; nota posterior de ADR-0020); la historia repite la medida sin acequias.
- **Compuertas:** no tienen historia aquí. S-7e decidió la compuerta de fondo GR; el usuario pide **S-7f** (en curso: Courant al reabrir y depósito profundo) antes de las historias del agua.
- **Con historia (ADR-0014, aprobado el 2026-12-07; [ADR-0014](../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md)):** primitivas del paso y su coste (016, hecha), con la diagonal junto a una celda ocupada sin muro permitida (G1). La rejilla de rutas y lo que la usa son de la épica de rutas, sin crear.
- **Con historia (ADR-0015, aprobado el 2026-12-07; [ADR-0015](../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md)):** índice por trozo para las consultas sobre la red (017, hecha).
- **Permiso del usuario:** `src/Simulation/Routing/` y `tests/Simulation.Tests/Routing/` son nuevos (016).
- **Desbloqueado, va en la épica de Presentación (ADR-0017, aprobado el 2026-12-07; [ADR-0017](../../docs/40-decisiones/adr-0017-render-del-terreno.md)):** dibujo del fantasma, del plano y de los caminos (TR-trazado-007).
- **Dependencia de Núcleo:** `WorldCapture` y los lectores de la captura necesitan la rejilla del terreno (`ITerrainReader`, ADR-0008), cuya épica no está creada; esas historias nacen bloqueadas. `[PREGUNTA: aplicada la recomendada: el contrato de lectura y los lectores de captura se quedan en esta épica y esperan a la rejilla]`
- **Sin medir:** coste del fantasma y de la consulta (criterios 4 y 5 de ADR-0016); se miden en la primera historia de la herramienta de caminos (Presentación).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación 1 (con lectores de prueba), 2, 3 y 6 de ADR-0016 verificados con test; vectores dorados del muestreo y del ajuste
- Test de arquitectura: sin `float` ni trascendentes en `Simulation.Geometry`; evaluadores solo con interfaces de lectura
- /soak-test sin regresiones si la épica toca la simulación
