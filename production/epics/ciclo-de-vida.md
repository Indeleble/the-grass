# Épica: Ciclo de vida (ficha civil, muerte, parejas, nacimientos y árbol del difunto)
> **Capa**: Núcleo · **Estado**: Lista · **Historias**: 29 (21 hechas, 3 listas, 5 bloqueadas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-06b (027 a 029: 2026-12-08b) · **Orden**: 12
> **Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (aprobada, 2026-12-06: sexo, orientación y tres listas de nombres; 2026-12-08: muerte solo por causas explícitas antes de los 30) · **Módulo**: colonos / ciclo de vida (`TheGrass.Simulation`, carpeta `src/Simulation/Settlers/Lifecycle/`)

`[PREGUNTA: aplicada la recomendada: la capa es Núcleo, como dicen la especificación, capas.md (línea 67 y 103) y el manifiesto («TheGrass.Simulation — Núcleo»); el encargo decía «Funcionalidad». Si el usuario prefiere Funcionalidad, solo cambia la sección del manifiesto que citan las historias]`

## Visión general
Ficha civil y reloj biológico de cada colono, dueño de la **edad**, el **nacimiento** y la **muerte**: identidad estable (id nunca reutilizado), sexo, orientación y nombre sorteados por clave al crear la ficha y guardados; edad como función del contador (no se guarda) y cinco etapas con su capacidad laboral; muerte por el comando único `morir` (privación determinista de necesidades, riesgo diario desde los 30 años por edad, Salud y carencias, causas de mods); parejas formadas solas según compatibilidad por orientación, viudedad; concepción de una pareja de mujer y hombre, gestación, parto y comando `nacer`; árbol del difunto plantado en la zona Bosque de difuntos (sitio y especie por viabilidad, pendientes, replantar); extinción; publicación de los datos del colono (también de los fallecidos); guardado de fichas, parejas, gestaciones y pendientes.

Todo ocurre en el paso diario (fase 3) o al aplicarse un comando (fase 1): sin proceso por paso, coste O(colonos). Todo valor de balance, las tablas y las tres listas de nombres viven en `data/settlers/lifecycle/` (ADR-0007, ADR-0026); el texto que ve el jugador (estados, causas, avisos) es clave y parámetros (ADR-0027), con la única excepción de los nombres propios.

Fuera de esta épica: la interfaz del colono (panel, lista, resumen, «replantar» con ratón y teclado, capturas CA-65 a CA-69 y CA-77: Presentación, `interfaz/capas-de-informacion`, sin especificar); la zona Bosque de difuntos y sus rechazos de solape (CA-76, CA-78: épica de zonas); los innatos, la Salud efectiva y el declive (atributos), las plazas y los niveles (necesidades), el reparto de trabajo (trabajo), la posición del nacido y del difunto (transporte), el árbol y su ciclo (vegetación), el fin de partida (inicio y fin). Con esas épicas sin crear, esta épica define puertos de lectura mínimos y los prueba con dobles (el «arnés» de `pruebas.md`); los adaptadores reales son de la épica de cada sistema.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0002 D11 | Fases del paso, orden de procesos, `IHashableState` por sistema, hash por sistema | aprobado |
| ADR-0003 | Un comando = una operación atómica; origen y secuencia por identificador (`morir`, `nacer`, `plantar`) | aprobado |
| ADR-0004 | Números exactos: edad con fracción de día natural sin deriva, `Ratio`, `Chance` en enteros | aprobado |
| ADR-0005 | Azar por clave sin estado (semilla, colono, día, propósito); elección ponderada exacta | aprobado |
| ADR-0006 | Tablas propias de entidades, id estrictamente creciente, bajas compactadas | aprobado |
| ADR-0007 | `data/` en JSONC con esquema, IDs de texto, validación al arrancar | aprobado |
| ADR-0010 | Publicación inmutable a la vista, cada dueño publica lo suyo | aprobado |
| ADR-0012 | `ISavableState`, exportar e importar, ID ausente | aprobado |
| ADR-0021 | `TheGrass.ModApi`: un mod emite comandos, nunca escribe estado | aprobado |
| ADR-0022 | Avisos: emitir al búfer con `IAlertSink`, un tipo informativo | aprobado |
| ADR-0026 | Identificadores técnicos en inglés; glosario | aprobado |
| ADR-0027 | Textos por clave; el sexo del colono se publica para la concordancia (D5) | aprobado |
| ADR-0015 | Índices espaciales y a escala (búsqueda del sitio funerario) | aprobado ([ADR-0015](../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md)) |
| ADR-0014 | Primitivas de pasos y desplazamiento | aprobado ([ADR-0014](../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md)); esta épica no desplaza a nadie, no lo necesita |

## Requisitos
| TR-ID | Requisito | ADR (✅ aprobado / ❌ sin ADR aprobado) |
|---|---|---|
| TR-ciclo-001 | Tiradas por clave para muerte, pareja, concepción, sexo, orientación, nombre y especie | ✅ ADR-0005 |
| TR-ciclo-002 | Edad exacta durante siglos | ✅ ADR-0004 |
| TR-ciclo-003 | Almacenamiento de fichas (cientos de vivos, miles de fallecidos) | ✅ ADR-0006, ADR-0012 |
| TR-ciclo-004 | Búsqueda del sitio funerario: coste por muerte y por reintento, índice de candidatas | ✅ ADR-0015 D1 |
| TR-ciclo-005 | Orden en la fase 3: trabajo → atributos → ciclo de vida → necesidades | ✅ ADR-0002 |
| TR-ciclo-006 | Guardado de gestaciones y árboles pendientes; mods que cambian tablas | ✅ ADR-0012 |
| TR-ciclo-007 | Origen y secuencia de `morir` y `nacer` | ✅ ADR-0003 |
| TR-ciclo-008 | Punto de plantado dentro de la celda y `distancia_min_m` | ✅ ADR-0015 D1 |
| TR-idioma-001 | Identificadores técnicos solo en inglés | ✅ ADR-0026 |
| TR-idioma-002 | Textos por clave (estado y causa como clave y parámetros; sexo publicado) | ✅ ADR-0027 |
| TR-datos-001 | Todo valor de balance en `data/` con esquema | ✅ ADR-0007 |

Requisitos cubiertos por ADRs aprobados: todos (TR-ciclo-004 y TR-ciclo-008 desde el 2026-12-07, ADR-0015). Las historias 018 a 021 siguen **bloqueadas** por las épicas de vegetación y zonas; la 022 espera a la épica de avisos.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Datos: tablas y parámetros](../stories/ciclo-de-vida/historia-001-datos-de-ciclo-de-vida.md) | Datos | Hecha | 0007, 0026 |
| 002 | [Datos: las tres listas de nombres](../stories/ciclo-de-vida/historia-002-listas-de-nombres.md) | Datos | Hecha (listas aceptadas por el usuario, 2026-12-06) | 0007, 0027 |
| 003 | [Definición tipada y validación](../stories/ciclo-de-vida/historia-003-definicion-tipada-y-validacion.md) | Lógica | Hecha | 0007 |
| 004 | [Ficha del colono, tabla y hash](../stories/ciclo-de-vida/historia-004-ficha-del-colono-y-tabla.md) | Lógica | Hecha | 0006, 0002 |
| 005 | [Sexo, orientación y nombre por clave](../stories/ciclo-de-vida/historia-005-sexo-orientacion-y-nombre.md) | Lógica | Hecha | 0005 |
| 006 | [Edad, etapas y capacidad laboral](../stories/ciclo-de-vida/historia-006-edad-etapas-y-capacidad-laboral.md) | Lógica | Hecha | 0004 |
| 007 | [Fundadores](../stories/ciclo-de-vida/historia-007-fundadores.md) | Integración | Hecha | 0003, 0005 |
| 008 | [Riesgo anual y probabilidad diaria](../stories/ciclo-de-vida/historia-008-riesgo-anual-y-probabilidad-diaria.md) | Lógica | Hecha | 0004 |
| 009 | [Comando `die` y su aplicación](../stories/ciclo-de-vida/historia-009-comando-morir.md) | Integración | Hecha | 0003, 0006 |
| 010 | [Sorteo diario de muerte](../stories/ciclo-de-vida/historia-010-sorteo-diario-de-muerte.md) | Lógica | Hecha | 0005, 0002 |
| 011 | [Muerte desde mods y comandos prohibidos](../stories/ciclo-de-vida/historia-011-morir-y-comandos-de-mods.md) | Integración | Lista | 0021, 0003 |
| 012 | [Compatibilidad y candidatos](../stories/ciclo-de-vida/historia-012-compatibilidad-y-candidatos.md) | Lógica | Hecha | 0005 |
| 013 | [Formación de parejas y viudedad](../stories/ciclo-de-vida/historia-013-formacion-de-parejas-y-viudedad.md) | Lógica | Hecha (sin soak) | 0005, 0002 |
| 014 | [Fertilidad y probabilidad de concepción](../stories/ciclo-de-vida/historia-014-fertilidad-y-probabilidad-de-concepcion.md) | Lógica | Hecha (sin soak) | 0004 |
| 015 | [Condiciones y sorteo de concepción](../stories/ciclo-de-vida/historia-015-condiciones-y-sorteo-de-concepcion.md) | Lógica | Hecha (sin soak) | 0005, 0002 |
| 016 | [Gestación y parto](../stories/ciclo-de-vida/historia-016-gestacion-y-parto.md) | Lógica | Hecha (sin soak) | 0003, 0004 |
| 017 | [Aplicar el nacimiento](../stories/ciclo-de-vida/historia-017-aplicar-nacimiento.md) | Integración | Hecha (sin soak) | 0003, 0006 |
| 018 | [Sitio y especie del árbol](../stories/ciclo-de-vida/historia-018-sitio-y-especie-del-arbol.md) | Lógica | Bloqueada (vegetación y zonas) | 0005, 0015 |
| 019 | [Plantado al morir](../stories/ciclo-de-vida/historia-019-plantado-al-morir.md) | Integración | Bloqueada (018; vegetación y zonas) | 0003, 0015 |
| 020 | [Pendientes y reintento](../stories/ciclo-de-vida/historia-020-pendientes-y-reintento.md) | Integración | Bloqueada (019) | 0003, 0015 |
| 021 | [Replantar y sitio funerario](../stories/ciclo-de-vida/historia-021-replantar-y-sitio-funerario.md) | Integración | Bloqueada (019 y 020) | 0003, 0015 |
| 022 | [Aviso `settler_died`](../stories/ciclo-de-vida/historia-022-aviso-colono-fallecido.md) | Integración | Bloqueada (épica de avisos sin crear) | 0022 |
| 023 | [Publicación de los datos del colono](../stories/ciclo-de-vida/historia-023-publicacion-de-datos-del-colono.md) | Integración | Hecha | 0010, 0027 |
| 024 | [Guardado del ciclo de vida](../stories/ciclo-de-vida/historia-024-guardado-del-ciclo-de-vida.md) | Integración | Hecha | 0012 |
| 025 | [La velocidad no cambia el resultado](../stories/ciclo-de-vida/historia-025-invariancia-y-semillas.md) | Integración | Lista | 0002, 0005 |
| 026 | [Calibración con soak](../stories/ciclo-de-vida/historia-026-calibracion-con-soak.md) | Integración | Lista (el soak espera a SimCli; no se cierra sin necesidades) | 0002 |
| 027 | [Umbral de edad sin riesgo](../stories/ciclo-de-vida/historia-027-umbral-de-edad-sin-riesgo.md) | Lógica | Hecha (sin soak) | 0007, 0004 |
| 028 | [Causa `natural_causes`](../stories/ciclo-de-vida/historia-028-causa-natural-causes.md) | Lógica | Hecha (sin soak) | 0003, 0026 |
| 029 | [Textos de las causas de muerte](../stories/ciclo-de-vida/historia-029-textos-de-las-causas.md) | Datos | Hecha | 0027 |
| 030 | [La cadencia de publicación se lee de `data/` y se usa (hallazgo 1 de r397)](../stories/ciclo-de-vida/historia-030-cadencia-de-publicacion-conectada.md) | Integración | Implementada | 0007, 0029 |
| 031 | [`funerary_species` validada con `x-ref` (hallazgo 2 de r397)](../stories/ciclo-de-vida/historia-031-especies-del-difunto-validadas-con-x-ref.md) | Datos | Implementada | 0007 |
| 032 | [La carga comprueba la coherencia entre fichas (menor 5 de r397)](../stories/ciclo-de-vida/historia-032-carga-coherente-entre-fichas.md) | Lógica | Implementada | 0012, 0029 |
| 040 | [Las probabilidades diarias no desbordan](../stories/ciclo-de-vida/historia-040-probabilidades-sin-desbordamiento.md) | Lógica | Lista | 0005, 0012 |
| 041 | [Las tiradas y fracciones del ciclo de vida, cada cosa en un sitio](../stories/ciclo-de-vida/historia-041-orden-en-las-tiradas.md) | Lógica | Bloqueada (por la 040) | 0005 |

Orden recomendado: 001 → 003 (002 en paralelo; la 003 carga las dos) → 004 → 005 → 006 → 007 → 008 → 009 → 010 → 011 → 012 → 013 → 014 → 015 → 016 → 017 → 023 → 024 → 025 → 026; 018 a 022 cuando se levanten sus bloqueos. Añadidas el 2026-12-08: 027 → 028 (antes de 011 y de 023) y 029 (desacoplada de la 023 por decisión del usuario el 2026-12-08; hecha); 027 y 028 van antes de la 026. Las historias que dependen de épicas de Núcleo sin crear (atributos, necesidades, trabajo, vegetación, zonas, avisos) usan puertos mínimos de esta épica con dobles; la 018 a 022 sí esperan, porque el sitio y el plantado no se pueden probar sin la vegetación y las zonas reales.

Casos sin historia aquí: CA-65 a CA-69 y CA-77 (Presentación e interfaz de colonos); CA-76 y CA-78 (zonas); CA-81 solo en su parte de este sistema (017; la prioridad del hijo para la plaza es de necesidades); CA-82 está retirado.

## Bloqueos
- **ADR-0015 (aprobado el 2026-12-07, [ADR-0015](../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md)):** ya no bloquea; resuelve TR-ciclo-004 (coste de buscar sitio por muerte y por reintento, índice de candidatas) y TR-ciclo-008 (punto de plantado y `distancia_min_m`).
- **Dependencias de épicas de Núcleo sin crear:** vegetación (viabilidad, celda libre, `plantar`, estado del árbol), zonas (tercer tipo Bosque de difuntos), avisos (catálogo; 022). Las historias 018 a 021 también las esperan; 022 espera a la de avisos.
- **ADR-0014:** no se usa; esta épica no desplaza a nadie ni mueve posiciones (la colocación del nacido y la retirada del difunto son comandos a transporte).
- **SimCli (bucle-y-hash 012):** sin él, 026 se cierra sin soak anotado como desviación (feedback de cierre sin soak, 2026-12-04) y se queda con un criterio pendiente.
- **Carpetas nuevas que piden permiso del usuario:** `src/Simulation/Settlers/Lifecycle/`, `tests/Simulation.Tests/Settlers/Lifecycle/` y `data/settlers/lifecycle/` (nombres por el glosario: colonos = `settlers`, ciclo de vida = `lifecycle`).
- `[PREGUNTA: aplicada la recomendada: las listas de nombres (002) las propone la historia y las revisa el usuario antes de darla por buena; se anotan como propuesta en el archivo]`
- `[PREGUNTA: aplicada la recomendada: los puertos de lectura (Salud efectiva, plazas, estado de necesidades, zonas, vegetación) son interfaces mínimas definidas en la historia que las usa; nombres definitivos los decide /dev-story con el glosario]`

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Todos los casos de `colonos/ciclo-de-vida/pruebas.md` que tocan este módulo verificados (test o soak); CA-65 a CA-69, CA-76, CA-77 y CA-78 por sus épicas
- Los criterios CA-51, CA-52, CA-55 a CA-58 y CA-100 con /soak-test sin regresiones cuando exista SimCli; la calibración se reescribe con las cifras medidas (especificación, «Calibración con sexo y orientación»)
- Revisión del usuario de las tres listas de nombres
