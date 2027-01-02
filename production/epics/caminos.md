# Épica: Caminos
> **Capa**: Funcionalidad · **Estado**: Congelada (recorte del 2026-12-16: la pasarela pasa a [pasarelas](pasarelas.md)) · **Historias**: 38 (30 hechas, 2 listas, 2 bloqueadas y 4 partidas; más 9 aplazadas en pasarelas; contadas el 2026-12-16, con la 021 partida y la 029c movida); historia previa: 45 (el 2026-12-16 se añadieron 029a a 029g: 5 listas y 2 bloqueadas; antes, 38: 23 implementadas sin cerrar, 5 listas, 7 bloqueadas y 3 partidas, contadas en las cabeceras el 2026-12-14; la 010 partida en 010a a 010d, D72; la 010b en 010b-1 a 010b-3, D77; y la 024 en 024a a 024c, D110, 2026-12-14; el estado de cada una, en la tabla)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (**en borrador**) · **Módulo**: Caminos (`TheGrass.Simulation.Roads`; código compartido en `Simulation.Geometry`, `Preview` y `Routing`)
> **Manifiesto de control**: 2026-12-12b (las historias hechas citan el anterior) · Creada el 2026-12-11 sin usuario delante y sin informe de puerta de fase propio. `[PREGUNTA: aplicada la recomendada]`
> Corregida el 2026-12-12 (sesión r8-historias) según `production/informes/revisiones/historias-hidrologia-caminos-2026-12-12.md` y las decisiones D2 y D3 de `production/informes/decisiones-2026-12-12.md`.

## Visión general
La red de caminos como estado, su validación (evaluador puro que usa la geometría compartida), la construcción en modo de validación (ciclo 7 del mapa de sistemas), el efecto del terreno en el desplazamiento, los senderos, el barro, la pasarela, la rejilla de rutas y la conectividad.

Parte de lo hecho en `geometria-compartida`: trazos, ajuste del trazo libre, celdas, huella, uniones, punto del eje más cercano, evaluador y huella, primitivas del paso (`StepCost`) e índice por trozo.

Fuera de esta épica (cada criterio de `pruebas.md` tiene historia aquí o destino abajo):
- **Rutas y transporte** (búsqueda, caché, colono que cruza): CA-39a, 39c, 39d.
- **Avisos**: CA-53c, 53d, 53j a 53m, 53o a 53z (con 53t2 a 53t4), CA-80, 80b, 81, 87, 88, 89; la parte del aviso de CA-85 y CA-99 (sus zonas, en la 019).
- **Obras ajenas sobre caminos y Bloqueado por ellas** (necesitan obras y terraformación 014b y la historia de Bloqueado y revalidación de terraformación; historias de caminos sin escribir, se escriben al cerrarse esas): CA-49 a 51l, CA-62d, 62e, 62l, 62o, 62s, CA-65, 66, 66b, 67, 67b, 77, 82, 86. El lado de terraformación de CA-67 (nodos compartidos) es su CA-78, en su 014a.
- **Obras con colonos** (espera bajo agua, material, desmantelar la pasarela con obra, editar un tramo en obra): CA-48, 48b, 48c, 62m, 62n, 62p, 62q, 62r, 63, 69d, 69e, 69f, 69h, 71b, 93; CA-92 (vaciado de un almacenamiento pisado), con obras y almacenamiento.
- **Render y capturas**: CA-57 a 59d, 62t, 90.
- **Geometría compartida y herramienta**: CA-09 (curva de tres puntos; trazos de `geometria-compartida`, la principal confirma que la cubre).
- **Ya cubiertos por la 002** (esquema de `movement`): CA-68 y CA-84. La 002 no los cita.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0016 | Geometría compartida: milímetros enteros, trazos de rectas y arcos, uniones, huella | aprobado |
| ADR-0014 | Vecindad de 8, coste del paso, rejilla de rutas derivada, tablero, conectividad | aprobado |
| ADR-0003, ADR-0004 | Comandos y planos con huella de confirmación; números exactos | aprobado |
| ADR-0008, ADR-0015 | Rejilla del terreno; índices espaciales y reservas | aprobado |
| ADR-0012 | Guardado | aprobado |
| ADR-0002, ADR-0006, ADR-0007, ADR-0010 | Bucle y determinismo; entidades; datos; cadencia de la lámina (P8) | aprobado |
| ADR-0029 | Raíz de composición única para SimCli y el juego (D2 del usuario, 2026-12-12) | aprobado |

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
| 001 | Tipos de camino en datos | Datos | Hecha | 0007 | — |
| 002 | Datos de desplazamiento, uso y pasarela | Datos | Hecha | 0007, 0014 | — |
| 003 | La red como estado | Lógica | Hecha | 0016, 0006 | P-R |
| 004 | Evaluador: nodos, cruces y solapes | Lógica | Hecha | 0016 | P-R |
| 005 | Evaluador: uniones y sus límites | Lógica | Hecha | 0016 | P-R |
| 006 | Alzado «seguir el terreno» | Lógica | Hecha | 0016, 0008 | P-R |
| 007 | Alzado «rasante fija» y ajustes de altura | Lógica | Hecha | 0016, 0004 | P-R |
| 008 | Radio, ancho y motivos del plano | Lógica | Hecha | 0016 | P-R |
| 009 | Trabajo, madera y plantas del plano | Lógica | Hecha | 0004 | P-R |
| 010 | Confirmar y construir (partida en 010a a 010d) | — | Partida | — | — |
| 010a | El plano publica cotas y costes | Lógica | Hecha | 0016, 0004 | P-R |
| 010b | Confirmar el plano (partida en 010b-1 a 010b-3) | — | Partida | — | — |
| 010b-1 | El plano listo para confirmar | Lógica | Hecha | 0016 | P-R |
| 010b-2 | La red como lectora y estado | Lógica | Hecha | 0016, 0006 | P-R |
| 010b-3 | Construir el plano (`roads.build`) | Integración | Hecha | 0003, 0016 | P-R |
| 010c | Obra en modo de validación y cancelar | Integración | Hecha | 0003, 0016 | P-R |
| 011 | Editar y desmantelar la red | Lógica | Hecha | 0003 | P-R |
| 012 | Factor de velocidad (F1) | Lógica | Hecha | 0014, 0004 | P-R |
| 013 | Transitabilidad del paso | Lógica | Hecha | 0014 | P-R |
| 014 | Uso y senderos | Lógica | Hecha | 0014 | P-R |
| 015 | Barro e infiltración del camino | Lógica | Hecha | 0014 | P-R |
| 016 | Rejilla de rutas derivada | Integración | Hecha | 0014 | P-R |
| 017 | Pasarela: validación del plano | Lógica | Hecha | 0016 | P-R |
| 019 | Conectividad por sectores y zonas | Lógica | Hecha | 0014 | P-R |
| 020 | Rescate del colono sin salida | Integración | Lista (034 Hecha; repasada el 2026-12-18) | 0014 | P-R |
| 021 | Guardado y hash de caminos (partida en 021a y 021b) | — | Partida | — | — |
| 021a | Guardado y hash de la red de caminos | Integración | Hecha | 0012, 0006 | P-R |
| 021b | Guardado de uso, barro, agua de sitio y pasos de la rejilla | Integración | Hecha | 0012, 0014 | P-R |
| 022 | Determinismo de la red | Integración | Lista | 0002, 0003 | — |
| 023 | Agua de un sitio | Integración | Hecha | 0014, 0010 | P-R |
| 024 | Pasarela: geometría del tablero y de los pilares (partida en 024a a 024c) | — | Partida | — | — |
| 024a | Pasarela: tablero y pilares en el plano | Lógica | Hecha | 0016, 0004 | P-R |
| 024b | Pasarela: pasar sobre y bajo caminos, edificios y acopios | Lógica | Hecha | 0016, 0004 | P-R |
| 024c | Pasarela: el paso de los colonos | Lógica | Hecha | 0014, 0004 | P-R |
| 025 | Factores de superficie por sustrato en tabla propia | Datos | Hecha | 0007 | — |
| 026 | Retirar la lista de factores y ajustes de desplazamiento | Datos | Hecha | 0007 | — |
| 027 | Pendiente del camino de tierra con un solo dueño | Datos | Hecha | 0007, 0009 | — |
| 028 | Datos de las uniones (previa de la 005) | Datos | Hecha | 0016, 0007 | — |
| 030 | [Una unión sobre un tramo en reemplazo se rechaza (M1 de la revisión r357)](../stories/caminos/historia-030-union-sobre-un-tramo-en-reemplazo.md) | Lógica | Hecha | 0001 | — |
| 031 | [Dividir un tramo usa la cota del perfil (M2 de r357; TD-480)](../stories/caminos/historia-031-dividir-con-la-cota-del-perfil.md) | Lógica | Hecha | 0001 | — |
| 032 | [Limpieza de la red de caminos (m5, m6 y m8 de r357)](../stories/caminos/historia-032-limpieza-de-la-red-de-caminos.md) | Lógica | Lista | 0001 | — |
| 033 | [La rampa de unión se mide por el borde, y el giro por su tipo](../stories/caminos/historia-033-medidas-de-union-y-giro.md) | Lógica | Hecha | 0001 | — |
| 036 | [El giro suave usa el radio mínimo de su tipo](../stories/caminos/historia-036-giro-suave-con-el-radio-de-su-tipo.md) | Lógica | Hecha | 0001 | — |
| 039 | [Partir un arco conserva el arco](../stories/caminos/historia-039-partir-un-arco-conserva-el-arco.md) | Lógica | Lista | 0029 | — |
| 040 | [Una pasarela puesta se borra al instante](../stories/caminos/historia-040-pasarela-se-borra-al-instante.md) | Integración | Hecha | 0016, 0029 | 038 |
| 034 | [La exención del nodo de curva vale también contra lo construido](../stories/caminos/historia-034-exencion-en-caminos-ya-redondeados.md) | Lógica | Bloqueada | 0016 | — |
| 038 | [Pasarela: se ve en el valle](../stories/caminos/historia-038-pasarela-se-ve-en-el-valle.md) | Integración | Hecha | 0016 | — |
| 041 | [Un camino no se traza sobre una acequia](../stories/caminos/historia-041-un-camino-no-se-traza-sobre-una-acequia.md) | Lógica | Hecha | normal | obras-hidraulicas 006 |
| 042 | [Rampa desde una pasarela](../stories/caminos/historia-042-rampa-automatica-desde-una-pasarela.md) | Lógica | Hecha | 0016 | 010d-1 |
| 042b | [El extremo se apoya en la rampa](../stories/caminos/historia-042b-el-extremo-de-la-pasarela-se-apoya-en-la-rampa.md) | Integración | Hecha | 0016 | 042 |
| 042c | [Motivo del camino corto](../stories/caminos/historia-042c-motivo-del-camino-corto-para-bajar.md) | Lógica | Hecha | 0016 | 042 |
| 043 | [Pasarela en ladera sin escalón](../stories/caminos/historia-043-sin-escalon-en-la-pasarela-en-ladera.md) | Integración | Hecha | 0016 | 042b |
| 044 | [La pasarela no atraviesa un muro](../stories/caminos/historia-044-la-pasarela-no-atraviesa-un-muro.md) | Integración | Lista | 0016 | — |
| 042d | [Varios caminos en un extremo](../stories/caminos/historia-042d-varios-caminos-en-un-extremo-de-pasarela.md) | Lógica | Bloqueada (042b) | 0016 | 042b |
| 042e | [Los rótulos no se pisan](../stories/caminos/historia-042e-los-rotulos-del-plano-y-del-iman-no-se-pisan.md) | Visual | Lista | normal | herramientas 157-4 |
| 045 | [La tierra no tapa el tablero a media distancia](../stories/caminos/historia-045-la-tierra-no-tapa-el-tablero-a-media-distancia.md) | Integración | Hecha | 0016 | 043 |
| 046 | [Sin escalón en los bordes del tablero](../stories/caminos/historia-046-sin-escalon-en-los-bordes-del-tablero.md) | Integración | Hecha | 0016 | 043 |
| 010d-1 | [Pasarela: se construye en rasante fija](../stories/caminos/historia-010d-1-pasarela-construir-sin-tocar-el-terreno.md) | Integración | Hecha | 0003, 0016 | P-R |
| 010d-2 | [Pasarela: reservar la madera y editarla](../stories/caminos/historia-010d-2-pasarela-madera-y-edicion.md) | Integración | Bloqueada (después del MVP) | 0003, 0014 | P-R |
| 029c-1 | [Pasarela: la red guarda los pilares](../stories/caminos/historia-029c-1-pasarela-la-red-guarda-los-pilares.md) | Lógica | Hecha | 0016, 0012 | P-R |
| 029c-2 | [Pasarela: publicar los pilares](../stories/caminos/historia-029c-2-pasarela-publicar-los-pilares.md) | Lógica | Hecha | 0016 | P-R |
| 029c-3 | [Pasarela: construir fija los pilares](../stories/caminos/historia-029c-3-pasarela-construir-fija-los-pilares.md) | Integración | Hecha | 0016 | P-R |
| 029d-1 | [Pasarela: su tipo de camino en `data/`](../stories/caminos/historia-029d-1-pasarela-el-tipo-de-camino-en-datos.md) | Lógica | Hecha | 0016, 0007 | P-R |
| 029d-2 | [Pasarela: obstáculos del plano](../stories/caminos/historia-029d-2-pasarela-obstaculos-del-plano.md) | Integración | Hecha | 0016, 0029 | P-R |
| 047 | [El índice de la red no copia los ejes ni mira todo el rectángulo (TD-166, TD-167)](../stories/caminos/historia-047-el-indice-de-la-red-no-copia-ejes-ni-mira-todo-el-rectangulo.md) | Lógica | Lista (calidad-de-codigo 024a) | 0015, 0016 | — |

**Recorte del 2026-12-16 (decisión del usuario, tras el `/scope-check`):** la pasarela (018, 029a a 029g y 010d) pasa a la épica [pasarelas](pasarelas.md), aplazada; sus fichas siguen en `production/stories/caminos/`. Incluye la 029c (pilares en el tramo), movida el mismo día: el guardado (021a) se hace sin pilares. Esta épica queda **congelada**; la 021 se partió en 021a y 021b sin añadir alcance. El primer camino no cruza el río (sin vados). Montaje 019 ya no depende de la pasarela.

## Pendiente

| Pendiente | Criterios que debe llevar | Enlace |
|---|---|---|
| Malla de caminos (sin historia) | Los de CA-H026-1 a 3 (cotas de las tiras de unión: TD-304, TD-306, TD-441). Disparador: el primer consumidor de `HeightOnStrip` o `VertexHeights` fuera de `Geometry/JunctionElevation.cs`. | [geometria-compartida 026](../stories/geometria-compartida/historia-026-cotas-de-las-tiras-de-union.md) |

## Dependencias y avisos
- Geometría compartida (015 y la acequia 014 no hacen falta), entidades, comandos, rejilla del terreno, guardado (todo hecho salvo geometría 015).
- **TD-204 (alta):** un evaluador podría escribir en el estado desde la vista previa; disparador, el primer evaluador concreto (historia 004). **TD-245 (alta):** la tira absorbida en una unión compuesta no casa con la unión del otro extremo; antes de la 005. La principal decide si entran en esas historias.
- TD-305 (vértice compartido por dos tiras) va con TD-245. **Las dos se corrigen antes de la 005** en una historia de geometría compartida (sin escribir; la escribe la principal). `[PREGUNTA: aplicada la recomendada]`
- La vista previa en juego necesita `geometria-compartida/historia-015` (`WorldCapture`); los tests del evaluador usan lectores de prueba.
- **Terraformación antes de confirmar y construir** (D3 del usuario, 2026-12-12): la 010a y las partes de la 010b dependen de `terraformacion/historia-014a` (puerto de encargos de un camino) y, con ella, de terraformación 001 a 009. No hay rechazo provisional de los trazados que ajustan el terreno.
- **Raíz de composición** (D2 del usuario): registrar comandos y códecs, procesos (`roads.route_grid`, agua de un sitio, corte de la pasarela, `roads.rescue`, `roads.daily`), secciones de guardado y de hash, y las tablas de `data/` en SimCli y el juego es de ADR-0029 y de su historia de cableado. Las historias declaran su `Register` y su `ProcessDeclaration`; no tocan la raíz. La 022 espera a ese cableado.
- **Registrar una tabla de `data/`** obliga a tocar tres sitios: `tools/SimCli/Program.cs` (`LoadContent`), `tests/Simulation.Tests/Content/DataFolderTests.cs` (`LoadBaseGame`) y `tests/Simulation.Tests/Time/WorldTimeDataTests.cs` (lista duplicada). De las historias de caminos desde la 003, solo la 025 registra una tabla nueva (`road_surfaces`).

## Orden
1. 003 → 004 → (005 tras TD-245/305) · 006 → 007 · 008 · 009.
2. Terraformación 001 a 009 y 014a → **010a** (en paralelo con terraformación 014c) → **010b-1** y **010b-2** (a la vez) → **010b-3** → **010c** → 011 (→ terraformación 014b). La 010d, tras 017, 024a a 024c y 018. El montaje en la partida es `montaje/historia-019`. Donde otra historia dice «depende de la 010»: 016 y 021, de la 010b-3; 011, de la 010b-3 y la 010c. Un corte en T o en X sobre un tramo con la obra sin terminar se rechaza (D78); levantarlo no tiene historia.
3. 012 (con el traslado de `RoadMovementParameters`) · 013 · 014 → 015.
4. 016 → 023 → 019 → 020; 017 → 024a → 024b; 024c, tras 024a y 016; 018, tras las tres partes de la 024.
5. 021a y 021b, en paralelo y ya; la 020, tras montaje 034 (el radio de rescate en `data/`). 021a → montaje 019a → montaje 019b → 022. La 020 → montaje 019c-2; la 021b → montaje 019c-1a (la 019c-1 se partió el 2026-12-18 en 019c-1a y 019c-1b).
6. La pasarela, con su orden, en la épica [pasarelas](pasarelas.md).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `pruebas.md` verificados salvo los excluidos arriba.
- /soak-test sin regresiones (aplazado mientras no haya línea base).
