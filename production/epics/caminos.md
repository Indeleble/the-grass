# Épica: Caminos
> **Capa**: Funcionalidad · **Estado**: Lista · **Historias**: 22
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (**en borrador**) · **Módulo**: Caminos (`TheGrass.Simulation.Roads`; código compartido en `Simulation.Geometry`, `Preview` y `Routing`)
> **Manifiesto de control**: 2026-12-08b · Creada el 2026-12-11 sin usuario delante y sin informe de puerta de fase propio. `[PREGUNTA: aplicada la recomendada]`

## Visión general
La red de caminos como estado, su validación (evaluador puro que usa la geometría compartida), la construcción en modo de validación (ciclo 7 del mapa de sistemas), el efecto del terreno en el desplazamiento, los senderos, el barro, la pasarela, la rejilla de rutas y la conectividad.

Parte de lo hecho en `geometria-compartida`: trazos, ajuste del trazo libre, celdas, huella, uniones, punto del eje más cercano, evaluador y huella, primitivas del paso (`StepCost`) e índice por trozo.

Fuera de esta épica: la búsqueda de rutas, la caché y el movimiento del colono (épica de rutas y transporte), los avisos de islas y de tramos (CA-53c a 53e, 53j a 53m y 53o a 53z; épica de avisos), las obras ajenas sobre caminos (CA-49 a 51; con obras y terraformación 013 en adelante), el dibujo (render) y la herramienta de la interfaz.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0016 | Geometría compartida: milímetros enteros, trazos de rectas y arcos, uniones, huella | aprobado |
| ADR-0014 | Vecindad de 8, coste del paso, rejilla de rutas derivada, tablero, conectividad | aprobado |
| ADR-0003, ADR-0004 | Comandos y planos con huella de confirmación; números exactos | aprobado |
| ADR-0008, ADR-0015 | Rejilla del terreno; índices espaciales y reservas | aprobado |
| ADR-0012 | Guardado | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-cam-001, 005, 007, 008 | Paso, tablero, conectividad, representación de la red | ✅ ADR-0014, ADR-0016 |
| TR-cam-003 | Contrato «no hay ruta» | ✅ ADR-0014 D5 |
| TR-cam-009 | Desgaste: capa dispersa; decaimiento y resolución, de caminos | ✅ parcial (se cierra en la 014) |
| TR-cam-010, 011 | Tobler exacto; guardado | ✅ ADR-0014 D2, ADR-0012 |
| TR-trazado-010 | Vista previa pura y motivos estables | ✅ ADR-0016 D7, D8 |

## Historias
Rutas en `production/stories/caminos/`. «Permiso» P-R = crear `src/Simulation/Roads/` y `tests/Simulation.Tests/Roads/`.

| # | Historia | Tipo | Estado | ADR | Permiso |
|---|---|---|---|---|---|
| 001 | Tipos de camino en datos | Datos | Lista | 0007 | — |
| 002 | Datos de desplazamiento, uso y pasarela | Datos | Lista | 0007, 0014 | — |
| 003 | La red como estado | Lógica | Lista | 0016, 0006 | P-R |
| 004 | Evaluador: nodos, cruces y solapes | Lógica | Lista | 0016 | P-R |
| 005 | Evaluador: uniones y sus límites | Lógica | Lista | 0016 | P-R |
| 006 | Alzado «seguir el terreno» | Lógica | Lista | 0016, 0008 | P-R |
| 007 | Alzado «rasante fija» y ajustes de altura | Lógica | Lista | 0016, 0004 | P-R |
| 008 | Radio, ancho y motivos del plano | Lógica | Lista | 0016 | P-R |
| 009 | Trabajo, madera y plantas del plano | Lógica | Lista | 0004 | P-R |
| 010 | Confirmar y construir en modo de validación | Integración | Lista | 0003, 0016 | P-R |
| 011 | Editar y desmantelar la red | Lógica | Lista | 0003 | P-R |
| 012 | Factor de velocidad (F1) | Lógica | Lista | 0014, 0004 | P-R |
| 013 | Transitabilidad del paso | Lógica | Lista | 0014 | P-R |
| 014 | Uso y senderos | Lógica | Lista | 0014 | P-R |
| 015 | Barro e infiltración del camino | Lógica | Lista | 0014 | P-R |
| 016 | Rejilla de rutas derivada | Integración | Lista | 0014 | P-R |
| 017 | Pasarela: validación del plano | Lógica | Lista | 0016 | P-R |
| 018 | Pasarela: tablero y paso cortado | Integración | Lista | 0014 | P-R |
| 019 | Conectividad por sectores y zonas | Lógica | Lista | 0014 | P-R |
| 020 | Rescate del colono sin salida | Integración | Lista | 0014 | P-R |
| 021 | Guardado y hash de caminos | Integración | Lista | 0012 | P-R |
| 022 | Determinismo de la red con SimCli | Integración | Lista | 0002 | — |

## Dependencias y avisos
- Geometría compartida (015 y la acequia 014 no hacen falta), entidades, comandos, rejilla del terreno, guardado (todo hecho salvo geometría 015).
- **TD-204 (alta):** un evaluador podría escribir en el estado desde la vista previa; disparador, el primer evaluador concreto (historia 004). **TD-245 (alta):** la tira absorbida en una unión compuesta no casa con la unión del otro extremo; antes de la 005. La principal decide si entran en esas historias.
- La vista previa en juego necesita `geometria-compartida/historia-015` (`WorldCapture`); los tests del evaluador usan lectores de prueba.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `pruebas.md` verificados salvo los excluidos arriba y las capturas CA-57 a 59d (épica de render).
- /soak-test sin regresiones (aplazado mientras no haya línea base).
