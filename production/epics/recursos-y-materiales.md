# Épica: Recursos y materiales (catálogo y traspasos)
> **Capa**: Base · **Estado**: Lista · **Historias**: 18 (5 hechas, 8 implementadas sin cerrar, 5 bloqueadas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-07 · **Orden**: 10
> **Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada) · **Módulo**: recursos (`TheGrass.Simulation`)

`[PREGUNTA: aplicada la recomendada: recursos va en la Base, como en la especificación y en capas.md; la fase 6 de vision-general lo nombra también en el Núcleo (capas.md, pregunta 2)]`

## Visión general
Catálogo único de recursos tipado desde `data/` (unidad, masa, etiquetas, atributos, deterioro) con su validación, y recursos como **dueño único de las cantidades** de todos los sitios (almacenamiento, tránsito, obra, montón): lotes con Σ q y Σ q·a exactos, existencias libres, reservadas y comprometidas (F3), reservas, entradas y salidas con tipo y dueño declarado, traspasos indivisibles en la fase 1, montones sueltos como sitios, recursos del MVP en `data/` y la cuenta de conservación (F4).

Fuera de esta épica: las reglas de cada almacén, acopio, obra y transporte (sus sistemas); la pudrición del residuo en montón (vegetación); el aspecto y el dibujo de los almacenes, el panel de existencias y la ficha del montón (Presentación). El dibujo de los montones tiene aquí dos historias provisionales (017 y 018) hasta que exista la épica de render de instancias. El deterioro, los atributos continuos de lo que no sea tierra con suelo y las cargas en tránsito que caducan están fuera del MVP según la especificación.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0003 D6, D10 | Un comando = una operación atómica; recursos, dueño único; registro de dueños en código | aprobado |
| ADR-0004 D3 | Cantidades enteras en unidad mínima, Σ q·a en `Int128`, reparto con resto explícito | aprobado |
| ADR-0007 | Catálogo en JSONC con esquema, IDs ASCII a enteros, parches de mods de datos | aprobado |
| ADR-0012 D1, D4, D11 | Exportar e importar, IDs de texto por lista, ID ausente | aprobado |
| ADR-0002 D5 | Cadencia diaria del deterioro (fuera del MVP) | aprobado |
| ADR-0006 | Tablas propias en orden de id | aprobado |
| ADR-0015 D2 | Índices de existencias libres y reservas, refrescados en `resources.indexes` | aprobado |
| ADR-0018 D1, D4, D9 | Montones como instancias por bloque y catálogo de aspectos | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-recur-001 | Traspasos indivisibles; dueño del estado de cada sitio | ✅ ADR-0003 D6 |
| TR-recur-002 | Σ q y Σ q·a exactos por lote; redondeo y reparto | ✅ ADR-0004 D3 |
| TR-recur-003 | Cadencia del deterioro y su llegada como comando | ✅ ADR-0002 D5, ADR-0003 D6 (el deterioro, fuera del MVP) |
| TR-recur-004 | IDs, esquema del catálogo y estructuras tipadas | ✅ ADR-0007 |
| TR-recur-006 | Cuenta de F4 por recurso, variante y tipo para tests y soak, sin coste en partida | ❌ sin ADR aprobado |
| TR-recur-007 | Aspecto enlazado desde `data/` y dibujo de cientos de montones | ✅ ADR-0018 D4, D9; Presentación |

TR-recur-005 (registro de dueños) lo cierra comandos 010; esta épica solo lo consume (historia 006). El guardado del estado de recursos usa el contrato de ADR-0012 D1 (exportar, importar e ida y vuelta desde la primera historia). TR-alm-002 (hueco exacto) y TR-nec-005 se cierran en la épica de su sistema.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Definición tipada del catálogo](../stories/recursos-y-materiales/historia-001-definicion-tipada-del-catalogo.md) | Lógica | Hecha | 0007, 0004 |
| 002 | [Esquema y validación](../stories/recursos-y-materiales/historia-002-esquema-y-validacion-del-catalogo.md) | Datos | Hecha | 0007 |
| 003 | [Recursos del MVP](../stories/recursos-y-materiales/historia-003-recursos-del-mvp.md) | Datos | Hecha | 0007 |
| 004 | [Validación del deterioro](../stories/recursos-y-materiales/historia-004-validacion-del-deterioro.md) | Datos | Hecha | 0007 |
| 005 | [Sitios, lotes y mezcla](../stories/recursos-y-materiales/historia-005-sitios-lotes-y-mezcla.md) | Lógica | Hecha | 0004, 0006, 0012 |
| 006 | [Entradas y salidas con dueño](../stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md) | Integración | Hecha | 0003 |
| 007 | [Existencias F3](../stories/recursos-y-materiales/historia-007-existencias-f3.md) | Lógica | Hecha | 0003, 0004 |
| 008 | [Reservas](../stories/recursos-y-materiales/historia-008-reservas.md) | Lógica | Hecha | 0003 |
| 009 | [Traspasos indivisibles](../stories/recursos-y-materiales/historia-009-traspasos-indivisibles.md) | Integración | Hecha | 0003 |
| 010 | [Cuenta de conservación F4](../stories/recursos-y-materiales/historia-010-cuenta-de-conservacion-f4.md) | Integración | Hecha | N/A |
| 011 | [Guardado de recursos](../stories/recursos-y-materiales/historia-011-guardado-completo-de-recursos.md) | Integración | Hecha | 0012 |
| 012 | [Montones como sitios](../stories/recursos-y-materiales/historia-012-montones-como-sitios.md) | Lógica | Hecha | 0003, 0006 |
| 013 | [Celda libre más cercana](../stories/recursos-y-materiales/historia-013-celda-libre-mas-cercana.md) | Integración | Bloqueada (rejilla, agua) | 0003, 0008, 0015 |
| 014 | [Montones bajo agua](../stories/recursos-y-materiales/historia-014-montones-bajo-agua.md) | Integración | Bloqueada (agua) | 0001, 0002, 0010 |
| 015 | [Almacenamiento que deja de existir](../stories/recursos-y-materiales/historia-015-almacenamiento-que-deja-de-existir.md) | Lógica | Hecha | 0003 |
| 016 | [Índices de existencias y reservas](../stories/recursos-y-materiales/historia-016-indices-de-existencias-y-reservas.md) | Integración | Bloqueada (007, 008, entidades 011) | 0015, 0003 |
| 017 | [Instancias de los montones](../stories/recursos-y-materiales/historia-017-instancias-de-los-montones.md) | Lógica | Bloqueada (012; render de instancias) | 0018 |
| 018 | [Dibujo de los montones](../stories/recursos-y-materiales/historia-018-dibujo-de-los-montones.md) | Visual | Bloqueada (017; render de instancias) | 0018 |
| 019 | [Los rangos de los atributos continuos en milésimas exactas (hallazgo 3 de r397)](../stories/recursos-y-materiales/historia-019-rangos-de-atributos-en-milesimas-exactas.md) | Lógica | Lista | 0004 |
| 020 | [La reserva recuerda quién la hizo](../stories/recursos-y-materiales/historia-020-la-reserva-recuerda-quien-la-hizo.md) | Lógica | Lista | 0003 |
| 021 | [Cancelar o gastar una reserva exige ser su titular](../stories/recursos-y-materiales/historia-021-cancelar-una-reserva-exige-ser-su-titular.md) | Lógica | Lista | 0003 |
| 022 | [El estado de recursos conoce los emisores](../stories/recursos-y-materiales/historia-022-el-estado-de-recursos-conoce-los-emisores.md) | Lógica | Lista | 0003, 0012 |

Orden: 012 va antes que 009. Sin historia (otra épica): CA-18h y CA-24b (vegetación); dueños declarados por mods de código (segunda tanda, ADR-0021 D7); aspecto y dibujo de pilas de almacenamiento y acopios (ADR-0018); índice de huecos (almacenamiento); avance del deterioro (fuera del MVP).

## Bloqueos
- **Desbloqueado (ADR-0015, aprobado el 2026-12-07; [ADR-0015](../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md)):** índices de reservas, existencias y huecos a escala, y búsqueda de la celda libre más cercana sin límite de distancia con índice espacial. El SP-6 (`docs/30-investigacion/spike-rutas.md`, PARCIAL) solo aporta a ADR-0015 el coste de camino y la alcanzabilidad; la regla 9 mide en línea recta y no espera a ADR-0014.
- **Con historia (ADR-0018, aprobado el 2026-12-07; [ADR-0018](../../docs/40-decisiones/adr-0018-render-de-instancias.md)):** aspecto y dibujo de montones (TR-recur-007) en la 017 y la 018, bloqueadas por el mecanismo de lotes y el catálogo de aspectos (épica de render de instancias, sin crear).
- ADR-0021 (aprobado) no bloquea: recursos y formas de devolución de un mod son datos (ADR-0007, con el cargador), sus recursos visuales van por `.pck` (registro-de-contenido 017) y declarar dueños por código queda aplazado.
- **Dependencia de Núcleo:** la colocación de montones (celda libre, ocupación, agua visible, huellas) necesita la rejilla del terreno y el agua, cuyas épicas no están creadas; esas historias nacen bloqueadas.
- `[PREGUNTA: aplicada la recomendada: crear la épica y aceptar el hueco de TR-recur-006; se resuelve en su historia como instrumentación de prueba, sin ADR nuevo]`

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `produccion/recursos-y-materiales/pruebas.md` que tocan este módulo verificados; F4 cuadra al final de cada fase
- Criterios de ADR-0003 y ADR-0004 sobre traspasos y repartos verificados con test
- /soak-test sin regresiones

## Cambio de diseño del 2026-12-30 (comida que se estropea y nopal)
Los tres alimentos se deterioran con vida media (CN1, CN2): el «avance del deterioro (fuera del MVP)» de arriba tiene ya regla. Filas pendientes en [comida-y-nopal](comida-y-nopal.md). Ninguna historia cerrada se reabre.
