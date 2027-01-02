# Épica: Registro de contenido y validación de `data/`
> **Capa**: Base · **Estado**: Lista · **Historias**: 38 (34 hechas, 1 implementadas sin cerrar, 3 listas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-04c · **Orden**: 3
> **Especificación**: transversal; requisitos de la descripción (D17), `CLAUDE.md` y las secciones «Pendiente de arquitectura» de las especificaciones aprobadas · **Módulo**: registro de contenido (`TheGrass.Simulation` y `TheGrass.Content`)

## Visión general
Lectura de `data/` en JSONC con un JSON Schema por archivo, validación en tres pasos con todos los errores de un archivo, migración en memoria, capas base y mods de datos (`anadir`, `sustituir`, `parchear`), unidades (`_mundo`), un dueño por parámetro, `ContentSet` tipado e inmutable en `Simulation`, IDs de texto a enteros y hash del modelo canónico. En el MVP, los mods llegan hasta aquí (parches), sin cargador.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0007 | JSONC + JSON Schema 2020-12 con JsonSchema.Net en `TheGrass.Content`; convenciones | aprobado |
| ADR-0004 D4 | Cantidades y fracciones convertidas desde el texto sin pasar por `double` | aprobado |
| ADR-0021 | Carpeta, manifiesto, orden, inspección, contexto, `.pck` y `anadir_a`/`quitar_de`; el cargador, en el vertical slice | aprobado |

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
- Sin bloqueos por ADR. ADR-0021 (aprobado) lleva el cargador al vertical slice (historias 014 a 017). Capas, panel, cultivos y procesos de un mod son solo datos (D7): sus esquemas van en las épicas de esos sistemas.
- Versión, API y **licencia** de JsonSchema.Net 7.4.0 (ADR-0007, nota; revisión M7): comprobadas en la historia 003.
- Permiso del usuario para la carpeta `src/Content`: concedido el 2026-12-04.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Registro tipado e inmutable por ID](../stories/registro-de-contenido/historia-001-registro-por-id.md) · M | Lógica | Hecha | 0007 |
| 002 | [Hash SHA-256 del modelo canónico](../stories/registro-de-contenido/historia-002-hash-del-contenido.md) · M | Lógica | Hecha | 0007 |
| 003 | [`TheGrass.Content` y lectura de JSONC](../stories/registro-de-contenido/historia-003-ensamblado-content-y-jsonc.md) · M | Integración | Hecha | 0007 |
| 004 | [Validación por esquema](../stories/registro-de-contenido/historia-004-validacion-por-esquema.md) · M | Lógica | Hecha | 0007 |
| 005 | [Convenciones: unidades, `_mundo` y dueño](../stories/registro-de-contenido/historia-005-convenciones-de-esquema.md) · M | Lógica | Hecha | 0007 |
| 006 | [Cantidades y fracciones desde el texto](../stories/registro-de-contenido/historia-006-cantidades-desde-texto.md) · S | Lógica | Hecha | 0004, 0007 |
| 007 | [Migración en memoria](../stories/registro-de-contenido/historia-007-migracion-en-memoria.md) · S | Lógica | Hecha | 0007 |
| 008 | [Capas: `anadir`, `sustituir`, `parchear`](../stories/registro-de-contenido/historia-008-capas-anadir-sustituir-parchear.md) · M | Lógica | Hecha | 0007 |
| 009 | [Validación de capas y hash compuesto](../stories/registro-de-contenido/historia-009-validacion-de-capas.md) · M | Integración | Hecha | 0007 |
| 010 | [Referencias y validaciones cruzadas](../stories/registro-de-contenido/historia-010-referencias-y-validaciones-cruzadas.md) · M | Lógica | Hecha | 0007 |
| 011 | [`ContentLoader` de extremo a extremo](../stories/registro-de-contenido/historia-011-cargador-de-contenido.md) · M | Integración | Hecha | 0007 |
| 012 | [Datos de presentación](../stories/registro-de-contenido/historia-012-datos-de-presentacion.md) · S | Integración | Hecha | 0007, 0011 |
| 013 | [Carga en Godot y en el juego exportado](../stories/registro-de-contenido/historia-013-carga-en-godot-y-exportado.md) · M | Integración | Lista | 0007 |
| 014 | [Manifiesto, orden y huella de mods](../stories/registro-de-contenido/historia-014-manifiesto-orden-y-huella-de-mods.md) · L · vertical slice | Integración | Hecha | 0021, 0007 |
| 015 | [Inspección y contexto de carga; `ModApi` 1.0.0](../stories/registro-de-contenido/historia-015-inspeccion-y-contexto-de-carga.md) · L · vertical slice | Integración | Lista | 0021 |
| 016 | [`add_to` y `remove_from`](../stories/registro-de-contenido/historia-016-anadir-a-y-quitar-de.md) · S · vertical slice | Lógica | Hecha | 0021, 0007 |
| 017 | [`.pck` de mods](../stories/registro-de-contenido/historia-017-pck-de-mods.md) · L · vertical slice | Integración | Lista | 0021 |
| 018 | [Errores en las migraciones](../stories/registro-de-contenido/historia-018-errores-en-las-migraciones.md) · S · deuda, antes de la 011 | Lógica | Hecha | 0007 |
| 019 | [Huecos en las comprobaciones de esquemas](../stories/registro-de-contenido/historia-019-comprobaciones-de-esquemas.md) · M · deuda, antes de bucle-y-hash 004 | Lógica | Hecha | 0007 |
| 020 | [Limpieza de `TheGrass.Content`](../stories/registro-de-contenido/historia-020-limpieza-de-contenido.md) · S · deuda, al cerrar la épica | Lógica | Hecha | 0007 |
| 021 | [Capas de mods en el cargador](../stories/registro-de-contenido/historia-021-capas-de-mods-en-el-cargador.md) · M · tras la 011 | Integración | Hecha | 0007 |
| 022 | [Rendimiento de la carga y archivos migrados](../stories/registro-de-contenido/historia-022-rendimiento-de-la-carga-y-archivos-migrados.md) · S · tras la 021 | Integración | Hecha (CA-RC022-2 cumplido con un mod en la primera carga, medido el 2026-12-06; varios mods, TD-120) | 0007 |
| 023 | [Parámetros sueltos y fallos del cargador](../stories/registro-de-contenido/historia-023-parametros-sueltos-y-fallos-del-cargador.md) · M · antes de bucle-y-hash 004 | Integración | Hecha | 0007 |
| 024 | [Deuda de los recorridos de esquema](../stories/registro-de-contenido/historia-024-deuda-de-recorridos-de-esquema.md) · M · deuda, tras la 020 | Lógica | Hecha | 0007 |
| 025 | [Deuda de capas y cantidades](../stories/registro-de-contenido/historia-025-deuda-de-capas-y-cantidades.md) · M · deuda, tras la 024 | Lógica | Hecha | 0007, 0004 |
| 026 | [Ocultos y mensajes del cargador](../stories/registro-de-contenido/historia-026-ocultos-mensajes-y-nombres-de-parametros.md) · S | Lógica | Hecha | 0007 |
| 027 | [Validadores de parámetros y reglas de raíz](../stories/registro-de-contenido/historia-027-validadores-de-parametros-y-reglas-de-raiz.md) · M · deuda | Lógica | Hecha | 0007, 0002 |
| 028 | [`$ref` entre archivos de esquema](../stories/registro-de-contenido/historia-028-referencias-entre-esquemas.md) · M | Lógica | Hecha | 0007 |
| 029 | [Marca de tasa o duración](../stories/registro-de-contenido/historia-029-marca-obligatoria-de-tasa-o-duracion.md) · M | Lógica | Hecha | 0007, 0004 |
| 030 | [Preguntar si un ID existe](../stories/registro-de-contenido/historia-030-preguntar-si-un-id-existe.md) · S · deuda | Lógica | Hecha | 0007 |
| 031 | [Medida de carga con varios mods](../stories/registro-de-contenido/historia-031-medida-de-carga-con-varios-mods.md) · S · deuda | Integración | Hecha | 0007 |
| 032 | [Errores de carga en inglés](../stories/registro-de-contenido/historia-032-errores-de-carga-en-ingles.md) · S · migración ADR-0026 (M-1) | Lógica | Hecha | 0026 |
| 033 | [Cabecera `schema_version`](../stories/registro-de-contenido/historia-033-cabecera-schema-version.md) · S · migración (M-2) | Lógica | Hecha | 0026 |
| 034 | [Marcas de esquema en inglés](../stories/registro-de-contenido/historia-034-marcas-de-esquema-en-ingles.md) · M · migración (M-3) | Lógica | Hecha | 0026, 0007 |
| 035 | [Datos del tiempo en inglés](../stories/registro-de-contenido/historia-035-datos-del-tiempo-en-ingles.md) · S · migración (M-4) | Integración | Hecha | 0026 |
| 036a | [Capas y recursos en inglés](../stories/registro-de-contenido/historia-036a-capas-y-recursos-en-ingles.md) · S · migración (M-5) | Lógica | Hecha | 0026 |
| 038 | [Los datos incoherentes de especies y del presupuesto del agua no se aceptan](../stories/registro-de-contenido/historia-038-datos-incoherentes-de-especies-y-presupuesto-del-agua.md) | Lógica | Lista | 0007 |
| 036b | [Propósito de azar `game.founder`](../stories/registro-de-contenido/historia-036b-proposito-de-azar-game-founder.md) · S · migración (M-5) | Lógica | Hecha | 0026, 0005 |
| 037 | [Tests en inglés y test de restos](../stories/registro-de-contenido/historia-037-tests-en-ingles-y-test-de-restos.md) · M · migración (M-6) | Lógica | Hecha | 0026 |

Notas de la división (2026-12-03):
- Condiciones de permiso del usuario: `src/Simulation/Content/` y `tests/Simulation.Tests/Datos/` (001), **concedidas el 2026-12-04**; `src/Content/` y el paquete JsonSchema.Net (003), **concedidas el 2026-12-04**. La verificación de versión, API y licencia es el criterio CA-RC003-1 (cumplido).
- De la revisión de la 003 (2026-12-04): en la **004**, el texto técnico del error de sintaxis incluye el `LineNumber` contado desde 0; en la **011**, el BOM al principio del archivo.
- Ninguna historia crea archivos en `data/`: el primero llega con la historia de su sistema, con el test que valida la carpeta real.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: namespace y carpeta src/Simulation/Content; tests de Content en tests/Simulation.Tests/Datos]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: cita por clave con un campo marcado x-cita (005)]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: anadir de un ID existente y sustituir o parchear de uno ausente son error (008)]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: no correr referencias ni cruzadas que leen una tabla con errores (010)]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: esquema junto a su archivo, <nombre>.schema.json (011)]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada: datos de presentación fuera del hash de simulación (012)]`
- Revisión del qa-tester: **NOT ASSESSED** (sesión sin subagentes).
- La 011 se parte (2026-12-05, decisión del usuario) en 011 (juego base), 021 (capas de mods, TD-094) y 022 (rendimiento y TD-073).
- Cierre de la 009 (2026-12-05): a la **011** solo le falta la 010.
- Cierre de la 019 (2026-12-05): desbloquea **bucle-y-hash 004** en lo que dependía de esta épica. La **011** debe pasar a `SchemaValidator` el nombre del archivo del esquema.
- Cierre de la 010 (2026-12-05): desbloquea la **011**, que ya tiene todas sus dependencias hechas (002, 005, 006, 007, 009, 010 y 018) y debe unir referencias y cruzadas con las capas.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0007 verificados con test; cada archivo de `data/` pasa su esquema
- /soak-test sin regresiones si la épica toca la simulación
