# Épica: Estado de la partida
> **Capa**: Base · **Estado**: Lista · **Historias**: 8 · **Manifiesto**: 2026-12-03c · **Orden**: 11
> **Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (aprobada; solo la parte de estado) · **Módulo**: inicio y fin, parte de estado de la partida (`TheGrass.Simulation`)

## Visión general
Estado de la partida (Sin partida, Creando, En curso, Terminada) y sus transiciones en `Simulation`; entradas de la creación (semilla como texto y tamaño, con rechazo de las no válidas); secuencia de creación como orquestador determinista de pasos en orden fijo, con su fase, progreso y error (un fallo vuelve a Sin partida sin partida a medias); entrega En pausa a 1x; paso a Terminada al publicarse «Colonia extinta», resumen del final, y su guardado y carga.

`[PREGUNTA: aplicada la recomendada: la épica cubre la máquina de estados y el orquestador probados con pasos y hechos falsos inyectados; cada paso real (generación, asentamiento, campamento, fundadores) se conecta en la épica de su sistema o en la de inicio y fin de Funcionalidad]`

Fuera de esta épica: el campamento, sus pilas, las existencias iniciales, las edades y los comandos de fundadores (reglas 5 a 9; épica de inicio y fin en Funcionalidad); las pantallas de creación y final y el sorteo de la semilla propuesta (`src/Game`, Presentación); «seguir observando» y las confirmaciones, en su parte visible.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0010 D11 | `GameStatePublication` inmutable por canal propio y resumen referenciado desde él | aprobado |
| ADR-0012 D1, D4 | El estado y el resumen se exportan como los demás; marca «Terminada» en la cabecera | aprobado |
| ADR-0005 | Azar por clave; propósito `partida.fundador` congelado con vectores dorados | aprobado |
| ADR-0009 D7 | La capa de entrada normaliza la semilla a NFC | aprobado |
| ADR-0003 | Cambios solo por comandos; la creación y el final no escriben estado ajeno | aprobado |
| ADR-0002 | Paso, fases y pausa | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-partida-001 | Estado de la partida y fases de la creación publicados a `Game` | ✅ ADR-0010 D11 (el canal, en la épica de publicación; aquí su dueño) |
| TR-partida-002 | Secuencia de creación determinista en `Simulation`; sorteo de la semilla propuesta solo en `Game` | ❌ sin ADR aprobado |
| TR-partida-003 | Clave de azar de los fundadores estable entre versiones | ✅ ADR-0005 (la fuente y el vector dorado, en la épica de azar; la tirada, con los fundadores) |
| TR-partida-004 | Datos del resumen publicados a `Game` | ✅ ADR-0010 D11 |
| TR-guardado-005 | Partida Terminada con su resumen | ✅ ADR-0012 D4 (contrato y formato, en la épica de guardado) |

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Máquina de estados](../stories/estado-de-la-partida/historia-001-maquina-de-estados.md) | Lógica | Lista | 0010, 0003, 0012 |
| 002 | [Entradas de la creación](../stories/estado-de-la-partida/historia-002-entradas-de-la-creacion.md) | Lógica | Lista | 0009, 0005 |
| 003 | [Publicación del estado](../stories/estado-de-la-partida/historia-003-publicacion-del-estado.md) | Integración | Lista | 0010 |
| 004 | [Orquestador de la creación](../stories/estado-de-la-partida/historia-004-orquestador-de-la-creacion.md) | Integración | Bloqueada (TR-partida-002) | N/A |
| 005 | [Fallo y progreso de la creación](../stories/estado-de-la-partida/historia-005-fallo-y-progreso-de-la-creacion.md) | Integración | Bloqueada (TR-partida-002) | 0010 |
| 006 | [Resumen y su guardado](../stories/estado-de-la-partida/historia-006-guardado-del-estado-y-resumen.md) | Lógica | Lista | 0012, 0010 |
| 007 | [Fin por extinción](../stories/estado-de-la-partida/historia-007-fin-por-extincion.md) | Integración | Lista | 0002, 0003, 0010 |
| 008 | [Resumen desde ciclo de vida](../stories/estado-de-la-partida/historia-008-resumen-desde-ciclo-de-vida.md) | Integración | Bloqueada (ciclo de vida) | 0010, 0006 |

Sin historia (otra épica): campamento, existencias y fundadores (reglas 5 a 9); mods de código en la creación (ADR-0021); pasos reales de la creación.

## Bloqueos
- **Sin ADR (TR-partida-002):** las historias del orquestador de creación nacen bloqueadas. `[PREGUNTA: aplicada la recomendada: crear la épica y aceptar el hueco; antes de esas historias, el usuario decide si basta un ADR corto o una nota en un ADR aprobado]`
- **Bloqueado (Núcleo, épicas sin crear):** la creación completa necesita la generación del valle y el asentamiento del agua, y el campamento necesita necesidades, almacenamiento, trabajo, recolección y colonos/transporte.
- **Bloqueado (ciclo de vida, épica sin crear):** `crear_colono_inicial`, «Colonia extinta» y los datos del resumen (nacidos, fallecidos, población máxima, último colono).
- **Bloqueado (ADR-0014, sin escribir):** la colocación de los fundadores en el punto de inicio por `colonos/transporte`. El SP-6 (`docs/30-investigacion/spike-rutas.md`, PARCIAL) no añade bloqueos al estado de la partida; ADR-0015 tampoco.
- **Bloqueado (ADR-0021, sin escribir):** mods de código activos en la creación y registrados en el guardado (regla 13, TR-guardado-012).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `partida/inicio-y-fin/pruebas.md` que tocan este módulo verificados (con pasos falsos mientras no existan los reales); misma semilla, tamaño y datos dan la misma secuencia
- Ida y vuelta de guardado en estado Terminada con su resumen
- /soak-test sin regresiones
