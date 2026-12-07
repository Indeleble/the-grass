---
titulo: ADR-0026 — Identificadores técnicos en inglés y migración
sistema: transversal
estado: aprobado
fecha: 2026-12-06
relacionados: [production/informes/decisiones-2026-12-05.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/manifiesto-de-control.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0025-archivos-de-guardado.md, docs/40-decisiones/adr-0027-traduccion.md]
sustituye: nada (corrige puntos concretos de ADR-0005 y ADR-0007 con notas posteriores; ver «Decisiones vigentes que cambian»)
---

# ADR-0026 — Identificadores técnicos en inglés y migración

## Resumen
Todo lo que lee un programador o un modder (código, claves y rutas de `data/`, marcas de esquema, formato de mods, IDs de texto, procesos, comandos, propósitos de azar y errores técnicos) pasa a estar solo en inglés, y este ADR fija la regla, la tabla de equivalencias español → inglés de lo que ya existe y la convención para derivar lo que aún no está en código. La migración son 12 archivos de `src/`, 2 de `data/` y unos 45 de tests, en 6 historias, ahora que no hay guardados, mods ni SimCli que romper.

## Fecha de la decisión
2026-12-05 (decisiones I1, I2 e I4 del usuario, `production/informes/decisiones-2026-12-05.md`, «Tercera ronda», P1–P8, «Cuarta ronda», y Q1–Q2, «Quinta ronda»). Responder las preguntas no es aprobar: la redacción y la tabla siguen pendientes de su revisión.

## Última verificación
2026-12-05, frente a `src/`, `data/`, `tests/` (inventario con Grep en el commit `290d855`), los ADR 0002, 0003, 0005, 0007, 0012, 0021, 0022 y 0025 y el manifiesto de control. No toca APIs de Godot. El 2026-12-06 se comprobó con Grep que `puede_gestar`, `prob_gestante` y el propósito `gestante` no existen en `src/`, `tests/` ni `data/`.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| Decisión I1 del usuario (2026-12-05) | Claves de `data/`, marcas de esquema, operaciones de mod, identificadores y rutas en español pasan a inglés ya, antes de seguir con contenido nuevo | Regla R1–R9, tabla de equivalencias y migración en 6 historias |
| Decisión I2 | Mensajes de error de la carga de datos: solo inglés | R8; historia M-1 |
| Decisión I4 | Documentos, ADR, historias y conversación siguen en español; solo cambian los identificadores técnicos que citan, con tabla de equivalencias | R10; esta tabla es la referencia; notas posteriores en los ADR aprobados |
| CLAUDE.md «Idioma» | Código y comentarios en inglés | Se amplía a datos, mods e IDs (texto propuesto al final de Decisión) |
| TR-datos-001, TR-datos-006 | IDs de texto estables, ASCII | Los IDs se congelan ya en inglés, antes de que exista el primer guardado |
| TR-mods-001, TR-mods-003 | Mods de datos y manifiesto | El modder escribe un solo idioma: claves, operaciones y manifiesto en inglés |
| TR-determinismo-002, TR-partida-003 | Propósitos de azar estables entre versiones | El único propósito publicado se renombra una vez, con sus vectores dorados, antes de la primera versión |
| TR-idioma-001 | Identificadores técnicos, datos y formato de mods solo en inglés | R1–R11 |

[decisión del usuario, 2026-12-05, P7] `TR-idioma-001` se añade a `requisitos-tecnicos.md`, con origen en las decisiones I1 e I2. Ya está en el registro (comprobado el 2026-12-06).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (ninguna API de Godot) |
| Ensamblado | `Content`, `Simulation`, tests; después, todos |
| Capa | Base |
| APIs de Godot usadas | Ninguna |
| Verificación | No hace falta Context7 |
| Qué probar antes de dar por buena la decisión | Nada fuera de los tests |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0007 (formato y marcas que se renombran), ADR-0005 (regla de propósitos publicados), ADR-0021 (manifiesto y operaciones de mod), ADR-0002 y ADR-0003 (forma `<system>.<name>` de procesos y comandos). Todos aprobados. Sin DESCONOCIDO |
| Permite | ADR-0027 (traducción: las claves de texto se derivan de IDs en inglés); toda historia de datos nueva |
| Bloquea | Las historias que creen archivos, claves o IDs nuevos en `data/` (I1: «antes de seguir con contenido nuevo»). No bloquea las historias de código sin datos |
| Nota de orden | Las notas posteriores en los ADR aprobados las aplica la principal en modo admin al aprobar este ADR |

## Contexto
### Problema
El código ya está en inglés, pero lo que el código lee y escribe como texto no: `version_esquema`, `x-clase`, `anadir`, `partida.fundador`, `data/partida/tiempo/tiempo.jsonc`, los mensajes de error de la carga. Un modder tendría que escribir en español dentro de un formato en inglés, y cada sistema nuevo añadiría más nombres que luego habría que migrar con guardados y mods ya publicados. Hoy el coste es mínimo: un archivo de datos, un propósito de azar, ningún guardado, ningún mod, ningún SimCli.

### Restricciones (técnicas, de rendimiento, de las premisas)
- Los documentos aprobados no se editan: se anotan (modo admin) o se sustituyen.
- ADR-0005 dice que un propósito publicado no cambia de nombre y que cambiar los vectores dorados exige un ADR. Este es ese ADR.
- `.claude/rules/data.md`: un cambio de esquema exige una migración. Aquí se hace una excepción, decidida por el usuario (P4; ver Migración).
- Historias de como mucho 6 archivos sin contar tests.

### Decisiones vigentes que cambian
| Decisión vigente | Qué dice | Qué pasa |
|---|---|---|
| ADR-0005, pregunta 3 (cerrada 2026-11-30) y pauta de nombres | Los propósitos llevan los nombres de las especificaciones, **en español** | I1 la deja sin efecto: propósitos en inglés. Nota posterior en ADR-0005 |
| ADR-0005, «un propósito publicado no debe cambiar de nombre» | `partida.fundador` congelado | Sigue vigente **desde** esta migración. Se renombra una sola vez porque no hay ninguna partida guardada ni versión publicada |
| ADR-0007, pregunta 3 (cerrada 2026-11-30) | Mensajes al modder en español con el texto técnico entre paréntesis | I2 la deja sin efecto: mensajes propios en inglés, con el texto técnico entre paréntesis como hasta ahora |
| ADR-0007 D1, D5, D7, D8 | `version_esquema`, `anadir`/`sustituir`/`parchear`, `_mundo`, `x-clase`, `x-flujo`, `x-duena` | Mismos mecanismos, nombres de la tabla. Nota posterior |
| ADR-0021 D4 | Campos del manifiesto `nombre`, `autor`, `descripcion`, `requiere`, `ensamblado`… | Nombres de la tabla. Nota posterior |

Ninguna decisión de comportamiento cambia: solo nombres.

### Spike
Sin spike: no hay nada que medir. El inventario se hizo con Grep sobre `src/`, `data/` y `tests/`.

## Decisión
**Decidido por el usuario (2026-12-05):** la regla (I1, I2, I4); el sistema `partida` se llama `game` (P1); ortografía británica (P2); 6 historias (P3); sin pasos de migración (P4); los nombres de las especificaciones, sistema a sistema (P5); el glosario, aceptado con ortografía británica (P6), con `TR-idioma-001` (P7) y un documento vivo (P8); la regla de `Game` en C# (Q1) y los verbos con `-ise` (Q2). **El ADR sigue en borrador:** falta su revisión y aprobación.

### La regla
- **R1. Código.** Tipos, miembros, espacios de nombres, comentarios, nombres de archivo y de carpeta de `src/`, `tests/` y `tools/` (salvo los scripts de sesión de `tools/`, que son del flujo de trabajo y siguen en español).
- **R2. Datos.** Nombres de carpeta y de archivo de `data/`, todas las claves, los valores de conjuntos cerrados (`"piece"`, `"natural"`, `"world"`), los nombres de tabla y de archivo de parámetros, y los comentarios de los `.jsonc`.
- **R3. Esquemas.** Marcas propias (`x-…`) y sus valores, sufijos de nombre con significado (`_world`, `_per_`), símbolos de unidad y la cabecera (`schema_version`).
- **R4. Mods.** Campos del manifiesto, operaciones de capa, rutas dentro de la carpeta del mod y nombres de sección del guardado.
- **R5. IDs de texto estables.** Contenido (`firewood`), tipos de aviso, validadores cruzados, procesos (`<system>.<process>`), comandos (`<system>.<command>`) y propósitos de azar (`<system>.<purpose>[@n]`). La forma no cambia: ASCII en minúsculas, dígitos y `_`.
- **R6. Guardado.** Nombres de sección, de archivo interno y de carpeta técnica (`user://saves/`). El nombre que el jugador da a su partida es suyo.
- **R7. Herramientas.** Opciones y salida de SimCli, nombres de métricas y registros de diagnóstico.
- **R8. Errores técnicos.** Errores de carga de datos y de mods, excepciones, aserciones y diagnósticos: solo inglés, sin pasar por el sistema de traducción (ADR-0027). Las comillas tipográficas «…» de los mensajes pasan a comillas simples `'…'`, como ya usan las excepciones de `Simulation`.
- **R9. Lo que no es identificador.** El texto que ve el jugador no se escribe en ninguno de los sitios anteriores: va en archivos de idioma (ADR-0027). Un ID nunca se muestra como texto del juego.
- **R10. Documentos.** `docs/`, `production/`, `.claude/` y la conversación siguen en español, también sus nombres de archivo y carpeta (`.claude/rules/docs.md` no cambia). Cuando citan un identificador técnico, citan el inglés. Las fases, estados y conceptos de diseño se siguen nombrando en español en la prosa.
- **R11. Ortografía británica** [decisión del usuario, 2026-12-05, P2] en todo lo de R1–R8: identificadores, claves, comentarios y mensajes (`CubicMetre`, `Litre`, `colour`, `behaviour`, `neighbour`, `centre`, `catalogue`). Para los verbos, `-ise` (`normalise`, `serialise`, `initialise`). [decisión del usuario, 2026-12-05, «Quinta ronda», Q2: `-ise`, frente a `-ize` (Oxford)]
  - **Excepción: los nombres que imponen .NET, Godot o una librería externa** se escriben como los define su API: tipos, miembros, interfaces implementadas y métodos redefinidos (`Color`, `ISerializable`, `JsonSerializer.Deserialize`, `String.Normalize`, `Initialize` si se redefine). La excepción cubre ese nombre, no los propios que lo rodean: un campo nuestro que guarde un `Color` se llama `fillColour`.
  - El idioma inglés **del juego** (los textos de `data/locale/en/`, ADR-0027) no es un identificador; su variante se fija en la especificación de idioma y textos.

### Convención para derivar nombres nuevos
Para los parámetros e IDs de las especificaciones que aún no están en código (cientos, en español):
1. **Glosario antes que traducción libre.** Un término de diseño tiene una sola palabra inglesa y se usa siempre la misma. El glosario vivo es `docs/20-arquitectura/glosario-de-identificadores.md` [decisión del usuario, 2026-12-05, P8]: ya existe y lo mantiene la sesión principal a partir de las tablas de este ADR, que quedan como su punto de partida. Un término que no esté se añade al glosario en la historia que lo introduce (la escritura en el documento la hace la principal); no se improvisa en el código.
2. **Forma.** `snake_case`, ASCII en minúsculas, palabras completas. Abreviaturas admitidas: `min`, `max`, `id` y los símbolos de unidad.
3. **Orden de las palabras: el natural en inglés**, con el calificador delante y la unidad al final: `[min_|max_]<frase nominal>_<unidad>[_world]`. `radio_curva_min_acequia_m` → `min_ditch_curve_radius_m`; `paso_real_max_s` → `max_real_step_s`; `limite_lena_campamento_m3_mundo` → `camp_firewood_limit_m3_world`. Así la unidad es siempre lo último (o lo penúltimo, ante `_world`).
4. **Cocientes:** `_por_` → `_per_` (`subpasos_por_dia_natural` → `substeps_per_natural_day`).
5. **Unidades:** símbolos SI sin traducir (`_m`, `_m3`, `_s`, `_h`, `_kg`, `_l`…). `ud` → `unit`; `grado` → `deg`; `dias` → `days`; `pasos` → `steps`; `celdas` → `cells`; `hz` igual.
6. **IDs de contenido:** sustantivo inglés en singular (`lena` → `firewood`, `mijo` → `millet`, `lenteja` → `lentil`, `nopal` → `nopal`).
7. **Procesos, comandos y propósitos:** `<system>.<name>`, con el nombre de sistema del glosario; verbo en infinitivo para comandos y procesos que hacen algo (`work.assign`), sustantivo para cadencias (`soil.daily`).
8. **Carpetas de `data/`:** `data/<system>/<subsystem>/<subsystem>.jsonc`, con los nombres del glosario en kebab-case.
9. **Ortografía:** británica, con la excepción de las API externas (R11). Las tablas y el glosario de este ADR cumplen la regla.

### El sistema `game` y el ensamblado `src/Game`
[decisión del usuario, 2026-12-05, P1: «partida» es `game`] Convive con tres usos más de la palabra: el ensamblado `TheGrass.Game` (`src/Game`, la presentación en Godot), «the base game» (el origen `base` del contenido) y «the game» como producto en comentarios. **Consecuencia aceptada:** al leer `game` hay que mirar dónde está.

Comprobado con Grep el 2026-12-05 (`src/`, `tests/`, `data/`, `tools/`): hoy no hay ninguna carpeta `data/game/`, ningún espacio de nombres con un segmento `Game` fuera de `TheGrass.Game`, ni carpeta `Game` fuera de `src/Game`; los nombres nuevos (`data/game/time/`, `game.founder`, `GameRollPurposes`) **no chocan**. `data/game/` y `src/Game/` cuelgan de raíces distintas, también en un sistema de archivos sin distinción de mayúsculas.

Para que siga sin chocar [decisión del usuario, 2026-12-05, «Quinta ronda», Q1: prohibido `Game` como carpeta, espacio de nombres o tipo fuera de `src/Game`; `GameSession` si hace falta]:
- `game` es nombre del sistema solo en texto: carpetas de `data/`, IDs (`game.<name>`) y claves.
- En C# **no se crea** ningún espacio de nombres, carpeta ni tipo llamado exactamente `Game` fuera de `src/Game`. Motivo: dentro de `TheGrass.*`, el nombre simple `Game` ya resuelve al espacio de nombres `TheGrass.Game`, así que un tipo llamado `Game` solo se podría usar con el nombre completo, y un segundo segmento `Game` (`TheGrass.Simulation.Game`) haría que `Game.X` significara cosas distintas según desde dónde se escriba. El código del sistema usa el nombre del subsistema (`Time`, `Saves`) o, si hace falta uno de sistema, `GameSession`.
- Un tipo puede **empezar** por `Game` (`GameRollPurposes`) cuando se refiere a la partida; los del ensamblado `src/Game` no usan ese prefijo para otra cosa.
- El test de M-6 falla si aparece un segmento de espacio de nombres `Game` distinto de `TheGrass.Game`.

Del resto de nombres nuevos, la única coincidencia está en los tests: `Datos` pasa a `Content` y `Recursos` a `Resources`, de modo que `TheGrass.Simulation.Tests.Content` y `…Tests.Resources` repiten el último segmento de `TheGrass.Content`, `TheGrass.Simulation.Content` y `TheGrass.Simulation.Resources`. Las directivas `using` completas no se ven afectadas; una referencia parcial (`Content.X`) desde los tests resolvería al espacio de nombres de los tests y fallaría al compilar, no en silencio. Se acepta: es la misma disposición que ya tiene `Tests.Time`. `Architecture` y `Geometry` no chocan con nada que se referencie de forma parcial. Las secciones y carpetas `saves` (ADR-0025) y `locale` (ADR-0027) no existen hoy.

### Tabla de equivalencias: lo que ya existe en código y datos
**Cabecera, marcas y convenciones de esquema** (`src/Content`)
| Español | Inglés | Dónde |
|---|---|---|
| `version_esquema` | `schema_version` | `SchemaValidator.cs`, datos, manifiesto de mod |
| `x-clase` | `x-class` | `SchemaConventions.cs`, esquemas |
| `x-flujo` | `x-flow` | `SchemaConventions.cs` |
| `x-duena` | `x-owner` | `ParameterOwnership.cs`, esquemas |
| `x-cita` | `x-cites` | `ParameterOwnership.cs`, `SchemaTree.cs` |
| `x-ref` | `x-ref` (sin cambio) | `ReferenceValidator.cs` |
| valor `natural` | `natural` (sin cambio) | `SchemaConventions.cs` |
| valor `mundo` | `world` | `SchemaConventions.cs` |
| sufijo `_mundo` | `_world` | `SchemaConventions.cs`, `QuantityConverter.cs` |
| `_por_` | `_per_` | nombres de campo |
| símbolo `ud` | `unit` | `QuantityConverter.cs` |
| símbolo `grado` | `deg` | `QuantityConverter.cs` |
| `m`, `m2`, `m3`, `mm`, `cm`, `km`, `l`, `g`, `kg`, `j`, `kj`, `w`, `kw`, `t`, `_s`, `_h` | sin cambio | `QuantityConverter.cs` |

**Datos del tiempo** (`data/` y `WorldTimeBinding.cs`)
| Español | Inglés |
|---|---|
| `data/partida/tiempo/tiempo.jsonc` | `data/game/time/time.jsonc` |
| `data/partida/tiempo/tiempo.schema.json` | `data/game/time/time.schema.json` |
| nombre del conjunto `tiempo` (y valor de `x-duena`) | `time` |
| `paso_mundo_s` | `world_step_s` |
| `pasos_por_s_max` | `max_steps_per_s` |
| `dias_por_estacion` | `days_per_season` |
| `hora_inicio_h` | `start_time_h` |
| validador `tiempo.paso` | `time.step` |

**Capas de mods y recursos**
| Español | Inglés | Dónde |
|---|---|---|
| `anadir` | `add` | `LayerComposer.cs` |
| `sustituir` | `replace` | `LayerComposer.cs` |
| `parchear` | `patch` | `LayerComposer.cs` |
| `anadir_a` / `quitar_de` (aún sin código) | `add_to` / `remove_from` | ADR-0007, nota 2026-12-03 |
| unidad `pieza` | `piece` | `ResourceUnit.cs` |
| campo `unidad` | `unit` | `ResourceDefinition.cs` |
| campo `masa_por_unidad_kg` | `mass_per_unit_kg` | `ResourceDefinition.cs` |
| origen `base` | `base` (sin cambio) | `ContentLoader.cs` |

**Azar y código**
| Español | Inglés | Dónde |
|---|---|---|
| propósito `partida.fundador` | `game.founder` | `RollPurposeRegistry.cs` |
| clase `PartidaRollPurposes` | `GameRollPurposes` | `RollPurposeRegistry.cs` |
| todos los mensajes de `ErrorMessages`, 3 de `WorldTimeBinding.StepRules` y 1 de `JsoncReader` | los mismos en inglés | `src/Content` |
| comentarios con ortografía americana (`initialized`, `normalized`, `normalizes`) | `initialised`, `normalised`, `normalises` (R11) | `RollPurposeRegistry.cs`, `StableHash.cs`, `WorldSeed.cs` |

**Tests** (solo tests; se renombran en la historia M-6)
| Español | Inglés |
|---|---|
| carpetas y espacios de nombres `Arquitectura`, `Datos`, `Geometria`, `Recursos` | `Architecture`, `Content`, `Geometry`, `Resources` |
| `ReferenciasProhibidasTests` | `ForbiddenReferencesTests` |
| `modapi-superficie.txt` | `modapi-surface.txt` |
| sistema de pega `prueba.*` | `test.*` (ya hay `test.rejection`) |
| datos de pega: `recursos`, `recurso`, `lena`, `agua`, `madera`, `etiquetas`, `masa_g`, `potable` | `resources`, `resource`, `firewood`, `water`, `wood`, `tags`, `mass_g`, `potable` |
| comandos de pega `recursos.traspaso`, `recursos.otro`, `suelo.aplicar_enmienda` | `resources.transfer`, `resources.other`, `soil.apply_amendment` |
| lista dorada de procesos de `ProcessScheduleTests` (32 IDs) | ver la tabla siguiente |

**Procesos** (ADR-0002 D3 y D4, ADR-0022 D2; hoy solo en la lista dorada del test)
| Español | Inglés | Español | Inglés |
|---|---|---|---|
| `agua.entradas` | `water.inputs` | `deterioro.diario` | `decay.daily` |
| `agua.paso` | `water.step` | `hidrologia.diario` | `hydrology.daily` |
| `agua.publicacion` | `water.publish` | `avisos.inundaciones` | `alerts.floods` |
| `caminos.bajo_agua` | `roads.underwater` | `avisos.reinicio_estacion` | `alerts.season_reset` |
| `edificios.anegado` | `buildings.waterlogged` | `avisos.resolver` | `alerts.resolve` |
| `edificios.publicar` | `buildings.publish` | `caminos.diario` | `roads.daily` |
| `logistica.puestos` | `logistics.posts` | `caminos.reinicio_estacion` | `roads.season_reset` |
| `obras.puestos` | `worksites.posts` | `maduracion.diario` | `ripening.daily` |
| `zonas.reparto` | `zones.allocation` | `paseo.rejilla` | `walk.grid` |
| `trabajo.asignar` | `work.assign` | `pozos.diario` | `wells.daily` |
| `necesidades.paso` | `needs.step` | `suelo.diario` | `soil.daily` |
| `colonos_transporte.paso` | `settler_transport.step` | `trabajo.diario` | `work.daily` |
| `logistica.viajes` | `logistics.trips` | `atributos.diario` | `attributes.daily` |
| `ocio.paso` | `leisure.step` | `ciclo_de_vida.diario` | `lifecycle.daily` |
| `caminos.rescate` | `roads.rescue` | `necesidades.diario` | `needs.daily` |
| `vegetacion.diario` | `vegetation.daily` | `cultivos.diario` | `crops.daily` |

El orden de la lista dorada **cambia** donde decide el desempate ordinal del identificador (ADR-0002 D4): es el resultado esperado y se revisa en el diff de M-6.

**Fijado en ADR aprobados o en el manifiesto y aún sin código** (se aplica al implementarlo; la nota posterior remite aquí)
| Español | Inglés | Fuente |
|---|---|---|
| manifiesto: `nombre`, `autor`, `descripcion` | `name`, `author`, `description` | ADR-0021 D4 |
| `requiere`, `version_min` | `requires`, `min_version` | ADR-0021 D4 |
| `ensamblado` | `assembly` | ADR-0021 D4 |
| `id`, `version`, `modapi_min`, `modapi_max_excl`, `pck`, `mod.jsonc`, `user://mods/`, `mod:<id>` | sin cambio | ADR-0021 |
| aviso `fallo_de_mod` | `mod_failure` | ADR-0021 D2, manifiesto |
| `data/partida/mods` | `data/game/mods` | ADR-0021 |
| `partida_id` | `game_id` | `partida/guardado` (TR-guardado-009) |
| `data/avisos/` | `data/ui/alerts/` | ADR-0022 D1 |
| `histeresis_resolucion_dias`, `pasos_por_dia` | `resolution_hysteresis_days`, `steps_per_day` | ADR-0022 D2 |
| secciones `registro-ordenes`, `terreno-instantanea` | `command-log`, `terrain-snapshot` | ADR-0012 |
| `user://partidas/` | `user://saves/` | ADR-0025 D1 (borrador; ya recogido) |
| `version_formato`, `version_metadatos`, `terreno_autonomo` | `format_version`, `metadata_version`, `standalone_terrain` | manifiesto (ADR-0012) |
| `subpasos_por_dia_natural`, `presupuesto_operaciones_por_llamada` | `substeps_per_natural_day`, `operation_budget_per_call` | manifiesto |
| `cadencia_lamina_caminos_pasos`, `theta_difusion`, `perdida_compuerta` | `road_sheet_cadence_steps`, `diffusion_theta`, `gate_loss` | manifiesto |
| `lado_microclima_celdas`, `hietograma_pesos` | `microclimate_side_cells`, `hyetograph_weights` | manifiesto |
| `radio_curva_min_acequia_m`, `paso_real_max_s` | `min_ditch_curve_radius_m`, `max_real_step_s` | manifiesto |
| `refresco_panel_hz`, `capa_agua_refresco_hz` | `panel_refresh_hz`, `water_layer_refresh_hz` | manifiesto |
| propósitos `concepcion`, `gestante`, `nombre`, `especie_funeraria`, `candidato`, `sorteo`, `preferencia_paseo` | `conception`, `pregnancy`, `name`, `funeral_species`, `candidate`, `draw`, `walk_preference` | ADR-0005, pautas |
| anclas `primero` / `último` | `first` / `last` (en código ya son `Anchor.First`/`Last`) | ADR-0002 D4 |

**Sexo, orientación y nombres de los colonos** (decisión del usuario, 2026-12-05, «Quinta ronda», N1 a N1d; aún sin código ni datos). Los nombres en español son los de `docs/10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md`, que propone el cambio de la especificación aprobada: valen cuando esa propuesta se apruebe y se aplique.
| Español | Inglés | Nota |
|---|---|---|
| `sexo`; valores `mujer`, `hombre` | `sex`; `female`, `male` | Conjunto cerrado (R2) |
| `orientacion`; valores `heterosexual`, `homosexual`, `bisexual` | `orientation`; los mismos tres | Conjunto cerrado |
| `prob_mujer` (sustituye a `prob_gestante`) | `female_probability` | |
| `pesos_orientacion` | `orientation_weights` | Claves: los tres valores de `orientation` |
| `nombres_mujer`, `nombres_hombre`, `nombres_neutros` (sustituyen a `nombres`) | `female_names`, `male_names`, `neutral_names` | Las cadenas de las listas son nombres propios, no identificadores: no se traducen ni siguen R5 |
| propósitos `sexo`, `orientacion` | `lifecycle.sex`, `lifecycle.orientation` | |
| propósito `nombre` | `lifecycle.name` (sin cambio respecto a la fila de arriba) | |
| `puede_gestar`, `prob_gestante`, propósito `gestante` (`pregnancy` en la fila de arriba) | desaparecen | No llegaron a existir en código: no hay nada que migrar |
| parámetro de texto `X_sex` (`settler_sex`); valores `female`, `male`, `other` | ya en inglés | ADR-0027 D5 |

### Glosario de sistemas y términos (base de la convención)
| Español | Inglés | Español | Inglés |
|---|---|---|---|
| partida | `game` | mundo | `world` |
| tiempo | `time` | clima | `climate` |
| guardado | `saves` | generación del mapa | `map_generation` |
| inicio y fin | `start_and_end` | suelo | `soil` |
| opciones y mods | `options_and_mods` | terraformación | `terraforming` |
| agua | `water` | ecología / vegetación | `ecology` / `vegetation` |
| hidrología | `hydrology` | agricultura / cultivos | `agriculture` / `crops` |
| obras hidráulicas | `waterworks` | producción | `production` |
| riego | `irrigation` | recursos y materiales | `resources` |
| colonos | `settlers` | minería | `mining` |
| atributos y habilidades | `attributes` | procesos y subproductos | `processes` |
| ciclo de vida | `lifecycle` | recolección | `gathering` |
| necesidades | `needs` | zonas | `zones` |
| ocio | `leisure` | logística | `logistics` |
| trabajo | `work` | almacenamiento | `storage` |
| transporte | `transport` | caminos | `roads` |
| construcción | `construction` | interfaz | `ui` |
| edificios | `buildings` | avisos | `alerts` |
| obras | `worksites` | cámara y controles | `camera_and_controls` |
| capas de información | `info_layers` | ciclo de luz | `daylight` |
| herramientas de trazado | `layout_tools` | paso (de mundo) | `step` |
| colono | `settler` | fundador | `founder` |
| estación | `season` | jornada | `workday` |
| acequia | `ditch` | compuerta | `gate` |
| montón | `pile` | caseta | `hut` |
| puesto (de trabajo) | `post` | viaje | `trip` |
| anegado / inundado / bajo agua | `waterlogged` / `flooded` / `underwater` | lámina (de agua) | `sheet` |
| cuenta de mundo | `world count` (`_world`) | etiqueta | `tag` |

[decisión del usuario, 2026-12-05, P6] Glosario aceptado, con ortografía británica (incluidos `worksites`, `post`, `sheet`, `waterlogged` y `daylight`). Idioma y textos (ADR-0027) añade: archivos de idioma `locale`, especificación `interfaz/idioma-y-textos` → `ui.language_and_text`. La «Quinta ronda» añade los términos sexo → `sex`, mujer → `female`, hombre → `male`, orientación → `orientation` y nombre (propio) → `name` (tabla «Sexo, orientación y nombres de los colonos»); al glosario vivo los lleva la principal.

### Texto propuesto para la sección «Idioma» de CLAUDE.md
La aplica la principal, con aprobación explícita:
```markdown
## Idioma
- Conversación, documentos de diseño, ADR, historias e informes: en español.
- Todo lo técnico, solo en inglés británico (salvo los nombres que imponen las API de .NET, Godot o librerías): código y comentarios; carpetas, archivos, claves y valores de `data/`; marcas de esquema; manifiesto y operaciones de mods; IDs de texto (contenido, procesos, comandos, propósitos de azar, avisos); secciones del guardado; SimCli; errores y diagnósticos. Los documentos citan esos identificadores en inglés (convención: ADR-0026; glosario: `docs/20-arquitectura/glosario-de-identificadores.md`).
- El texto que ve el jugador no se escribe en el código ni en los datos de simulación: va en archivos de idioma, `data/locale/<lang>/` (ADR-0027). Inglés es el idioma de referencia y de respaldo; el juego sale con inglés y español.
```

### Diagrama
No aplica.

### Interfaces
Ninguna nueva. Cambian constantes de texto y un nombre de clase (`PartidaRollPurposes` → `GameRollPurposes`). La superficie de `ModApi` no cambia (su fichero dorado solo cambia de nombre).

### Pautas de implementación
- **Debe** escribirse en inglés todo identificador técnico: código, rutas, claves y valores cerrados de `data/`, marcas de esquema, manifiesto y operaciones de mod, IDs de texto, secciones del guardado y salida de herramientas.
- **Debe** derivarse cada nombre nuevo con la convención de ADR-0026 y el glosario vivo; un término que falte se añade al glosario en la misma historia.
- **Debe** usarse ortografía británica en identificadores, claves, comentarios y mensajes, salvo en los nombres que impone una API de .NET, Godot o una librería externa.
- **No debe nunca** crearse un espacio de nombres, carpeta o tipo de C# llamado `Game` fuera de `src/Game`.
- **Debe** ir la unidad al final del nombre de un campo numérico, solo seguida de `_world`.
- **Debe** escribirse en inglés todo error técnico (carga de datos, mods, excepciones, diagnósticos), sin pasar por el sistema de traducción.
- **No debe nunca** aparecer un identificador en español en `src/`, `data/`, `tests/` ni en un mod de ejemplo.
- **No debe nunca** mostrarse al jugador un ID de texto como si fuera texto del juego.
- **No debe nunca** renombrarse un ID de texto publicado después de esta migración: se crea uno nuevo (propósitos: `@n`, ADR-0005).

## Alternativas consideradas
### Alternativa 1 (decidida por el usuario, I1): migrar ya todo a inglés
- Pros: coste mínimo hoy (1 archivo de datos, 1 propósito, 0 guardados); un solo idioma para el modder; los IDs se congelan una vez.
- Contras: 6 historias sin funcionalidad nueva; notas posteriores en 6 ADR aprobados; las especificaciones nombran los parámetros en español hasta que se pasen (P5).

### Alternativa 2: alias (aceptar español e inglés en el cargador)
- Pros: nada se rompe. Contras: dos nombres para todo, para siempre; el código de alias es deuda desde el primer día; el hash de datos debe ignorar el alias. No recomendada: no hay nada publicado que proteger.

### Alternativa 3: inglés solo en lo nuevo
- Pros: cero migración. Contras: formato mezclado visible al modder (`schema_version` junto a `x-clase`); contradice I1.

### Descartadas al responder las preguntas (2026-12-05)
| Pregunta | Elegido | Descartado y qué se pierde |
|---|---|---|
| P1, nombre de «partida» | `game` | `session` (era la recomendada): se pierde que el sistema no se confunda con el ensamblado `TheGrass.Game` ni con «the base game»; se compensa con la regla de espacios de nombres. `playthrough` |
| P2, ortografía | Británica | Americana (era la recomendada): se pierde coincidir con las API de .NET y Godot (`Color`, `Initialize`, `Normalize`); conviven las dos grafías donde manda una API (R11). Se gana no renombrar `CubicMetre` ni `Litre` |
| P3, reparto | 6 historias de ≤6 archivos | Una sola con permiso para 14 archivos |
| P4, migración | Sin pasos, `schema_version` en 1 | Escribir migraciones y subir a 2 |
| P5, especificaciones | Sistema a sistema, antes de su primera historia de datos | Pasada única ahora; no tocarlas |
| P8, glosario vivo | `docs/20-arquitectura/glosario-de-identificadores.md` | Solo en este ADR |

## Consecuencias
### Positivas
- El modder y el programador leen un solo idioma; los editores con JSON Schema autocompletan en inglés.
- Los IDs de texto quedan congelados antes del primer guardado y del primer mod.
- ADR-0027 puede derivar las claves de texto de los IDs.

### Negativas (costes aceptados)
- Quien diseña lee español en las especificaciones e inglés en `data/`: hacen falta la tabla y el glosario hasta que las especificaciones se pasen.
- `game` nombra a la vez la partida, el ensamblado de presentación y el producto (P1).
- La ortografía británica convive con la americana de las API (P2).
- Vectores dorados del azar regenerados una vez.
- Notas posteriores en ADR aprobados y manifiesto de control regenerado.

## Riesgos
- **Traducciones incoherentes del mismo término** en sistemas distintos → glosario obligatorio (convención 1) y revisión en `/revisar-codigo`.
- **Vectores dorados regenerados «a ojo»** (se copian del resultado y dejan de probar nada) → en M-5 los valores nuevos se calculan con la misma referencia independiente que usó la historia original de azar, no con el código bajo prueba; el informe lo muestra.
- **Restos en español que nadie ve** → test de arquitectura nuevo (M-6): recorre claves y rutas de `data/` y los literales de texto de `src/` y falla con caracteres no ASCII o con palabras de una lista corta de restos conocidos (`_mundo`, `version_esquema`, `x-clase`, `anadir`…). Los valores traducidos de `data/locale/` (ADR-0027) quedan fuera: se revisan sus rutas y claves, no su texto.
- **La ortografía se mezcla** al copiar nombres de las API → revisión en `/revisar-codigo`; no hay test automático, porque no distingue un nombre propio de uno impuesto.
- **Historias en curso que usan los nombres viejos** → la migración se hace en un hueco sin otras sesiones de código sobre `src/Content`; la principal lo coordina con `/repartir`.

## Rendimiento
No afecta.

## Determinismo y mods
- **Azar:** el hash del propósito sale de su texto. Al renombrar `partida.fundador` cambian todas las tiradas de fundadores: mismo mundo imposible entre antes y después. No hay partidas guardadas ni soak de referencia; se acepta.
- **Hash de datos:** se calcula sobre el modelo tipado (ADR-0007 D10), no sobre las claves del archivo: renombrar claves no lo cambia. Renombrar el conjunto `tiempo` → `time` sí puede cambiarlo si el nombre de la tabla entra en la forma canónica (sin comprobar en `ContentHashWriter`; M-4 lo anota). El hash de `data/` real no está fijado en ningún test. Los dos hashes dorados de `ContentHashTests` usan tablas de pega y cambian solo si M-6 renombra sus nombres de tabla.
- **Hash de estado:** no hay nombres en español en `Simulation/Hashing`; no cambia.
- **Mods:** no existe ninguno; el formato nace en inglés.

## Migración
### Tamaño (inventario del 2026-12-05)
- `src/`: 14 archivos (`ErrorMessages`, `WorldTimeBinding`, `JsoncReader`, `SchemaValidator`, `SchemaConventions`, `ParameterOwnership`, `SchemaTree`, `QuantityConverter`, `LayerComposer`, `ResourceUnit`, `ResourceDefinition`, `RollPurposeRegistry`, y por un comentario `StableHash` y `WorldSeed`).
- `data/`: 2 archivos, que además se mueven de carpeta.
- `tests/`: unas 290 apariciones de nombres en español en 24 archivos, 112 textos de error en español en 23, y 40 archivos en 4 carpetas con nombre en español.
- Documentos: notas posteriores en 6 ADR aprobados, manifiesto regenerado, CLAUDE.md, y los nombres en las especificaciones (P5).

### Historias
[decisión del usuario, 2026-12-05, P3: 6 historias de ≤6 archivos sin contar tests] Cada una con TDD: primero se cambian los tests a los nombres en inglés (fallan), después el código. Ninguna pasa de 6 archivos sin contar tests. Orden recomendado: el de la lista.
| # | Historia | Archivos (sin tests) | Tests que cambian |
|---|---|---|---|
| M-1 | Errores de carga en inglés | `ErrorMessages.cs`, `WorldTimeBinding.cs`, `JsoncReader.cs` (3) | Las aserciones de texto de 23 archivos de `Datos/` y `Time/` |
| M-2 | Cabecera `schema_version` | `SchemaValidator.cs`, `tiempo.jsonc`, `tiempo.schema.json` (3) | Todos los datos de pega con cabecera |
| M-3 | Marcas `x-class`, `x-flow`, `x-owner`, `x-cites`, sufijo `_world`, símbolos `unit` y `deg` | `SchemaConventions.cs`, `ParameterOwnership.cs`, `SchemaTree.cs`, `QuantityConverter.cs`, `ErrorMessages.cs`, `tiempo.schema.json` (6) | `SchemaConventionsTests` (44), `ParameterOwnershipTests` (69), `QuantityConverterTests`, `SchemaFixtures` |
| M-4 | Datos del tiempo: carpeta, archivo, claves, conjunto y validador | los 2 de `data/` (movidos), `WorldTimeBinding.cs`, `SchemaConventions.cs` (comentario) (4) | `WorldTimeDataTests`, `DataFolderTests`, `ParameterLoadingTests` |
| M-5 | Operaciones de capa, campos y unidad de recursos, propósito de azar y los tres comentarios con ortografía americana | `LayerComposer.cs`, `ResourceUnit.cs`, `ResourceDefinition.cs`, `RollPurposeRegistry.cs`, `StableHash.cs`, `WorldSeed.cs` (6) | `LayerComposerTests`, `ContentLoaderLayerTests`, `LayerValidationTests`, `ResourceDefinitionTests`; **vectores dorados**: 5 filas de `KeyedRandomTests`, 5 de `KeyedDistributionsTests`, los valores de `KeyedRandomBaseTests`, y `RollPurposeRegistryTests`, `ModRandomTests` |
| M-6 | Solo tests (commit de refactor): carpetas y espacios de nombres, datos y sistemas de pega, lista dorada de procesos, fichero dorado de `ModApi` renombrado, el test nuevo que detecta restos en español y la regla del segmento `Game` | 0 (unos 45 de tests) | Todos los citados; la lista dorada de `ProcessScheduleTests` cambia de orden; las filas doradas con `prueba.*` de azar (2 + 2) se regeneran |

Se recomienda hacerlas en una sola sesión y seguidas.

[decisión del usuario, 2026-12-05, P4] **Excepción a «un cambio de esquema exige una migración»:** no se escriben pasos de migración y `schema_version` sigue en 1. Motivo: no existe ningún archivo fuera del repositorio que migrar y un paso de migración no puede leer una cabecera cuya propia clave cambia de nombre. Vale solo para esta migración; se anota en el informe de M-2 a M-4. **Consecuencia:** una copia de datos con las claves viejas no se migra, falla al cargar.

### Documentos
- **Notas posteriores (admin, la principal) al aprobar este ADR**, cada una con una línea que remite a esta tabla, sin cambiar el texto anterior:
  - ADR-0002: D1 (`paso_mundo_s`, `pasos_por_s_max`, `data/partida/tiempo`), D3 y D4 (IDs de proceso).
  - ADR-0003: los ejemplos de IDs de comando, si los cita en español.
  - ADR-0005: pregunta 3 sin efecto; pauta de nombres; `partida.fundador` → `game.founder`; criterio 2 (vectores regenerados por este ADR).
  - ADR-0007: D1, D5, D7, D8; preguntas 2 y 3; notas del 2026-12-03.
  - ADR-0012: nombres de sección. ADR-0021: manifiesto, `fallo_de_mod`, `data/partida/mods` → `data/game/mods`. ADR-0022: procesos, `data/avisos/`, parámetros.
- **ADR-0025** (borrador): ya recoge `user://saves/`; la historia guardado-y-carga 009 y el manifiesto, si citan `partidas`, los pone al día la principal.
- **Registro TR:** `TR-idioma-001` ya está añadido.
- **Glosario vivo:** lo mantiene la principal en `docs/20-arquitectura/glosario-de-identificadores.md`; le faltan los términos de la tabla «Sexo, orientación y nombres de los colonos».
- **Manifiesto de control:** se regenera con `/create-control-manifest` (cita `x-clase`, `x-duena`, `version_esquema`, `anadir_a` y unos 20 parámetros).
- **`docs/20-arquitectura/`** (`datos.md`, `determinismo.md`, `mods.md`): la principal sustituye los identificadores citados.
- **Épicas e historias sin empezar** que citen nombres viejos: la principal las pone al día al repartir.
- **Especificaciones aprobadas:** [decisión del usuario, 2026-12-05, P5] sus nombres de parámetro se cambian sistema a sistema, en la pasada admin que precede a la primera historia de datos de cada sistema, que además añade sus términos al glosario.

## Criterios de validación
1. `dotnet build` sin warnings y `dotnet test TheGrass.sln` en verde tras cada historia; el historial muestra el test antes que el cambio.
2. Tras M-6, el test de restos en español pasa: ni claves, ni rutas de `data/`, ni literales de `src/` con caracteres no ASCII o palabras de la lista.
3. Los vectores dorados nuevos coinciden con la referencia independiente (M-5).
4. Un archivo de datos con una marca vieja (`x-clase`) falla con un error en inglés que nombra archivo, línea y clave.
5. `/architecture-review` no encuentra identificadores en español citados como vigentes en ADR, manifiesto ni historias.

## Preguntas abiertas
Ninguna abierta.

Cerradas el 2026-12-05 («Quinta ronda»):
- **Q1.** `Game` prohibido en C# como carpeta, espacio de nombres o tipo fuera de `src/Game`; `GameSession` si hace falta un nombre de sistema (frente a otro nombre de sistema solo en C# y a no poner regla). [decisión del usuario]
- **Q2.** Verbos con `-ise` (frente a `-ize`, Oxford). [decisión del usuario]

Cerradas el 2026-12-05 («Cuarta ronda»):
- **P1.** «partida» = `game`. [decisión del usuario]
- **P2.** Ortografía británica. [decisión del usuario]
- **P3.** 6 historias de ≤6 archivos sin contar tests. [decisión del usuario]
- **P4.** Sin pasos de migración; `schema_version` en 1. [decisión del usuario]
- **P5.** Nombres de las especificaciones: sistema a sistema, antes de su primera historia de datos. [decisión del usuario]
- **P6.** Glosario aceptado, con ortografía británica. [decisión del usuario]
- **P7.** Se añade `TR-idioma-001`. [decisión del usuario]
- **P8.** Glosario vivo en `docs/20-arquitectura/glosario-de-identificadores.md`. [decisión del usuario]

## Notas posteriores
- **2026-12-06 (admin, decisión del usuario «Las notas a ADR aprobados»; resultado de `revision-arquitectura-2026-12-06.md`, M1 y M2; sin tocar el texto anterior).**
  1. **Aprobado el 2026-12-06.** Las menciones a «El ADR sigue en borrador» («Fecha de la decisión», primera línea de «Decisión», «Documentos») y la referencia a ADR-0025 D1 como borrador en la fila `user://partidas/` quedan sin efecto: ADR-0025 también está aprobado (y la subcarpeta es `saves`).
  2. **Roce con ADR-0027 D3.** El test de restos de M-6 falla con literales no ASCII en `src/`; la marca `⟦clave⟧` será un literal de `src/Presentation`. Hoy no hay ninguno; la historia que lo introduzca escribe la marca con escapes o añade una excepción al test (ver la nota del 2026-12-06 de ADR-0027). [PREGUNTA: sin decidir cuál.]
  3. **Citas en español.** `agua.publicacion` ya se cita como `water.publish` (R10); ADR-0014 (borrador) aún lo cita en español y lo corrige quien lo reclame.
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, M1; sin tocar el texto anterior).** La tabla «Procesos» no tiene los cuatro procesos de los ADR aprobados el 2026-12-07: `roads.route_grid` y `settler_transport.invalidate` (ADR-0014 D3), `storage.indexes` y `resources.indexes` (ADR-0015 D2). Se leen como parte de ella; sus filas completas están en las notas del 2026-12-07 de ADR-0002. El «ADR-0014 (borrador)» del punto 3 anterior queda sin efecto: está aprobado.
- **2026-12-07 (admin; corrección de recuento aprobada por el usuario; no cambia ninguna decisión).** La fila de tests de la lista dorada decía «31 IDs» y la tabla «Procesos» lista **32**: se corrige la cifra. Con los cuatro procesos de la nota anterior son **36**, los que tiene `ProcessScheduleTests`.
