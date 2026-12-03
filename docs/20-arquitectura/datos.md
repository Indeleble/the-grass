---
titulo: Arquitectura — datos, registro de contenido y ajustes
sistema: arquitectura
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/mods.md
  - docs/10-sistemas/revision-cruzada-2026-11-30b.md
  - docs/10-sistemas/partida/opciones-y-mods/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/30-investigacion/spike-formato-datos.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/30-investigacion/spike-mods.md
---

# Datos, registro de contenido y ajustes

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007.** Formato, dependencia, unidades y dueño único están decididos por ADR-0007 (aprobado) tras SP-5. La premisa anterior «JSON con esquema, sin dependencia nueva» era **falsa** (la BCL de .NET 8 lee JSONC pero no valida JSON Schema) y queda corregida abajo.

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** sección nueva «Parámetros que fijan ADR-0009, 0012 y 0013».

> **Actualizado 2026-12-03 con ADR-0022 y ADR-0023 (aprobados):** sección nueva «Catálogo de avisos y parámetros del microclima».

> **Actualizado 2026-12-03 con ADR-0020 y ADR-0021 (aprobados) y SP-10:** operaciones de parche y mods, carpeta de mods y manifiesto, datos de las acequias y parámetros de mods.

Requisitos: TR-datos-001 a 007 y los esquemas de cada sistema (TR-recur-004, TR-alm-004, TR-edif-002, TR-rec-005, TR-min-005, TR-zonas-008, TR-cult-003, TR-proc-005, TR-suelo-004, TR-mapa-006, TR-camara-003, TR-luz-007). Decide ADR-0007 (aprobado, tras el mini-spike SP-5). Regla vigente: `.claude/rules/data.md`.

## Lo que ya es premisa
- Todo valor de balance, parámetro de diseño y definición de contenido en `data/`, con esquema validado al arrancar e IDs de texto estables; el código define comportamientos (CLAUDE.md; paquete R-07, decisiones 1 y 2).
- Formato de texto con comentarios y esquema: **JSONC + JSON Schema 2020-12** (ADR-0007); no `.tres` (la simulación no puede depender de Godot). Unidad en el nombre (`_m`, `_s`, `_kg`, `_m3`, `_h`). `version_esquema` entero por archivo y migraciones en memoria. Hash SHA-256 del modelo tipado en forma canónica, en la cabecera del guardado y en la salida de SimCli.
- Los IDs de texto (ASCII, sin tildes: `lena`) se convierten a enteros al cargar; los bucles no buscan por texto.

## Registro de contenido
- **Ensamblado `TheGrass.Content`** (`src/Content`, ADR-0007; lo crea la primera historia, con permiso del usuario): lee `data/` y los mods de datos, migra, valida con JsonSchema.Net y compone las capas; entrega a `Simulation` un `ContentSet` tipado e inmutable. Los tipos (`ResourceDef`…), el `ContentSet`, el registro por ID y el hash viven en `Simulation` (C# puro); `Content` los construye y `Simulation` nunca lo referencia. Lo enlaza el punto de entrada (`Game`, `SimCli`, tests).
- Una tabla tipada por tipo de contenido (recursos, sustratos, especies, cultivos, tipos de edificio, almacenamiento, procesos, zonas, avisos, capas…), construida al arrancar y **inmutable durante la partida**.
- Capas de carga: juego base, después cada mod en el orden efectivo (F2 de opciones y mods). Para un mismo ID gana el último; cada entrada guarda su origen para el gestor («cambia contenido existente»). Operaciones: añadir, sustituir entera, parchear campos (TR-datos-006). `anadir`, `sustituir` y `parchear` están desde el MVP, con capas en memoria; la partida del MVP se crea sin mods. `anadir_a` y `quitar_de` (sobre listas de escalares) llegan con el cargador, en el vertical slice (ADR-0021 D12; nota de ADR-0007).
- El ID entero es el índice en la tabla de esta carga; en el guardado va el **ID de texto** (TR-guardado-003), y al cargar se vuelve a resolver.

## Validación al arrancar
1. Esquema de cada archivo (tipo, rango, unidad, campos obligatorios) con error «archivo, clave, motivo».
2. Referencias entre tablas (un cultivo que cita un recurso que no existe).
3. **Validaciones cruzadas entre sistemas, en un orden declarado** (TR-datos-003): cada validador declara qué tablas lee; se ejecutan en orden topológico, igual que los procesos (`determinismo.md` §2.2). Casos conocidos: horario de necesidades contra las franjas de tiempo; puestos de trabajo contra atributos practicables; F2 del ciclo de luz contra los datos de tiempo de la partida; tamaño mínimo de zona contra `m2_por_plaza`; latencia de tiempo (regla 11) contra las velocidades.
4. Datos base inválidos bloquean crear partida (inicio y fin, regla 4.1); un mod inválido queda «Con error» y no se activa (opciones y mods, regla 18).

## Catálogo de avisos y parámetros del microclima (ADR-0022 y ADR-0023)
- **Catálogo de tipos de aviso** en `data/avisos/`, tipado por `Content` (ADR-0022 D1). Cada tipo fija su clase (estado o suceso), gravedad, sujeto y calificador de su clave (D3) y su plantilla. Validaciones: un tipo crítico sin señal en el mundo no valida; el esquema **no tiene campo de previsión** (solo hechos, regla 5 de avisos). Los tipos de un mod se declaran igual y pasan la misma validación (D9). En el guardado, tipos y ordinales de contenido van por ID de texto.
- **`lado_microclima_celdas`** (= 4, celda de 8 m) en `data/mundo/clima`: parámetro técnico validado (divisor de 16), guardado con la partida; un mod no lo cambia en una partida empezada (ADR-0023 D1). El usuario quiere valorar más adelante 4 o 2 m.
- **`hietograma_pesos`**: lista de pesos enteros positivos que se estira sobre la duración de la tormenta; uniforme (un solo peso) en el MVP. Validación: ningún paso lleva más de la mitad de la lámina; duración mínima ≥ 1 h con α > 0,7 (ADR-0023 D7, ADR-0001).
- **`duracion_tormenta_h`** (mínimo y máximo): la duración se sortea en minutos enteros entre ambos, incluidos.
- El umbral del nivel de trozos de los radios del microclima (8 trozos) es una constante técnica, no un dato (ADR-0023 D3).

## Convención de unidades y k (aviso N-A1, TR-datos-004) — decidida por ADR-0007
**Decidido:** opción (a) con el sufijo `_mundo` **al final, tras la unidad** (`limite_lena_campamento_m3_mundo`). Cada campo numérico declara `x-clase` (`natural` | `mundo`) y, si es un flujo, `x-flujo`; el nombre acaba en `_mundo` si y solo si la clase es `mundo`, y una prueba recorre los esquemas. Las cantidades se guardan en la unidad mínima de ADR-0004 (cm³, g, 0,1 L, ms). El texto siguiente conserva el análisis original.

Desde la opción C del tiempo observable, todo flujo de la actividad se escribe en cifras reales por día natural y la simulación lo multiplica por k. La revisión cruzada 30b encontró valores ya en «cuenta de mundo» (× k) junto a otros en natural en la misma tabla (`limite_lena_campamento_m3` = 24,4 frente a `lena_inicial_campamento_m3` = 1; `plantas_arranque_max`, `nopalera_plantas_min`).

Opciones:
- **(a, recomendada por la revisión)** Flujos y existencias iniciales en unidades naturales; capacidades y recuentos de mundo, ya en cuenta de mundo, con el sufijo `_mundo` en el nombre. El esquema marca cada campo con su clase (`natural` o `mundo`) y la carga solo aplica k a los `natural` que son flujos.
- (b) Todo en natural y k al crear la partida.

Requisito para el ADR, sea cual sea la opción: la clase de cada campo está en el esquema, no en el código; una prueba recorre los esquemas y falla si un campo de flujo no declara su clase. La decisión es del usuario (`vision-general.md`, decisión 4).

## Un parámetro, un dueño (aviso N-A3, TR-datos-005)
Cada parámetro vive en el archivo del sistema dueño; los demás lo citan por su clave (`necesidades.jornada_max_h`), nunca con una copia. Una prueba busca claves repetidas en `data/` y falla. El caso que lo motiva: `jornada_max_h` aparece en necesidades (dueño, rango 8–12) y en trabajo (10 h «provisional»); la corrección de la especificación de trabajo va por `/propagate-design-change`.

## Formato (SP-5 y ADR-0007) — decidido
**Decidido por el usuario (2026-11-30, ADR-0007 aprobado): JSONC + JSON Schema 2020-12 validado con JsonSchema.Net 7.4.0, fijada en `TheGrass.Content`.** SP-5 refutó la premisa de este borrador («JSON con esquema, sin dependencia nueva»): la BCL lee JSONC (`JsonCommentHandling.Skip`, comas finales) pero **no valida JSON Schema**, así que hace falta un paquete; lo que se decide es dónde vive. JsonSchema.Net aporta 1 dependencia directa y 3 transitivas (JsonPointer.Net, Json.More.Net, Humanizer.Core) y solo las usa `TheGrass.Content`, de modo que `Simulation` sigue sin dependencias externas. Hay que comprobar que cargan dentro de un proyecto Godot mono y que `data/` está disponible fuera del `.pck` en el juego exportado.

| | TOML (+ Tomlyn) | JSONC + JSON Schema (elegida) |
|---|---|---|
| Lectura humana y comentarios | Muy buena; comentarios nativos | Buena con JSONC |
| Esquema y validación | Sin estándar; mismo esquema tras convertir | JSON Schema maduro; editores que autocompletan; todos los errores de un archivo de una pasada, 10/10 con archivo, clave y línea |
| Dependencias | 2 | 1 directa + 3 transitivas, aisladas en `Content` |
| Coste (SP-5) | 136 ms por 1.000 entradas; 65 mensajes en cascada por una comilla sin cerrar | 0,89 ms (9 entradas reales), 72 ms por 1.000 |

La opción B de SP-5 (JSONC con modelo tipado, solo BCL) paraba en el primer error y no podía llevar la clase `_mundo` en el esquema. Migración, parche, `_mundo` y hash no dependen del formato.

**Capas y parches:** RFC 7396 con tres operaciones (`anadir`, `sustituir`, `parchear`), desde el MVP; las listas se sustituyen enteras (ADR-0007 D5). El orden de las capas es el orden de carga efectivo de los mods (ADR-0021 D5). SP-10 confirmó que JsonSchema.Net 7.4.0 carga y da el mismo resultado en consola, editor y exportado.

## Parámetros que fijan ADR-0009, 0012 y 0013
Todos con esquema y validación; los nombres de archivo los fija la historia.

| Parámetro | Valor | Dónde y reglas | ADR |
|---|---|---|---|
| R (`retardo_lectura_pasos`) | 8 pasos | `data/agua/`, técnico. **El guardado lo conserva** hasta una migración explícita | 0001 (nota), 0012 P14 |
| R_h | 20 pasos | `data/`, técnico; debe seguir siendo mayor que R | 0013 D2 |
| `subpasos_por_dia_natural` | 4 | `data/`, técnico; se guarda con la partida y los mods no lo cambian en una partida empezada. No es palanca de precisión | 0013 D5 |
| Presupuesto de GPU por subpaso de humedad | ≤ 2,5 ms a 4 km | `data/` | 0013 |
| `tec_*` (forma del valle: radio mínimo del eje, longitud de onda, ω y márgenes del cauce, transición de la curva del inicio, escarpe objetivo, meandros y charca, rampa de máscara…) | los de ADR-0009 D2 y D4 | Bloque aparte del archivo de generación en `data/mundo/`; cambiarlos sube la versión del generador. Validaciones nuevas al arrancar (D14) | 0009 |
| `n_manning_asentamiento` | 0,035 (rango 0,02–0,06) | Datos de hidrología: asentamiento no explícito y nivel de crecida (F6, regla 16; pregunta 18, cerrada el 2026-12-01) | 0009 D13 |
| Días de G del asentamiento | por medir con ventana | `data/` (ADR-0001 D12) | 0009 D13 |
| `paso_mundo_s` | 60 | `data/partida/tiempo`; se guarda con la partida | 0002 D1 |

**Acequias (ADR-0020 D10), por tipo, en `data/agua/obras-hidraulicas/`:** `radio_curva_min_acequia_m` (2 m, rango 2–50), `perdida_local_conducto` (1,5; 1,0–2,8), `altura_conducto_m` (0,5; 0,2–1), además de los que ya pide la especificación.

**Mods (ADR-0021 D8), en `data/partida/mods`, técnicos y no parcheables:** `presupuesto_operaciones_por_llamada` (10.000) y `presupuesto_operaciones_inicio` (1.000.000), dentro del hash de `data/`; `aviso_tiempo_llamada_ms` (2) y `mod_sin_respuesta_s` (10), fuera.

**Manifiesto de mod (ADR-0021 D4):** `mod.jsonc`, validado con esquema en `Content`; un mod de datos declara `modapi_min` como versión del formato y de los esquemas que espera.

**No van en `data/`** (constantes técnicas, con comentario): tamaño de bloque y filtros del archivo de guardado (ADR-0012 D7), tablas φ y ψ (se generan al arrancar), cos 22,5° y la ventana de T4, intervalo de cancelación del generador.

**Hash de `data/` y guardado:** la cabecera lleva el hash y las versiones de esquema; si difiere con los mismos mods, aviso sin bloqueo. Un ID ausente al cargar se resuelve con una tabla de alias de migración o se rechaza la carga (ADR-0012 D11).

## Datos de presentación (TR-datos-007)
Asignación de acciones y contextos, capas y paletas, secciones del panel, curva del ciclo de luz, textos: mismo formato y mismo validador, cargados por `Presentation`/`Game`. Pueden leer datos de la simulación (franjas de tiempo) para validar, nunca al revés.

## Ajustes del jugador (TR-opciones-001, 002)
- Archivo por instalación en la carpeta de usuario de Godot (`user://`; ruta exacta al implementar, TR-opciones-002), con versión propia. No entra en la partida ni en el hash; nada cruza a `Simulation`.
- Valores por defecto en `data/` (opciones y mods, regla 5); opciones de mods registradas con ID estable; un valor de una opción retirada se ignora.
- Ilegible o de otra versión: valores por defecto, aviso llano y el archivo roto se conserva (caso 1).
- Carpeta de mods del jugador: `user://mods/<id>/` (ADR-0021 D4). SimCli y los tests reciben la carpeta y la lista ordenada por parámetro.

## Preguntas abiertas
1. ~~Formato de `data/`~~ y ~~convención `_mundo`~~: cerradas por ADR-0007 (aprobado).
2. Cerrada (ADR-0021 D12): en el MVP no hay mods; `anadir`, `sustituir` y `parchear` en el registro; `anadir_a` y `quitar_de`, en el vertical slice.
3. [PREGUNTA] Verificar la API de JsonSchema.Net 7.4.0 con Context7 antes de la primera historia de datos (ADR-0007, «Qué probar»). La carga en Godot mono y en el exportado quedó confirmada por SP-10 (M11).
