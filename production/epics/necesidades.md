# Épica: Necesidades de los colonos (niveles, horario, servicios, calor mínimo y muerte por privación)
> **Capa**: Núcleo · **Estado**: Lista · **Historias**: 17 (14 hechas, 1 implementadas sin cerrar, 2 listas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-08b · **Orden**: 14
> **Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada, 2026-12-08) · **Módulo**: colonos / necesidades (`TheGrass.Simulation`, carpeta `src/Simulation/Settlers/Needs/`)

## Visión general
Cuatro necesidades con nivel de 0 a 100 (agua, comida, descanso y calor) y una condición (refugio: una plaza en una vivienda). El nivel baja con las horas y sube cuando el colono acude a su fuente: bebe en el agua visible del valle, come de las existencias, duerme en su vivienda y quema leña según el frío del clima (el calor mínimo del MVP: sumidero de la leña, deja ceniza). Un **horario único** para toda la colonia reparte el día en dormir, servicios, trabajo y tiempo libre, y es el dueño de la jornada. Una necesidad sin cubrir resta rendimiento en el trabajo y, si se agota durante demasiadas horas, mata: esta épica es **la que emite la muerte por privación** (`water_deprivation`, `food_deprivation`, `heat_deprivation`) por el comando `lifecycle.die`, que hoy nadie emite (decisión del usuario del 2026-12-08, propuesta «muerte solo por causas explícitas», N4; la lectura inversa, `IHealthInputs.IsInDeprivation`, la implementa también esta épica).

Un servicio (reservar, consumir, producir ceniza) es una sola operación indivisible de recursos. El jugador no manda a nadie a comer: crea las condiciones. Sin pantalla de gestión propia. Paso diario en fase 3 tras ciclo de vida (orden declarado en ADR-0002); los valores de balance, el horario y las tablas viven en `data/settlers/needs/` (ADR-0007, ADR-0026); los textos de las causas y avisos van por claves (ADR-0027).

Fuera de esta épica: la elección de la fuente más cercana y el reparto cuando muchos piden lo mismo (primitivas de ADR-0014 D11 y ADR-0028 D5; las usa, no las construye); el tipo de comida y la variedad (`colonos/nutricion`, Vertical slice); el ánimo y el ocio (`colonos/animo`, `colonos/ocio`); `colonos/salud` (enfermedad y accidentes, N5, sin especificar); los iconos y avisos en pantalla (Presentación). Con las épicas de hidrología, almacenamiento, clima, edificios, trabajo y transporte de colonos sin crear, esta épica define puertos de lectura mínimos y los prueba con dobles; los adaptadores reales son de la épica de cada sistema.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0002 | Fases del paso, orden de procesos y de pasos diarios (trabajo → atributos → ciclo de vida → necesidades), hash por sistema | aprobado |
| ADR-0003 | Un comando = una operación atómica; un servicio como una sola operación de recursos; `lifecycle.die` con causa | aprobado |
| ADR-0004 | Números exactos: niveles, consumos y cantidades pequeñas en enteros y `Ratio` | aprobado |
| ADR-0007 | `data/` en JSONC con esquema, IDs de texto, validación al arrancar; validación cruzada del horario con las franjas de tiempo | aprobado |
| ADR-0012 | `ISavableState`: guardado de niveles, horas de agotamiento, plazas, servicio en curso y necesidades de mods | aprobado |
| ADR-0014 | Primitivas de rutas y desplazamiento; elección de la fuente más cercana (D11) | aprobado ([ADR-0014](../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md)) |
| ADR-0015 | Índices espaciales y reservas por recurso | aprobado ([ADR-0015](../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md)) |
| ADR-0028 | Asignación con rutas y reparto cuando muchos piden lo mismo (D5) | aprobado ([ADR-0028](../../docs/40-decisiones/adr-0028-asignacion-con-rutas.md)) |
| ADR-0021 | `TheGrass.ModApi`: un mod añade necesidades y emite comandos, nunca escribe estado | aprobado |
| ADR-0022 | Avisos: emitir al búfer con `IAlertSink` | aprobado |
| ADR-0026 | Identificadores técnicos en inglés; glosario | aprobado |
| ADR-0027 | Textos por clave | aprobado |

Además, ADR-0023 (microclima por celda: el frío del día de cada hogar) gobierna el cálculo del frío de la historia 003 y ADR-0010 la presentación de la 017.

## Requisitos
| TR-ID | Requisito | ADR (✅ aprobado / ❌ sin ADR aprobado) |
|---|---|---|
| TR-nec-001 | Coste por paso de N colonos × 4 necesidades más la decisión de servicio: O(N) por paso | ✅ ADR-0002 |
| TR-nec-002 | Cantidades exactas para niveles y consumos pequeños (ceniza 0,000336 m³, leña 0,0168 m³) con sumas durante cientos de años | ✅ ADR-0004 |
| TR-nec-003 | Elección de la fuente más cercana y reparto cuando muchos piden lo mismo | ✅ ADR-0014 D11, ADR-0015, ADR-0028 D5 |
| TR-nec-004 | Validación cruzada del horario con las franjas de tiempo: orden de validación de los datos | ✅ ADR-0007 |
| TR-nec-005 | Un servicio como una sola operación indivisible de recursos | ✅ ADR-0003 |
| TR-nec-006 | Guardado de niveles, horas de agotamiento, plazas y servicio en curso; necesidades añadidas por un mod | ✅ ADR-0012 |
| TR-ciclo-005 | Orden en la fase 3: trabajo → atributos → ciclo de vida → necesidades | ✅ ADR-0002 |
| TR-idioma-001 | Identificadores técnicos solo en inglés | ✅ ADR-0026 |
| TR-idioma-002 | Textos por clave (causas de muerte y avisos) | ✅ ADR-0027 |
| TR-datos-001 | Todo valor de balance en `data/` con esquema | ✅ ADR-0007 |
| TR-datos-005 | Un parámetro, un dueño: `jornada_max_h` aparece en necesidades y trabajo (N-A3); prueba automática de claves duplicadas | ✅ ADR-0007 |

Cobertura: 11 de 11 por ADRs aprobados.

## Dependencias y bloqueos
- **Hecho y usable:** números exactos, azar, registro de contenido, comandos (con etapa `Births` y `lifecycle.die`), bucle y hash, entidades, ciclo de vida (consume `IHealthInputs`; la muerte por privación cierra CA-99 de su `pruebas.md` y la historia 026 de ciclo de vida, que no se cierra sin esta épica).
- **Sin épica (las historias que los necesiten nacerán bloqueadas, con dobles hasta entonces):** hidrología (agua visible como fuente), almacenamiento (comida, leña y ceniza), clima (el frío del calor mínimo), edificios (vivienda y plazas), trabajo (jornada y horas), transporte de colonos (desplazarse a la fuente), avisos (iconos de hambre y sed).
- Recursos y materiales (épica 10): la ceniza y la comida genérica son recursos de esa épica.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Datos y validación de las necesidades](../stories/necesidades/historia-001-datos-y-validacion.md) · M | Datos | Hecha (2026-12-09; CA-01, CA-26 y CA-62 parciales: TD-279) | 0007, 0026 |
| 002 | [Desgaste de agua, comida y descanso (F1)](../stories/necesidades/historia-002-desgaste-agua-comida-descanso.md) · S | Lógica | Hecha (2026-12-09; sin soak: no existe SimCli; CA-05 y CA-14, calor de 32,8 en la 003) | 0004, 0002 |
| 003 | [Calor, frío y refugio (F4)](../stories/necesidades/historia-003-calor-frio-y-refugio.md) · M | Lógica | Hecha (2026-12-09; sin soak: no existe SimCli; CA-76: la mitad con leña, cumplida en la 007) | 0004, 0023 |
| 004 | [Estados, urgencia y rendimiento](../stories/necesidades/historia-004-estados-urgencia-y-rendimiento.md) · S | Lógica | Hecha (2026-12-09; sin soak: no existe SimCli; CA-56 parcial: horas de práctica en atributos) | 0004 |
| 005 | [Horario, franjas y jornada configurable](../stories/necesidades/historia-005-horario-franjas-y-jornada.md) · M | Lógica | Hecha (2026-12-09; sin soak: no existe SimCli; CA-52 parcial: horas de trabajo en 014 y 015; cableado en TD-232) | 0007, 0003 |
| 006 | [Servicio de agua, comida y descanso (F2) y escala k](../stories/necesidades/historia-006-servicio-agua-comida-descanso.md) · M | Lógica | Hecha (2026-12-10; sin soak: no existe SimCli; CA-96 parcial: existencias iniciales en inicio-y-fin) | 0004, 0003 |
| 007 | [Quema de leña y ceniza](../stories/necesidades/historia-007-quema-de-lena-y-ceniza.md) · M | Lógica | Hecha (2026-12-10; sin soak: no existe SimCli; CA-11, CA-33 y CA-93 parciales: celda de la ceniza y masa con recursos; TD-293 a TD-296) | 0003, 0004 |
| 008 | [Decisión de servicio por franja y urgencia](../stories/necesidades/historia-008-decision-de-servicio.md) · L | Lógica | Hecha (2026-12-10; sin soak: no existe SimCli; CA-53 parcial: la bajada de agua es desgaste; destino lógico, TD-289 a TD-292) | 0002, 0014 |
| 009 | [Elección de fuente, reservas y reparto](../stories/necesidades/historia-009-fuente-reservas-y-reparto.md) · L | Integración | Hecha (2026-12-10; sin soak: no existe SimCli; rendimiento parcial: sin medida en ms; TD-297 a TD-299) | 0014, 0015, 0028 |
| 010 | [Extracción de agua y saldo diferido](../stories/necesidades/historia-010-extraccion-de-agua.md) · M | Integración | Hecha (2026-12-10; sin soak: no existe SimCli; sin cablear; CA-30 parcial; TD-319 a TD-321) | 0003, 0004 |
| 011 | [Plazas de vivienda, campamento y descanso agotado](../stories/necesidades/historia-011-plazas-campamento-y-descanso-agotado.md) · M | Lógica | Hecha (2026-12-10; sin soak: no existe SimCli; sin cablear en el bucle; TD-300 a TD-302) | 0002, 0006 |
| 012 | [Muerte por privación y lectura para ciclo de vida](../stories/necesidades/historia-012-muerte-por-privacion.md) · M | Integración | Hecha (2026-12-10; sin soak: no existe SimCli; CA-99 de ciclo de vida parcial: la parte del mod en ciclo de vida 011) | 0003, 0002 |
| 013 | [Avisos de carencia y textos](../stories/necesidades/historia-013-avisos-de-carencia-y-textos.md) · M | Integración | Hecha (2026-12-10; sin soak: no existe SimCli; sin cablear; rendimiento sin medir; desviación de ADR-0022; TD-322 a TD-324) | 0022, 0027 |
| 014 | [Nacimiento, muerte y horas de trabajo](../stories/necesidades/historia-014-nacimiento-muerte-y-horas-de-trabajo.md) · S | Integración | Hecha (2026-12-10; sin soak: no existe SimCli; sin cablear; CA-43 parcial: horas en trabajo; TD-325 y TD-326) | 0003, 0006 |
| 015 | [Órdenes del jugador, auditoría de comandos, guardado y mods](../stories/necesidades/historia-015-ordenes-auditoria-guardado-y-mods.md) · M | Integración | Hecha | 0012, 0021 |
| 016 | [Determinismo y soak de veinte años](../stories/necesidades/historia-016-determinismo-y-soak.md) · M | Lógica | Lista | 0002, 0004 |
| 017 | [Presentación: colonos, leña y panel](../stories/necesidades/historia-017-presentacion.md) · M | UI | Lista | 0010, 0027 |
| 018 | [Las necesidades de un mod no matan mal ni tumban la partida](../stories/necesidades/historia-018-necesidades-de-mods-que-no-matan-mal-ni-tumban-la-partida.md) · S | Lógica | Implementada | 0007 |
| 019 | [El agua bebida sale del valle y lo servido sube el nivel](../stories/necesidades/historia-019-el-agua-bebida-sale-del-valle.md) · M | Lógica | Lista | 0020, 0012 |
| 020 | [Los fundadores nacen con sus niveles](../stories/necesidades/historia-020-los-fundadores-tienen-niveles.md) · S | Integración | Lista | 0003, 0029 |
| 021 | [Las necesidades validan los recursos que citan](../stories/necesidades/historia-021-referencias-de-recursos.md) · S | Datos | Bloqueada (por la 018) | 0007 |

Sin historia (tras la 019, 2026-12-24): adaptador real de `IWaterSource` con hidrología (identificadores de sistema en `SessionWater`, lo servido por colono, puerto en `SessionPorts`; espera a r323); TD-321 (con 0 l, elegir en el paso siguiente); retirar `IHomeCellSource` y `IWaterSource.Deposit` si siguen sin consumidor (toca `SessionPorts.cs` y `AbsentPorts.cs`).

Revisión del qa-tester: no hecha (ahorro de tokens); los casos de prueba de cada historia dicen «N/A — implementar contra los criterios de aceptación». Carpetas nuevas `src/Simulation/Settlers/Needs/`, `tests/Simulation.Tests/Settlers/Needs/` y `data/settlers/needs/`: permiso concedido por el usuario el 2026-12-09.

**Lección para el reparto (historia 001):** cada historia que añade datos debe registrar su binding en `DataFolderTests.LoadBaseGame` y en `WorldTimeDataTests`, y reclamar esos archivos.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Todos los casos de `pruebas.md` del subsistema verificados (test o captura)
- /soak-test sin regresiones si la épica toca la simulación (sin SimCli: desviación anotada hasta que exista)
- CA-99 de ciclo de vida (muerte por privación con la causa de cada necesidad) verificado de extremo a extremo

## Cambio de diseño del 2026-12-30 (comida que se estropea y nopal)
La comida tiene un valor por kilo por alimento (CN4). Filas pendientes en [comida-y-nopal](comida-y-nopal.md). Ninguna historia cerrada se reabre.
