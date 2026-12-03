# Épica: Recursos y materiales (catálogo y traspasos)
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories recursos-y-materiales` · **Manifiesto**: 2026-12-03c · **Orden**: 10
> **Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada) · **Módulo**: recursos (`TheGrass.Simulation`)

`[PREGUNTA: aplicada la recomendada: recursos va en la Base, como en la especificación y en capas.md; la fase 6 de vision-general lo nombra también en el Núcleo (capas.md, pregunta 2)]`

## Visión general
Catálogo único de recursos tipado desde `data/` (unidad, masa, etiquetas, atributos, deterioro) con su validación, y recursos como **dueño único de las cantidades** de todos los sitios (almacenamiento, tránsito, obra, montón): lotes con Σ q y Σ q·a exactos, existencias libres, reservadas y comprometidas (F3), reservas, entradas y salidas con tipo y dueño declarado, traspasos indivisibles en la fase 1, montones sueltos como sitios, recursos del MVP en `data/` y la cuenta de conservación (F4).

Fuera de esta épica: las reglas de cada almacén, acopio, obra y transporte (sus sistemas); la pudrición del residuo en montón (vegetación); el aspecto y el dibujo de montones y almacenes, el panel de existencias y la ficha del montón (Presentación). El deterioro, los atributos continuos de lo que no sea tierra con suelo y las cargas en tránsito que caducan están fuera del MVP según la especificación.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0003 D6, D10 | Un comando = una operación atómica; recursos, dueño único; registro de dueños en código | aprobado |
| ADR-0004 D3 | Cantidades enteras en unidad mínima, Σ q·a en `Int128`, reparto con resto explícito | aprobado |
| ADR-0007 | Catálogo en JSONC con esquema, IDs ASCII a enteros, parches de mods de datos | aprobado |
| ADR-0012 D1, D4, D11 | Exportar e importar, IDs de texto por lista, ID ausente | aprobado |
| ADR-0002 D5 | Cadencia diaria del deterioro (fuera del MVP) | aprobado |
| ADR-0006 | Tablas propias en orden de id | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-recur-001 | Traspasos indivisibles; dueño del estado de cada sitio | ✅ ADR-0003 D6 |
| TR-recur-002 | Σ q y Σ q·a exactos por lote; redondeo y reparto | ✅ ADR-0004 D3 |
| TR-recur-003 | Cadencia del deterioro y su llegada como comando | ✅ ADR-0002 D5, ADR-0003 D6 (el deterioro, fuera del MVP) |
| TR-recur-004 | IDs, esquema del catálogo y estructuras tipadas | ✅ ADR-0007 |
| TR-recur-005 | Registro de dueños de entradas y salidas | ✅ ADR-0003 D10 (el mecanismo, en la épica de comandos; aquí se declara y se rechaza) |
| TR-recur-006 | Cuenta de F4 por recurso, variante y tipo para tests y soak, sin coste en partida | ❌ sin ADR aprobado |
| TR-recur-007 | Aspecto enlazado desde `data/` y dibujo de cientos de montones | ❌ sin ADR aprobado (ADR-0018 sin escribir); Presentación |

El guardado del estado de recursos usa el contrato de ADR-0012 D1 (exportar, importar e ida y vuelta desde la primera historia). TR-alm-002 (hueco exacto) y TR-nec-005 se cierran en la épica de su sistema.

## Bloqueos
- **Bloqueado (ADR-0015, sin escribir):** índices de reservas, existencias y huecos a escala, y búsqueda de la celda libre más cercana sin límite de distancia con índice espacial. El SP-6 (`docs/30-investigacion/spike-rutas.md`, PARCIAL) solo aporta a ADR-0015 el coste de camino y la alcanzabilidad; la regla 9 mide en línea recta y no espera a ADR-0014.
- **Bloqueado (ADR-0018, sin escribir):** aspecto y dibujo de montones (TR-recur-007).
- **Bloqueado (ADR-0021, sin escribir):** recursos, formas de devolución y dueños declarados por un mod de código, y recursos visuales de un mod. Los mods de datos entran por ADR-0007.
- **Dependencia de Núcleo:** la colocación de montones (celda libre, ocupación, agua visible, huellas) necesita la rejilla del terreno y el agua, cuyas épicas no están creadas; esas historias nacen bloqueadas.
- `[PREGUNTA: aplicada la recomendada: crear la épica y aceptar el hueco de TR-recur-006; se resuelve en su historia como instrumentación de prueba, sin ADR nuevo]`

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Casos de `produccion/recursos-y-materiales/pruebas.md` que tocan este módulo verificados; F4 cuadra al final de cada fase
- Criterios de ADR-0003 y ADR-0004 sobre traspasos y repartos verificados con test
- /soak-test sin regresiones
