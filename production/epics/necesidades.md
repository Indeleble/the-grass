# Épica: Necesidades de los colonos (niveles, horario, servicios, calor mínimo y muerte por privación)
> **Capa**: Núcleo · **Estado**: Lista · **Historias**: sin crear — `/create-stories necesidades` · **Manifiesto**: 2026-12-08b · **Orden**: 14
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

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Todos los casos de `pruebas.md` del subsistema verificados (test o captura)
- /soak-test sin regresiones si la épica toca la simulación (sin SimCli: desviación anotada hasta que exista)
- CA-99 de ciclo de vida (muerte por privación con la causa de cada necesidad) verificado de extremo a extremo
