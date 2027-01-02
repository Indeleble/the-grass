# Épica: Terraformación
> **Capa**: Funcionalidad · **Estado**: Congelada (solo defectos con test y huecos de criterios) · **Historias**: 61 sin contar las partidas: las 57 del recorte del 2026-12-16, la 039, una más por partir la 022 en 022a y 022b, la 040 (defecto, 2026-12-17) y la 041 (hueco, 2026-12-17) (47 hechas, 9 listas, 5 bloqueadas; contadas el 2026-12-16, con la 040 y la 041 sumadas; más 10 aplazadas en [muros-editables](muros-editables.md))
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` · **Módulo**: `TheGrass.Simulation.World.Terraforming`
> **Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: **borrador**)
> **Manifiesto de control**: 2026-12-12b (las historias hechas citan el anterior) · Creada el 2026-12-11 por orden del usuario, sin informe de puerta de fase propio.
> Corregida el 2026-12-12 (sesión r8-historias) según `production/informes/revisiones/historias-terraformacion-render-2026-12-12.md` y las decisiones D2 y D3 de `production/informes/decisiones-2026-12-12.md`.

## Visión general
Encargos de allanar, excavar y elevar que cambian la rejilla por tramos, con taludes, muros, roca, acopios y balance exacto de tierra. En el modo de validación los tramos se aplican directamente, sin colonos; obras y transporte son dobles en los tests.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0008 | Rejilla, columna de estratos, edición por comandos y orden canónico | aprobado |
| ADR-0016 | Evaluador puro del plano, incremental y fuera del hilo principal | aprobado |
| ADR-0003 | Comandos: validar sin mutar y orden total | aprobado |
| ADR-0004 | Números exactos | aprobado |
| ADR-0012 | Guardado por secciones | aprobado |
| ADR-0001 | Agua: canal en las caras (acequias), relleno bajo agua | aprobado |
| ADR-0002 | Bucle, fases del paso y determinismo | aprobado |
| ADR-0005, ADR-0006 | Estado y entidades | aprobado |
| ADR-0007 | Datos y esquemas | aprobado |
| ADR-0009 | Generación: afloramientos y mapa estático del agua | aprobado |
| ADR-0015 | Índices espaciales (celda libre más cercana) | aprobado |
| ADR-0029 | Raíz de composición única para SimCli y el juego (D2 del usuario, 2026-12-12) | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-terra-002 a 006 | Entidades, volúmenes exactos, clave de comandos, rango de altura, invalidaciones | ✅ (ver registro TR) |
| TR-terra-008 a 011 | Escalón abierto, referencia de roca (TR-terra-009: se recalcula, no se guarda), columna de estratos, plano incremental | ✅ (ver registro TR) |

TR-terra-001 (render) está en la épica de render del terreno.

## Historias
Permisos: **P-F** `src/Simulation/World/Terraforming/` + `tests/Simulation.Tests/World/Terraforming/` · **P-D** `data/world/terraforming/`. La historia 001 pide los dos; las demás usan P-F.

| # | Historia | Tipo | Estado | ADR | Permiso |
|---|---|---|---|---|---|
| 001 | Parámetros en datos | Datos | Hecha | 0004 | P-F, P-D |
| 002 | Trabajo y material | Lógica | Hecha | 0004 | P-F |
| 003 | Talud y muro como fórmulas | Lógica | Hecha | 0004 | P-F |
| 004 | Tramos y orden | Lógica | Hecha | 0008 | P-F |
| 005 | Talud sobre la rejilla | Lógica | Hecha | 0008, 0016 | P-F |
| 006 | Encargos como estado | Lógica | Hecha | 0005, 0006 | P-F |
| 007 | Confirmar y validez | Lógica | Hecha | 0003 | P-F |
| 008 | Aplicar tramo en validación | Integración | Hecha | 0008 | P-F |
| 009 | Balance de tierra | Lógica | Hecha | 0004, 0008 | P-F |
| 010a | Ocupación de celdas por entidad en la rejilla | Lógica | Hecha | 0008, 0003 | `src/Simulation/World/Terrain/` |
| 010b-1 | Acopios que coloca el jugador | Lógica | Hecha | 0006, 0008 | P-F, `src/Simulation/Resources/` |
| 010b-2a | Sobrante de las obras y acopio automático | Lógica | Hecha | 0006, 0008, 0015 | P-F, `src/Simulation/Resources/` |
| 010b-2b | Previsión de las horas de amontonar el sobrante | Lógica | Hecha | 0006, 0008 | P-F |
| 011a | Reservas de relleno desde acopios | Lógica | Hecha | 0003, 0004 | P-F, `src/Simulation/Resources/` |
| 011b | Tierra y piedra comprometidas | Lógica | Hecha | 0003, 0004 | P-F, `src/Simulation/Resources/` |
| 012-1 | El muro entra en el encargo | Lógica | Hecha | 0003, 0006, 0008 | P-F |
| 012-2 | Muro terminado, apoyo y talud sobre el muro | Lógica | Hecha | 0006, 0008 | P-F |
| 012-3 | Material del muro y piedra comprometida | Lógica | Hecha | 0003, 0004, 0006, 0008 | P-F |
| 012b-1 | Pedir la demolición de un muro | Lógica | Hecha | 0003, 0006, 0008 | P-F |
| 012b-2 | Ejecutar la demolición de un muro | Lógica | Hecha | 0003, 0006, 0008 | P-F |
| 012b-3 | Lo que queda del muro sigue sujetando | Lógica | Hecha | 0003, 0008 | P-F |
| 013a | Datos de la generación a la vista | Lógica | Hecha | 0008, 0009 | — |
| 013 | Roca: volumen vivo de los afloramientos (CA-68 y 68b) | Lógica | Hecha |
| 013b | Piedra del corte y referencia de roca | Lógica | Hecha |
| 013c | Cara de roca y paredes | Lógica | Hecha | 0008, 0009 | P-F |
| 014a-1 | Puerto, lector y grupo del camino | Integración | Hecha | 0016, 0003, 0008 | P-F |
| 014a-2 | Plataforma de la unión | Integración | Hecha | 0016, 0003, 0008 | P-F |
| 014a-3 | Nodos compartidos | Integración | Hecha | 0016, 0003 | P-F |
| 014b | Respetar caminos y borrar lo pisado | Integración | Partida (014b-1 a 014b-4) | 0016, 0003 | P-F |
| 014b-1 | «Respetar caminos»: la opción, la franja y el talud contra el camino | Integración | Lista | 0003, 0008, 0016 | P-F |
| 014b-2 | Obra ajena sobre un camino: solape, quién manda y borrar lo pisado | Integración | Bloqueada (espera 014b-1) | 0003, 0016, 0029 | P-F |
| 014b-3 | Obra ajena bajo una pasarela | Integración | Bloqueada (espera 014b-2) | 0003, 0016 | P-F |
| 014b-4 | Encargos de los restos de un camino y bordes absorbidos | Integración | Bloqueada (espera 014b-2) | 0003, 0008, 0016 | P-F |
| 014c | Cancelar y leer el encargo de un camino | Integración | Hecha | 0003, 0016 | P-F |
| 015 | Cancelar | Lógica | Hecha | 0003 | P-F |
| 016 | Cierres y escalón abierto (índice de la partición 016a-c) | Lógica | Partida | 0006, 0008 | P-F |
| [016a](../stories/terraformacion/historia-016a-calculo-de-cierres.md) | Cálculo de los taludes de cierre y del escalón abierto | Lógica | Hecha | 0006, 0008 | P-F |
| [016b](../stories/terraformacion/historia-016b-cablear-los-cierres.md) | Cablear los cierres en la cancelación y guardar el escalón abierto (índice de la partición 016b-1 a 016b-3) | Lógica | Partida | 0006, 0008 | P-F |
| [016b-1](../stories/terraformacion/historia-016b-1-estado-del-escalon-abierto.md) | Estado del escalón abierto | Lógica | Hecha | 0006, 0008 | P-F |
| [016b-2](../stories/terraformacion/historia-016b-2-cablear-la-cancelacion.md) | Cablear la cancelación con los cierres | Lógica | Hecha | 0006, 0008 | P-F |
| [016b-3](../stories/terraformacion/historia-016b-3-tierra-de-los-cortes-del-cierre.md) | La tierra de los cortes del mismo cierre (D121) | Lógica | Hecha | 0006, 0008 | P-F |
| [016c](../stories/terraformacion/historia-016c-cierre-sobre-un-acopio.md) | Un cierre que pisa un acopio lo vacía antes (índice de la partición 016c-1 y 016c-2) | Lógica | Partida | 0006, 0008 | P-F |
| [016c-1](../stories/terraformacion/historia-016c-1-el-vaciado-en-un-encargo.md) | El tramo de vaciado dentro de un encargo (CA-94d, CA-94e) | Lógica | Hecha | 0006, 0008 | P-F |
| [016c-2](../stories/terraformacion/historia-016c-2-el-cierre-usa-el-vaciado.md) | El cierre que pisa un acopio usa el vaciado (CA-94h) | Lógica | Hecha | 0006, 0008 | P-F |
| [016c-3](../stories/terraformacion/historia-016c-3-reservas-al-vaciar-un-acopio.md) | Las reservas y la tierra comprometida siguen a lo que sale de un acopio vaciado | Lógica | Hecha | 0006, 0008 | P-F |
| 017 | Agua sobre un tramo | Integración | Hecha | 0001, 0002 | P-F |
| 018 | Conexión con el agua | Lógica | Lista | 0009 | P-F |
| 019-1 | Confirmar un lote de terraza | Lógica | Hecha | 0003 | P-F |
| 019-2 | Balance y cancelación conjunta del lote | Lógica | Hecha | 0003 | P-F |
| 019-3 | Taludes y muros entre las partes del lote | Lógica | Hecha | 0003 | P-F |
| 020 | Aceptación de extracción | Lógica | Hecha | 0003, 0008 | P-F |
| 021 | Evaluador del plano | Lógica | Lista | 0016 | P-F |
| 022 | Guardado (partida en 022a y 022b) | — | Partida | — | — |
| [022a](../stories/terraformacion/historia-022a-guardado-de-encargos-tramos-y-muros.md) | Guardado de encargos, tramos y muros | Integración | Hecha | 0012, 0006 | P-F |
| [022b](../stories/terraformacion/historia-022b-guardado-de-acopios-y-afloramientos.md) | Guardado de acopios y afloramientos | Integración | Hecha | 0012, 0006 | P-F |
| 023 | Balances, determinismo y soak | Integración | Lista | 0002, 0007, 0029 | P-F |
| 024 | Plantas y montones | Integración | **Bloqueada** (vegetación; sale de esta épica el 2026-12-16 y espera a la de vegetación) | 0003, 0006 | P-F |
| 025 | Bloqueado y revalidación | Lógica | Lista | 0003, 0006, 0008 | P-F |
| 026 | Vaciar lo pisado: acopios y almacenamientos | Lógica | Hecha | 0006, 0008 | P-F |
| [027](../stories/terraformacion/historia-027-muro-libre.md) | Muro libre y un solo muro por celda | Lógica | Hecha | 0003, 0004, 0006, 0008 | P-F |
| [028](../stories/terraformacion/historia-028-lado-que-sujeta-el-muro-libre.md) | El muro sujeta los dos lados y solo lo descalza cortar bajo su base (D94, D95; cambia lo implementado) | Lógica | Hecha | 0003, 0006, 0008 | P-F |
| [029](../stories/terraformacion/historia-029-cancelar-deja-los-muros.md) | Cancelar deja los muros terminados | Lógica | Hecha | 0003, 0008 | P-F |
| [036](../stories/terraformacion/historia-036-coronacion-del-muro-libre.md) | Coronación del muro libre y cota objetivo (D93, D99–D101) | Lógica | Hecha | 0003, 0004, 0006, 0008 | P-F |
| [039](../stories/terraformacion/historia-039-base-de-afloramiento-como-pared.md) | La base de un afloramiento sobre roca es base de pared (D126; entra con la épica congelada como hueco de CA-86a) y reserva de un talud de cierre abandonado (defecto con test) | Lógica | Lista | 0003, 0006, 0008, 0009 | P-F |
| [040](../stories/terraformacion/historia-040-hash-de-encargos-con-ids-estables.md) | El hash de encargos, tramos y muros usa IDs estables (defecto con test de la 022a; antes de montaje 020b) | Integración | Hecha | 0012, 0006, 0029 | P-F |
| [041](../stories/terraformacion/historia-041-lector-de-huella-y-cotas-del-encargo-de-un-camino.md) | Leer la huella y las cotas objetivo del encargo de un camino (hueco con test; antes de montaje 019a-2) | Integración | Hecha | 0016, 0003, 0029 | P-F |
| [042](../stories/terraformacion/historia-042-demolicion-de-muro-sin-material.md) | Demoler un muro hecho sin material no crea piedra (defecto con test; hallazgo H1 de la revisión r353) | Lógica | Hecha | 0001 | P-F |
| [043](../stories/terraformacion/historia-043-cierre-cuenta-solo-tierra-reservable.md) | El cierre al cancelar solo cuenta la tierra que puede reservar (defecto con test; H2 de r353) | Lógica | Hecha | 0001 | P-F |
| [044](../stories/terraformacion/historia-044-conectar-el-corte-de-afloramientos.md) | Conectar `LiveOutcrops.Cut` para que el volumen vivo del afloramiento baje (defecto con test; medio de r353) | Integración | Hecha | 0001, 0029 | P-F |
| [045b](../stories/terraformacion/historia-045b-umbral-del-agua-y-carga-de-muros.md) | Una sola fuente para el umbral del agua y carga de muros validada (menores M2 y M3 de r353; parte de la 045) | Lógica | Hecha | 0001 | P-F |
| [045](../stories/terraformacion/historia-045-limpieza-de-reservas-y-cargas.md) | Limpieza de reservas y cargas (menores H4 y M1 de r353; M2 y M3 pasaron a la 045b) | Lógica | Hecha | 0001 | P-F |
| [046](../stories/terraformacion/historia-046-corte-en-roca.md) | El corte en roca cuesta como roca | Lógica | Lista | 0008, 0009, 0016 | P-F |
| [047](../stories/terraformacion/historia-047-liberar-piedra-de-muro-parado.md) | La piedra de un muro parado se libera | Lógica | Hecha | 0016 | P-F |
| [048](../stories/terraformacion/historia-048-superficie-solo-con-suelo-listo.md) | La superficie de un camino espera a que la tierra esté movida | Lógica | Lista | 0016 | P-F |
| [049](../stories/terraformacion/historia-049-muro-sin-piedra-no-frena-los-cortes.md) | Un muro sin piedra no frena los cortes que la producen | Lógica | Hecha | 0016 | P-F |
| [050](../stories/terraformacion/historia-050-cara-de-un-muro-oblicuo.md) | La cara de un muro oblicuo, en el pedido y en el plano | Lógica | Hecha | 0016 | P-F |
| [050d](../stories/terraformacion/historia-050d-codigos-de-rechazo-sin-choques.md) | Los motivos de rechazo no comparten código | Lógica | Hecha | 0016 | P-F |
| [050b](../stories/terraformacion/historia-050b-el-muro-levantado-conserva-su-largo.md) | El muro levantado conserva el largo de su línea | Lógica | Hecha | 0016 | P-F |
| [050c](../stories/terraformacion/historia-050c-el-muro-publica-la-linea-dibujada.md) | El muro guarda y publica la línea dibujada | Lógica | Hecha | 0016 | P-F |
| [051](../stories/terraformacion/historia-051-piedra-demolida-al-acopio-mas-cercano.md) | La piedra y la madera demolidas van al acopio más cercano | Lógica | Lista | 0001 | P-F |
| [052](../stories/terraformacion/historia-052-minimo-de-agua-propio-de-las-obras.md) | Mínimo de agua propio de las obras | Lógica | Hecha | 0016 | P-F |
| [053](../stories/terraformacion/historia-053-el-minimo-de-las-obras-con-su-nombre.md) | El mínimo de las obras con su nombre | Lógica | Lista | 0016 | P-F |
| [054](../stories/terraformacion/historia-054-el-monton-automatico-no-nace-en-agua-visible.md) | El montón automático no nace en agua visible | Lógica | Hecha | 0016 | P-F |
| [055](../stories/terraformacion/historia-055-la-partida-nace-con-su-lamina-publicada.md) | La partida nace con su lámina publicada | Lógica | Hecha | 0016 | P-F |
| [056](../stories/terraformacion/historia-056-herramienta-de-acopios.md) | Herramienta de acopios: poner, mover y quitar | UI | Bloqueada (por detallar) | 0016 | P-F |

«Estado: Lista» no significa lanzable: cada historia dice sus dependencias.

**Recorte del 2026-12-16 (decisión del usuario, tras el `/scope-check`):** las historias 030-1, 030-2, 031, 032-1, 032-2, 033, 034, 035, 037 y 038 (muros editables y apilados) pasan a la épica [muros-editables](muros-editables.md), aplazada; sus fichas siguen en `production/stories/terraformacion/`. El 2027-01-02 se partieron la 030-2 (en 030-2a y 030-2b), la 034 (034-1 a 034-3) y la 038 (038-1 y 038-2). La 024 (plantas y montones) sale de esta épica y espera a la de vegetación. Esta épica queda **congelada**: solo entran defectos con test y huecos de criterios que ya existen.

Fuera de esta épica: marcas y avisos (regla 15, CA-34a a 34d), capturas (CA-38 a 38c), la vista sin herramienta (CA-92c, render), la herramienta de terreno (CA-97), obras con colonos, transporte y el render. Los demás criterios de `pruebas.md` tienen historia.

## Dependencias
- Rejilla del terreno (hecha), comandos, entidades, recursos y materiales; generación del mapa (datos de roca y mapa del agua, por la 013a), hidrología (lámina por celda: 002 y 015, sin hacer), caminos (huellas, por la interfaz de solo lectura de la 014a-1).
- **Terraformación antes de caminos 010** (D3 del usuario, 2026-12-12). Alcance mínimo para el primer hito: **001 a 009, 014a-1 y 014a-2**. `[PREGUNTA: aplicada la recomendada]` Los acopios y las reservas (010a, 010b-1, 010b-2a, 010b-2b, 011a y 011b) quedan detrás: un relleno de un camino que no cubre su propia tierra queda «esperando tierra» (regla 4), no rechazado.
- La 014 se partió en 014a (puerto de encargos de un camino, antes de caminos 010) y 014b (respetar caminos y borrar lo pisado, después de caminos 011) para romper el ciclo caminos 010 → terraformación 014 → caminos 011 → caminos 010. La 014a se partió en 014a-1 (puerto, lector y grupo: CA-17e, CA-50a, CA-50b), 014a-2 (plataforma de la unión: CA-96) y 014a-3 (nodos compartidos: CA-78); CA-50c, CA-50e y CA-50f pasaron a la 014b (D67 del usuario).
- La 010 se partió en 010a (ocupación en la rejilla) y 010b (acopios) (D51 del usuario, 2026-12-13). La 010b se partió en 010b-1 (acopios del jugador) y 010b-2 (sobrante y acopio automático) (D52; las horas de amontonar se prevén al confirmar, D53). La 010b-2 se partió en 010b-2a (sobrante y acopio automático) y 010b-2b (previsión de horas) (D54). La 010b-2a no espera a `recursos-y-materiales/historia-013` (bloqueada): la celda libre más cercana se inyecta.
- La 011 se partió en 011a (reservas desde acopios) y 011b (tierra y piedra comprometidas); la obra reserva todo el tramo con un comando de terraformación (D57). CA-66 y CA-93m pasan a la 012 `[PREGUNTA: aplicada la recomendada]`.
- La 012 (muros) se partió en 012-1 (el muro en el encargo: CA-28, CA-72), 012-2 (muro terminado, apoyo y talud: CA-48, CA-51) y 012-3 (material y piedra comprometida: CA-57, CA-66, CA-93m) (D61). Un muro cuenta como terreno hasta su coronación, por segmento, y nunca baja la cota (D62, en la 012-2).
- La 012b se partió en 012b-1 (pedir la demolición: CA-94b, CA-94c) y 012b-2 (ejecutarla: CA-94a y por segmentos), y la 019 en 019-1 (confirmar el lote) y 019-2 (balance y cancelación conjunta) (D73). Al demoler no se toca el terreno (D74). Al demoler parte de un muro, lo que queda sigue sujetando (D75, historia 012b-3). Elevar un muro con un segundo muro (D76) quedó sustituida por la edición y el apilado de muros (D82 a D89): historias 027 a 037.
- Muros editables (D94 a D102 aplicadas el 2026-12-14): **029 → 028 → 027** (la 028 cambia lo implementado: el muro sujeta los dos lados y solo lo descalza cortar bajo su base; la 027 renombra `HighSide` a `Facing` tras quitar la 029 su último uso en la cancelación) → 036 y 037 (una después de otra) → 030-1 → 030-2a → 030-2b → 031 → 032-1 → 032-2; 033 tras 031 y 036; 034-1 → 034-2 → 034-3 (tras 027; la 034-3 también tras 031); 035 al final. No van a la vez las que comparten `Wall.cs`, `Walls.cs`, `WallDemolition.cs`, `WorkOrderValidation.cs` o `WallEditing.cs`; la 027, la 036 y la 034-3 suben por turno la versión del códec de `terraforming.confirm`. (Recorte del 2026-12-16: 030-1 a 035, 037 y 038 pasan a la épica muros-editables.) La 022 (guardado, hoy 022a y 022b) **no espera a la 035 ni a la 025**: cada historia de muros-editables amplía luego el guardado, y el estado anterior de un Bloqueado ya existe en `WorkOrders`.
- La pipeta de cota de la herramienta de muros y del relleno (D99, D102) es de la interfaz (épica [herramientas-de-trazado](herramientas-de-trazado.md), historias 001 y 003); la simulación solo recibe la cota de la coronación (036). La vista previa de zonas no construibles (su historia 004) pide que el evaluador de la 021 dé el motivo por segmento.
- **Raíz de composición** (D2 del usuario): registrar comandos y códecs, la etapa de la fase 1 (008), el proceso de Bajo agua de la fase 2 (017), las secciones de guardado y hash (022), la tabla de `data/` y el traspaso de los datos de generación (013a) es de ADR-0029 y de su historia de cableado. Las historias declaran su `Register`, su etapa o su proceso; no tocan la raíz.
- Registrar la tabla de `data/` (001) toca tres sitios: `tools/SimCli/Program.cs`, `DataFolderTests` y `WorldTimeDataTests`. La 001 y la 023 tocan `tools/SimCli/Program.cs`: no van a la vez.
- Desbloquea: minería (020), caminos 010 (014a-1 y 014a-2), caminos de rasante fija con colonos, herramienta de terreno.

## Orden
1. 001 → 002, 003 y 004 en paralelo.
2. 005 y 006 → 007 → 008 → 009 → **014a-1** → **014a-2** → caminos 010a (con caminos 005 a 009; en paralelo con **014c**, D72) → caminos 010b → caminos 010c (tras 014c) → caminos 011; 014a-3 tras 014a-1, sin a la vez con 014a-2. En paralelo desde la 007: 021 (sin plantas).
3. 010a → 010b-1 → 010b-2a → 011a → 011b → 012-1 → 012-2 → 012-3 → 012b-1 → 012b-2 → 012b-3; 010b-2b y 026 (tras 010b-2a); 015 (tras 011b y 012-3).
4. 013a → 013 → 016 (tras 015 y 026) → 025 (tras 014a-1 y 014b). 019-1 y 020 tras 012-3 y 015; 019-2 tras 019-1. La 012b-1 y la 019-1 no van a la vez (`WorkOrderValidation.cs`), ni la 016 con la 019-2 (cancelación).
5. 017 y 018 cuando estén hidrología 002 y 015 (018 tras 013a).
6. 014b-1 → 014b-2 → 014b-3 → 014b-4 (la 3 y la 4 no van en paralelo), sin esperar a caminos 011, 018 ni 024. La 025, tras 014b-3 y 014b-4.
7. 022a y 022b, en paralelo y ya (no esperan a la 025) → montaje 020b → 023. La 024 sigue bloqueada por vegetación.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `docs/10-sistemas/mundo/terraformacion/pruebas.md` verificados.
