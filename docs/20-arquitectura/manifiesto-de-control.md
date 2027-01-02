---
titulo: Manifiesto de control
sistema: transversal
estado: borrador
fecha: 2027-01-02
relacionados:
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0006-entidades.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0008-rejilla-del-terreno.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0010-publicacion-a-la-vista.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md
  - docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - docs/40-decisiones/adr-0017-render-del-terreno.md
  - docs/40-decisiones/adr-0018-render-de-instancias.md
  - docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md
  - docs/40-decisiones/adr-0028-asignacion-con-rutas.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
  - docs/40-decisiones/adr-0025-archivos-de-guardado.md
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/40-decisiones/adr-0027-traduccion.md
  - docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/capas.md
  - docs/20-arquitectura/glosario-de-identificadores.md
  - docs/20-arquitectura/rendimiento.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-07.md
---

# Manifiesto de control

> **Versión del manifiesto:** 2027-01-02 (las historias guardan esta versión; `/story-readiness` detecta las escritas con reglas antiguas). Cambios en «Cambios por versión», al final.
> **ADRs incluidos (29, todos aprobados):** 0001 a 0029 · **ADRs fuera:** ninguno de los escritos · **Regenerar con:** `/create-control-manifest actualizar`
> Documento derivado: no se edita a mano. El porqué de cada regla está en su ADR. Las «Notas posteriores» de cada ADR mandan sobre su texto antiguo.
> «A-0004» = ADR-0004; «D5» = punto de su Decisión; «nota» = nota posterior. Regenerado entero el 2026-12-06 (versión «b»): reglas por ensamblado y capa para A-0025, A-0026 y A-0027.
> **Migración a inglés hecha el 2026-12-06** (`registro-de-contenido` 032 a 037, integradas): el código y los datos de `Content`, el tiempo del mundo, el azar y los tests ya usan los nombres en inglés. Quedan en español **solo** los nombres de lo que aún no tiene código (bucle de avisos, mods, guardado y parámetros de Núcleo): se aplican al implementarlos, con la tabla «Nombres de lo que aún no tiene código» de Globales. Al citar reglas más abajo, un nombre en español entre paréntesis o sin él que figure en esa tabla se lee como su equivalente inglés.

## Globales

### Enlaces (no se repiten aquí)
- Premisas: `CLAUDE.md` (arquitectura, datos y mods, calidad, definición de hecho).
- Reglas por carpeta: `.claude/rules/` (`simulation.md`, `codigo.md`, `data.md`, `game.md`, `tests.md`, `docs.md`, `shell.md`, `sesiones.md`, `assets.md`, `production.md`).
- Formato del caso «datos» de `data.md`: lo decidió A-0007 (**JSONC + JSON Schema 2020-12**).

### Alcance y puerta (decisiones del usuario, 2026-12-02)
- **Puerta parcial:** se pueden abrir las épicas de la **Base**; los ADR de Núcleo siguen en paralelo (revisión, decisión 7).
- **Mods en el MVP:** registro de contenido con parches, tipos numéricos y contratos `0.x` en `ModApi` y anfitrión mínimo en `Simulation` con mods de prueba en la solución; **sin cargador, carpeta de mods ni gestor** (revisión, decisión 6; A-0021 D12).
- **Sin ADR aprobado no se programa** (`CLAUDE.md`). Desde el 2026-12-07 están aprobados también rutas (0014), índices y asignación (0015), render (0017–0019) y la consulta de coste y llegada (0028).
- **Historias bloqueadas por medida:** ninguna de acequias ni compuertas: S-7d cumple ≤ 10 % con 2.000 (TFx) y S-7e midió la pérdida local (compuerta GR) — fuente: A-0020 (notas 2026-12-03). La medida de TFx sin acequias se repite en la historia.
- **Historias de rutas:** SP-6d está hecho (parcial) y ya no las bloquea; la primera fija cómo se reconoce en la medida cada tipo de paso de frontera — fuente: A-0014 (nota 2026-12-07, R31 y R34)

### Idioma e identificadores (A-0026, aprobado el 2026-12-06; TR-idioma-001)
El inglés británico de todo lo técnico y la regla de qué va en `data/locale/` ya los carga `CLAUDE.md` («Idioma»); no se repiten. Lo que añade A-0026, por ensamblado y capa en cada sección:
- **Nombres nuevos con la convención de A-0026 y el glosario vivo** (`docs/20-arquitectura/glosario-de-identificadores.md`): `[min_|max_]<frase>_<unidad>[_world]`, `_per_`, unidad al final (solo seguida de `_world`); IDs de proceso, comando y propósito `<system>.<name>` (verbo en infinitivo para lo que hace algo); un término que falte se añade al glosario en la misma historia — fuente: A-0026 («Convención para derivar nombres nuevos», pautas)
- **Nunca** un espacio de nombres, carpeta o tipo de C# llamado exactamente `Game` fuera de `src/Game` (la partida es `game` solo en carpetas de `data/`, IDs y claves; en C#, `GameSession`; un tipo puede empezar por `Game`, p. ej. `GameRollPurposes`) — fuente: A-0026 (Q1)
- **Nunca** un identificador en español en `src/`, `data/`, `tests/` ni en un mod de ejemplo; **nunca** mostrar un ID como texto del juego; **nunca** renombrar un ID de texto publicado después de la migración (se crea otro; propósitos, `@n`) — fuente: A-0026 pautas, A-0005
- **Los nombres que impone una API de .NET, Godot o una librería** se escriben como los define su API (`Color`, `Initialize`…); los campos propios que los rodean, en británico (`fillColour`) — fuente: A-0026 R11
- **Errores técnicos** (carga de datos, mods, excepciones, diagnósticos): solo inglés, comillas simples `'…'`, texto técnico entre paréntesis, y nunca por la traducción — fuente: A-0026 R8, A-0007 (nota 2026-12-06)
- **Migración hecha** (`registro-de-contenido` 032 a 037, 2026-12-06): `schema_version`, `x-class`, `x-flow`, `x-clock`, `x-owner`, `x-cites`, `_world`, `_per_`, `add`/`replace`/`patch`, `data/game/time`, `game.founder` y los errores de carga en inglés ya rigen en código y datos. **No se escribe contenido nuevo con nombres en español**; sin pasos de migración (`schema_version` sigue en 1; una copia con claves viejas falla al cargar). El nombre de la tabla entra en el hash de datos: renombrar `tiempo` → `time` lo cambió y ningún test lo fija — fuente: A-0026 (P4, Migración), historia 035
- **Los vectores dorados que cambien con el renombrado** (propósitos de azar, orden de la lista dorada de procesos) se calculan con la referencia independiente de su historia original, no con el código bajo prueba — fuente: A-0026 (Riesgos), A-0005

### Nombres de lo que aún no tiene código (A-0026): se implementan con el equivalente inglés
Ya migrados y vigentes en inglés (`schema_version`, `x-class`, `x-flow`, `x-owner`, `x-cites`, `_world`, `_per_`, `add`/`replace`/`patch`, `world_step_s`, `max_steps_per_s` con `x-flow: true`, `data/game/time`, `game.founder`, `GameRollPurposes`, símbolos `unit` y `deg`): no figuran aquí. Las reglas que más abajo citan alguno con su nombre español antiguo se leen con el inglés.
| Nombre en español (aún sin código) | Equivalente (A-0026) | Dónde se cita aquí |
|---|---|---|
| `anadir_a`, `quitar_de` | `add_to`, `remove_from` | `Content` |
| procesos `avisos.resolver`, `avisos.inundaciones`, `avisos.reinicio_estacion`, `agua.paso`… (lista dorada de 36; los cuatro del 2026-12-07 ya nacen en inglés) | `alerts.resolve`, `alerts.floods`, `alerts.season_reset`, `water.step`… (tabla «Procesos» de A-0026) | Base (bucle), Núcleo |
| `fallo_de_mod`, `data/partida/mods`, `presupuesto_operaciones_por_llamada` | `mod_failure`, `data/game/mods`, `operation_budget_per_call` | Base (mods) |
| manifiesto de mod: `nombre`, `autor`, `descripcion`, `requiere`, `version_min`, `ensamblado` | `name`, `author`, `description`, `requires`, `min_version`, `assembly` | `Content` (mods) |
| secciones y campos del guardado: `registro-ordenes`, `terreno-instantanea`, `version_formato`, `version_metadatos`, `terreno_autonomo`, `partida_id`, `user://partidas/` | `command-log`, `terrain-snapshot`, `format_version`, `metadata_version`, `standalone_terrain`, `game_id`, `user://saves/` | Base (guardado) |
| `subpasos_por_dia_natural`, `cadencia_lamina_caminos_pasos`, `theta_difusion`, `perdida_compuerta`, `lado_microclima_celdas`, `hietograma_pesos`, `radio_curva_min_acequia_m`, `paso_real_max_s`, `refresco_panel_hz`, `capa_agua_refresco_hz` | `substeps_per_natural_day`, `road_sheet_cadence_steps`, `diffusion_theta`, `gate_loss`, `microclimate_side_cells`, `hyetograph_weights`, `min_ditch_curve_radius_m`, `max_real_step_s`, `panel_refresh_hz`, `water_layer_refresh_hz` | Núcleo, Funcionalidad, Presentation |
| `data/avisos/`, `histeresis_resolucion_dias`, `pasos_por_dia` | `data/ui/alerts/`, `resolution_hysteresis_days`, `steps_per_day` | Núcleo (avisos) |
| propósitos `sexo`, `orientacion`, `nombre`, `concepcion`, `especie_funeraria`, `candidato`, `sorteo`, `preferencia_paseo`; anclas `primero`/`último` | `lifecycle.sex`, `lifecycle.orientation`, `lifecycle.name`, `lifecycle.conception`, `funeral_species`, `candidate`, `draw`, `walk_preference`; `first`/`last` | Base (azar, bucle) |
Lo que A-0026 no recoge (`factor_cfl_2d`, `presupuesto_operaciones_inicio`, `aviso_tiempo_llamada_ms`, `mod_sin_respuesta_s`, `accion_de_mod`, secciones `metadatos`, `presentacion`, `avisos`, `clima`…) se deriva con la convención y el glosario al implementarlo; hasta entonces se cita como en el ADR. Fuente: A-0026 (tabla de equivalencias) y las notas del 2026-12-06 de A-0002, A-0003, A-0005, A-0007, A-0012, A-0021 y A-0022.

### Textos traducibles (A-0027, aprobado el 2026-12-06; TR-idioma-002 a 005)
Qué va en `data/locale/` y los idiomas de referencia y respaldo, en `CLAUDE.md` («Idioma»). Reglas de A-0027 que no recoge, por ensamblado y capa en cada sección:
- **Todo texto que ve el jugador se pide por clave** (`<table>.<id>.name|description`, `alerts.<type>.title|body`, `reasons.<system>.<reason>`, `ui.<screen>.<element>`, `language.<field>`, `<key>.gender`); segmentos ASCII `[a-z0-9_]` separados por punto — fuente: A-0027 D2
- **Reparto:** `Simulation` y `ModApi` publican IDs, tipos y parámetros tipados; `Content` lee y funde los PO; `Presentation` valida y compone toda frase; `Game` solo pinta — fuente: A-0027 D7
- **Siempre una cultura explícita** a la librería ICU; nunca la cultura actual — fuente: A-0027 D4, pautas
- **Los textos no entran en el hash de datos ni en el de estado; el guardado no contiene textos traducidos** (avisos e historial guardan tipo y parámetros y se recomponen) — fuente: A-0027 D10
- **Excepción anotada a «todo en `data/` con esquema validado»:** los PO se validan por código (lector de `Content` y validador de `Presentation`), no con JSON Schema — fuente: A-0027 D9 (N10)

### Guardado a disco (A-0025, aprobado el 2026-12-06; TR-guardado-007)
- **Todo guardado a disco, del juego o de SimCli, pasa por `AtomicFileWrite`** (en `src/Content/Saves/`): temporal en la carpeta del destino, volcado a disco antes de renombrar, `Commit` solo si el coordinador dio el guardado por correcto — fuente: A-0025 D3, pautas
- **Carpeta de usuario propia** `%APPDATA%\The Grass`, guardados en `saves/`, extensión `.tgsave`, nombre de archivo del nombre visible saneado (igual en todos los sistemas) y `game` si queda vacío — fuente: A-0025 D1, D2
- **Nunca** borrar o mover el destino antes del renombrado ni borrar un guardado para hacer sitio; el barrido de temporales huérfanos solo borra lo que cumple el patrón exacto y no entra en subcarpetas; nunca identificar un guardado, su tipo o su partida por el nombre de archivo — fuente: A-0025 pautas
- Reglas por ensamblado: `Simulation` (sin rutas), `Content` (escritor, saneado, barrido), `Game` (carpeta, cuándo barrer), SimCli (ruta por parámetro) — ver sus secciones.

### Convenciones de nombres
- C#: las que fija `.editorconfig` (namespaces por archivo, `using` fuera del namespace, llaves obligatorias, CA1502 como error).
- Proceso del bucle: ID de texto estable `<sistema>.<proceso>` (A-0002 D4). Propósito de azar: `<sistema>.<propósito>` (A-0005); los de mods, `mod:<id>/<nombre>`.
- Datos: IDs ASCII en minúsculas y `_`; unidad en el nombre del campo; `_world` al final, tras la unidad (A-0007, A-0026).

### Librerías aprobadas
- **JsonSchema.Net 7.4.0**, solo en `TheGrass.Content`; única dependencia externa del producto (A-0007). Comprobar versión, API y licencia antes de la primera historia de datos (A-0007, nota).
- **xUnit** en tests (A-0011, `capas.md`). **GodotSharp** solo en `Game` y `WaterGpu` (A-0001 D13).
- BCL para lo demás: xxHash64 propio (A-0005), compresión `System.IO.Compression` (A-0012), `System.Reflection.Metadata` en el test de arquitectura (A-0004) y en la inspección de mods, y `AssemblyLoadContext` y `AssemblyDependencyResolver` en el cargador (A-0021).
- **MessageFormat 8.0.0** (MIT según su repositorio; el `.nuspec` no declara licencia), solo en `TheGrass.Presentation` y con versión fijada (la 8.0.0 cambió su API pública): elegida y con permiso del usuario concedido (A-0027, N2); **añadida el 2026-12-06 por la historia textos-traducibles 003**: `PackageReference` con `Version="[8.0.0]"` solo en `src/Presentation/Presentation.csproj`, sin dependencias transitivas en net8.0; el `.nupkg` no lleva licencia y la MIT sale del `LICENSE` del repositorio `jeffijoe/messageformat.net` en el commit `dae6f0b05094893f4f5e51ec46a0f0d68ba9ed54`. **Verificada por spike** (2026-12-06, `spike-icu-messageformat`): 2,5–2,9 µs por frase, MIT según el repositorio, plurales CLDR correctos, salida independiente de la cultura de la máquina con cultura explícita; el validador de Presentation (A-0027 D9) es obligatorio porque la librería compone sin error `date`, `time`, `selectordinal`, `offset`, `percent`, `currency` y `#`. Comprobar versión, API y licencia al añadirla. Se descartan ICU4N (sin `MessageFormat` público) e icu.net (sin parámetros con nombre y binarios nativos) — fuente: A-0027 («Librería ICU»)
- **Terrain3D 1.1.0**, solo en `Game` y detrás de `ITerrainView` (A-0017).
- Sin ECS (A-0006). Cualquier otra dependencia, se pregunta.

### Referencias entre ensamblados
| Ensamblado | Puede referenciar | Nunca |
|---|---|---|
| `TheGrass.ModApi` | BCL | Godot, `Simulation`, `Content`, `Presentation`, `Game` |
| `TheGrass.Simulation` | `ModApi`, BCL | Godot, `Content`, `Presentation`, `WaterGpu`, `Game`, JsonSchema.Net, librerías de ECS |
| `TheGrass.Content` (datos, cargador de mods, escritura atómica de guardados en `src/Content/Saves/` y lector de PO en `src/Content/Locale/`) | `Simulation`, `ModApi`, JsonSchema.Net | Godot, `Presentation`, `Game`, `WaterGpu`, la librería ICU |
| `TheGrass.Presentation` (textos en `src/Presentation/Text/`) | `Simulation`, `ModApi`, MessageFormat (la librería ICU, solo aquí) | Godot, `Content`, `Game`, JsonSchema.Net |
| `TheGrass.WaterGpu` | `Simulation` (contrato), GodotSharp | `data/`, reglas de juego |
| `TheGrass.Game` | todos los anteriores, GodotSharp | — |
| `tools/SimCli` | `Simulation`, `ModApi`, `Content` (incluido `AtomicFileWrite`), `Presentation` (solo normalizar la semilla) | Godot, `WaterGpu` |
| Mod de código | `TheGrass.ModApi`, BCL, sus dependencias privadas | Godot, cualquier otro `TheGrass.*` |
| `tests/Presentation.Tests` | `Presentation`, `Simulation`, `ModApi`; `Content` solo para probar el recorrido entero de los textos | Godot |

Carpetas nuevas **autorizadas** por el usuario (las crea la historia que las use, no antes): `src/Content/Saves/` (A-0025 D5, A1), `src/Content/Locale/` y `src/Presentation/Text/` (A-0027 D7, N11). Las carpetas de índices, rutas e instancias autorizadas el 2026-12-07 (R15) están en `capas.md`. Cualquier otra carpeta, proyecto o referencia nueva, se pregunta (`CLAUDE.md`).

Fuentes: `capas.md`; A-0001 D13, A-0007, A-0009 D7, A-0011 y sus notas, A-0021 D2 y D3, A-0025 D5, A-0027 D7. `src/Presentation` y `tests/Presentation.Tests` existen desde el 2026-12-05 (bucle-y-hash 014). `src/WaterGpu` y `tools/SimCli` existen.

### Presupuestos de rendimiento
Todos medidos o fijados en una sola máquina (portátil i7-13700HX, RTX 4070 Laptop). **Fotograma:** 60 fps en esa máquina (referencia provisional) y ≥ 30 fps en la GPU mínima, nivel GTX 1660 (decisiones R3, R6 y R10). **Objetivo de fotogramas:** opción del jugador, 30 o 60 (A-0019, nota 2026-12-07, R18). **CPU mínima provisional:** 6 núcleos / 12 hilos de hace unos 4 años (nivel Ryzen 5 3600 / i5-10400), sin medir nada en ella (A-0002 y A-0014, notas 2026-12-07, R20). **Sin presupuesto aprobado** para la memoria total y de GPU (R-04, `rendimiento.md`). Las cifras por sistema están en su sección.

### APIs de Godot y del motor sin verificar
- Modelo de hilos de render: el `RenderingDevice` principal puede exigir `RenderingServer.CallOnRenderThread` — A-0001 (nota, M1).
- Hilo en que llega la retrollamada de `BufferGetDataAsync` y tamaño del búfer de transferencia — A-0001 (nota, M2), A-0010.
- Driver por defecto en Windows; los sombreadores de cómputo exigen Forward+ o Mobile (esto sí confirmado) — A-0001 (nota, M3).
- Biblioteca de clases con GodotSharp que compila sombreadores desde texto; otra marca de GPU — A-0001.
- Hilo .NET propio con Godot mono al cerrar o recargar la partida — A-0002.
- JsonSchema.Net y sus transitivas dentro de Godot mono y del juego exportado; `data/` fuera del `.pck` — A-0007.
- Vectores dorados de `DetMath` y del azar en otra CPU x64, en ARM64 y en el juego exportado — A-0004, A-0005.
- Terrain3D con 4.7.2 mono: importación y colisión — A-0008, A-0009. La subida por regiones con `Edited` está comprobada (SP-8) y la altura va en el centro de la celda — A-0017.
- Cómo dibujar las marcas después del tonemap en Godot 4.7 (si no vale, tonemap lineal) — A-0019, decisión R7.
- Ruta de la carpeta de datos del jugador — A-0012. `Presentation` (net8) enlazada desde `Game` — A-0011.
- Núcleos de canales en el dispositivo principal con render y activación dispersa; coste de un `ChannelEdit` con TF — A-0020.
- Desmontar un `.pck`; leer su tabla sin montarlo; `AssemblyDependencyResolver` sin `.deps.json`; `project.binary` y cachés de un `.pck` de `--export-pack` con `replace_files = false`; Linux y macOS — A-0021.
- Hash igual entre el juego lanzado desde el editor (.NET 10) y SimCli o el exportado (.NET 8) — A-0021 D11.
- Asentamiento desde el hilo de fondo de la creación con el solver de GPU atendido por el principal, con la pantalla viva — A-0024.
- Textos (A-0027): traducción automática de un `Control` con un `Translation` creado en código, su refresco con `SetLocale`, nombres en C#, tipografía con los glifos de `es`, `CultureInfo` y qué traducción gana entre dos del mismo idioma (la primera añadida) están **comprobados por ejecución** en el editor y en el exportado (nota 2026-12-06, `spike-traduccion-motor`); MessageFormat 8.0.0 también (segunda nota, `spike-icu-messageformat`). **Siguen sin verificar:** la jerarquía de excepciones de MessageFormat (un test debe fijarla), su uso desde varios hilos, el coste de `PropagateNotification` con una interfaz grande, y `RemoveTranslation` con el refresco de los controles en una interfaz grande — A-0027.
- Carpeta de usuario propia `%APPDATA%\The Grass` fijada en `project.godot` (`use_custom_user_dir`, `custom_user_dir_name`), `OS.GetUserDataDir()` o `ProjectSettings.GlobalizePath("user://…")` en el exportado, y barrido de temporales al arrancar; solo Windows se comprueba — A-0025. Sin verificar (BCL): `File.Move(…, overwrite: true)` en Windows y si es atómico ante un corte de luz, `FileStream.Flush(flushToDisk: true)`, borrado de un archivo abierto por otro proceso, rutas largas, coste del volcado de 135–460 MB en la parada — A-0025.

---

## TheGrass.Simulation — Base
Bucle, comandos, azar, números, entidades, registro de contenido, geometría, publicación, guardado y hash, estado de la partida.

### Obligatorio

**Bucle, fases y orden**
- **Paso de mundo de 60 s** (`paso_mundo_s`, equivalente `world_step_s`; en `data/game/time`; se guarda con la partida, los mods no lo parchean); contador `long`; fecha y hora derivadas en enteros y `Ratio`; `pasos_por_s_max` (`max_steps_per_s`) = 2.400 — fuente: A-0002 D1 y nota 2026-12-06
- **Fases del paso fijas:** 1 comandos, 2 procesos por paso, 3 diarios y diferidos, 4 suscriptores externos (solo leen y emiten), 5 reloj y clima, 6 avisos, 7 publicación y hash — fuente: A-0002 D2
- **Cada proceso declara un `ProcessDescriptor`** con ID estable `<system>.<name>` (los del código actual en español, p. ej. `agua.paso` = `water.step`; los nuevos, en inglés), fase, cadencia, antes/después y ancla opcional (`first`/`last`; en código ya son `Anchor.First`/`Last`); orden topológico con desempate ordinal; ciclo, ID inexistente o ancla doble fallan al arrancar — fuente: A-0002 D4
- **Cadencias por fase:** 1, 2, 4 y 6, `EveryStep`; 3, `DayClose` o `DeferredDayClose`; 5, `EveryStep` (reloj) o `DayClose` (clima). Lo que va después de un proceso diferido es diferido; un sistema con trabajo en el cierre y en el diferido declara dos procesos — fuente: A-0002 (nota 2026-12-05)
- **Cuatro procesos más en la fase 2 (lista dorada: 35):** `roads.route_grid` (después de `water.publish` y `roads.underwater`) y `settler_transport.invalidate` (después de `roads.route_grid`), los dos antes de `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step` y `settler_transport.step`; `storage.indexes` y `resources.indexes` (después de `water.publish` y `buildings.publish`; antes de `logistics.posts`, `worksites.posts`, `work.assign`, `needs.step` y `logistics.trips`; sin arista entre sí) — fuente: A-0002 (notas 2026-12-07), A-0026 (nota 2026-12-07)
- **Un proceso escribe solo el estado de su sistema**; lo ajeno se pide por comando — fuente: A-0002
- **Los procesos por paso aplican `StepSeconds`**; solo los diarios usan la diferencia de días naturales; cada proceso diario declara su método de integración — fuente: A-0002 D5
- **El paso diario diferido corre en p + R** con la lámina pedida en p; el diferido pendiente es estado — fuente: A-0002 D5
- **Todo paralelismo usa `IPartitionRunner`** con particiones definidas por los datos; lo que cruza particiones va a un búfer por partición y se combina en orden de partición; los conflictos se resuelven por clave — fuente: A-0002 D6
- **Entre hilo principal e hilo de simulación solo cruzan colas o intercambios seguros**; una excepción del hilo de simulación detiene el ejecutor y se muestra — fuente: A-0002 D7
- **El ejecutor en línea (SimCli, tests) y el de hilo propio dan el mismo hash** — fuente: A-0002 D7
- **Tope de pasos autorizados sin terminar** T = máx(1, ⌈2 × pasos_por_s / 60⌉); el ejecutor para tras un paso con aviso crítico nuevo — fuente: A-0002 D8
- **Crédito de tiempo y viaje encadenado:** el crédito del colono es estado (ms), no supera un paso; los traspasos siguientes del viaje se emiten con su instante dentro del paso siguiente — fuente: A-0002 D10

**Comandos**
- **El estado de otro sistema cambia solo por comando** — fuente: A-0003
- **Comando = `readonly record struct` inmutable sin lógica**, en el namespace de su dueño, con `ICommand<TOwner>`, ID de texto, versión y códec a mano sobre el escritor canónico — fuente: A-0003 D1, D11
- **Validar forma al emitir y estado al aplicar (el dueño)**; `Validate` no muta, `Apply` no falla; se aplica entero o nada — fuente: A-0003 D2, D6
- **Una sola cola ordenada por (paso, etapa, instante, origen, emisor, secuencia)**; etapas `Terrain`, `General` y `Births` (esta última solo `lifecycle.give_birth`; nota de ADR-0003 del 2026-12-09); origen jugador → sistemas → mods; instante ≠ 0 solo en tipos `ITimedCommand` — fuente: A-0003 D3, D4
- **Emisión en orden determinista**; cada emisor tiene su `ICommandSink` y su contador de secuencia guardado — fuente: A-0003 D4, D10
- **Cantidades de comando en `long` de unidad mínima y referencias como IDs** — fuente: A-0003
- **Recursos es el dueño único de las cantidades**; rechaza toda entrada o salida sin tipo o cuyo emisor no sea su dueño declarado; dos dueños del mismo par fallan al arrancar — fuente: A-0003 D6, D10
- **Las interfaces de escritura entre dueños se inyectan solo en manejadores** — fuente: A-0003 D6
- **Todo comando del jugador nacido de una vista previa lleva huella**; si no coincide se rechaza entero — fuente: A-0003 D7
- **Solo se registran las órdenes del jugador**, con su resultado; los rechazos de sistemas se cuentan por tipo y emisor — fuente: A-0003 D5
- **Las órdenes entran por el buzón del jugador**; un lote no se parte entre pasos — fuente: A-0003 D8
- **La secuencia del jugador se asigna al sellar (`ApplyPending`)**; retirar no consume secuencia ni deja hueco; el número del tique es propio del buzón, no se guarda ni entra en el hash; las órdenes en cola se guardan en orden y sin secuencia, con el contador de claves — fuente: A-0003 (nota 2026-12-08)

**Creación de la partida**
- **Solo por el orquestador de `Simulation`**, con pasos en orden fijo `validacion` → `generacion` → `asentamiento` → `campamento` → `fundadores` → entrega; el orquestador rechaza una lista incompleta o desordenada — fuente: A-0024 D1
- **Campamento, almacenamiento, existencias, fundadores y colocación se escriben con comandos**, aplicados sin dar un paso (en orden de `CommandKey`, paso 0, hasta vaciar la cola, con máximo de rondas); un rechazo o una excepción hace fallar la creación entera — fuente: A-0024 D2, A-0003 (nota 2026-12-03)
- **Al entregar:** contador 0, cola vacía, registro de órdenes vacío, En pausa a 1x y publicación completa — fuente: A-0024 D2, D5
- **Todo o nada:** la partida anterior se descarta antes; el resultado es creada, fallida (fase, motivo, detalle) o abortada; sin reintento ni cambio de semilla — fuente: A-0024 D4
- **En el juego corre en un hilo de fondo con las reglas del hilo de simulación**; en SimCli y tests, en línea, con el mismo resultado; el asentamiento hace los días de `data/` — fuente: A-0024 D3, D6

**Anfitrión de mods (`Simulation.Mods`)**
- **Toda llamada a un mod pasa por el anfitrión**, en la fase 4 y por comparación ordinal del ID: captura de excepción, comandos y avisos retenidos y cuenta de operaciones (el presupuesto de operaciones y la sección `mod:<id>`, desde el vertical slice) — fuente: A-0021 D2, D5, D8, D12
- **Una llamada que falla** (excepción o presupuesto de operaciones, aunque el mod capture la excepción) descarta sus comandos y avisos, y el anfitrión emite `fallo_de_mod` (`mod_failure`; clave mod, día); es determinista; sin suspensión — fuente: A-0021 D8, A-0003 y A-0022 (notas 2026-12-03)
- **`Initialize` que falla impide empezar; `Load` que falla rechaza la carga; `Save` que falla cancela ese guardado** — fuente: A-0021 D8

**Números**
- **Toda cantidad que se conserva o acumula es `long`** en cm³ (sólidos), g, 0,1 L (agua) o ms; aritmética `checked`; intermedios en 128 bits — fuente: A-0004 D1, D2
- **Factores no enteros como `Ratio`**; k = 1461/240 con `RationalAccumulator`; su resto es estado, entra en hash y guardado; ninguna división pierde el resto — fuente: A-0004 D3
- **Los reales son `double`**; exp, log, seno, coseno y potencias pasan por `DetMath`, con dominio declarado y vectores dorados bit a bit — fuente: A-0004 D5–D7
- **Única exención a la prohibición de `float`:** el caudal por cara del agua, el de canal y el del enlace de conducto en `float32`, solo como almacén dentro de los tipos ya exentos (lista nominal y cerrada en el test; ampliarla exige decisión del usuario) — fuente: A-0004 y A-0001 (notas 2026-12-02 y 2026-12-03), A-0020 D9
- **Cantidades, `Ratio`, `RationalAccumulator`, `DetMath` y `Distributions` viven en `TheGrass.ModApi.Numerics`**, una sola implementación que `Simulation` usa; `Apportion`, `StableHash`, `KeyedRandom`, `WorldSeed` y `RollKey`, en `Simulation` — fuente: A-0021 D1, A-0004 (nota 2026-12-03)
- **Reducciones de `double` en orden fijo de particiones**; `double` → entero solo con la función que comprueba el rango; ningún `NaN` ni infinito en el estado — fuente: A-0004 D9, D10
- **Cambiar un bit de `DetMath` o de una distribución sube `DetMath.Version`** y exige aprobación del usuario — fuente: A-0004 D11

**Azar**
- **Azar por clave sin estado:** xxHash64 (propio, solo `ulong`, con vectores oficiales) e índice con SplitMix64; `KeyedRandom` inyectado, nunca estático — fuente: A-0005
- **Clave = propósito + tres palabras:** IDs de contenido como hash de su texto, entidades por su id, tiempo como entero; dos hashes iguales fallan al arrancar — fuente: A-0005
- **Cada propósito se declara una vez y no cambia de significado** (si cambia el algoritmo, `<nombre>@2`); los propósitos nuevos son `<system>.<purpose>` en inglés, y los actuales en español se renombran una sola vez en M-5 y M-6 (`partida.fundador` = `game.founder`, `GameRollPurposes`), desde cuando «un propósito publicado no cambia de nombre» — fuente: A-0005 y notas 2026-12-06, A-0026 R5
- **Ficha del colono:** sexo, orientación y nombre se sortean al crearla en ese orden, con los propósitos `lifecycle.sex`, `lifecycle.orientation` (elección ponderada exacta) y `lifecycle.name`, y **se guardan en la ficha**: ya no se recalculan; no existe el propósito `gestante` ni `prob_gestante` (sustituido por `prob_mujer`, `female_probability`) — fuente: A-0005 (nota 2026-12-06, S4), A-0026 (tabla de sexo y orientación; vale cuando se aplique la propuesta de `colonos/ciclo-de-vida`)
- **Probabilidades de datos con `Chance` en enteros**; elección ponderada en orden fijo; rechazo con máximo de intentos de `data/` — fuente: A-0005, A-0004 D8

**Entidades**
- **Tablas propias:** columna `Id` estrictamente creciente, contador por tabla que se exporta; el id no se reutiliza; toda referencia guardada es el id — fuente: A-0006 D1, D3
- **Los ids son `long`, también en las interfaces entre sistemas** (el `int EntityId` orientativo de A-0016 se lee `long`) — fuente: A-0006 D1; decisión del usuario, 2026-12-03
- **Bajas marcadas y compactadas en orden** antes de acabar el proceso; recorrido siempre por fila ascendente — fuente: A-0006 D5, D6
- **Con bajas marcadas sin compactar, el recorrido salta las filas marcadas**; un `Span` de 0 a `Count` solo vale sin ellas — fuente: A-0006 (nota 2026-12-05)
- **Reglas como funciones puras sobre `ref`/`in` de structs**; el proceso es el adaptador — fuente: A-0006 D9
- **Paralelismo por bloques fijos de filas**; altas y bajas por búfer de partición — fuente: A-0006 D7
- **Índices siempre derivados:** fuera del hash y del guardado, con test «reconstruido = incremental» — fuente: A-0006 D3, A-0002 D11
- **Columnas de plantas y montones, solo `unmanaged`** — fuente: A-0006

**Contenido**
- **Tipos de datos, `ContentSet`, registro y hash viven en `Simulation`**; los IDs de texto se convierten a entero al cargar; el hash es SHA-256 del modelo tipado canónico (no cambia al renombrar claves; sí podría el nombre de tabla — ver `ContentHashWriter`, M-4) — fuente: A-0007, A-0026 (Determinismo)
- **`IContentTable<T>` expone `Count` y `Contains(int id)`**: un ID válido va de 0 a `Count` − 1; se pregunta antes de consultar, sin provocar excepción — fuente: A-0007 (nota 2026-12-05)

**Publicación**
- **La vista solo lee publicaciones inmutables con número de paso**; tipos en `TheGrass.Simulation.Publication` — fuente: A-0010 D1, D3
- **Conjunto de 8 búferes con fusión:** la simulación nunca espera; estado se sobrescribe, trozos se unen, sucesos se concatenan — fuente: A-0010 D2
- **Cada dueño publica solo lo suyo** con `IStatePublisher`, fase 7, orden ordinal de ID, en la forma A (copia), B (inmutable por referencia), C (trozo con versión) o D (GPU) según cadencia declarada en `data/` y tamaño — fuente: A-0010 D3, D4
- **El hash es el mismo con y sin publicación y con cualquier `ViewInterest`** — fuente: A-0010 D8
- **`PathVertex` y toda posición publicada en enteros de milímetro** (`int32` desde la esquina (0, 0)) — fuente: A-0010 (notas 2026-12-02), A-0016 D2
- **El marco del colono publica el bit de superficie `OnDeck`** (la vista toma de él la altura del tablero) — fuente: A-0010 (nota 2026-12-07), A-0014 D4, A-0018 D11
- **La copia por paso publica la lista de islas vivas con su huella** por tramos de fila, copiada solo cuando cambia — fuente: A-0010 (nota 2026-12-07), A-0014 D5, A-0018 D6
- **La cota máxima de la superficie del agua se publica por trozo**, como columna de forma A (para la cámara) — fuente: A-0010 (nota 2026-12-07), A-0017 D12
- **El estado visual de las plantas por trozo** da especie, posición, S, etapa, σ, estado, fracción restante, rebrote, fruta e identificador, además de la herbácea por celda; su historia comprueba que cabe en la forma C — fuente: A-0010 (nota 2026-12-07), A-0018 D2

**Hash**
- **Todo sistema con estado implementa `IHashableState` en su primera historia**, con test de doble ejecución — fuente: A-0002 D11
- **Entra todo lo que influye en el futuro** (estado, cola, secuencias, restos, créditos, entradas y resúmenes del agua, `DetMath.Version`); sistemas por ID ordinal, entidades por id, rejillas por índice; escritor canónico; xxHash64 por sistema y total — fuente: A-0002 D11
- **Alcance del hash:** con `CpuWaterSolver`, mismo hash en todos los equipos como **objetivo** (pendiente de medir); con GPU, solo misma máquina y mismo solver; el hash por sistema solo aísla a los que no leen el agua; cargar un guardado es exacto en cualquier equipo — fuente: A-0001, A-0002, A-0004, A-0013 (notas 2026-12-02)

**Guardado**
- **Todo sistema con estado implementa `ISavableState`** (solo lo suyo) con `StateVersion` y test exportar → importar en su primera historia — fuente: A-0012 D1
- **Lo exportado más la cabecera reconstruye lo que entra en el hash**; contenido como ordinal sobre una lista de IDs de texto — fuente: A-0012 D1, A-0006 D8
- **Guardar solo en frontera de paso**; `CaptureForSave` solo copia; segundo plano y congelado dan los mismos bytes crudos — fuente: A-0012 D2, D9
- **La lectura del agua al guardar la atiende el hilo principal**, desde la cola del agua; el hilo de simulación no llama al solver de GPU — fuente: A-0002 D7, A-0012 D2; decisión del usuario, 2026-12-03
- **`ImportState` valida y rechaza; `RebuildDerived` reconstruye**; la carga construye un mundo nuevo y solo sustituye si termina bien; se comprueba el hash del pie y se entra En pausa a 1x — fuente: A-0012 D1, D13
- **Formato:** cabecera, secciones en orden de `SystemId`, bloques de 4 MB con xxHash64, compresión y filtro declarados por sección, índice con la posición absoluta de cada sección; escritura en temporal y renombrado; `Simulation` recibe un `Stream` — fuente: A-0012 D3, D4, D7 y nota 2026-12-03
- **En el MVP: D3 entero, D4 y D7, sin compresión** (único identificador «ninguno»); D8 (Deflate `Fastest`), filtro F, instantánea, G-2, lectores de versiones anteriores, `mod:<id>` con contenido y el presupuesto de tamaño, desde el vertical slice; `terreno_autonomo` siempre «no» y un «sí» se rechaza; el rechazo por valle no reconstruible sí entra — fuente: A-0012 (nota 2026-12-03); decisión del usuario
- **Marco de cabecera, igual en todas las versiones:** marca, `version_formato`, longitud, cabecera y xxHash64 de todo lo anterior; íntegra y con número menor, «versión anterior no admitida»; hash que no cuadra, «dañado» — fuente: A-0012 (nota 2026-12-03)
- **Marco de `metadatos`:** `version_metadatos`, longitud, contenido y xxHash64; si falla o la versión no se conoce, «sin datos» y la carga sigue — fuente: A-0012 (nota 2026-12-03)
- **Secciones y campos con nombre en inglés** (`command-log`, `terrain-snapshot`, `format_version`, `metadata_version`, `standalone_terrain`, `game_id`; hoy `registro-ordenes`, `terreno-instantanea`, `version_formato`, `version_metadatos`, `terreno_autonomo`, `partida_id`); los demás nombres de sección se derivan con la convención y el glosario al implementarlos; `mod:<id>` no cambia — fuente: A-0012 (nota 2026-12-06), A-0026 R6
- **La forma dibujada de cada excavación** (línea, ancho y cota del fondo, en enteros de mm) **se publica, se guarda y entra en el hash**; se conserva al terminar el encargo — fuente: A-0010 y A-0012 (notas 2026-12-28)
- **`Simulation` solo recibe y entrega un `Stream`**: la carpeta, el nombre y el escritor de archivos son de `Content` (`AtomicFileWrite`), `Game` y SimCli; la coordinación de guardado no abre archivos — fuente: A-0025 (pautas), A-0012
- **Mandan sobre `data/`:** calendario, `paso_mundo_s` (`world_step_s`), `subpasos_por_dia_natural` (`substeps_per_natural_day`) y R — fuente: A-0012 D3
- **ID ausente:** alias de migración o rechazo con la lista — fuente: A-0012 D11
- **La cabecera registra por mod ID, versión, orden y huella** (SHA-256 sobre (ruta, longitud, SHA-256) de lo que el juego carga, en orden ordinal de ruta); misma versión con otra huella avisa y deja entrar — fuente: A-0012 D12 y nota 2026-12-03, A-0021 D9, `CLAUDE.md`
- **Estado de mod solo por `IModSaveHook` en `mod:<id>`** (versión del mod, `StateVersion`, bytes); sin gancho no hay sección; `Save` pura y canónica, en la frontera de paso y también al calcular el hash — fuente: A-0021 D9
- **Orden de implementación:** exportar, importar e ida y vuelta desde la primera historia; en el MVP, escritura a disco con el guardado mínimo; el formato puede cambiar sin compatibilidad hasta el vertical slice — fuente: A-0012 D10, Migración y notas 2026-12-03
- **Guardado mínimo del MVP en modo congelado:** se acepta su parada (~0,5 s a 4 km), con «Guardando…» visible antes de la parada; la parada ≤ 50 ms y la copia en segundo plano (G-2) se exigen desde el vertical slice — fuente: A-0012 D9 y nota 2026-12-03; decisión del usuario

**Textos (lo que `Simulation` publica para ellos)**
- **Publica IDs de contenido, tipos de aviso o motivo y parámetros tipados** (números y cantidades, no frases); el sexo de cada colono, también el de los fallecidos, sale de su ficha para que la presentación entregue `X_sex` — fuente: A-0027 D1, D4, D5, D7; A-0022
- **Los nombres propios de colonos** (listas `female_names`, `male_names`, `neutral_names`, hoy `nombres`) son contenido de `ciclo-de-vida`, únicos para todos los idiomas, y la simulación solo copia el nombre — es la única excepción a «sin texto visible en datos de simulación» — fuente: A-0027 D1 (N1c, N1d, T6), A-0026

**Geometría (`Simulation.Geometry`, `Simulation.Preview`)**
- **Posiciones horizontales públicas en `Mm2`, alturas `int32` en 0,1 mm; decisiones discretas en enteros exactos** (`long`/`Int128`); derivados con `+ − × ÷` y `Sqrt`, redondeados con `GeoRound` — fuente: A-0016 D2
- **Trazos = rectas y arcos (flecha entera)**; solo nodos y tramos con sus primitivas son estado; lo demás de la red es derivado — fuente: A-0016 D3
- **Uniones en forma canónica con lista de vértices compartida** — fuente: A-0016 D4
- **Nodos al empezar y al acabar cada curva generada o ajustada, como puntos del `Stroke`** (el manejador no los deduce; las excepciones por distancia, en las notas); los extremos cuya superficie toca otro camino se unen, también sin imán; borrar una curva la quita entera. Solo caminos: acequias, `[PREGUNTA]` (13) — fuente: A-0016 (notas 2026-12-21 y 2026-12-22)
- **Formas a celdas o caras solo con `GridResolve`** (E1 semiabierta, supercubierta, E2 4-conexa; **la diagonal de E2 sigue apagada**); salvo el trazo de acequia, que va solo en `World/Terrain.ChannelResolve` — fuente: A-0016 D5 (nota 2027-01-02)
- **Un evaluador puro por dueño de plano**, que solo recibe interfaces de lectura; lo llaman el manejador (`CanApply`) y la vista previa; huella solo de la parte estructural; todo lo que lee está publicado — fuente: A-0016 D8
- **Trazo de acequia a caras:** E2 sobre la polilínea del trazo canónico (arcos hasta 10 mm), cadena 4-conexa con la regla de ida y vuelta, largo por cara `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋` mm, sin largo mínimo ni fusión; solo en `World/Terrain.ChannelResolve` — fuente: A-0020 D2, A-0016 (notas 2026-12-03 y 2027-01-02)
- **Límites y tolerancias de `data/`, convertidos a enteros al cargar** — fuente: A-0016
- **`Preview` solo guarda lo común a los planos y no usa ningún sistema; cada dueño define en su carpeta lo que lee su evaluador; lo que los junta vive en `Preview/Captures`, que ningún sistema usa** — fuente: A-0016 (nota 2027-01-01)

**Índices y reservas (valen para todo sistema)**
- **Todo índice es derivado, con un constructor desde cero y su test «reconstruido = incremental»** — fuente: A-0015
- **Índice espacial por trozo de 16 × 16 con ids ascendentes; búsqueda por anillos con su condición de parada; clave total que acaba en el id y distancias al cuadrado en `long`** — fuente: A-0015
- **Los índices se refrescan en el punto declarado** (`storage.indexes` y `resources.indexes` para los de otro sistema) **y solo cuando algo cambia; cachés exactas, con invalidación declarada; memoria de trabajo reutilizada (0 asignaciones por paso)** — fuente: A-0015
- **Reservas en la tabla de su dueño, con hash y guardado y causas de liberación cerradas; las de otro sistema se piden por comando, en orden de prioridad** — fuente: A-0015
- **Un solo montaje de la partida:** la raíz (`TheGrass.Simulation.Session`, `src/Simulation/Session/`, nombre orientativo `GameSession`) es el único sitio de `src` que construye `CommandTypeRegistry`, `CommandQueue`, `SimulationStep` y `SimulationWorld`; devuelve un mundo vacío y parado en el paso 0, que se llena creando (A-0024) o cargando (A-0012); SimCli, `Game` y los tests de integración la usan, y un test puede sustituir un puerto pero no escribir otro montaje — fuente: A-0029 D1, D2
- **La raíz recibe el terreno ya hecho y el paso de arranque de los mods;** no genera terreno — fuente: A-0029 D2 y nota 2026-12-12 (D15)
- **El anfitrión (`Game` o SimCli) solo aporta a la raíz adaptadores del motor;** hoy, uno: el solver de GPU, por su entrada — fuente: A-0029 D1 y nota 2026-12-14 (D91)
- **Orden de montaje fijo:** contenido, azar, comandos, estado (siempre por su envoltorio de guardado), eventos entre sistemas, mods, procesos, publicación, mundo y E/S — fuente: A-0029 D3
- **Fallar al montar, nombrando la pieza:** comando con manejador sin códec, estado del hash que no se puede guardar, falta de la auditoría de conservación u orden de procesos no válido; el orden resultante se fija en un test de lista dorada sobre la raíz real — fuente: A-0029 D3
- **Todo lo que corre en un paso es un `IStepProcess` registrado por la raíz;** muertes y nacimientos llegan a todos sus suscriptores en orden ordinal del identificador del sistema suscrito; los sistemas sin código entran con su épica — fuente: A-0029 D4
- **Una arista hacia un sistema sin código se cubre con un proceso neutro con el identificador real** (`attributes.daily`) — fuente: A-0029 D5
- **Fase 4: la única vía de los mods es `ModHost` (`mods.host`),** registrado siempre (también con cero mods) e iniciado antes de construir el mundo (al cargar, con el contador de pasos de la cabecera); sus fallos no se descartan nunca: hasta que existan los avisos, a un destino que llega al resultado del paso y al informe de SimCli — fuente: A-0029 D6
- **Un neutro `Absent…` por puerto sin sistema, junto a la raíz:** dice «no hay nada», no tiene estado ni lee `data/` (salvo `AbsentEffectiveHealth`, que recibe de la raíz los puntos de referencia de `lifecycle.jsonc`), y la raíz publica la lista de sistemas ausentes; el paso `fundadores` no se monta hasta que fuentes, agua y movimiento sean reales, y el frío en casa y el declive no se montan hasta que existan sus sistemas — fuente: A-0029 D7 y nota 2026-12-12 (D23)
- **Puertos `IExtraDeathRisk` e `INeedSupply`, con sus neutros** (`AbsentExtraDeathRisk`, riesgo 0, en la lista como `health`; `AbsentNeedSupply`, en la lista como `needs_resources_bridge`) — fuente: A-0029 D7 y nota 2026-12-12 (D24)
- **Lo que el hilo principal pide a la simulación entre pasos** (`RequestSave`, `PublishBetweenSteps`, `StandAt`) **va por la operación del ejecutor** (`RunBetweenSteps`, orientativo), que el ejecutor con hilo atiende también en pausa — fuente: A-0029 D9

### Prohibido
- **Nunca Godot ni tipos del motor**; la simulación no conoce velocidades, fps ni opciones: el planificador es de `Presentation` — fuente: A-0001, A-0002 D8
- **Nunca llamar a Godot, al `RenderingDevice` o al solver de GPU desde el hilo de simulación** — fuente: A-0002
- **Nunca leer reloj, fps, número de hilos o velocidad dentro de un paso** — fuente: A-0002
- **Nunca `Parallel.For` con estado por hilo, `AsParallel` ni `Task` con continuaciones dentro de un paso**, porque el hash dependería del reparto — fuente: A-0002, A-0004 D9
- **Nunca partir un paso ni repartir un paso diario en varios** (salvo el diferido declarado) — fuente: A-0002
- **Nunca emitir comandos o avisos directamente desde una partición** — fuente: A-0002
- **Nunca resolver por «el primero que llega» ni por el orden de un contenedor, de registro o de carga** — fuente: A-0002, A-0003, A-0006
- **Nunca una arista entre un proceso `DayClose` y uno `DeferredDayClose`**: corren en pasos distintos y no garantiza orden — fuente: A-0002 (nota 2026-12-05)
- **Nunca aplicar un comando en el paso en que se emite ni desde dentro de otro** — fuente: A-0003
- **Nunca `float`, referencias a objetos, tiradas ni reloj real dentro de un comando** — fuente: A-0003
- **Nunca aplicar comandos fuera de la fase 1 salvo en la creación** (test de arquitectura); **nunca entregar ni publicar un mundo a medio crear** — fuente: A-0024
- **Nunca usar `DateTime`, `Random` ni el reloj para decidir cuánto asienta la creación; nunca sortear la semilla propuesta en `Simulation`** — fuente: A-0024 D6, D7
- **Nunca reflexión, archivos, contextos de carga ni reloj en el anfitrión de mods; nunca decidir por reloj descartar, suspender o avisar** — fuente: A-0021
- **Nunca que el orden de carga gobierne la fase 4, `Initialize`, comandos o avisos** — fuente: A-0021 D5
- **Nunca deshacer en la simulación**, porque el mundo no es reversible; **nunca registrar comandos de sistemas o mods** — fuente: A-0003 D9, D5
- **Nunca `float` ni `MathF`** (salvo la exención del caudal), tampoco con otro nombre (`Vector2/3/4`, `Quaternion`, `Plane`, `Matrix3x2`, `Matrix4x4`); **nunca trascendentales ni FMA de `System.Math`, `System.Double` o la matemática genérica, `System.Runtime.Intrinsics`, `Vector<T>`, `Half`, `Complex`, `NFloat` ni `BigInteger.Log`/`Log10`**, porque cambian los bits entre equipos — fuente: A-0004 D5, D6 y notas
- **Nunca acumular cantidades conservadas en `double`; nunca mm³** (desborda a 8 km) **ni coma fija para los reales** (no cumple resolución) — fuente: A-0004
- **Nunca un generador con estado, `System.Random`, `Random.Shared`, `RandomNumberGenerator`, `DateTime`, `DateTimeOffset`, `Stopwatch`, `TimeProvider`, `Guid.NewGuid`, `Environment.TickCount`/`TickCount64`, `System.HashCode` ni `string.GetHashCode`** (tampoco vía `StringComparer` o `EqualityComparer<string>`) — fuente: A-0005, A-0004 nota del 2026-12-04
- **Nunca meter en una clave el entero de carga, una posición en lista o el tiempo real; nunca la misma clave e índice para dos decisiones** — fuente: A-0005
- **Nunca `Simulation` normaliza ni recorta el texto de la semilla**; llega ya recortado y normalizado a NFC por la capa de entrada — fuente: A-0009 D7, que manda sobre el «sin normalización» de A-0005 (decisión del usuario, 2026-12-03)
- **Nunca ECS (Arch, Friflo u otro)**, porque no garantiza el orden — fuente: A-0006
- **Nunca reutilizar un id, derivarlo de la fila o guardar una fila entre pasos; nunca *swap-remove* ni huecos reutilizados; nunca altas, bajas o compactación durante un recorrido o en una partición** — fuente: A-0006
- **Nunca escribir columnas de otro sistema ni recorrer `Dictionary`/`HashSet` de entidades** — fuente: A-0006
- **Nunca usar un `Span` o un `ref` obtenido antes de un alta, una inserción, una baja o una compactación** (tablas hijas y vistas incluidas); el código no lo detecta — fuente: A-0006 (nota 2026-12-05)
- **Nunca modificar el registro de contenido en partida ni usar IDs enteros entre ejecuciones** — fuente: A-0007
- **Nunca escribir en una publicación sellada o encolada; publicar nunca cambia estado, consume azar ni emite** — fuente: A-0010
- **Nunca meter presentación en el hash ni dejar fuera estado que cambie el futuro** — fuente: A-0002
- **Nunca guardar enteros de carga, filas, índices, cachés, publicaciones, estado de azar, fecha u hora ni datos del equipo** — fuente: A-0012
- **Nunca exportar o importar estado ajeno, cargar a medias o sustituir un ID ausente; nunca la copia o el hilo de guardado escriben estado** — fuente: A-0012
- **Nunca rutas, carpetas ni nombres de archivo en `Simulation`** — fuente: A-0025 pautas
- **Nunca texto traducible, claves de idioma ni la librería ICU en `Simulation`** — fuente: A-0027 pautas, D7
- **Nunca un espacio de nombres, carpeta o tipo `Game` dentro de `Simulation`** (usar el nombre del subsistema, p. ej. `Time`, `Saves`, o `GameSession`) — fuente: A-0026 (Q1)
- **Nunca guardar como diferencias con el terreno generado** (ahorra < 1 %) **ni como semilla + registro de comandos** (cargar exigiría repetir la partida) — fuente: A-0012 D5, A-0003
- **Nunca `float` ni trascendentes en `Simulation.Geometry` ni en un evaluador; nunca decidir con ángulos o distancias de trascendentes; nunca Bézier ni splines como forma canónica** — fuente: A-0016
- **Nunca un recorrido completo donde hay índice; nunca elegir por orden de llegada o con tolerancias; nunca copiar en un índice los datos de elegibilidad de otro sistema** — fuente: A-0015
- **Nunca reservas que caducan; nunca escribir la tabla de reservas de otro ni publicar peticiones en la fase 2; nunca leer la memoria de trabajo de otro paso ni el aforo de una zona a media franja** — fuente: A-0015
- **Nunca un punto de entrada (`SimCli`, `Game`) que construya colas, registros, pasos o mundos por su cuenta, ni con su propia lista de bindings** — fuente: A-0029 D1
- **Nunca reglas de juego ni valores de diseño en la raíz; nunca un neutro que invente abundancia o tenga estado; nunca dos vías de mods en la fase 4** (`SubscriberPhase` no se registra y se retira) — fuente: A-0029 D2, D6, D7
- **Nunca aristas opcionales en `ProcessSchedule`**, porque una referencia inexistente es un error — fuente: A-0029 D5, A-0002 D4

### Límites de rendimiento
- **Paso normal sin agua:** p99 ≤ 4 ms (1.000 colonos) — fuente: A-0002 P9
- **Cierre del día:** ≤ 50 ms de simulación (fases 3 y 5, 10⁵ plantas) **más** ≤ 10 ms de publicación (fase 7), separados. **Riesgo:** con barro llega a 69 ms (2–4 de aristas + 14–65); se mide en la historia de `roads.daily` — fuente: A-0002 y A-0010 (notas 2026-12-02), A-0002 y A-0014 (notas 2026-12-07)
- **Publicación por paso:** objetivo ≤ 0,3 ms p99 con 1.000 colonos — fuente: A-0010
- **Guardado (provisional), 4 km / 8 km:** archivo ≤ 150 / 300 MB (desde el vertical slice; en el MVP, sin compresión, 3–3,5 veces mayor, aceptado); parada ≤ 50 / 250 ms y segundo plano ≤ 2 / 6 s (desde el vertical slice); carga ≤ 5 / 15 s — fuente: A-0012 y notas 2026-12-03
- **Mods:** `presupuesto_operaciones_por_llamada` (`operation_budget_per_call`) = 10.000 e inicio 1.000.000 (`presupuesto_operaciones_inicio`, nombre inglés por derivar) (en `data/partida/mods`, futuro `data/game/mods`; en el hash, no parcheables) — fuente: A-0021 D8
- **Datos:** 2 s para cargar y validar el juego base y 500 ms por mod (a confirmar) — fuente: A-0007

---

## TheGrass.Simulation — Núcleo
Rejilla, generación, agua y humedad, clima y microclima, avisos (parte de simulación).

### Obligatorio

**Rejilla del terreno**
- **Celda de 2 m** (`CellSizeMm` constante en código, con comentario); índice por filas = orden canónico; los comandos llevan celdas o milímetros — fuente: A-0008 D1 y nota
- **Alturas, espesores y cotas en `int32` de 0,1 mm**; volumen = diferencia × área en cm³ en `long` — fuente: A-0008 D2
- **Columna = base densa inmutable (tres arreglos paralelos) + pila dispersa**; techo de la capa y del fondo derivados con las fórmulas de D3 — fuente: A-0008 D3
- **Capas dispersas como tablas de clave natural ordenadas**; trozo común de 16 × 16 — fuente: A-0008 D5, D9
- **`TerrainGrid` es el único dueño**; se lee por `ITerrainReader`; `ITerrainEditor` solo en manejadores; cambia solo en la fase 1 (cota y columna en etapa `Terrain`) — fuente: A-0008 D7, D8
- **Al cerrar la fase 1 se publica el `TerrainChangeSet`** en orden canónico; de él salen `ElevationEdits` y `ChannelEdits` — fuente: A-0008 D7
- **Sustrato en exportación y hash como ordinal de su ID de texto** — fuente: A-0008 D3, D11
- **Una capa por celda nueva declara dueño, forma, tipo y MB** en la tabla de D9 o en su ADR — fuente: A-0008
- **Guardado: semilla + trozos editados enteros** (filtro F en altura) + capas dispersas; instantánea opcional solo ante cambio de generador — fuente: A-0008 D10, A-0012 D5, D6
- **Las versiones por trozo distintas de 0 se guardan, fuera del hash** — fuente: A-0008 D7, D10 y nota 2026-12-12
- **Con la hierba, la rejilla densa llena el tope** (128 MB a 4 km, 512 MB a 8 km): **ninguna capa densa nueva** sin estudiar antes si se puede subir — fuente: A-0008 D9 y nota 2026-12-24

**Generación**
- **Función pura de (semilla, tamaño, datos)**, mismo resultado con cualquier orden de trozos e hilos; fases por trozo sin leer otros trozos — fuente: A-0009 D1, D6
- **Bandas y terrazas sobre el eje del valle; F2 en cada paso del cauce** — fuente: A-0009 D2, D3
- **Remate en enteros, empates por índice, sin tocar celdas de pieza**; todo cambio queda en el registro de correcciones — fuente: A-0009 D5, D8
- **Pendientes comparadas con tangentes precalculadas; azar con propósitos `mapgen.*`** — fuente: A-0009 D6
- **Cambiar la salida con los mismos datos sube la versión del generador** y actualiza los hashes dorados en el mismo cambio — fuente: A-0009 D8
- **Parámetros `tec_*` en `data/`**; el agua asentada no entra en el hash del valle — fuente: A-0009 D11, D14

**Agua**
- **`IWaterSolver`, `WaterState`, planificador de subpasos y gemela `CpuWaterSolver` en `Simulation`**; entradas de cada paso en orden estable — fuente: A-0001 D13
- **Rejilla 2D explícita de 2 m en todo el mapa; edificios como obstáculo de cota; acequias como canal en las caras** — fuente: A-0001 D1, D3, D7
- **Agua en enteros de 0,1 L**; lo que sale de una cara es lo que entra en la otra — fuente: A-0001 D4
- **La gemela calcula en `double` con `DetMath` y redondea al guardar el caudal** — fuente: A-0004, A-0001 (notas)
- **Subpasos del paso k solo del resumen k − R**; si no ha llegado, se espera; **R = 8**, en `data/` — fuente: A-0001 D5 y nota
- **Agua = subfases 2a entradas, 2b paso, 2c publicación**, pedida por cola; la simulación puede ir hasta R pasos por delante — fuente: A-0002 D3, D7 y A-0001 (nota C1)
- **La gemela da el mismo hash con cualquier número de hilos**; todo cambio del núcleo se hace en gemela y GPU y pasa la equivalencia — fuente: A-0001
- **Se guardan lámina, caudales por cara, R resúmenes, láminas pendientes y entradas acumuladas** — fuente: A-0001 D16, A-0012 D2
- **R, α (0,85), trozo, cadencia de activación, presupuesto por fotograma y días de asentamiento en `data/`**; con α > 0,7 se rechaza un hietograma de menos de 1 h — fuente: A-0001 D8
- **Lámina para caminos con cadencia en `data/agua/`** (`cadencia_lamina_caminos_pasos` = `road_sheet_cadence_steps`) — fuente: A-0010 D10
- **Estabilidad, solo en la superficie:** el planificador usa `α_sup = α × factor_cfl_2d` (0,7) y el caudal de superficie lleva la difusión θ de de Almeida (`theta_difusion`, `diffusion_theta`, 0,9) en todas las caras mojadas, sin lámina mínima; los dos en `data/`; nunca en el canal ni en el conducto; la tormenta de S-4 se valida frente a la 2D de 0,5 m en coma flotante (IoU y volumen; el pico, dato) — fuente: A-0001 y A-0020 (notas 2026-12-04), A-0001 (nota 2026-12-12)
- **El resumen por trozo (`WaterChunkSummary`) lleva también la cota máxima de la superficie del agua**, en entero de 0,1 mm; se publica como columna de forma A para la cámara — fuente: A-0001 (nota 2026-12-07), A-0017 D12

**Canales**
- **Tabla dispersa por índice de cara, estado de la rejilla:** ancho nominal (cm), solera (0,1 mm), largo (mm), apertura (milésimas) y marca de conducto; **hay canal mientras existe la fila** — fuente: A-0020 D1, A-0008 (nota 2026-12-03)
- **Entradas del paso: `ChannelEdits`, `Withdrawals`, `Transfers`, `Deposits` y lluvia**, cerradas en 2a en orden canónico; `CellDeltas` ya no existe; el ancho (20–100 cm) y el hondo los elige el jugador por trazo, y la fila lleva la solera con signo y una marca de boca — fuente: A-0020 D7 y notas 2026-12-29, A-0002 (nota 2026-12-03), A-0008 (nota 2026-12-29)
- **Extracciones por entrada con traslados:** servido = mín(pedido, agua de la celda al empezar el paso), reparto a igual fracción en enteros con producto de 64 bits, lo servido de un traslado va a su descarga en el mismo `apply_sources`; lo servido vuelve con el resumen; lotes cortando solo entre celdas; peticiones sin respuesta, guardadas — fuente: A-0020 D7
- **Planificador:** N = máx(N₁, N₂), con la cara de canal más corta y `maxChannelDepth` del resumen k − R, con α × `cfl_channel_factor` (0,8) y un largo mínimo de cara `min_channel_face_length_m` (1 m; solo para el cálculo del agua: ni la fila ni el trazo cambian); desde el paso de la edición cuenta las caras nuevas hasta que las trae el resumen; solo resumen, tabla de caras y parámetros — fuente: A-0020 D4 y notas 2026-12-29 y 2026-12-30
- **Toda geometría de canal pasa por una única cuantización** (gemela y GPU); un trozo sin marca ejecuta el núcleo sin canales; la marca cubre toda celda con registro a ≤ 2 celdas; el formato del búfer no cambia el resultado — fuente: A-0020 D3
- **Conducto (C3KF):** enlace de A a B que salta la celda de muro, solo cruce recto de un muro de una celda; una compuerta sobre una cara de conducto está **solo abierta o cerrada** (en el MVP no se ofrece la posición media): abierta, el enlace de D5; cerrada, no lleva agua — fuente: A-0020 D5 y nota 2026-12-03
- **Compuerta de fondo GR:** la apertura limita la lámina que conduce la cara a `apertura × hondo de la acequia`, con pérdida local `perdida_compuerta` (`gate_loss`; dato, 2,7; rango 2,0–4,0) y salida libre, solo mientras la hoja toca el agua (si no, canal abierto); el ancho de la cara no cambia; cerrada (0) no pasa agua, la fila sigue contando como cara con canal y `apply_edits` pone a 0 su caudal; va en el registro extendido sin cambiar el formato — fuente: A-0020 D6 (notas S-7e y 2026-12-29)
- **Núcleo TFx:** la marca por trozo lleva el bit «extendida» (alguna celda extendida a ≤ 2 celdas del trozo), calculado también en cada `ChannelEdit` que cree o quite una; un trozo marcado sin él recorre solo los enlaces E y S (y sus entrantes) — fuente: A-0020 D3 (nota S-7d)
- **Bocas y desagüe:** las bocas tienen salida libre, y los extremos y esquinas desaguan por una **cara abierta derivada** (no es estado) si la celda de al lado queda por debajo del fondo de la zanja — fuente: A-0020 (notas 2026-12-29)
- **Roce con radio hidráulico** en las caras con canal, igual en gemela y GPU — fuente: A-0020 (nota 2026-12-29)
- **Tope del donante:** una cara con canal saca en un subpaso como mucho 1/n del agua de la zanja de su celda (n, sus caras con canal por las que pasa agua), más un cuarto de la que está sobre el terreno; la superficie de la zanja nunca pasa de la de la celda — fuente: A-0020 (notas 2026-12-31)
- **La primera cara de `ditches.build` es la del lado alto del trazo**; quien arma la orden le da la vuelta si hace falta — fuente: A-0020 D2 (nota 2026-12-31)
- **Con conductos, `cadencia_activacion_subpasos` × 2 ≤ `lado_trozo_celdas`**, validado al montar el solver — fuente: A-0020 (nota 2026-12-12)
- **Pared, compuerta de borde, hueco en el muro, acequia sobre un muro y muro sobre una acequia**, según las notas; la apertura de la compuerta de borde es estado. **No programar la pared (ni la acequia sobre un muro) sin la prueba con agua** — fuente: A-0020 y A-0008 (notas 2026-12-31)

**Humedad y acuífero**
- **Núcleo de humedad solo con aritmética entera, igual rama a rama en C# y GLSL; GPU y gemela, mismo hash** — fuente: A-0013 D1
- **Unidad f = 0,1 L / 65 536**; los traspasos, en 0,1 L enteros, con resto por celda o tramo — fuente: A-0013 D3, A-0004 (nota 2026-12-01)
- **Un subpaso como mucho por paso, calendario función del número de paso**; `subpasos_por_dia_natural` (`substeps_per_natural_day`, 4) y `R_h` (20) en `data/` — fuente: A-0013 D2, D5
- **El cierre usa la foto de H pedida en p − R_h**; si no ha llegado, espera la lectura asíncrona — fuente: A-0013 D2, D8
- **Infiltración en dos clases** (tormenta como evento; lámina como tasa); el vertido del exceso va fundido en la entrada de lluvia — fuente: A-0013 D4
- **En una celda con acequia sin rebosar**, infiltración × superficie mojada / superficie de la celda × `bed_infiltration_factor` del tipo; si rebosa, infiltra la celda entera sin el factor — fuente: A-0013 D4 y notas 2026-12-29 y 2026-12-31
- **Tablas φ y ψ Q16 generadas con `DetMath.Exp`**, con vector dorado — fuente: A-0013 D5
- **Acuífero en CPU, `long`, balance exacto; descarga repartida en los pasos del día siguiente** — fuente: A-0013 D6
- **F7 por recolección** con límite de un cuarto — fuente: A-0013 D7
- **Capas derivadas, solo trozos sucios, calculadas por hidrología** y entregadas al solver — fuente: A-0013 D9

**Clima y microclima**
- **Celda de 8 m** (`lado_microclima_celdas` = `microclimate_side_cells` = 4, en `data/mundo/clima`, guardado); lectura sin interpolar; entradas como sumas enteras — fuente: A-0023 D1, D2
- **Radios como discos; ≥ 256 m sobre nivel de trozos**; sin trigonometría por celda — fuente: A-0023 D3
- **Capa de relieve derivada, con test «incremental = completo»** — fuente: A-0023 D4
- **Foto entera en la fase 5 del paso que cierra el día; entra en hash y guardado** — fuente: A-0023 D5, D6
- **Lluvia por paso desde la fracción acumulada Q16** (`IRainSource`, función pura); suma exacta; pesos `hietograma_pesos` (`hyetograph_weights`) en `data/` — fuente: A-0023 D7

**Avisos (simulación)**
- **Identidad, F2, escalada, registro de vivos e inundaciones en `Simulation`, con hash y guardado** — fuente: A-0022 D1, D7
- **Emitir = anotar en el búfer del paso con `IAlertSink`**; orden total fase → proceso → partición → llamada; solo hechos ocurridos — fuente: A-0022 D2
- **`avisos.resolver` (fase 6) único escritor de vivos**; `avisos.inundaciones` y `avisos.reinicio_estacion` (diferidos), del registro de inundaciones — fuente: A-0022
- **El registro de inundaciones se indexa por sitio y paso; el aviso de cada inundación lo enlaza la fase 6** (los procesos diferidos no asignan `AlertId`) — fuente: A-0022 D5; decisión del usuario, 2026-12-03
- **Lista e historial de avisos se guardan en `presentacion`**, fuera del hash; la sección de estado `avisos` lleva vivos, huellas e inundaciones — fuente: A-0022 D6, D7 y nota de A-0012; decisión del usuario, 2026-12-03
- **F2 en pasos enteros; tablas ordenadas; entidades por id y contenido por ordinal** — fuente: A-0022 D2, D3
- **Inundaciones incrementales** a partir de los sitios que entran y salen (los publica hidrología) — fuente: A-0022 D5
- **La etiqueta de zona de un sitio es `ZoneOf`; la vecindad de sitios es la geométrica de 8**, sin mirar muros ni transitabilidad, recorrida en orden de índice de sitio — fuente: A-0022 D4, D5 y nota 2026-12-07, A-0014 D5
- **Catálogo en `data/avisos/`** (`data/ui/alerts/`); un crítico sin señal en el mundo no valida; procesos `avisos.resolver`, `avisos.inundaciones` y `avisos.reinicio_estacion` = `alerts.resolve`, `alerts.floods` y `alerts.season_reset`; parámetros `histeresis_resolucion_dias` y `pasos_por_dia` = `resolution_hysteresis_days` y `steps_per_day` — fuente: A-0022 D1, D9 y nota 2026-12-06

**Rutas (`Simulation.Routing`)**
- **`ZoneOf` antes de cualquier búsqueda o consulta de coste** — fuente: A-0014, A-0028
- **Coste de paso entero, en ms; `tobler_inv` con `DetMath.Exp`; cota inferior pura a partir de datos y nunca por encima del coste** — fuente: A-0014
- **`tobler_inv` es una tabla derivada en memoria de 2.001 entradas** (pendiente en ‰, de −1000 a 1000), construida al cargar con `DetMath.Exp`; nunca una curva en `data/` — fuente: A-0014 D2, A-0004 (nota 2026-12-07)
- **La diagonal junto a una celda ocupada sin muro se permite** en las primitivas del paso (no confundir con la diagonal de E2 de `GridResolve`, apagada) — fuente: A-0016 D10 y nota 2026-12-07, A-0014 D2
- **Caché, rejilla de rutas, conectividad y campos son derivados** («reconstruido = incremental»), fuera del hash y del guardado — fuente: A-0014
- **Con hash y guardado:** cola, rutas en curso, llegada, respuestas de coste, `Unreachable`, paso `p` de cada campo, `RouteGridStep` y `DailyChangeStep` — fuente: A-0014
- **`settler_transport.invalidate` va después de `roads.route_grid` y antes de quien lee campos** — fuente: A-0014
- **El lote va en tres fases:** secuencial, paralela por bloques fijos y secuencial; desempate del A* del grafo de regiones por celda semilla — fuente: A-0014
- **Cualquier byte que cambie en la rejilla de rutas vacía la caché y reinicia los campos de la ventana; los campos se construyen desde una copia inmutable de la ventana** (8 B por celda) en búferes reutilizados — fuente: A-0014
- **`routes_max_per_step`, `flow_field_radius`, `flow_field_delay_steps` (270) y `route_corridor_dilation` (2) en `data/`** — fuente: A-0014
- **`flow_field_worker_threads` (2) es configuración del anfitrión, no de `data/`**: no cambia ningún resultado — fuente: A-0014 (nota 2026-12-07, M2), A-0002 D6
- **Campos de flujo solo de destino compartido** (2 hilos de fondo y retraso de 270 pasos, R8): **nunca un campo local por casa** — fuente: A-0014 (nota 2026-12-07, R25)
- **La copia de las ventanas de los campos usa búferes reutilizados y se reparte en varios pasos**, de forma determinista — fuente: A-0014 (nota 2026-12-07, R27), A-0014 D11
- **Clave total de la cola de rutas:** (paso de entrada, clase de petición —ruta = 0, coste = 1—, ordinal del tipo de solicitante, id, etiqueta); afecta al hash, y la primera historia de la cola lo prueba con un colono que tiene las dos a la vez — fuente: A-0014 (nota 2026-12-07, H3), A-0028 (nota 2026-12-07)
- **Los campos se construyen en hilos de fondo que trabajan entre pasos**, sobre la copia inmutable; si uno no ha terminado en su paso fijo, la simulación espera (se pierde tiempo real, no pasos; no cuenta en el p99) — fuente: A-0002 (nota 2026-12-07), A-0014 D8, D11

**Consulta de coste y llegada (trabajo, necesidades, logística y ocio)**
- **El coste se pide por comando** (`settler_transport.request_path_cost`) **y la respuesta se copia en el mismo paso; las comparaciones hechas son estado** — fuente: A-0028, A-0014
- **La selección por cota da lo mismo que la completa cuando no caduca** — fuente: A-0028
- **`path_cost_requests_per_round` (4), `path_cost_rounds_max` (3) y `path_cost_requests_per_step_max` en `data/`** — fuente: A-0028
- **El trabajo usa la llegada que publica el transporte**; los puestos de acarreo y los desplazamientos dentro del puesto se resuelven en la historia de asignación, sin cambiar D1 — fuente: A-0028 y nota 2026-12-07 (R19)

### Prohibido
- **Nunca otra rejilla del agua (8 m, refinado, red 1D) ni obstáculos como muro infinito** — fuente: A-0001, A-0008
- **Nunca deducir que hay canal del ancho efectivo; nunca calcular el largo de cara por celda, primitiva o largo mínimo; nunca encender la diagonal de E2** — fuente: A-0020
- **Nunca sumar extracciones por celda antes del núcleo ni recortarlas por trozo; nunca guardar agua en la celda de muro de un conducto ni cambiar su cota** — fuente: A-0020
- **Nunca usar un resumen distinto de k − R; nunca despacho indirecto; nunca leer el estado de trabajo del solver** — fuente: A-0001
- **Nunca que el reparto en fotogramas cambie núcleos o argumentos; nunca la tormenta entera en un paso con α > 0,7** — fuente: A-0001
- **Nunca guardar una altura en `float` o `double`; nunca exponer los arreglos de la rejilla con escritura; nunca modificar la base de la columna; nunca `Dictionary` o `GetHashCode` en caminos que afecten al resultado** — fuente: A-0008
- **Nunca reintentos ni errores al generar** (lo imposible lo rechaza la validación), **ni trascendentes en comparaciones, ni generador con estado o estático** — fuente: A-0009
- **Nunca drenaje FIFO tipo Barnes ni rotura sin protección** (descartados por medida) — fuente: A-0009
- **Nunca `float` en la humedad, tampoco en GPU; nunca descartar un resto; nunca otra foto de H ni lectura bloqueante de H en el cierre; nunca W leída del solver; nunca acuífero en `double`** — fuente: A-0013
- **Nunca subir `subpasos_por_dia_natural` para ganar precisión** (el error crece) **ni humedad como bloque de medianoche o en CPU** — fuente: A-0013
- **Nunca microclima por celda de 2 m ni interpolado en la simulación; nunca repartir la foto entre pasos; nadie lee la capa de relieve** — fuente: A-0023
- **Nunca lluvia como lámina × fracción en `double`; nunca entregar una tormenta de otro día; clima nunca escribe la entrada del agua** — fuente: A-0023
- **Nunca publicar previsiones ni márgenes en un aviso; un emisor nunca lee ni escribe el registro; nada que decida aparición o fin depende de reloj real, velocidad, opciones o `Presentation`** — fuente: A-0022
- **Nunca recalcular todas las inundaciones en cada evaluación ni resolver una publicación al emitirla** — fuente: A-0022
- **Nunca un resultado que dependa de un acierto de caché o del momento de un hilo; nunca el hilo de campos lee la rejilla viva** — fuente: A-0014
- **Nunca una búsqueda síncrona pedida por otro sistema, ni que otro escriba la cola, la llegada o las respuestas; nunca búsquedas reanudables ni reutilizar subcaminos; nunca recorrer `Dictionary`/`HashSet`; nunca dar un paso sin comprobar que se puede pasar** — fuente: A-0014
- **Nunca una petición de coste por pareja, escribir en colonos o transporte, buscar dentro de `work.assign`, `needs.step` o `logistics.trips`, recalcular o tolerar el coste, ni comprobar la llegada por posición cada paso** — fuente: A-0028

### Límites de rendimiento
- **Agua:** 4 ms de GPU por fotograma a 60 fps; 10 ms repartiendo una tormenta (en `data/`). **El presupuesto escala con el fps objetivo** y se acepta que el agua vaya más lenta en equipos débiles; cuánto, en la primera historia de agua, con una tabla de velocidad por escalón de GPU — fuente: A-0001 D14 y nota 2026-12-07, A-0017 (nota 2026-12-07, R16)
- **Humedad:** ≤ 2,5 ms de GPU por subpaso a 4 km, dentro del presupuesto del agua — fuente: A-0013
- **Canales (sobrecoste del paso del agua, 4 km, GPU y gemela):** ≤ 5 % sin acequias y con 200; **≤ 10 % con 2.000** (cumple con TFx, +2,9 % en GPU, S-7d, una máquina); `apply_sources` ≤ 0,15 ms con 10.000 entradas — fuente: A-0020 D3
- **Memoria densa de la rejilla del terreno en CPU:** ≤ 128 MB (4 km) y ≤ 512 MB (8 km); el tope es solo de la rejilla — fuente: A-0008 D9 y nota 2026-12-03
- **Memoria del microclima:** presupuesto propio ≤ 40 MB con celda de 8 m; se mide en su primera historia y se revisa si se valora la celda de 4 o 2 m — fuente: A-0008 (nota 2026-12-03), A-0023
- **Hash de la rejilla:** objetivo ≤ 10 / 20 ms — fuente: A-0008 D11
- **Generación 4 km:** 60 s en total (5 generación, 5 vista, 50 asentamiento); pico ≤ 512 MB; hueco de cancelación ≤ 500 ms — fuente: A-0009 D12, D13
- **Microclima 4 km:** foto ≤ 6 ms en paralelo y ≤ 15 ms en un hilo (≤ 20 ms a 8 km, provisional); publicación ≤ 0,1 ms — fuente: A-0023 D5
- **Avisos (provisional):** `avisos.resolver` ≤ 0,005 ms vacío y ≤ 0,1 ms con 100 publicaciones; inundaciones ≤ 5 ms con 10⁵ sitios; etiquetas ≤ 8 MB a 4 km — fuente: A-0022
- **Reparto del paso normal (provisional y reabierto en rutas):** rutas p99 ≤ 3 ms, índices y asignación ≤ 0,5 ms, resto 0,5 ms. **El criterio 4 de A-0014 queda en «tope propio provisional», no cumplido en sentido estricto** (SP-6d: p99 37–40 ms). Índices y asignación están medidos solo en parte: se repite con los procesos reales — fuente: A-0014, A-0015, decisiones R11 y R34; notas 2026-12-07 de A-0002, A-0014 y A-0015
- **Topes de frontera por tipo de búsqueda (provisionales):** comedor de las 13:00 con crecida 200 ms, tráfico de la crecida 60, camino terminado 80, porteadores 20; en `data/` (`route_boundary_step_budget_ms`), nunca en código. Son un presupuesto que se comprueba al medir: no cortan ni aplazan búsquedas. Definitivos, cuando haya hardware objetivo — fuente: A-0014 (nota 2026-12-07, R31 y R34)
- **Rutas:** espera en la cola ≤ 10 pasos; exceso sobre el óptimo con mediana ≤ 5 % y máximo ≤ 25 % (la clase de 5 km, sin medir con dilatación 2) — fuente: A-0014 y nota 2026-12-07; decisiones R2 y R12
- **Memoria de rutas:** criterio ≤ 256 MB a 8 km, **ni cumplido ni comprobado** (la revisión suma ≈ 326–350 MB con 4 hilos); se limita a mapas de 4 km hasta medirla a 8 km, o se sube el tope con una nota — fuente: A-0014 (nota 2026-12-07, H9, R20)
- **Pasos de frontera:** cambio de día ≤ 25 ms (con búferes reutilizados y copias repartidas, R27; sin medir así); índices de turno y franja ≤ 5 ms; inundación general ≤ 200 ms a 4 km, una vez por lectura de la lámina. Con la salida desfasada, **la ventana entera de desfase (15 pasos) del turno es de frontera** (el ocio no se desfasa), con tope de 5 ms de índices. **Mods: 0,1 ms** dentro del 0,5 «resto» del reparto de 4 ms — fuente: A-0014, A-0015 y A-0002 (notas 2026-12-07); decisiones R9, R23, R27 y R33

---

## TheGrass.Simulation — Funcionalidad
Terraformación, caminos, procesos, obras hidráulicas, riego, cultivos, ocio, inicio y fin. Valen además todas las reglas de la Base y del Núcleo.

### Obligatorio
- **Los caminos van por encima de la terraformación:** le encargan sus obras, y ella no los conoce; lo que está en Núcleo y necesita algo de los caminos lo recibe por una interfaz definida abajo, nunca por una referencia a `Simulation.Roads` — fuente: `capas.md` (decisión del usuario, 2027-01-01)
- **Los planos de terraformación y obras hidráulicas usan su evaluador puro compartido** — fuente: A-0016 D8
- **Ocio, elección cercana:** el ocio general de un adulto se elige entre los **4** puntos de paseo más cercanos a donde está al empezar el paseo (`leisure_nearest_candidates`; el radio es solo un tope), no alrededor de su casa; el ocio laboral y el de los niños, alrededor de su ancla; cada tramo pide su ruta a la cola, con tope de distancia y `leisure_retries_max` reintentos. **El ocio no tiene salida desfasada** (`leisure_stagger_steps`, retirado). Valores en `data/` — fuente: `colonos/ocio` reglas 8 y 10, A-0014 (nota 2026-12-07, R25, R32 y R33)
- **El comando de acequias lleva trazo canónico, tipo, pendiente, soleras fijadas y lista de caras; el manejador resuelve el trazo con la misma función y rechaza si no coincide**; el largo por cara no viaja — fuente: A-0020 D2, A-0016 (nota 2026-12-03)
- **Estado de una acequia:** trazo, tipo, pendiente, soleras fijadas y obra de sus tramos; la cadena de caras es derivada, con test «reconstruido = incremental», y si al cargar no cuadra con la tabla de caras el guardado es corrupto; un trazo se reparte entero y solo un cambio de tipo lo parte — fuente: A-0020 D2, A-0012 (nota 2026-12-03)
- **Radio mínimo, pérdida y altura del conducto y aperturas, por tipo en `data/`** (dos tipos: `earth` y uno de piedra); el ancho y el hondo no son del tipo (`radio_curva_min_acequia_m` = `min_ditch_curve_radius_m` = 2, rango 2–50) — fuente: A-0020 D2, D5, D10 y notas 2026-12-29 y 2026-12-31
- **Pozos fuera del solver** (acuífero en CPU, cierre del día); shaduf = traslado; riego y colonos extraen con entradas corrientes — fuente: A-0020 D7, D8
- **El cálculo del plano de terreno es incremental por tramo y da lo mismo que el completo** — fuente: A-0016 D9
- **Planos de acequias y zonas: un comando atómico; edificios: lote de comandos independientes** — fuente: A-0003 D6
- **Riego decide con la vista de humedad** (foto de H + aportes dispersos) — fuente: A-0013 D8
- **Cultivos leen en el cierre la H y la celda de microclima de ese día** — fuente: A-0013 D2, A-0023 D1
- **Las capas diarias propias de un sistema usan la forma y el trozo de la rejilla** (cultivos: clave natural por celda) — fuente: A-0006 D4, A-0008 D8

### Prohibido
- **Nunca transacciones entre comandos ni un plano de edificios como comando atómico** — fuente: A-0003
- **Nunca un validador ligero aparte de la regla real**, porque el jugador vería planos válidos que luego se rechazan — fuente: A-0016 D8

### Límites de rendimiento
- Sin presupuesto aprobado propio de esta capa (comparte los de la Base).

---

## TheGrass.Content

### Obligatorio
- **Es el único que lee `data/`**; entrega a `Simulation` un `ContentSet` tipado e inmutable — fuente: A-0007
- **JSONC con un JSON Schema por archivo, `$schema` y `version_esquema` (`schema_version`)** — fuente: A-0007 y nota 2026-12-06
- **Validar al arrancar en tres pasos** (esquema, referencias, cruzadas en orden topológico), con todos los errores de un archivo en una pasada: `archivo:línea [clave] motivo` — fuente: A-0007
- **Migrar en memoria, sin reescribir archivos** — fuente: A-0007
- **Capas base y mods con `anadir`, `sustituir` y `parchear` (`add`, `replace`, `patch`; RFC 7396)**, en el orden de carga efectivo; se revalida el resultado y cada entrada guarda su origen; `anadir_a` y `quitar_de` (`add_to`, `remove_from`; listas de escalares), en el vertical slice — fuente: A-0007 y nota 2026-12-03, A-0021 D5, D12
- **Cargador de mods (`Content.Mods`, vertical slice):** `mods/<id>/mod.jsonc` validado, versiones y orden de carga (ciclos y dependencias), huella, y la instancia `IMod` entregada al anfitrión — fuente: A-0021 D2, D4, D5, D9
- **Inspeccionar el ensamblado sin ejecutarlo:** referencias a Godot u otro `TheGrass.*`, destino distinto de `net8.0` o `ModApi` más nuevo bloquean; reloj, azar, hilos y `float` propios solo avisan — fuente: A-0021 D3
- **Un `AssemblyLoadContext` coleccionable por mod**, cuyo `Load` devuelve el `ModApi` del anfitrión; descarga al volver al menú o cambiar de conjunto — fuente: A-0021 D3
- **Cada campo numérico declara `x-clase` (`x-class`); `_mundo` (`_world`) si y solo si es `mundo` (`world`); cada parámetro tiene un solo dueño (`x-duena`, `x-owner`) y se cita por clave (`x-cita`, `x-cites`)** — fuente: A-0007 y nota 2026-12-06
- **Mensajes de error propios en inglés**, con `archivo:línea [clave] motivo` y el texto técnico entre paréntesis; comillas simples `'…'` — fuente: A-0026 R8, A-0007 (nota 2026-12-06)
- **Manifiesto de mod en inglés** (`name`, `author`, `description`, `requires`, `min_version`, `assembly`; sin cambio: `id`, `version`, `modapi_min`, `modapi_max_excl`, `pck`) — hoy los nombres españoles de A-0021 D4 — fuente: A-0021 (nota 2026-12-06), A-0026 R4
- **Escritura atómica de guardados (`src/Content/Saves/`, carpeta autorizada):** `AtomicFileWrite` (`Begin`, `Stream`, `Commit`, `Dispose`) con temporal único `<archivo>.tgsave.<token>.tmp` en la carpeta del destino, abierto en modo «crear nuevo» y sin compartir; `Commit` = `Flush(flushToDisk: true)`, cerrar y `File.Move(temporal, destino, overwrite)` con `overwrite` solo al sustituir a propósito; sin `Commit` correcto cierra y borra **solo su propio temporal** y propaga la excepción original sin traducirla; sin reintento automático — fuente: A-0025 D3
- **`SaveFiles`:** `NewFileName` saneado igual en todos los sistemas (NFC; `< > : " / \ | ? *` y control → `_`; sin espacios, puntos o espacios finales ni puntos iniciales; reservados de Windows con prefijo `_`; tope en bytes UTF-8 sin partir un carácter; `game` si queda vacío; colisión sin distinguir mayúsculas con ` (2)`, ` (3)`…); guardar sobre uno existente reutiliza su ruta; crear uno nuevo nunca pisa un archivo; `IsSaveFile` acepta solo nombres que **terminan** en `.tgsave` (comparación en el código, no solo con el patrón del sistema); `DeleteOrphanTemporaries` solo en la carpeta dada, sin subcarpetas y con el patrón exacto, y un fallo al borrar se ignora; extensión, topes y sustitutos son constantes técnicas con comentario — fuente: A-0025 D2, D4
- **Lector de PO (`src/Content/Locale/`, carpeta autorizada):** lector propio del subconjunto de A-0027 D3 (cabecera con `Language` igual a la carpeta y `charset=UTF-8`; `msgid` = clave; `#, fuzzy` o `msgstr` vacío = sin traducir) que valida **solo la forma** (sintaxis, cabecera, construcciones prohibidas, forma de clave, clave repetida en un origen), con errores en inglés, archivo, línea y clave; funde las capas por (idioma, clave) en el orden efectivo de carga (el juego base primero, gana el último; una entrada sin traducir no sustituye); entrega por idioma entradas (`PoEntry`: clave, texto, origen, archivo, línea) en tipos de la BCL; no interpreta ICU ni compone — fuente: A-0027 D3, D7, D8, D9
- **Los `.po` de un mod entran en su huella** (están bajo `data/**`); un mod de solo textos es un mod y se registra en el guardado — fuente: A-0027 D8 (N9), A-0021 D9
- **Un error de forma en un mod marca el mod con error; en el juego base bloquea el arranque**; una traducción que falta nunca es error al arrancar — fuente: A-0027 D9 (N8)
- **Carpetas de datos nuevas con nombres de A-0026:** `data/<system>/<subsystem>/<subsystem>.jsonc` en kebab-case inglés (`data/game/time/time.jsonc`; hoy `data/partida/tiempo/tiempo.jsonc`); carga y validación en 2 s para el juego base y 500 ms por mod, también con los idiomas (sin medir) — fuente: A-0026 convención 8, A-0027 («Rendimiento»)
- **Cantidades y fracciones convertidas desde el texto** sin pasar por `double`; si no son múltiplo de la unidad mínima, la carga falla — fuente: A-0004 D4
- **Una única función carga y valida `data/`** con todos los bindings y validadores del juego base (`BaseGameContent`, orientativo) — fuente: A-0029 D1
- **Las franjas del día son un archivo de `data/` junto a `time.jsonc`;** la regla «sueño y trabajo del horario por defecto caen en límites de franja» es un validador cruzado del archivo de franjas, que lee el de necesidades y nunca al revés — fuente: A-0029 D8, A-0007

### Prohibido
- **Nunca lógica ni expresiones en `data/`; nunca hash sobre el texto de los archivos** — fuente: A-0007
- **Nunca TOML ni validación solo con la BCL** (no valida esquemas y para en el primer error) — fuente: A-0007
- **Nunca `Assembly.LoadFile` ni `LoadFrom` para un mod** (fallan en Godot); **nunca Godot ni `.pck` en el cargador** — fuente: A-0021
- **Nunca borrar o mover el destino antes del renombrado ni borrar un guardado para hacer sitio; nunca que el barrido borre algo fuera del patrón exacto del temporal ni entre en subcarpetas; nunca leer un nombre de archivo como nombre visible, tipo o partida; nunca borrar el temporal ajeno de otra instancia** — fuente: A-0025 D2–D4, pautas
- **Nunca interpretar patrones ICU, componer frases ni referenciar la librería ICU, `Presentation` o Godot en el lector de PO**; nunca admitir `msgid_plural`, `msgstr[n]`, `msgctxt` ni `.mo` (error de forma) — fuente: A-0027 D3, D7
- **Nunca traducir un error técnico** — fuente: A-0026 R8, A-0027 D1
- **Nunca un identificador, clave o comentario en español en `src/Content` ni en `data/`, ** (tras la migración de 2026-12-06 no queda ninguna excepción; lo vigila `SpanishRemnantsTests`) — fuente: A-0026

### Límites de rendimiento
- **Carga:** ver «Datos» en la Base; los idiomas se cargan y validan dentro del mismo presupuesto (sin medir) — fuente: A-0007, A-0027
- **Guardado a disco:** el volcado entra en la parada del modo congelado (~0,5 s a 4 km aceptada); sin medir, a medir con 135 y 460 MB — fuente: A-0025

---

## TheGrass.ModApi (API pública con versión)
Frontera de los mods y casa de los tipos numéricos exactos (A-0021). `0.x` hasta el cargador; `1.0.0` con él.

### Obligatorio
- **Solo BCL** — fuente: `capas.md`, `CLAUDE.md`, A-0021
- **Aloja `TheGrass.ModApi.Numerics`** (cantidades, `Ratio`, `RationalAccumulator`, `DetMath`, `Distributions`): una sola implementación, la que usa `Simulation` — fuente: A-0021 D1, A-0004 (nota 2026-12-03)
- **Versión semántica en `ModApiInfo.Version` y lista dorada de la superficie pública**; todo cambio actualiza ambas; interfaces que implementa el mod, congeladas dentro de un MAYOR — fuente: A-0021 D6
- **Servicios válidos solo durante una llamada del anfitrión**; lectores que devuelven valores e IDs en orden estable; contenido por ID de texto, entidades por `long` — fuente: A-0021 D7
- **Un mod solo emite comandos (origen Mod, emisor = su ID)** por fachadas tipadas; los de una llamada se retienen hasta que termina bien — fuente: A-0003 D10, A-0021 D7, D8
- **Primera versión:** anuncios (también el de paso), tiempo, comandos de edificios y de obras, resultado de los comandos propios, azar (`IModRandom`, prefijo `mod:<id>/` puesto por el juego) y avisos de tipos propios; los lectores entran con la historia de su sistema — fuente: A-0021 D7, A-0005
- **Contenido solo por datos** (tipos de edificio, aviso, capas y columnas sobre lo publicado, cultivos, procesos, ocio, necesidades, sustratos, opciones y teclas) — fuente: A-0021 D7, A-0022 D9
- **Estado de mod por `IModSaveHook`** (sección `mod:<id>`, dentro del hash; con el cargador) — fuente: A-0021 D9, A-0012 D12
- **`paso_mundo_s` y `pasos_por_s_max`, solo lectura** — fuente: A-0002
- **Mismas prohibiciones numéricas y de azar que `Simulation`** — fuente: A-0004, A-0005
- **Nombres de la superficie pública en inglés británico** (también operaciones de mod y manifiesto, `mod_failure`); la lista dorada pasa de `modapi-superficie.txt` a `modapi-surface.txt` sin cambiar la superficie — fuente: A-0026 R4, «Interfaces»
- **Los mods de código publican avisos con tipo y parámetros y traen sus textos como PO** (`data/locale/<lang>/` del mod); sin API de texto en el MVP; el mod puede traducir `mods.<id>.name` y `mods.<id>.description` — fuente: A-0027 D8 (T10)

### Prohibido
- **Nunca referenciar Godot, `Simulation`, `Content`, `Presentation` ni `Game`; nunca duplicar los tipos numéricos en `Simulation`** — fuente: A-0011, A-0021
- **Nunca exponer manejadores, interfaces de escritura, el solver, tablas, colecciones vivas, la rejilla interna, tipos de `Simulation`, el entero de carga, la semilla, los ajustes del jugador ni el guardado de otros** — fuente: A-0001, A-0003, A-0005, A-0006, A-0008, A-0021
- **Nunca `float`** (sin exenciones aquí) — fuente: A-0004
- **Nunca texto traducible, claves de idioma, la librería ICU, rutas ni nombres de archivo en `ModApi`** — fuente: A-0027 pautas, A-0025 pautas
- **Nunca un identificador en español en la superficie nueva** — fuente: A-0026
- **Nunca JsonSchema.Net ni otro paquete externo** — fuente: A-0007
- **Nunca procesos de mod en las fases 2 y 3 ni comportamiento de mod dentro de cultivos, procesos u ocio**; tipos de comando propios y publicadores de código, aplazados — fuente: A-0002, A-0021 D7

### Límites de rendimiento
- Sin presupuesto de tiempo por llamada: corta el presupuesto de operaciones (Base) — fuente: A-0021 D8

---

## TheGrass.Presentation
C# sin Godot, probado en `tests/Presentation.Tests`.

### Obligatorio
- **Toda la lógica de interfaz vive aquí:** herramientas, cámara y gestos, curva de luz y destellos, capas, panel y lista, lista de avisos, opciones, pantallas — fuente: A-0011
- **Tiempo (`IRealTimeSource`) y entrada inyectados; tipos `System.Numerics`; datos de presentación tipados que entrega `Game`** — fuente: A-0011
- **Lee solo `ISimulationView` y la réplica; ordena solo por el buzón del jugador, un lote por gesto** — fuente: A-0011, A-0003 D8
- **El planificador de pasos (reloj inyectado) autoriza, pausa y reescala el tramo en curso**; `paso_real_max_s` (`max_real_step_s`) solo se valida a ≥ 1x — fuente: A-0002 D8, D9
- **La réplica aplica todas las publicaciones en orden y es igual a la de una publicación completa; se devuelve cada búfer en cuanto sobra** — fuente: A-0010 D2, D4
- **Interpolación en funciones puras**, sobre la ruta publicada — fuente: A-0010 D7
- **Panel y lista de la misma publicación, texto como mucho a `refresco_panel_hz` (`panel_refresh_hz`); el cursor da el valor publicado, del mismo paso que el relleno** — fuente: A-0010 D5, D6
- **Capas Profundidad y Flujo y su cursor salen de la misma lámina**, pedida como mucho a `capa_agua_refresco_hz` (`water_layer_refresh_hz`) — fuente: A-0010 D9
- **El punto resuelto se cuantiza a `Mm2` una sola vez; el fantasma se calcula en el hilo principal con `Simulation.Geometry`, incremental** — fuente: A-0016 D2, D6
- **La vista previa corre en su hilo (`IPreviewExecutor`, con versión en línea) sobre una `WorldCapture`**: una en vuelo y una pendiente; el resultado se recoge en `OnFrame` — fuente: A-0016 D7, A-0011 (nota)
- **El corte y la triangulación del plano ya colocado van en ese mismo y único hilo de trabajo**; solo el tramo fantasma es síncrono en el principal — fuente: A-0016 D6, D7 y nota 2026-12-20
- **Las fichas de un sitio consultan funciones puras de cada dueño**, sobre la captura y en el hilo de trabajo; el resultado se recoge en `OnFrame` — fuente: A-0016 (nota 2026-12-14, D117)
- **Al confirmar se consulta la publicación más reciente**; si cambia lo estructural, no se envía — fuente: A-0016 D7
- **Guías, imán y su ancla son de aquí**; el comando lleva ids y milímetros — fuente: A-0016 D10
- **Lista, historial (con su tope), nuevo/visitado/descartado y F1 de avisos, a partir de los sucesos; se guardan en la sección `presentacion`** — fuente: A-0022 D6
- **Recorte y normalización NFC de la semilla**, compartidos con SimCli — fuente: A-0009 D7

**Terreno, instancias, luz y clima (la lógica, aquí; `Game` solo la aplica)**
- **Las alturas salen de `TerrainHeightSampler`; lo visible se construye solo desde `ViewMirror`, publicaciones inmutables e `IPresentationView`** — fuente: A-0017
- **Los campos por teselas de excavaciones y acequias** se sacan de la forma y el trazo publicados; en lo excavado, lo que se apoya en el suelo lee la altura de la forma — fuente: A-0017 (notas 2026-12-28, 2026-12-29 y 2027-01-01)
- **Las listas de instancias se arman aquí; la variación sale del hash del id; reconstruir un bloque da lo mismo que construirlo entero; el cursor y el relleno salen del mismo `LayerRaster`** — fuente: A-0018
- **Posición interpolada, clip y fase del colono, y contorno de la isla desde la huella publicada, se deciden aquí** — fuente: A-0018
- **`LightCycleModel` con TDD y reloj inyectado; el filtro y el seguidor se congelan fuera de la partida en marcha** — fuente: A-0019
- **Solo `DegradationPolicy` calcula el nivel de degradación (escalera de nueve peldaños), con histéresis y umbrales que salen del fps objetivo; decide con el tiempo del fotograma entero que mide `Game`, nunca con la API del viewport** — fuente: A-0019 D6 y nota 2026-12-07 (R22)
- **`IPresentationView` lleva** los planos de recorte (`ClipPlanes`) y las marcas por celda de `ToolPreview`; las instancias por bloque sucio (`BlockInstances`), los colonos por fotograma (`SettlerInstances`), los rangos por lote, los iconos agrupados (`IconRecord`), las etiquetas del mundo, la textura de índice (zonas e islas) y el `LayerRaster`; y `LightState`, `ShadowPlan`, `WeatherView` (con `MotionScale`) y el nivel de degradación. **`IPresentationInput` lleva el tiempo de fotograma que mide `Game`** — fuente: A-0011 (nota 2026-12-07), A-0019 (nota R22)
- **Clima del día, con versión estática para reducir movimiento** — fuente: A-0019
- **El objetivo de fotogramas es una opción del jugador, 30 o 60** (sección «Gráficos», MVP), con un valor inicial medido unos segundos en el primer arranque, 60 si no se puede medir; «Restablecer» vuelve al detectado — fuente: A-0019 (nota 2026-12-07, R18), `partida/opciones-y-mods` regla 28 (R24)

**Textos (`src/Presentation/Text/`, carpeta autorizada; A-0027)**
- **Compone toda frase** con `ITextCatalogue` (`SelectLanguage`, `Text`, `Format`, `StaticTexts`): recibe de `Game` entradas `TextEntry` (el mapeo desde `PoEntry` es de `Game`), es el único ensamblado que referencia MessageFormat y no lee archivos — fuente: A-0027 D7, «Interfaces»
- **Respaldo por clave:** idioma activo → `language.fallback` (sin ciclos) → `en`; `en` completo; clave que falta también en `en`: `[[clave]]` y un diagnóstico, nunca texto vacío ni excepción; parámetro que falta en ejecución: `[[clave]]` y diagnóstico — fuente: A-0027 D3, D9
- **Cultura explícita por idioma:** un `CultureInfo` propio para la regla de plural, con el formato de número de la cultura invariante y los separadores de `language.po`; **el código de carpeta se normaliza a BCP 47 antes de crearlo (`pt_BR` → `pt-BR`), porque `CultureInfo.GetCultureInfo("pt_BR")` no lanza pero devuelve en silencio otra cultura, y un test lo cubre** (Godot sí usa `pt_BR`; A-0027, nota 2026-12-06); el número que elige la categoría de plural se pasa ya redondeado a los decimales que se enseñan, como `int` o `decimal`; unidades SI sin traducir; «piezas», «días»… son claves con plural — fuente: A-0027 D4
- **Construcciones ICU admitidas solo:** `{x}`, `{x, number}`, `{x, plural, …}` (con `=N` entero) y `{x, select, …}`, con `other` obligatorio; todo lo demás (`date`, `time`, `currency`, `selectordinal`, `offset`) y **`#` son error**; parámetros con nombre en `[a-z0-9_]` — fuente: A-0027 D4
- **Género y sexo:** por cada parámetro que es referencia a contenido entrega `X_gender` (`other` si el nombre no tiene género); por cada colono, `X_sex` con `female`, `male` u `other` (`other` solo sin dato); los sufijos `_gender` y `_sex` quedan reservados; un `.name` puede ser un patrón plural al que se pasa `count` — fuente: A-0027 D5
- **Valida al arrancar el significado:** metadatos (`language.name`, respaldo, separadores, `language.genders`, `language.plural_categories`), cada `msgstr` recorrido entero incluidas las ramas anidadas, huecos (parámetros de una traducción ⊆ los de `en` más `X_gender` y `X_sex`), plurales (categorías CLDR declaradas, `other`; `en` y `es`: `one other`), géneros y sexo, y `en` con `name` en toda entrada de contenido; en el juego base, un error bloquea el arranque; en un mod, descarta solo esa entrada y queda en el diagnóstico — fuente: A-0027 D9
- **Un mod nunca impide arrancar al juego base:** la referencia de huecos es el `en` del juego base (se descarta el `en` de un mod que pierde uno; una traducción puede omitirlos) y se usa el texto anterior; los metadatos de idioma erróneos o incompatibles de un mod se descartan y quedan los del juego base o el último válido anterior; en un idioma del juego un mod solo **añade** géneros o categorías de plural (nunca los quita ni da géneros a un idioma sin ellos) — fuente: A-0027 (nota 2026-12-08)
- **Compone una vez por idioma los textos estáticos** (sin parámetros, con su respaldo resuelto) y los modelos de vista con parámetros; **al cambiar de idioma** cambia de catálogo y recompone sus modelos de vista y el historial de avisos, sin reiniciar — fuente: A-0027 D3, D6, D10
- **Un mod que cambia un nombre sin redeclarar su `.gender` hereda el anterior** y se anota un diagnóstico — fuente: A-0027 D8 (N7)

### Prohibido
- **Nunca Godot, ni sus tipos; nunca `Content` ni JsonSchema.Net** — fuente: A-0011, A-0007
- **Nunca un literal visible en código de `Presentation`; nunca una frase por concatenación de trozos traducidos; nunca `msgid_plural`, `msgctxt` ni `#`; nunca la cultura actual ni la de la máquina con la librería ICU; nunca traducir un error técnico ni un ID, ni mostrar un ID como texto** — fuente: A-0027 pautas, A-0026 pautas
- **Nunca una clave de texto que no sea constante conocida o derivada de un ID** (el test de código lo comprueba) — fuente: A-0027 («Tests», 4)
- **Nunca un espacio de nombres, carpeta o tipo `Game` en `Presentation`** — fuente: A-0026 (Q1)
- **Nunca escribir en la simulación, tocar la cola, leer fuera de la vista ni tomar cerrojos de la simulación** — fuente: A-0011, A-0003, A-0016
- **Nunca `DateTime`, `Stopwatch` ni `Random` global** — fuente: A-0011
- **Nunca retener un span, array o publicación tras `Release`; nunca interpolar a través de una fusión o un salto** — fuente: A-0010
- **Nunca devolver a la simulación un valor calculado en `float`; nunca píxeles, `double` o muestras sin ajustar en un comando** — fuente: A-0010, A-0016
- **Nunca reimplementar reglas de construcción, límites de unión o resolución a celdas** — fuente: A-0016
- **Nunca entregar la vista previa por retrollamada fuera del hilo principal** — fuente: A-0016
- **Nunca decidir si un aviso es nuevo ni generar comandos al visitarlo o descartarlo** — fuente: A-0022
- **Nunca valores de diseño en el código** — fuente: A-0011, `CLAUDE.md`
- **Nunca leer estructuras derivadas de la simulación, usar un generador de azar ni retener un span de una publicación** — fuente: A-0018
- **Nunca reconstruir por fotograma lo que basta con un parámetro global, ocultar una marca crítica ni degradar las marcas; nunca fallar la carga por un aspecto que falta** — fuente: A-0018
- **Nunca una segunda escalera de degradación ni degradar el tope del sol, la curva, el filtro, la noche o las marcas; nunca relámpagos ni destellos** — fuente: A-0019

### Límites de rendimiento
- **Fantasma** ≤ 2 ms p95 por fotograma; **captura** ≤ 0,5 ms; **consulta** p95 < 100 ms (provisionales) — fuente: A-0016
- **Textos:** componer solo cuando cambia un modelo de vista, nunca por paso de simulación; sin presupuesto en ms (sin medir) — fuente: A-0027 («Rendimiento»)
- **Fantasma** ≤ 1 ms de CPU p95 en el dibujo del terreno — fuente: A-0017

---

## TheGrass.WaterGpu

### Obligatorio
- **Solo `GpuWaterSolver : IWaterSolver` y sus sombreadores**; dispositivo principal, núcleo fusionado, despacho directo — fuente: A-0001 D2, D13
- **Recibe todo por la interfaz, en orden estable y en enteros** — fuente: A-0001, A-0013 D9
- **Todo cambio del núcleo, a la vez en gemela y GPU, con equivalencia** (agua: tolerancia; humedad y lo entero de las extracciones: bit a bit) — fuente: A-0001, A-0013
- **Foto de H y sumas, solo con lectura asíncrona** — fuente: A-0013 D8
- **Listas de trozos activos de capacidad fija, sin desbordar** — fuente: A-0001
- **Canales en formato TF** (marca por trozo, con el bit «extendida» de TFx, y registro de 16 B; PF de recambio), decodificación `precise`; extracciones y traslados con un hilo por celda pedida y `atomicAdd`, idénticos a la gemela — fuente: A-0020 D3, D7

### Prohibido
- **Nunca leer `data/`, calcular capas derivadas, decidir subpasos, ordenar entradas ni contener balance** — fuente: A-0001, A-0013
- **Nunca despacho indirecto, un segundo dispositivo o una biblioteca de cómputo ajena** — fuente: A-0001
- **Nunca el vertido de la lluvia pendiente como despacho aparte** — fuente: A-0013

### Límites de rendimiento
- Los del agua y la humedad (Núcleo) — fuente: A-0001 D14, A-0013

---

## TheGrass.Game — Presentación (Godot)

### Obligatorio
- **Capa fina:** traduce eventos del motor a `IPresentationInput` y `IPresentationView` a nodos, render, audio y archivos — fuente: A-0011
- **Crea el solver de GPU y lo inyecta; enlaza `Content` con `Simulation` al arrancar** — fuente: A-0001 D13, A-0007
- **Sin GPU capaz, el juego arranca, avisa y calcula el agua con la gemela en CPU**; requisito mínimo de GPU, `[PREGUNTA]` (12) — fuente: A-0001 (notas 2026-12-14, D71 y D80)
- **Todas las llamadas al solver de GPU desde el hilo principal**, atendiendo la cola del agua; el principal nunca espera bloqueado a la simulación sin atenderla — fuente: A-0002 D7
- **Toma y devuelve las publicaciones; sube trozos al render con tope por fotograma** (`terrain_upload_regions_per_frame_max` = 2 y `terrain_uploads_per_frame_max` = 32), sin descartar trozos sucios — fuente: A-0010, A-0017
- **El agua visible se dibuja desde las texturas del solver** — fuente: A-0010 D9
- **Entrega `CameraFrame` cada fotograma; el picking va contra la rejilla, no contra la física** — fuente: A-0011
- **Recorta y normaliza la semilla (por `Presentation`) y genera en una tarea de fondo** — fuente: A-0009 D7, D12
- **Sortea la semilla propuesta aquí, con una fuente de azar inyectada**, y lanza la creación en un hilo de fondo — fuente: A-0024 D3, D7
- **Mods:** resuelve `user://mods`, valida y monta cada `.pck` con `replace_files = false` bajo `res://mods/<id>/` y después del ensamblado, muestra el gestor, la confirmación de código, los diagnósticos y «mod sin respuesta» — fuente: A-0021 D2, D8, D10
- **Pone rutas y archivos del guardado y entrega un `Stream`**; `data/` va junto al ejecutable — fuente: A-0012, A-0007
- **Carpeta de usuario propia:** activa `use_custom_user_dir` con `custom_user_dir_name = "The Grass"` en `project.godot`; resuelve `user://saves/` una vez a ruta absoluta y la pasa al resto; `user://mods/` y los ajustes cuelgan de la misma carpeta — fuente: A-0025 D1, A-0021 D4
- **Escribe los guardados solo con `AtomicFileWrite`** (de `Content`), llama a `Commit` solo si el coordinador dio el guardado por correcto, **barre los temporales huérfanos al arrancar** (solo en la carpeta de guardados) y la lista toma solo lo que `IsSaveFile` acepta; decide el mensaje que se enseña ante un fallo — fuente: A-0025 D3, D4, pautas
- **Textos:** pasa las entradas de `Content` (PO) a `Presentation` mapeándolas a `TextEntry`, fija el idioma (por defecto el del sistema si existe; si no, `en`), vuelca los textos estáticos en un `Translation` por idioma creado en código (`add_message`) y cambia el idioma del motor y refresca los controles al cambiar de idioma (al recomponer un idioma activo: `RemoveTranslation` **antes** de `AddTranslation` (entre dos `Translation` del mismo idioma gana la primera añadida; sigue siendo una por idioma) y después `GetTree().Root.PropagateNotification((int)Node.NotificationTranslationChanged)`, comprobado; `SetLocale` al mismo idioma no notifica); los controles con parámetros se pintan con la traducción automática desactivada — fuente: A-0027 D3, D6, D7
- **Solo pinta:** texto de escena y de código que sea una clave de `en`; los textos con parámetros los compone `Presentation` — fuente: A-0027 D6, pautas
- **Tipografía que cubra los glifos de `es`** y los nombres propios de los colonos — fuente: A-0027 («Qué probar», D1)
- **Convierte milímetros a `float` solo al dibujar** — fuente: A-0010 (nota), A-0016 D1
- **Un sonido de aviso por paso; las marcas del mundo salen del estado de caminos, no de los avisos** — fuente: A-0022 D1, D8
- **Todo lo visible se verifica con captura revisada por el usuario** — fuente: A-0011, `game.md`
- **Todo acceso al terreno va por `ITerrainView`; solo el adaptador nombra Terrain3D**, y él crea el `Terrain3DTextureAsset` plano — fuente: A-0017
- **Subida del terreno:** escribir en la imagen de la región, marcar `Edited`, ordenar por visibilidad y un solo `UpdateMaps` por mapa; al regenerar se reconstruye entero; mm a `float` respecto de un origen local — fuente: A-0017
- **Las excavaciones y las acequias de 0,2–1 m las talla el sombreador del terreno** con campos por teselas (acequias: cuatro enteros de 16 bits cada 0,25 m); no hay malla aparte — fuente: A-0017 (notas 2026-12-28, 2026-12-29 y 2027-01-01)
- **Instancias por `RenderingServer`, en bloques de `instance_block_size_m` (128), con tope `instance_block_rebuilds_per_frame_max`;** `Game` solo sube los lotes: formato del `MultiMesh` antes que la cuenta, AABB propio y rango de visibilidad con umbrales en píxeles; la degradación solo cambia los rangos — fuente: A-0018; decisión R4
- **Marcas sin sombreado ni niebla** — fuente: A-0018
- **Aplica `LightState` tal cual; exposición fija, tono como color de la luz y sombras apagadas sin luz directa** — fuente: A-0019
- **Las marcas se dibujan después del posproceso, el agua y la lluvia; las críticas en dos pases** (si el mecanismo no vale en Godot 4.7, tonemap lineal) — fuente: A-0019; decisión R7
- **Llama a la lista del juego base y a la raíz, elige el ejecutor con hilo y no monta nada más de la simulación;** añade solo lo suyo (idioma, `.pck`, vista) — fuente: A-0029 D1

### Prohibido
- **Nunca lógica de decisión** (qué hace un gesto, qué valida una vista previa, cuántos destellos hay) — fuente: A-0011
- **Nunca el agua ni otra regla de juego en `Game`; nunca excepciones para que `Simulation` use Godot** — fuente: A-0001
- **Nunca leer la rejilla, las tablas o el estado de trabajo** — fuente: A-0008, A-0010
- **Nunca que su azar visual llegue a un comando o a la simulación** (puede proponer una semilla) — fuente: A-0005
- **Nunca un literal visible en una escena o en código de `Game`** (`text`, `tooltip_text`, `placeholder_text` y `title` no vacíos de los `.tscn` son claves de `en`); **nunca componer una frase ni concatenar trozos traducidos; nunca traducir un error ni un ID; nunca leer un PO con el cargador de Godot** (los lee `Content`) — fuente: A-0027 pautas, D7 (N3)
- **Nunca borrar, mover o sustituir un guardado fuera de `AtomicFileWrite`; nunca un nombre de archivo de guardado como nombre visible** — fuente: A-0025
- **Nunca un tipo de `src/Game` con el prefijo `Game` para algo que no sea la partida** (el prefijo `Game` se reserva a lo que se refiere a la partida, p. ej. `GameRollPurposes`, fuera de `src/Game`) — fuente: A-0026 (Q1)
- **Nunca cargar ensamblados de mod por su cuenta; nunca montar un `.pck` con rutas ajenas, scripts o librerías nativas, ni instanciar escenas de un mod; nunca devolver a la simulación el tiempo medido de un mod** — fuente: A-0021
- **Nunca física o colisión para la altura o el picking; nunca actualizar todas las regiones ni `SetHeight`/`SetColor` píxel a píxel; nunca leer la rejilla de trabajo, calcular formas o reglas ni devolver un `float` a la simulación** — fuente: A-0017
- **Nunca un nodo por planta, montón, colono o icono; nunca la F2 en un shader** — fuente: A-0018
- **Nunca mover el sol a saltos, calcular la luz en `Game` o en un shader, recalcular la radiancia del cielo cada fotograma ni dejar que el agua o la lluvia tapen las marcas** — fuente: A-0019

### Límites de rendimiento
- **Coste de la simulación en el hilo principal** ≤ 0,5 ms por fotograma — fuente: A-0002 P9
- **En tormenta**, el agua hasta 10 ms; el resto (≥ 6 ms) para render e interfaz, sin medir. Las cifras del agua escalan con el fps objetivo (Núcleo) — fuente: A-0002, A-0001 D14 y nota 2026-12-07
- **Fotogramas:** 60 fps en el equipo de referencia (portátil, provisional) y ≥ 30 fps en la GPU mínima (nivel GTX 1660); el objetivo lo elige el jugador (30 o 60) — fuente: decisiones R3, R6 y R10; A-0019 (nota 2026-12-07)
- **Terreno:** subidas ≤ 2 ms de CPU; terreno en el valle, con caminos y zanjas, ≤ 2,5 ms de GPU; VRAM ≤ 512 MB y construcción de la vista ≤ 5 s. Sin medir: 32 trozos repartidos en 2 regiones, y hasta +1,6 ms de GPU por fotograma durante una terraformación grande, fuera de la suma de D11 — fuente: A-0017 y notas 2026-12-07 y 2026-12-29
- **Instancias:** CPU del motor ≤ 1,5 ms p99. Con bloques de 128 m solo hay medianas: el p99 se mide en la primera historia de vegetación — fuente: A-0018 y nota 2026-12-07
- **Luz y clima:** sombras ≤ 2,5 ms, cielo ≤ 1 ms, clima ≤ 1 ms — fuente: A-0019

---

## tools/SimCli

### Obligatorio
- **Sin ventana: ejecutor en línea con `CpuWaterSolver`**, mismo código de paso que el juego — fuente: A-0002 D7
- **Imprime hash total (y por sistema a petición), hash de `data/` y mods cargados; admite hash en cada paso** — fuente: A-0002 D11, A-0007, `tests.md`
- **Imprime los sucesos de aviso y los contadores de rechazos de comandos de sistemas** — fuente: A-0022 D2, A-0003 D5
- **Prepara la semilla igual que `Game`** (única razón para referenciar `Presentation`) — fuente: A-0009 D7, A-0011 (nota)
- **Carga mods por `Content` con carpeta y lista ordenada por parámetro** (con el cargador) e imprime los diagnósticos de tiempo de mods; crea la partida en línea — fuente: A-0021 D2, D4, D8, A-0024 D3
- **Guarda con `AtomicFileWrite`** (de `Content`) en la ruta que recibe por parámetro; no tiene carpeta por defecto ni barre temporales; hasta que exista, la historia 015 puede escribir directamente y cambia después a `AtomicFileWrite` — fuente: A-0025 D1, D4, «Migración»
- **Opciones, salida, métricas y registros en inglés británico**, sin traducción; los errores, en inglés — fuente: A-0026 R7, R8
- **Monta con la lista del juego base y la raíz** (sin lista ni límites de franja propios) y escribe en su cabecera los sistemas ausentes; a la raíz solo le aporta adaptadores del motor — fuente: A-0029 D1, D7, D8 y nota 2026-12-14 (D91)

### Prohibido
- **Nunca Godot ni `WaterGpu`** — fuente: `capas.md`
- **Nunca barrer temporales ni elegir una carpeta de guardados por defecto** — fuente: A-0025 D1, D4
- **Nunca una referencia a `Presentation` para algo que no sea normalizar la semilla** (los textos no entran en SimCli) — fuente: A-0009 D7, A-0011 (nota), A-0027 D1

### Límites de rendimiento
- Sin presupuesto aprobado; la gemela es lenta (soak largo a 4 km sin resolver, A-0001, pregunta 4).

---

## tests (`Simulation.Tests`, `Presentation.Tests`)

### Obligatorio

**Test de arquitectura** (se amplía el existente)
- **Sin Godot en `Simulation`, `ModApi` y `Presentation`; `Simulation` y `ModApi` sin `Presentation`; `ModApi` sin `Simulation`** — fuente: A-0011
- **Sin los tipos y miembros numéricos prohibidos** (`float` y sus disfraces, trascendentales y FMA del sistema, intrínsecos, `Half`, `Complex`, `NFloat`) en `Simulation` y `ModApi` (metadatos e IL), con la única lista cerrada del caudal — fuente: A-0004 y notas
- **Sin azar, relojes ni hash por proceso del sistema** (la lista de «No debe nunca» de arriba) — fuente: A-0005, A-0004 nota del 2026-12-04
- **Sin JsonSchema.Net ni `Content` en `Simulation`, `ModApi` y `Presentation`; sin ECS** — fuente: A-0007, A-0006
- **Interfaces de escritura (incluida `ITerrainEditor`) solo en manejadores; comandos sin mutables, `float` ni referencias** — fuente: A-0003, A-0008
- **Sin `float` ni trascendentes en `Simulation.Geometry`; evaluadores solo con interfaces de lectura** — fuente: A-0016

- **Sin la librería ICU en `Simulation` y `ModApi`; `Presentation` sin Godot ni `Content`** (los tests de `Presentation` sí pueden referenciar `Content` para el recorrido entero) — fuente: A-0027 («Tests», 8), D7
- **Sin segmento de espacio de nombres `Game` distinto de `TheGrass.Game`** (test de M-6) — fuente: A-0026 (Q1)
- **Sin restos en español** (`SpanishRemnantsTests`, historia 037, ya existe; solo mira `data/` y los literales de `src/Simulation`, `src/Content` y `src/ModApi`): recorre claves y rutas de `data/` y los literales de texto de `src/` y falla con caracteres no ASCII o con palabras de una lista corta de restos conocidos (`_mundo`, `version_esquema`, `x-clase`, `anadir`…); los valores traducidos de `data/locale/` quedan fuera (se revisan sus rutas y claves) — fuente: A-0026 (Riesgos)
- **Lista dorada de la superficie de `ModApi`; los mods de prueba solo referencian `ModApi`; el punto de aplicación de comandos fuera de la fase 1 solo lo usa la creación** — fuente: A-0021 D6, D13, A-0024

**Determinismo, por sistema y global**
- **Doble ejecución, 1 frente a N hilos, ejecutor en línea frente a hilo propio y varias velocidades y pausas: mismo hash** — fuente: A-0002
- **Continuidad:** N pasos = N/2 + guardar + cargar + N/2 — fuente: A-0012, A-0002 D11
- **Lista dorada del orden de procesos y test de ciclo** — fuente: A-0002 D4
- **Vectores dorados:** `DetMath`, distribuciones, xxHash64/SplitMix64 y claves, hashes del valle, tablas φ/ψ, arcos y ajuste de trazo — fuente: A-0004, A-0005, A-0009, A-0013, A-0016
- **«Reconstruido = incremental»** en todo derivado — fuente: A-0006, A-0008, A-0016, A-0023
- **Códec de cada comando (ida y vuelta) y repetición desde el registro** — fuente: A-0003
- **Balance exacto** de agua, humedad, tierra y masa, con igualdad — fuente: A-0001, A-0004, A-0013
- **GPU frente a gemela** dentro de la tolerancia (IoU ≥ 0,997; ≥ 0,99 con obstáculo) — fuente: A-0001
- **Vista previa = aplicación:** misma evaluación y huella con lectores de captura y de estado — fuente: A-0016
- **Anfitrión de mods:** orden por ID, retención, descarte, `fallo_de_mod`, corte determinista, ida y vuelta de `mod:<id>`; invertir el orden de carga no cambia el hash — fuente: A-0021 D13
- **Cargador:** test con contexto no por defecto en la suite y ruta crítica en el exportado (historia del cargador, cada cambio de Godot, antes de publicar); ruta crítica de hash editor/SimCli — fuente: A-0021 D11, D13
- **Canales:** caudal ≤ 5 %, llegada y almacenado ≤ 10 % (rectas, arcos, giros, uniones), balance 0, vaciado por conducto, `Σ L_k = T`, hash igual entre formatos y tras guardar y cargar; extracciones ± 1 unidad e iguales con las entradas barajadas — fuente: A-0020
- **Creación:** orden de fases, misma secuencia de comandos y hash en dos creaciones, fallo en cada fase sin mundo, guardar nada más crear — fuente: A-0024
- **Rutas, condición de la primera historia:** repetir el hash con 1 y N hilos y los 5 cortes de guardar y cargar con el modelo de arista **estimado** y dilatación 2 (SP-6b los midió con el exacto) — fuente: A-0014 (nota 2026-12-07, H5)
- **Orden de la cola de rutas:** un colono con una ruta y una petición de coste entradas en el mismo paso — fuente: A-0014 (nota 2026-12-07, H3)
- **Degradación:** el criterio de «cambios de sentido» y el salto de 8 a 1 no se han medido; se prueban en la historia de `DegradationPolicy` — fuente: A-0019 (nota 2026-12-07, H5)
- **Datos:** cada archivo pasa su esquema; `x-clase` y `_mundo` concuerdan; sin claves repetidas — fuente: A-0007
- **Guardado a disco (A-0025):** un guardado válido sigue cargable tras una escritura abandonada a mitad (temporal huérfano puesto por el test), la lista no toma el temporal y el barrido lo borra (CA-36); un flujo que lanza «sin espacio» deja el destino con los mismos bytes y no borra ningún archivo (CA-32); tabla de saneado (prohibidos, reservados, vacío, 128 caracteres multibyte, colisión sin distinguir mayúsculas); medida del volcado con 135 y 460 MB; manual en Windows: matar el proceso mientras guarda — fuente: A-0025 («Criterios de validación»)
- **Textos (A-0027):** (1) **cobertura:** `en` y `es` del juego base con todas las claves y géneros exigibles, listando las que faltan; (2) **coherencia** de huecos, plurales y géneros entre idiomas, y que la librería devuelva las categorías declaradas; (3) **sin literales en escenas** (propiedades `text`, `tooltip_text`, `placeholder_text`, `title` no vacías = clave de `en`); (4) **sin literales en código** de `src/Game` y `src/Presentation` (excepción anotada: depuración); (5) **composición:** respaldo, plural, género de contenido, `X_sex` (`female`, `male`, sin dato), `other`, parámetro que falta, cambio de idioma y resultado idéntico con la cultura de la máquina cambiada; (6) **lector de PO:** subconjunto, cada error con su línea, fusión de capas; (7) **pseudoidioma** generado, revisado con captura — fuente: A-0027 («Tests»)
- **Renombrado (A-0026):** vectores dorados regenerados con la referencia independiente de su historia original (el informe lo muestra); el orden de la lista dorada de procesos cambia donde decide el desempate ordinal y se revisa en el diff de M-6 — fuente: A-0026 (Riesgos, «Procesos»)
- **`/soak-test` con semilla fija** sin deriva de coste, hash ni memoria — fuente: A-0002, A-0006, `CLAUDE.md`

### Prohibido
- **Nunca que `Presentation.Tests` necesite Godot** — fuente: A-0011
- **Nunca nombres de test, carpeta o archivo de `tests/` en español** (`Arquitectura`, `Datos`, `Geometria`, `Recursos` pasan a `Architecture`, `Content`, `Geometry`, `Resources` en M-6; `ReferenciasProhibidasTests` = `ForbiddenReferencesTests`) — fuente: A-0026 (tabla «Tests»)
- **Nunca copiar un prototipo a `src/`:** se reescribe con TDD — fuente: A-0001, A-0009, `codigo.md`

### Límites de rendimiento
- Los presupuestos de coste se miden fuera de la integración continua en la máquina de referencia — fuente: A-0016, `rendimiento.md`

---

## Preguntas abiertas
Contradicciones o huecos entre ADR detectados al redactar. Los ADR no se han tocado desde aquí. Los números se conservan.

1. Cerrada (decisión del usuario, 2026-12-03). **Normalización de la semilla:** manda A-0009 D7; la entrada normaliza a NFC y `Simulation` no.
2. Cerrada (A-0021 D1 y D7, 2026-12-03). **Qué expone `ModApi` (choque 2):** los tipos numéricos viven en `ModApi` y `Simulation` los usa desde ahí; el azar llega por `IModRandom`, implementado en `Simulation`.
3. Cerrada (decisión del usuario, 2026-12-03). **Lectura del agua al guardar:** la atiende el hilo principal (A-0002 D7).
4. Cerrada (decisión del usuario, 2026-12-03). **Lista e historial de avisos:** en `presentacion` (A-0022 D6; nota posterior de A-0012).
5. Cerrada (decisión del usuario, 2026-12-03). **`AlertId` de una inundación:** el registro de inundaciones va indexado por sitio y paso; la fase 6 enlaza el aviso.
6. Cerrada (decisión del usuario, 2026-12-03). **Tipo del id:** `long` (A-0006 D1).
7. [PREGUNTA] **Canales de pintura del terreno** (herbácea, escarcha, reverberación): cada uno con cuota y tope propios y la herbácea diaria repartida en varios fotogramas (R21); cifras, cuantización y forma de subida, sin fijar: se miden en la primera historia de terreno (A-0017, 0018 y 0019, notas 2026-12-07).
8. [PREGUNTA] **Suma del paso:** las copias de ventana en un paso normal no tienen tope (la parte de los mods y los pasos de frontera quedaron decididos, R23). Disparador: medida del criterio 4 de ADR-0014 (A-0002, nota 2026-12-07).
9. [PREGUNTA] **Sin valor o sin identificador:** `routes_max_per_step`, `path_cost_requests_per_step_max` y los valores de ronda de necesidades (A-0014 y A-0028, notas 2026-12-07).
10. [PREGUNTA] **Medida del tiempo de fotograma** (la señal es el fotograma entero, R22): con sincronía vertical o límite de fotogramas, la duración se queda en el intervalo del objetivo y los umbrales provisionales no sirven. Historia de `DegradationPolicy` (A-0019, nota 2026-12-07).
11. [PREGUNTA] **Carpeta de `data/` del catálogo de aspectos** (A-0018 D9) y **`delta_fotograma_max_s` con 30 fps** (A-0019): se preguntan en la primera historia que los toque.
12. [PREGUNTA] **Requisito mínimo de tarjeta gráfica** para calcular el agua en la GPU (A-0001, nota 2026-12-14, D71).
13. [PREGUNTA] **Nodos de curva en las acequias:** ¿valen también para ellas? Hasta decidirlo, solo caminos (A-0016, pregunta 11).

## Cambios por versión
- **2027-01-01 (actualización por partes, aprobada por el usuario, opción B):** aplica `production/informes/revisiones/propuesta-manifiesto-2027-01-01.md`, con las notas del 2026-12-12 al 2027-01-01 de ADR-0001, 0008, 0010, 0012, 0013, 0016, 0017, 0020 y 0029. **Decisión nueva del usuario:** los caminos pasan a Funcionalidad, por encima de la terraformación (`capas.md`). **Nuevo:** reglas de la raíz (terreno ya hecho, adaptadores del motor, dos puertos), versiones por trozo y tope de memoria, forma de las excavaciones, nodos de curva, bocas, desagüe, roce y tope de las acequias, pared pendiente de prueba, infiltración en la zanja, fichas y corte del plano en el hilo de trabajo, excavaciones y acequias talladas por el sombreador, y juego sin GPU capaz; preguntas 12 y 13. **Cambia:** terreno ≤ 2,5 ms de GPU (antes 2); ancho y hondo de la acequia, elegidos por el jugador; subpasos N₂ con factor y largo mínimo; `src/WaterGpu` y SimCli existen, y SimCli referencia también `ModApi`. **Quitadas:** ninguna regla. Las historias con una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-12b (actualización por partes):** nota del 2026-12-12 de ADR-0001 (D12): `factor_cfl_2d` de 0,8 a 0,7. Nota del 2026-12-12 de ADR-0007 (D7): los datos por día de juego, sin `factor_calendario`, llevan `"x-clock": "game_day"` en el esquema y se leen como tales.
- **2026-12-12 (actualización por partes):** entra ADR-0029 (raíz de composición). Reglas nuevas en `Simulation` Base, `Content`, `Game` y SimCli: un solo montaje, comprobaciones al montar, neutros `Absent…`, `ModHost` como única vía de mods, franjas en `data/` y operación entre pasos. No cambian las reglas de los demás ADR (sin cambios desde la versión anterior).
- **2026-12-08b (actualización por partes; TD-224):** nota del 2026-12-08 de ADR-0003. **Nuevo:** regla de comandos «la secuencia del jugador se asigna al sellar» (tique propio del buzón; guardado de las órdenes en cola). Las historias con una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-08a (actualización por partes; textos-traducibles 023 y 024):** nota del 2026-12-08 de ADR-0027. **Nuevo:** regla de `Presentation` «un mod nunca impide arrancar al juego base» (inglés de referencia y metadatos de idioma de un mod). Las historias con una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-07f (corrección de recuento, aprobada por el usuario):** la lista dorada de procesos es de **36**, no de 35 (32 de la tabla «Procesos» de A-0026 más los cuatro del 2026-12-07); la cifra de la entrada 2026-12-07b se lee igual. Notas del 2026-12-07 en ADR-0002, 0014, 0015 y 0026. Ninguna regla cambia.
- **2026-12-07e (actualización por partes; SP-6d y decisiones R28 a R34):** notas del 2026-12-07 de ADR-0002, 0014 y 0015. **Quitadas:** la salida desfasada del ocio (`leisure_stagger_steps`) y la exigencia de SP-6d antes de las historias de rutas. **Nuevo:** topes de frontera provisionales por tipo de búsqueda en `data/`. **Cambia:** el ocio general de adultos elige entre los 4 puntos más cercanos; la ventana de desfase de frontera es solo la del turno; el criterio 4 de ADR-0014 queda en «tope propio provisional». Las historias con una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-07d (actualización por partes; SP-6c y decisiones R25 a R27):** notas del 2026-12-07 de ADR-0002, 0014 y 0015. **Quitadas:** el campo local de la casa (en el reparto del paso normal) y la exigencia de SP-6c antes de la primera historia de rutas. **Nuevo:** elección cercana del ocio, con radio y candidatos pendientes de SP-6d; campos de flujo solo de destino compartido (R8 no cambia); copias de ventana repartidas en varios pasos; SP-6d antes de las historias de rutas. **Cambia:** el reparto 3 + 0,5 + 0,5 queda reabierto y el criterio 4 de ADR-0014 consta sin cumplir. Las historias con una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-07c (actualización incremental):** recoge reglas de las notas del 2026-12-07 de ADR-0004, 0010, 0011, 0016 y 0022 que faltaban (tabla de Tobler; diagonal junto a celda ocupada sin muro; `ZoneOf` y vecindad de 8 en avisos; `OnDeck`, islas publicadas, cota del agua y estado visual de plantas; superficie de `IPresentationView` e `IPresentationInput`) y las decisiones R15 y R21 a R24. **Cambia:** la escalera de degradación decide con el tiempo del fotograma entero y no con la API del viewport; la ventana de desfase es de frontera; mods, 0,1 ms; objetivo de fotogramas en «Gráficos»; preguntas 7, 8 y 10. Carpetas autorizadas, en `capas.md`. **Quitadas:** ninguna regla. Las historias con una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-07b (actualización incremental, notas del 2026-12-07 tras `revision-arquitectura-2026-12-07.md`):** notas de ADR-0001, 0002, 0014, 0015, 0017, 0018, 0019, 0026 y 0028 (R16 a R20; H1 a H5, H7 a H9, M1 a M4 y M6). **Nuevo:** clave de la cola de rutas con clase de petición; cuatro procesos de fase 2 (lista dorada de 35); hilos de fondo de campos y espera sin perder pasos; cota máxima del agua en `WaterChunkSummary`; objetivo de fotogramas 30 o 60; SP-6c antes de la primera historia de rutas; tests de rutas (hash y 5 cortes con el modelo estimado) y de degradación; preguntas 7 a 11. **Cambia:** `flow_field_worker_threads` sale de `data/` (configuración del anfitrión); el presupuesto del agua escala con el fps objetivo; el criterio de memoria de rutas a 8 km deja de darse por vigente sin más; CPU mínima provisional; cierre del día con barro, 69 ms; criterios medidos solo en parte, anotados. **Quitadas:** ninguna regla. Historias que guardan la 2026-12-07 (todas abiertas, no se editan): `bucle-y-hash` 028; `entidades` 011 y 017; `geometria-compartida` 016 y 017; `publicacion-a-la-vista` 016 y 017; `recursos-y-materiales` 016, 017 y 018. Las demás historias guardan versiones anteriores. Todas se actualizan al ejecutarse `/dev-story`.
- **2026-12-07 (actualización incremental, seis ADR aprobados):** entran ADR-0014 (rutas), 0015 (índices y reservas), 0017 (terreno visible), 0018 (instancias), 0019 (luz, clima visual y degradación) y 0028 (coste de ruta y llegada), con las decisiones R1 a R12. Reglas nuevas en la Base (índices y reservas), el Núcleo (rutas, coste y llegada), `Presentation` y `Game`; Terrain3D 1.1.0 pasa a librería aprobada; presupuestos de fotograma y reparto del paso. Ninguna regla anterior se quita ni cambia de sentido. Solo se leyeron las pautas, decisiones y presupuestos de los seis; el resto se conserva. Las historias que guardan una versión anterior se actualizan al ejecutarse `/dev-story`.
- **2026-12-06d (actualización incremental, notas a ADR aprobados):** cambia un mandato: `pt_BR` se normaliza a `pt-BR` antes de crear el `CultureInfo` (A-0027, nota 2026-12-06), con test. Aclaraciones sin mandato nuevo: `RemoveTranslation` antes de `AddTranslation` (ya estaba, ahora con su porqué); «APIs sin verificar» ya no lista como pendiente lo que las notas de A-0027 dan por comprobado (contradecía a «Librerías aprobadas»); sin cambios por A-0021 (`user://mods/` pasa físicamente a `%APPDATA%\The Grass\mods\`, nota 2026-12-06) ni por las notas de A-0025 y A-0026. Roce anotado: la marca `[[clave]]` contra el test de restos de A-0026 (la historia usa escapes o excepción; [PREGUNTA] sin decidir). Las historias que guardan la 2026-12-06c se actualizan al ejecutarse `/dev-story`.
- **2026-12-06c (actualización incremental):** cambia un mandato. `{x, number, integer}` sale de las construcciones ICU admitidas (A-0027 D4, segunda nota posterior 2026-12-06, decisión del usuario «Opción 1a»): `{x, number}` con un entero ya agrupa los miles y la librería no agrupa con `integer`; el validador lo rechaza. `Game`: al recomponer un idioma activo hay que llamar a `PropagateNotification(NotificationTranslationChanged)` desde la raíz. Globales: MessageFormat 8.0.0 verificada por spike (2,5–2,9 µs por frase, MIT según el repositorio). Las historias que guardan la 2026-12-06b se actualizan al ejecutarse `/dev-story`.
- **2026-12-06b (regeneración completa):** primera regeneración entera desde el 2026-12-03; los 22 ADR aprobados (0001 a 0013, 0016, 0020 a 0027) con sus notas posteriores. **Cambian mandatos** (por eso sube la versión): (1) ficha del colono: sexo, orientación y nombre se sortean en ese orden con `lifecycle.sex`, `lifecycle.orientation` y `lifecycle.name` y se guardan, y `gestante` desaparece (A-0005, nota 2026-12-06); (2) `IContentTable<T>` con `Count` y `Contains` (A-0007, nota 2026-12-05, antes no recogida); (3) los textos no entran en el hash ni en el guardado, y la simulación publica el sexo de cada colono también de los fallecidos (A-0027 D5, D10); (4) los `.po` de un mod entran en su huella y la herencia del género se diagnostica (A-0027 D8); (5) nombres de sección y campo del guardado, del manifiesto de mod y de la superficie de `ModApi` en inglés (A-0026 R4, R6); (6) tests nuevos: cobertura y coherencia de textos, sin literales, sin restos en español, `Game`, vectores dorados con referencia independiente; (7) `Game`: carpeta de usuario propia, barrido de temporales y textos. **Reglas movidas de capa:** las de A-0025, A-0026 y A-0027, que estaban solo en Globales, se reparten ahora entre `Simulation` (Base), `Content` (nueva sección `src/Content/Saves/` y `src/Content/Locale/`), `Presentation` (`src/Presentation/Text/`), `ModApi`, `Game`, SimCli y tests; Globales conserva solo lo transversal. **Nuevo en Globales:** tabla «Nombres vigentes y su equivalente», que enlaza cada nombre en español vigente en código con su inglés de A-0026; la tabla de referencias entre ensamblados autoriza las tres carpetas nuevas y `tests/Presentation.Tests`. **Quitadas:** ninguna regla. De los ADR 0001 a 0024 solo se releyeron sus notas posteriores del 2026-12-04 al 2026-12-06 y la de A-0007 del 2026-12-05; las demás reglas se conservan del manifiesto anterior, derivadas de sus secciones de mandatos en las versiones previas.
- **2026-12-06:** incorporados ADR-0025 (archivos de guardado), ADR-0026 (identificadores técnicos en inglés y migración) y ADR-0027 (textos traducibles), aprobados el 2026-12-06. Reglas nuevas en Globales (idioma, textos, guardado a disco, librería MessageFormat y APIs sin verificar). Actualización incremental, no regeneración completa: no se han releído los demás ADR. Pendiente: reglas de `Content`, `Presentation` y `Game` por ensamblado, que se aplican desde las secciones Globales hasta la próxima regeneración.
- **2026-12-05:** notas posteriores del 2026-12-05 de ADR-0002 (cadencias por fase y aristas entre cierre del día y diferido) y ADR-0006 (filas marcadas y referencias desfasadas). Actualización incremental de esas reglas, no regeneración completa: no se han releído los demás ADR.
- **2026-12-04c:** nota posterior del 2026-12-04 de ADR-0004: prohibiciones del test de arquitectura de las historias numeros-exactos 006, 015 y 016 (otros tipos numéricos, otras vías a las funciones del sistema, azar, relojes y hash por proceso). La otra nota nueva de ADR-0001 (tormentas de 1 y 3 h) no cambia reglas.
- **2026-12-04b:** notas posteriores del 2026-12-04 de ADR-0001 y ADR-0020 (S-7f y S-7g): remedio de estabilidad del agua en la superficie (`factor_cfl_2d`, `theta_difusion`) y nueva referencia de la tormenta.
- **2026-12-04:** notas posteriores de ADR-0020: núcleo TFx (S-7d), compuerta de fondo GR (S-7e; sustituye a «ancho × apertura») y compuerta sobre conducto solo abierta o cerrada. Se quita el bloqueo de las historias de acequias y compuertas. No entra nada de S-7f (sin nota en ningún ADR todavía).
- **2026-12-03d:** incorporados ADR-0020 (canales), ADR-0021 (ModApi y mods) y ADR-0024 (creación de la partida), con las notas posteriores del 2026-12-03 en ADR-0001 a 0004, 0007, 0008, 0011, 0012, 0016 y 0022. Nuevo: canales y extracciones, anfitrión y cargador de mods, sección `ModApi` reescrita (números en `ModApi`; cerrada la pregunta 2), creación de la partida y formato del guardado del MVP (sin compresión y marcos). Reglas cambiadas: `CellDeltas` desaparece; comando de acequias con trazo; mods en el MVP con anfitrión mínimo; exención de `float` ampliada; Deflate pasa al vertical slice.
- **2026-12-03c:** dos reglas de las decisiones del usuario del 2026-12-03: guardado mínimo del MVP en modo congelado con parada aceptada (Base) y presupuesto propio de memoria del microclima, con el tope de 128 MB solo para la rejilla (Núcleo).
- **2026-12-03b:** cerradas las preguntas 1, 3, 4, 5 y 6 con las decisiones del usuario del 2026-12-03. Reglas nuevas en la Base (ids `long`; lectura del agua al guardar en el hilo principal) y en el Núcleo (enlace del aviso de inundación en la fase 6; lista e historial en `presentacion`); precisada la de la semilla (NFC en la entrada). Queda abierta la 2 (A-0021).
- **2026-12-03:** primera versión, a partir de los 16 ADR aprobados.
- **2027-01-02:** el trazo de acequia a caras se resuelve solo en `World/Terrain.ChannelResolve` (A-0016 D5 y A-0020 D2, notas del 2027-01-02).
