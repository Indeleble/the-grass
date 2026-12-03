# Épica: Registro de contenido y validación de `data/`
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories registro-de-contenido` · **Manifiesto**: 2026-12-03c · **Orden**: 3
> **Especificación**: transversal; requisitos de la descripción (D17), `CLAUDE.md` y las secciones «Pendiente de arquitectura» de las especificaciones aprobadas · **Módulo**: registro de contenido (`TheGrass.Simulation` y `TheGrass.Content`)

## Visión general
Lectura de `data/` en JSONC con un JSON Schema por archivo, validación en tres pasos con todos los errores de un archivo, migración en memoria, capas base y mods de datos (`anadir`, `sustituir`, `parchear`), unidades (`_mundo`), un dueño por parámetro, `ContentSet` tipado e inmutable en `Simulation`, IDs de texto a enteros y hash del modelo canónico. En el MVP, los mods llegan hasta aquí (parches), sin cargador.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0007 | JSONC + JSON Schema 2020-12 con JsonSchema.Net en `TheGrass.Content`; convenciones | aprobado |
| ADR-0004 D4 | Cantidades y fracciones convertidas desde el texto sin pasar por `double` | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-datos-001 | Valores y contenido en `data/` con esquema e IDs estables | ✅ ADR-0007 |
| TR-datos-002 | Formato, versión de esquema, migraciones y hash | ✅ ADR-0007 |
| TR-datos-003 | Validaciones cruzadas en orden declarado | ✅ ADR-0007 |
| TR-datos-004 | Convención `_mundo` y su comprobación | ✅ ADR-0007 |
| TR-datos-005 | Un parámetro, un dueño | ✅ ADR-0007 |
| TR-datos-006 | Registro por ID con añadir, sustituir y parchear | ✅ ADR-0007 |
| TR-datos-007 | Datos de presentación con el mismo formato y validador | ✅ ADR-0007 |

Los esquemas de cada sistema (recur-004, alm-004, edif-002, rec-005, min-005, zonas-008, cult-003, proc-005, suelo-004, mapa-006, camara-003, luz-007, nec-004, atrib-004) los escribe la historia de su sistema con este mecanismo.

## Bloqueos
- **Bloqueado (ADR-0021, sin escribir):** carga de mods de código y de recursos, esquemas ampliables por mods de capas y panel (TR-capas-004, TR-panel-003), cultivos y procesos añadidos por un mod de código.
- **Antes de la primera historia:** comprobar versión, API y **licencia** de JsonSchema.Net 7.4.0 (ADR-0007, nota; revisión M7).
- **Permiso del usuario:** la carpeta `src/Content` es nueva.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0007 verificados con test; cada archivo de `data/` pasa su esquema
- /soak-test sin regresiones si la épica toca la simulación
