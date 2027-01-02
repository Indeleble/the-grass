# Épica: Textos traducibles (idioma y textos)
> **Capa**: Presentación · **Estado**: Lista · **Historias**: 26 (18 hechas, 5 implementadas sin cerrar, 2 bloqueadas, 1 lista; contadas en las cabeceras el 2026-12-13, y la 026 de deuda añadida el 2026-12-21) · **Manifiesto**: 2026-12-06c (una sesión admin lo sube desde la «b» al integrar esta rama)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada; `pruebas.md`: CA-01 a CA-34) · **Módulo**: textos (`TheGrass.Content` · `TheGrass.Presentation` · `TheGrass.Game`)

## Visión general
Todo texto que ve el jugador sale de claves de archivos PO en `data/locale/<lang>/` y de frases ICU MessageFormat, sin que `Simulation` ni `ModApi` compongan o traduzcan nada (ADR-0027 D7). Piezas, por ensamblado:

- **`Content`** (`src/Content/Locale/`, carpeta autorizada por ADR-0027 N11): lector propio del subconjunto de PO (solo forma) y fusión por capas de mods (por idioma y clave, gana el último).
- **`Presentation`** (`src/Presentation/Text/`, carpeta autorizada por N11): validador de patrones y de significado (D9), catálogo (`ITextCatalogue`) con respaldo por clave y `[[clave]]`, cultura explícita por idioma, concordancia por género de contenido y sexo del colono, formato de números, cantidades y fecha, pseudoidioma y elección de idioma. Es el único ensamblado que referencia **MessageFormat 8.0.0** (permiso del usuario, N2; lo añade la historia 003).
- **`Game`**: enlaza `Content` con `Presentation` (mapea `PoEntry` a `TextEntry`), entrega un `Translation` por idioma al motor (`RemoveTranslation` antes de `AddTranslation`, y `PropagateNotification(NotificationTranslationChanged)` para refrescar los controles), tipografía con los glifos necesarios y, cuando exista la pantalla, el selector «Idioma» y la marca de advertencia por mod.
- **`data/locale/en` y `es`:** esta épica solo lleva `language.po` y los textos de las pruebas; los textos de cada sistema los escribe la historia de contenido de ese sistema.

**Evidencia técnica ya medida** (concluyente, ambos): `docs/30-investigacion/spike-traduccion-motor.md` y `spike-icu-messageformat.md`. De ahí salen decisiones de implementación que están en las historias: normalización del código de carpeta a BCP 47 (`pt_BR` → `pt-BR`), `RemoveTranslation` + `AddTranslation` + `PropagateNotification`, `[[clave]]` puesta por `Presentation` (Godot pinta la propia clave), y el validador propio **obligatorio** (la librería compone sin error `date`, `time`, `selectordinal`, `offset`, `percent`, `currency` y `#`).

**Decisión del usuario del 2026-12-06 («Opción 1a»):** `{x, number, integer}` sale del subconjunto de D4 (la librería no agrupa miles con `integer`). El subconjunto vigente es `{x}`, `{x, number}`, `{x, plural, …}` y `{x, select, …}`, y el validador rechaza `integer`. **Pendiente para la principal:** aplicar ese cambio a ADR-0027 D4 y al manifiesto (hoy ambos aún listan `integer`); las historias ya citan la decisión del usuario.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0027 | Textos por clave en PO, frases ICU, concordancia por género y sexo, respaldo por clave, mods fundidos por clave; `Content` lee, `Presentation` valida y compone, `Game` pinta (con las notas del 2026-12-06 del spike de motor) | aprobado (2026-12-06) |
| ADR-0026 | Identificadores en inglés; los errores técnicos no se traducen (R8) | aprobado (2026-12-06) |
| ADR-0022 | Avisos: la simulación publica tipo y parámetros tipados; el texto lo compone `Presentation` (D1, D6) | aprobado |
| ADR-0011 | `Presentation` sin Godot ni `Content`; `Game` es capa fina | aprobado |
| ADR-0007 | `Content` es el único que lee `data/`; capas base y mods; presupuesto de carga (2 s base, 500 ms por mod) | aprobado |
| ADR-0021 D4, D9 | Rutas del `data/` de un mod y huella (los `.po` entran en ella) | aprobado |

## Requisitos
| TR-ID | Requisito | ADR (✅ aprobado / ❌ sin ADR aprobado) |
|---|---|---|
| TR-idioma-001 | Código, datos, identificadores y errores técnicos solo en inglés | ✅ ADR-0026 |
| TR-idioma-002 | Textos por clave, con inglés como referencia y respaldo | ✅ ADR-0027 D2, D3 |
| TR-idioma-003 | Idiomas y textos ampliables y modificables por mods | ✅ ADR-0027 D8 |
| TR-idioma-004 | Validación de los textos al arrancar | ✅ ADR-0027 D9 |
| TR-idioma-005 | Ningún texto visible escrito a mano en código o escenas | ✅ ADR-0027 D2, tests 3 y 4 |
| TR-avisos-007 | Plantillas traducibles con parámetros (números, nombres, IDs), también para motivos y actividades | ✅ ADR-0027 D4, D6 (los textos de cada aviso, en la épica de avisos) |

Requisitos cubiertos por ADRs aprobados: 6 de 6. Sin cubrir: ninguno.

## Historias
Orden sugerido y dependencias en cada archivo. Rutas: `production/stories/textos-traducibles/`.

| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Lector de PO del subconjunto](../stories/textos-traducibles/historia-001-lector-de-po.md) | Lógica | Hecha | 0027, 0026 |
| 002 | [Fusión por capas y descubrimiento de idiomas](../stories/textos-traducibles/historia-002-fusion-por-capas-y-descubrimiento.md) | Lógica | Hecha | 0027, 0021 |
| 003 | [MessageFormat y validador de patrones](../stories/textos-traducibles/historia-003-messageformat-y-validador-de-patrones.md) | Lógica | Hecha | 0027 |
| 004 | [Validador de metadatos y respaldo sin ciclos](../stories/textos-traducibles/historia-004-validador-de-metadatos-y-respaldo.md) | Lógica | Hecha | 0027 |
| 005 | [Validador de entradas: huecos, plurales, género y sexo](../stories/textos-traducibles/historia-005-validador-de-entradas.md) | Lógica | Hecha | 0027 |
| 006 | [Catálogo: respaldo por clave y `[[clave]]`](../stories/textos-traducibles/historia-006-catalogo-con-respaldo-por-clave.md) | Lógica | Hecha | 0027 |
| 007 | [Cultura explícita y composición con parámetros](../stories/textos-traducibles/historia-007-cultura-explicita-y-composicion.md) | Lógica | Hecha | 0027 |
| 008 | [Concordancia: contenido, colonos y grupos](../stories/textos-traducibles/historia-008-concordancia-contenido-colonos-grupos.md) | Lógica | Hecha | 0027 |
| 009 | [Cantidades con unidad y fecha del mundo](../stories/textos-traducibles/historia-009-cantidades-con-unidad-y-fecha.md) | Lógica | Hecha | 0027 |
| 010 | [Pseudoidioma](../stories/textos-traducibles/historia-010-pseudoidioma.md) | Lógica | Hecha | 0027 |
| 011 | [`language.po` de `en` y `es` y margen de crecimiento](../stories/textos-traducibles/historia-011-language-po-y-margen-de-crecimiento.md) | Datos | Hecha | 0027, 0007 |
| 012 | [Cobertura de `es`, ortografía y claves sin orientación](../stories/textos-traducibles/historia-012-cobertura-y-estilo-de-textos.md) | Datos | Hecha | 0027 |
| 013 | [Sin literales en escenas ni en código](../stories/textos-traducibles/historia-013-sin-literales.md) | Lógica | Hecha | 0027 |
| 014 | [Elección de idioma: defecto, guardado ausente y Restablecer](../stories/textos-traducibles/historia-014-eleccion-de-idioma.md) | Lógica | Hecha | 0027 |
| 015 | [Cambio de idioma sin tocar la simulación](../stories/textos-traducibles/historia-015-cambio-de-idioma-sin-tocar-la-simulacion.md) | Integración | Hecha | 0027, 0022 |
| 016 | [Advertencias de textos por mod y recorrido con mods](../stories/textos-traducibles/historia-016-advertencias-de-textos-por-mod.md) | Integración | Hecha | 0027, 0021 |
| 017 | [`Game`: lectura de carpetas y arranque de textos](../stories/textos-traducibles/historia-017-game-arranque-de-textos.md) | Integración | Hecha | 0027, 0011 |
| 018 | [`Game`: entrega al motor y refresco de controles](../stories/textos-traducibles/historia-018-game-entrega-al-motor-y-refresco.md) | Integración | Hecha | 0027 |
| 019 | [`Game`: tipografía y glifos](../stories/textos-traducibles/historia-019-game-tipografia-y-glifos.md) | Integración | Hecha | 0027 |
| 020 | [`Game`: pseudoidioma en escena y nombre recortable](../stories/textos-traducibles/historia-020-game-pseudoidioma-y-nombre-recortable.md) | UI | Hecha | 0027 |
| 021 | [Fila «Idioma» y Restablecer en Opciones](../stories/textos-traducibles/historia-021-fila-idioma-y-restablecer.md) | UI | Bloqueada (pantalla y ajustes) | 0027 |
| 022 | [Marca de advertencia de textos en el gestor de mods](../stories/textos-traducibles/historia-022-marca-de-advertencia-en-el-gestor-de-mods.md) | UI | Bloqueada (pantalla y gestor) | 0027, 0021 |
| 023 | [Corrección del «texto anterior» y del arranque con mods](../stories/textos-traducibles/historia-023-correccion-del-texto-anterior-y-del-arranque-con-mods.md) | Integración | Hecha | 0027, 0021 |
| 024 | [Los metadatos de idioma erróneos de un mod no impiden el arranque](../stories/textos-traducibles/historia-024-metadatos-de-idioma-de-un-mod-no-impiden-el-arranque.md) | Integración | Hecha | 0027, 0021 |
| 025 | [Un patrón inglés mal formado no deja el juego sin textos](../stories/textos-traducibles/historia-025-un-patron-ingles-mal-formado-no-deja-el-juego-sin-textos.md) | Lógica | Hecha | 0027 |
| 026 | [Un nombre descartado de un mod no deja su género](../stories/textos-traducibles/historia-026-deuda-de-textos-de-mods.md) · deuda (TD-217, 218, 219) | Lógica | Lista | 0027 |
| 027 | [Los fallos de textos se ven en el registro y un texto con género no bloquea el arranque](../stories/textos-traducibles/historia-027-fallos-de-textos-al-registro-y-arranque-con-genero.md) | Integración | Lista | 0027 |
| 028 | [El reloj y el selector cambian sus textos al cambiar de idioma](../stories/textos-traducibles/historia-028-reloj-y-selector-al-cambiar-de-idioma.md) | Integración | Hecha | 0027 |
| 028b | [Las herramientas sueltan la suscripción al idioma](../stories/textos-traducibles/historia-028b-bajas-del-idioma-en-las-herramientas.md) | Integración | Hecha | 0027 |
| 028c | [Los rótulos del plano a tamaño de pantalla](../stories/textos-traducibles/historia-028c-rotulos-del-plano-a-tamano-de-pantalla.md) | Visual | Hecha | 0027 |
| 029 | [Los rótulos del plano no se pisan entre sí](../stories/textos-traducibles/historia-029-rotulos-del-plano-que-no-se-pisan.md) (después del MVP) | Visual | Borrador | 0027 |
| 030 | [Coma decimal en español](../stories/textos-traducibles/historia-030-coma-decimal-en-espanol.md) | Datos | Lista | 0027 |

### Cobertura de `pruebas.md`
| CA | Historia | CA | Historia |
|---|---|---|---|
| CA-01 | 014 (lista), 021 (captura) | CA-18 | 009 |
| CA-02 | 015 | CA-19 | 009 |
| CA-03 | 014 | CA-20 | 010, 020; cada historia de UI lo repite en su evidencia |
| CA-04 | 007 (normalización), 014 | CA-21 | 020 |
| CA-05 | 006 | CA-22 | 019 |
| CA-06 | 006 | CA-23 | 013 |
| CA-07 | 004 | CA-24 | 012 |
| CA-08 | 002, 016 | CA-25 | 001, 006 |
| CA-09 | 008, 016, 022 (captura) | CA-26 | 014 |
| CA-10 | 005, 016, 023 | CA-27 | 007 |
| CA-11 | 008 | CA-28 | 012 |
| CA-12 | 008 | CA-29 | **Sin historia aquí:** el historial de avisos lo crea la épica de avisos, que debe citarlo; 015 deja el mecanismo y lo prueba con un modelo de vista de ejemplo |
| CA-13 | 005, 008 | CA-30 | 021 |
| CA-14 | 008 | CA-31 | 008 |
| CA-15 | 007 | CA-32 | 014 (lógica), 021 (pantalla) |
| CA-16 | 012 (claves), el panel «Sexo» en la épica del panel del colono | CA-33 | 004, 016 |
| CA-17 | 007 | CA-34 | 009 |

## Bloqueos
- **021 y 022 (UI):** dependen de la pantalla del ux-designer (`pantallas.md` de `partida/opciones-y-mods`, en curso), de la épica de opciones y mods (archivo de ajustes del jugador y gestor de mods), que aún no existe. La lógica que necesitan está en 014 y 016, que no esperan.
- **CA-29 y la fila «Sexo» del panel** (CA-16, parte de captura): pertenecen a las épicas de avisos y del panel del colono; esta épica deja los mecanismos (015, 008).
- **Decisiones aplicadas con `[PREGUNTA]`** (sin usuario delante; el informe de la sesión las lista): ver las historias 003, 004, 005, 008, 009, 011, 013 (solo queda la del análisis textual), 017, 018, 019 y 020.
- **CA-23 (código) parcial (013):** falta una historia, aún sin crear, que escriba `ui.calendar.date`, `date_time`, `time` y `year` en `data/locale/en` y `es` y quite sus 4 aceptaciones de `NoLiteralsInCodeTests.Accepted`. La épica no se cierra sin ella.
- **Arranque con mods (resuelto, 023 y 024):** la 023 cumplió CA-10 y cerró TD-135; la 024 cerró TD-216 y TD-200: los metadatos de idioma erróneos o incompatibles de un mod se descartan y quedan los del juego base. Ya no bloquea la 017. Sigue sin medir el presupuesto de 500 ms por mod (TD-223).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Todos los casos de `pruebas.md` del subsistema verificados (test o captura); CA-29 por la épica de avisos
- Captura con el pseudoidioma de cada pantalla existente, revisada por el usuario (CA-20)
- Tests 1 a 8 de ADR-0027 («Tests») en verde, y las seis comprobaciones de sus «Criterios de validación» (la 5, de carga medida, con la historia 017)
- /soak-test: no aplica (la épica no toca la simulación); el hash de estado y el de datos no cambian al cambiar de idioma (historia 015)
