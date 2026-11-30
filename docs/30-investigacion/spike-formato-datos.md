---
titulo: Spike — formato de data/ (TOML o JSON con esquema)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/datos.md
  - docs/20-arquitectura/vision-general.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/produccion/recoleccion/pruebas.md
origen: SP-5 de vision-general.md (mini-spike pedido por el paquete, R-07)
resultado: concluyente
---

# Spike: formato de data/ (TOML o JSON con esquema)

## Pregunta
¿Qué formato de `data/` —JSON con comentarios (JSONC) o TOML— permite, con el .NET del proyecto (SDK 8.0.428), cargar un archivo real del juego y cumplir a la vez: validación con error «archivo, clave, motivo», versión de esquema con migración, parche por mod sobre un ID existente, convención `_mundo` validada y hash del conjunto de datos, con el menor coste en dependencias y código?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-datos-002 | Formato de texto con comentarios y esquema (TOML o JSON con esquema), versión de esquema por archivo con migraciones, hash del conjunto de datos en el guardado y en SimCli | paquete R-07; `datos.md` |
| TR-datos-006 | Registro por ID que admite añadir, sustituir o parchear entradas (base y mods, en orden de carga); IDs de texto ASCII convertidos a enteros | paquete R-07, decisión 2; recursos, «Pendiente» |
| TR-datos-004 (de paso) | Convención `_mundo` (N-A1 a) y validación que la compruebe | revisión cruzada 30b |

## Decisiones que alimenta
ADR-0007 «Formato de datos, registro de contenido, validación y convenciones» (`vision-general.md`, decisión 4). Este spike no lo escribe.

## Restricciones
- Premisas de CLAUDE.md: `Simulation` en C# puro sin Godot (el cargador no puede usar `.tres` ni APIs de Godot); datos sin lógica; validación al arrancar y conversión a estructuras tipadas; mods de datos.
- ADRs vigentes: ninguno aprobado en este dominio.
- Determinismo exigido: los mismos datos dan el mismo hash en dos ejecuciones; además, el mismo contenido en JSON y en TOML debe dar el mismo hash (el hash se calcula sobre el modelo tipado, no sobre el texto).
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: Windows 11 Home, Intel i7-13700HX, 32 GB, .NET SDK 8.0.428 (`global.json`). La GPU no interviene.
- Arranque: normal (sesión en paralelo `spike-datos`, sin usuario).
- Base de spikes: **no se copia** (`prototypes/base/`): ninguna pieza aplica (no hay terreno, Godot ni medición de rendimiento fina). [PREGUNTA: aplicada la recomendada — consola .NET propia]

## Opciones
### A. JSONC + JSON Schema (validador JsonSchema.Net)
JSON con comentarios y comas finales (`JsonCommentHandling.Skip`, `AllowTrailingCommas`, en la BCL). Esquema en JSON Schema 2020-12, que los editores usan para autocompletar. Origen: `datos.md` (inclinación recomendada). Ganaría si da errores con clave y línea y el esquema sirve también a los modders. Se descarta si la validación exige mucho código propio. Dependencia: la BCL **no trae validador de JSON Schema** (análisis propio, se comprueba) → NuGet `JsonSchema.Net` (MIT), solo en el prototipo.

### B. JSONC + modelo tipado (solo BCL)
El «esquema» son los registros C# (`required`, `JsonUnmappedMemberHandling.Disallow`) más reglas propias (rangos, conjuntos cerrados). Opción más simple que podría bastar: cero dependencias. Ganaría si los errores de System.Text.Json llevan ruta y línea. Se descarta si pierde errores (para en el primero) o no da esquema a los editores.

### C. TOML (Tomlyn) + el mismo JSON Schema tras convertir
TOML leído con NuGet `Tomlyn` (BSD-2), convertido a árbol JSON y validado con el mismo esquema que A. Origen: `datos.md` y paquete. Ganaría si es claramente más legible y la línea del error se recupera del árbol sintáctico. Se descarta si pierde información al convertir (tipos, fechas, enteros frente a decimales) o si las tablas largas son mucho más verbosas.

Comunes a las tres (código propio, independiente del formato, sobre el árbol genérico): migración de versión, capas base + mods con parche, comprobaciones cruzadas (masa = 1 si kg, IDs duplicados, `_mundo`) y hash canónico.

## Métricas y criterios (fijados el 2026-11-30, antes de medir)
Sin usuario: los criterios salen de `datos.md` y TR-datos-002/006; donde no hay, se aplica el recomendado y se marca. [PREGUNTA: aplicada la recomendada — criterios propuestos por la sesión]

| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| M1 | Dependencias nuevas | n.º de paquetes, licencia | `.csproj` y `dotnet list package` | — | Informativo; menos es mejor | `datos.md` («sin dependencias nuevas») |
| M2 | Tamaño del archivo real | líneas y caracteres sin comentarios | contar en `scripts/medir.ps1` | `recursos` (9 recursos del MVP) | Informativo (legibilidad) | — |
| M3 | Errores localizados | casos detectados con archivo + clave (y línea) / casos | 10 archivos con un error inyectado cada uno | ver lista de casos | **10/10 con archivo y clave**; línea, deseable | `datos.md` «archivo, clave, motivo» |
| M4 | Todos los errores de un archivo de una pasada | sí/no | un archivo con 3 errores | — | Deseable (sí) | [PREGUNTA: aplicada la recomendada] |
| M5 | Migración v1 → v2 | correcta sí/no; líneas de código propias del formato | archivo v1 con la clave antigua | — | Correcta y sin código por formato | TR-datos-002 |
| M6 | Parche por mod | resultado correcto, origen guardado | mod que añade, sustituye y parchea | — | Correcto en las tres operaciones | TR-datos-006 |
| M7 | Convención `_mundo` | violaciones detectadas / violaciones | archivo `campamento` con 3 violaciones | — | 3/3, con la clase declarada en el esquema, no en el código | TR-datos-004; `datos.md` N-A1 |
| M8 | Hash del conjunto | igual entre 2 ejecuciones; igual JSON frente a TOML | `--hash` dos veces | `recursos` + `campamento` | Igual en ambos casos | TR-datos-002; determinismo |
| M9 | Tiempo de carga y validación | ms (mediana y máximo de 3, tras calentar) | `--bench` en Release | real y sintético de 1.000 recursos | Informativo: sin presupuesto aprobado de arranque | [PREGUNTA] presupuesto de arranque |

Casos de error de M3: (1) sintaxis rota; (2) clave desconocida (errata `masa_por_unidad_k`); (3) campo obligatorio ausente (`unidad`); (4) tipo erróneo (masa como texto); (5) masa ≤ 0; (6) unidad fuera del conjunto cerrado; (7) recurso en kg con masa ≠ 1; (8) etiqueta no declarada; (9) ID duplicado; (10) ID no ASCII (`leña`).

Pasadas máximas: 3 por medida. Lista cerrada: lo que no está aquí va a «Pendiente».

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: consola .NET 8 en `prototypes/spike-formato-datos/` con lectores JSONC y TOML a un árbol común, validación por esquema (A/C) y por modelo tipado (B), reglas cruzadas, migración, capas de mods, hash; archivos de datos y casos de error; `scripts/medir.ps1`.
- Se corta: interfaz, gestor de mods, referencias entre tablas distintas, validaciones cruzadas entre sistemas (TR-datos-003), conversión a IDs enteros más allá de lo mínimo.
- Orden: M1 y M3 primero (pueden descartar opciones), luego M5–M8, M9 al final.
- Tiempo máximo: una sesión. [PREGUNTA: aplicada la recomendada]
- Código: `prototypes/spike-formato-datos/` · Salidas: `prototypes/spike-formato-datos/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-11-30 15:51 | f5d69b8 + prototipo sin commit (guardado en af8cfc7) | `scripts/medir.ps1` | Win11, i7-13700HX, 32 GB, .NET 8.0.34 | Pasada 1. Válida salvo M3/M4 de A y C: el arnés leía la salida `List` de JsonSchema.Net, que incluye los fallos de las ramas `if` (no son errores) y metía 10 líneas de ruido por caso. Defecto del arnés, no de las opciones (`resultados/medida-2026-11-30_1551.txt`) |
| 2026-11-30 15:52 | af8cfc7 + filtro (guardado en fc83fb0) | `scripts/medir.ps1` | ídem | Pasada 2: salida jerárquica sin ramas `if`. Es la que resume esta ficha (`resultados/*-2026-11-30_1552.txt`) |

Cambio del arnés entre pasadas, no de los criterios: el filtro de errores de A y C (`Esquema.Fallos`). B no cambia.

## Resultados
Opciones: **A** JSONC + JSON Schema · **B** JSONC + modelo tipado (solo BCL) · **C** TOML + el mismo JSON Schema.

| Métrica | Carga | A | B | C |
|---|---|---|---|---|
| M1 dependencias | — | 1: JsonSchema.Net 7.4.0 (+ JsonPointer.Net 5.3.1, Json.More.Net 2.1.1, Humanizer.Core 2.14.1 transitivas) | 0 | 2: Tomlyn 0.20.0 + JsonSchema.Net 7.4.0 (y sus transitivas) |
| M2 tamaño | `recursos` | 84 líneas, 1.456 car. | = A | 70 líneas (−17 %), 1.363 car. (−6 %) |
| M3 errores localizados (archivo + clave) | 10 casos | **10/10**, con línea en 10/10 | **10/10**, con línea en 10/10 | **10/10**, con línea en 10/10 |
| M3 ruido | 10 casos | 1 error por caso (2 en la clave desconocida: «falta la masa» y «clave no permitida») | 1 por caso | Igual que A, salvo sintaxis: **65 mensajes** por una comilla sin cerrar (el primero por línea, el 25, es el correcto) |
| M4 todos los errores de una pasada | 3 errores | **Sí** (4 mensajes para 3 errores) | **No**: para en el primero (System.Text.Json lanza excepción) | **Sí** (4 para 3) |
| M5 migración v1 → v2 | `masa_kg` → `masa_por_unidad_kg` | Correcta: 19 errores sin migrar, 0 migrado, hash v1 migrado = hash v2 | NO MEDIDO — B no tiene árbol propio; haría lo mismo que A antes de deserializar | Correcta, idéntica a A |
| M6 parche por mod | añadir, sustituir, parchear | Correcto: `lena` 500 (base > parchear), `ceniza` 700 (base > sustituir), `recurso_de_prueba` nuevo; 3/3 errores del mod erróneo detectados, el de masa con origen pero **sin línea del mod** | NO MEDIDO — el registro trabaja sobre el árbol, como A | Correcto, idéntico a A (mismo hash compuesto) |
| M7 convención `_mundo` | esquema con 3 violaciones | 3/3; clase en el esquema (`x-clase`, `x-flujo`) | NO CUMPLE el requisito: la clase iría en código (atributo C#), y `datos.md` la exige en el esquema | 3/3; el mismo esquema |
| M8 hash | 2 ejecuciones; JSON frente a TOML | Estable; `C776A1BA88EE79A3` | Igual | Igual (mismo hash que A y B) |
| M9 carga + validación (mediana · máx.) | real (9) | 0,89 · 0,92 ms | 0,27 · 0,31 ms | 1,20 · 1,23 ms |
| | sintético (1.000) | 72 · 88 ms | 19 · 22 ms | 136 · 137 ms |

Observaciones (no son métricas):
- Los errores salen como `archivo:línea [recursos[comida].unidad] motivo`: el índice se traduce a ID (`Claves.Legible`). La línea en TOML de una tabla en línea es la de su clave (`atributos`), no la del elemento.
- Los mensajes de JsonSchema.Net son técnicos y en inglés («All values fail against the false schema» para una clave desconocida); harían falta textos propios para el modder.
- Los decimales de TOML llegan como `double`; con estos valores (24,4) el hash coincide con JSON. Más de 15 cifras significativas: no probado.
- Editores: el mismo esquema sirve para los dos formatos. JSONC con la clave `$schema` (VS Code); TOML con la directiva `#:schema ./ruta.json` de Taplo (documentación: https://github.com/tamasfe/taplo/blob/master/site/site/configuration/directives.md).
- Lo que no depende del formato (migración, capas, `_mundo`, hash, reglas cruzadas) trabaja sobre un árbol `JsonNode` común; el lector de cada formato y su mapa de líneas ocupan unas 70 líneas en JSONC y unas 60 en TOML (`src/Lectores.cs`).

NO MEDIDO: M5 y M6 en B (sin árbol propio; harían lo mismo que A); tablas anidadas de TOML más profundas que `[[recursos]]` (los atributos van en línea); exactitud decimal de TOML con más de 15 cifras.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| H1. «JSON con esquema» no añade dependencias (`datos.md`) | **REFUTADA** | La BCL de .NET 8 lee JSONC, pero no valida JSON Schema: hace falta un paquete (aquí JsonSchema.Net, con 3 transitivas). Sin paquete solo queda B, que no tiene esquema para los editores ni da todos los errores de una pasada |
| H2. TOML es «algo verboso» en catálogos (`datos.md`) | **REFUTADA** para este archivo | TOML ocupa un 17 % menos de líneas y un 6 % menos de caracteres, con `[[recursos]]` y los atributos en línea |
| H3. La migración, el parche y `_mundo` no dependen del formato | **CONFIRMADA** | Mismo código sobre el árbol común; mismo resultado y mismo hash en A y C (M5, M6, M7, M8) |

## Conclusión
Resultado: **CONCLUYENTE** para la pregunta planteada. A y C cumplen todos los criterios; B no cumple M4 (deseable) ni M7 (la clase de unidad tendría que ir en código). Entre A y C los datos no separan nada obligatorio: la elección es de preferencia.

Recomendación (la decisión es del usuario):
1. **A — JSONC + JSON Schema 2020-12 + JsonSchema.Net.** Una dependencia (MIT, a confirmar en el ADR), la carga más simple (sin conversión), errores con línea exacta y solo un mensaje por error de sintaxis. Coste: comas y llaves al editar a mano.
2. **C — TOML + el mismo JSON Schema.** Más legible y algo más corto; el mismo esquema y la misma validación. Coste: una segunda dependencia (Tomlyn, BSD-2-Clause, a confirmar en el ADR), errores de sintaxis en cascada, números como `double` y una carga 1,9 veces más lenta (despreciable: 136 ms por 1.000 entradas).
3. **B — solo BCL.** Solo si no se admite ninguna dependencia. Pierde el esquema para los editores y para los modders, la lista completa de errores y la clase `_mundo` en datos.

La decisión es poco arriesgada: con el árbol común y el mismo esquema, cambiar de A a C (o al revés) solo cambia el lector y convertir los archivos, que es mecánico.

## ADR propuesto
- Título: ADR-0007 «Formato de datos, registro de contenido, validación y convenciones» · Ubicación: `docs/20-arquitectura/adr/` (transversal) · TR: TR-datos-002, 004, 006 (y la parte de formato de 001 a 007 según `vision-general.md`).
- Alternativas que llevar: A, C y B, con los datos de esta ficha.
- Contenido que el spike deja probado para cualquiera de A o C:
  - Esquema JSON Schema 2020-12 por archivo, con anotaciones `x-clase` (`natural` | `mundo`) y `x-flujo` en cada campo numérico, y una prueba que recorre los esquemas (`ConvencionMundo`).
  - `version_esquema` entero por archivo; migraciones paso a paso en memoria sobre el árbol, antes de validar; los archivos no se reescriben (se conservan los comentarios).
  - Registro en capas base → mods con `anadir`, `sustituir` y `parchear` (parche de fusión RFC 7396; las listas se sustituyen enteras), el resultado compuesto se vuelve a validar y cada entrada guarda su origen.
  - Hash SHA-256 sobre el modelo tipado en forma canónica (orden por ID, decimales normalizados), independiente del formato.
  - Errores `archivo:línea [clave con ID] motivo`; con la salida jerárquica de JsonSchema.Net, ignorando las ramas `if`.
- [PREGUNTA: aplicada la recomendada] Orden de sufijos: `_mundo` al final, tras la unidad (`limite_lena_campamento_m3_mundo`), por la lectura literal de «sufijo» en N-A1.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] No se copia la base de spikes: ninguna pieza aplica.
- [PREGUNTA: aplicada la recomendada] Criterios M4–M9 y tiempo máximo (una sesión) propuestos por la sesión.
- [PREGUNTA: aplicada la recomendada] JsonSchema.Net se instaló en el prototipo además de Tomlyn: sin él, «JSON con esquema» no se podía medir.
- [PREGUNTA: aplicada la recomendada] Sufijo `_mundo` al final, tras la unidad.
- [PREGUNTA] Presupuesto de tiempo de arranque (M9).
- [PREGUNTA] Dónde vive el cargador y si `Simulation` puede depender de un paquete NuGet (JsonSchema.Net, y Tomlyn si se elige C) o va en un ensamblado propio.
- [PREGUNTA] Errores de un mod con línea de su archivo: validar cada entrada del mod contra `$defs/recurso` antes de componer.
- [PREGUNTA] Parche de listas: con el parche de fusión, añadir una etiqueta obliga a repetir la lista; ¿hace falta una operación para añadir a una lista?
- [PREGUNTA] Textos de error para el modder (los de JsonSchema.Net son técnicos y en inglés).
- [PREGUNTA] ¿El esquema se escribe a mano o se genera desde los tipos? (.NET 9 trae `JsonSchemaExporter`; el SDK fijado es 8.)
- [PREGUNTA] Licencias y mantenimiento de JsonSchema.Net y Tomlyn: comprobarlos en el ADR (aquí no se verificaron).

## Pendiente
Fuera de la lista cerrada: tablas TOML más anidadas; decimales de TOML con más de 15 cifras; validaciones cruzadas entre archivos (TR-datos-003); conversión de IDs a enteros.

## Revisión
Autorrevisión (sin subagentes por la regla de ahorro de tokens):
- **¿La medición es justa?** Sí, con un matiz. A y C comparten validador, esquema y reglas; solo cambia el lector. B tiene a mano las mismas reglas que el esquema. El ruido de la pasada 1 era del arnés y afectaba igual a A y a C; se corrigió antes de resumir y se anota. Los tiempos son de una máquina y sin presupuesto, así que solo informan.
- **¿La conclusión se sigue de los datos?** Sí: que B no cumple sale de M4 y M7. Que entre A y C no hay diferencia obligatoria sale de M3 y M5–M8. El orden A > C se apoya en M1, el ruido de sintaxis y M9, y en nada más; la legibilidad (M2) favorece a C y queda a criterio del usuario.
