---
titulo: ADR-0007 — Formato de datos, registro de contenido, validación y convenciones
sistema: transversal
estado: aprobado
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/datos.md, docs/20-arquitectura/capas.md, docs/20-arquitectura/vision-general.md, docs/30-investigacion/spike-formato-datos.md, docs/10-sistemas/revision-cruzada-2026-11-30b.md, docs/40-decisiones/adr-0004-numeros-exactos.md]
sustituye:
---

# ADR-0007 — Formato de datos, registro de contenido, validación y convenciones

## Resumen
`data/` se escribe en JSONC con un JSON Schema 2020-12 por archivo, validado con JsonSchema.Net desde un ensamblado de carga aparte (`TheGrass.Content`) que entrega a `Simulation` estructuras tipadas inmutables; `Simulation` sigue sin dependencias externas. Fija además el registro de contenido por ID (texto en disco, entero en memoria), la convención de unidades (`_mundo` al final, tras la unidad) y un único dueño por parámetro.

## Fecha de la decisión
2026-11-30 (formato, dependencia, unidades y dueño único: decididos por el usuario ese día; el resto de la redacción está pendiente de su revisión).

## Última verificación
2026-11-30 (frente a SP-5, `datos.md` y `capas.md`; las APIs de JsonSchema.Net y su licencia, sin verificar).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| TR-datos-001 | Todo valor y contenido en `data/`, con esquema validado al arrancar e IDs de texto estables | Un esquema por archivo; carga y validación en `TheGrass.Content` antes de crear la partida |
| TR-datos-002 | Formato con comentarios y esquema; versión de esquema con migraciones; hash del conjunto en guardado y SimCli | JSONC + JSON Schema; `version_esquema` entero; migraciones en memoria; hash SHA-256 del modelo tipado |
| TR-datos-003 | Validaciones cruzadas entre sistemas en orden declarado | Validadores cruzados declaran las tablas que leen y corren en orden topológico (detalle en Decisión §6) |
| TR-datos-004 | Convención `_mundo` y validación que la compruebe | Sufijo `_mundo` tras la unidad; clase (`x-clase`) en el esquema; prueba que recorre los esquemas |
| TR-datos-005 | Un parámetro, un dueño | Cada clave vive en el esquema del sistema dueño; los demás la citan por clave; prueba de claves repetidas |
| TR-datos-006 | Registro por ID que añade, sustituye o parchea; IDs ASCII a enteros | Capas base → mods; IDs de texto → enteros al cargar |
| TR-datos-007 | Datos de presentación con el mismo formato y validador | Mismo cargador; los lee `Presentation`/`Game`, nunca al revés |
| TR-recur-004, TR-alm-004, TR-edif-002, TR-rec-005, TR-min-005, TR-zonas-008, TR-cult-003, TR-proc-005, TR-suelo-004, TR-mapa-006, TR-camara-003, TR-luz-007, TR-nec-004, TR-atrib-004 | Esquemas de datos de cada sistema; validaciones cruzadas | Este ADR fija el formato y el mecanismo comunes; el contenido de cada esquema lo escribe la historia de su sistema |
| Premisa §15a / CLAUDE.md «Datos y mods» | `Simulation` C# puro; datos sin lógica; validados al arrancar y convertidos a estructuras tipadas; mods de datos | Dependencia aislada en `TheGrass.Content` |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica al formato (ninguna API de Godot). `Game` pasa la ruta de `data/` al cargador (`res://` o disco exportado: ver Preguntas abiertas) |
| Ensamblado | `TheGrass.Content` (nuevo) y `Simulation` (tipos y registro) |
| Capa | Base |
| APIs de Godot usadas | Ninguna |
| Verificación | SP-5 (consola .NET 8, SDK 8.0.428). Context7 sin consultar en esta sesión: JsonSchema.Net 7.4.0 medido en SP-5; versión, API y licencia sin verificar |
| Qué probar antes de dar por buena la decisión | Carga desde el juego exportado (los archivos de `data/` deben estar disponibles fuera de `.pck`); `JsonSchema.Net` y sus transitivas (JsonPointer.Net, Json.More.Net, Humanizer.Core) cargan dentro de un proyecto Godot mono |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0004 (unidades mínimas de las cantidades: cm³, g, 0,1 L, ms; el esquema las usa como unidad de almacenamiento). Ningún otro. Sin DESCONOCIDO |
| Permite | ADR de guardado (hash y versiones de datos en la cabecera), ADR de SimCli y de tests de datos, historias de esquemas de todos los sistemas, y ADR-0021 (mods), que usará el mecanismo de capas y parches de este ADR para fijar el orden de carga, la carpeta de mods y qué operaciones admite el MVP |
| Bloquea | Cualquier historia que cree un archivo de `data/` o lea el registro de contenido |
| Nota de orden | ADR-0004 debe estar aprobado antes. ADR-0021 no es requisito: hasta que exista, el registro carga solo el juego base y las tres operaciones de parche quedan implementadas y probadas sin mods reales (corrección de la principal, 2026-11-30, para respetar el orden de aprobación de `vision-general.md`). Este ADR no contradice ADR-0005 |

## Contexto
### Problema
Hay que decidir cómo se escribe, valida, versiona, combina con mods y convierte a estructuras tipadas todo `data/`, sin que `Simulation` dependa de librerías externas ni de Godot, y evitando errores de unidades (aviso N-A1: valores en cuenta de mundo mezclados con naturales) y parámetros duplicados (N-A3: `jornada_max_h`).

### Restricciones (técnicas, de rendimiento, de las premisas)
- `Simulation` solo referencia `ModApi` y la BCL (`capas.md`); sin Godot; determinista.
- Datos sin lógica; validación al arrancar; datos base inválidos bloquean crear partida; un mod inválido queda «Con error» y no se activa.
- El hash del conjunto de datos debe ser igual entre ejecuciones y no depender del texto (comentarios, orden, formato).
- Los mods de datos solo ven `data/` y el registro; los de código solo `ModApi` (ADR-0021).
- Corrección de una premisa: `datos.md` y `vision-general.md` decían «JSON con esquema, sin dependencia nueva (BCL)». **Es falsa** (hipótesis H1 de SP-5, refutada): la BCL de .NET 8 lee JSONC pero **no valida JSON Schema**. Hace falta un paquete NuGet; lo que se decide es dónde vive. Hay que corregir esa frase en `datos.md` y `vision-general.md` (ver Consecuencias).

### Spike
`docs/30-investigacion/spike-formato-datos.md` (SP-5, concluyente, 2026-11-30). Medido con `recursos` (9 entradas) y 1.000 sintéticas:
- A (JSONC + JSON Schema): 10/10 errores con archivo, clave y línea; todos los errores de un archivo de una pasada; `_mundo` 3/3 con la clase en el esquema; carga 0,89 ms (real) y 72 ms (1.000); 1 dependencia directa + 3 transitivas.
- B (JSONC + modelo tipado, solo BCL): 10/10 pero para en el primer error (M4) y no puede llevar la clase `_mundo` en el esquema (M7); 0 dependencias; 19 ms por 1.000.
- C (TOML + Tomlyn + el mismo esquema): mismos resultados que A, un 17 % menos de líneas, 2 dependencias, 65 mensajes en cascada por una comilla sin cerrar, carga 136 ms por 1.000.
- Migración, parche, `_mundo` y hash no dependen del formato (H3 confirmada): mismo código sobre un árbol común `JsonNode`.

## Decisión
**Elegida por el usuario el 2026-11-30:** alternativa A, con la dependencia en un ensamblado aparte, sufijo `_mundo` al final y dueño único por parámetro.

1. **Formato.** JSONC (JSON con comentarios y comas finales: `JsonCommentHandling.Skip`, `AllowTrailingCommas`, BCL) con un JSON Schema 2020-12 por archivo. Cada archivo lleva `$schema` (autocompletado en editores) y `version_esquema` (entero). Los IDs son texto ASCII en minúsculas y `_` (`lena`).
2. **Ensamblado `TheGrass.Content`** (`src/Content`, nuevo; la carpeta y el proyecto los crea la primera historia, con permiso del usuario): lee `data/` y las carpetas de mods de datos, migra, valida con JsonSchema.Net, compone las capas y entrega a `Simulation` un `ContentSet` tipado e inmutable. Es el único ensamblado del proyecto con JsonSchema.Net.
3. **Tipos tipados y registro.** Los registros de datos (`ResourceDef`, etc.), el `ContentSet`, el registro por ID y el hash se definen en **`Simulation`** (C# puro, BCL). `Content` los **construye**; `Simulation` nunca referencia `Content`. Quien enlaza ambos es el punto de entrada (`Game`, `SimCli`, tests).
4. **Migración.** Pasos en memoria sobre el árbol, antes de validar, de `version_esquema` n a n+1. Los archivos no se reescriben (se conservan los comentarios). Un cambio de esquema exige su migración (`.claude/rules/data.md`).
5. **Capas y parche.** Orden: juego base, después cada mod en el orden efectivo de ADR-0021. Operaciones: `anadir`, `sustituir` (entera) y `parchear` (parche de fusión RFC 7396; las listas se sustituyen enteras). Para un ID, gana el último. El resultado compuesto se vuelve a validar y cada entrada guarda su origen. El registro admite las tres operaciones desde el MVP; qué mods entran en el MVP lo decide ADR-0021.
6. **Validación en tres pasos:** (a) esquema por archivo (tipo, rango, unidad, obligatorios, conjuntos cerrados), con todos los errores de una pasada; (b) referencias entre tablas; (c) validaciones cruzadas entre sistemas (TR-datos-003, TR-nec-004, TR-atrib-004): cada validador declara las tablas que lee y se ejecutan en orden topológico. Errores con el formato `archivo:línea [clave con ID] motivo`.
7. **Unidades.** Cada campo numérico lleva la unidad en el nombre (`_m`, `_s`, `_kg`, `_m3`, `_h`...). Las cantidades se guardan en la unidad mínima que fija ADR-0004 (cm³, g, 0,1 L, ms). **Sufijo `_mundo` al final, tras la unidad** (`limite_lena_campamento_m3_mundo`), para capacidades y recuentos ya en cuenta de mundo (k aplicado). Los flujos y las existencias iniciales van en unidades naturales; la simulación aplica k a los flujos. Cada campo numérico declara en el esquema `x-clase` (`natural` | `mundo`) y, si es un flujo, `x-flujo`; el nombre debe acabar en `_mundo` si y solo si `x-clase` es `mundo`. Una prueba recorre todos los esquemas y falla si falta la clase o el nombre no concuerda.
8. **Dueño único.** Cada parámetro se define en un solo esquema, el del sistema dueño, que se anota en el propio esquema (`x-duena`). Los demás archivos lo citan por clave (`necesidades.jornada_max_h`), nunca con una copia. Una prueba busca claves repetidas en `data/` y falla.
9. **IDs.** Los IDs de texto se asignan a enteros al cargar, por tabla; el entero es el índice en la tabla de esa carga y **nunca se guarda** (el guardado lleva el ID de texto, TR-guardado-003). Los bucles no buscan por texto.
10. **Hash.** SHA-256 sobre el modelo tipado en forma canónica (orden por ID de texto, decimales normalizados), independiente del formato y de los comentarios. Se guarda en la cabecera del guardado y se imprime en SimCli. Las versiones de esquema y los mods con su versión van aparte, en la cabecera.
11. **Datos de presentación y ajustes** (TR-datos-007): mismo formato, cargador y validador, consumidos por `Presentation`/`Game`; pueden leer datos de simulación para validar, nunca al revés. Los ajustes del jugador (`user://`) quedan fuera de este ADR y del hash.

### Diagrama
```
data/*.jsonc + esquemas ─┐
mods de datos ───────────┤→ TheGrass.Content ──ContentSet tipado──→ Simulation (registro, hash)
                         │   (JsonSchema.Net)                         ↑ referencia solo ModApi + BCL
Game / SimCli / tests ───┘   enlaza ambos
Referencias: Content → Simulation, ModApi (solo tipos)   ·   Simulation ↛ Content
```

### Interfaces
Internas (no son API pública de `ModApi`; los mods de datos usan los archivos, no estas interfaces):
```csharp
// Simulation (BCL): contratos y modelo
public interface IContentSource { ContentSet Load(); }          // implementada por Content
public sealed record ContentSet(IReadOnlyDictionary<string, object> Tables, string Hash);
public interface IContentTable<T> { int IdOf(string textId); T Get(int id); string TextIdOf(int id); string OriginOf(int id); }

// Content
public sealed class ContentLoader : IContentSource { /* lee, migra, valida, compone */ }
public sealed record ContentError(string File, int? Line, string Key, string Reason);
```
La versión del formato de datos para mods (`version_esquema`) y las claves visibles al modder se incorporan a `ModApi` solo si ADR-0021 lo decide.

### Pautas de implementación
- **Debe** leer `data/` solo desde `TheGrass.Content`; `Simulation` recibe el `ContentSet` ya construido.
- **Debe** validar al arrancar, antes de crear la partida, y reunir todos los errores de un archivo en una pasada, con archivo, línea, clave con ID y motivo.
- **Debe** declarar `x-clase` en cada campo numérico y acabar en `_mundo` los de clase `mundo`; `_mundo` va tras la unidad.
- **Debe** migrar en memoria por pasos, sin reescribir archivos.
- **Debe** calcular el hash sobre el modelo tipado canónico.
- **Debe** tener cada parámetro en un solo archivo, con las demás referencias por clave.
- **No debe nunca** referenciar JsonSchema.Net (ni otro paquete externo) desde `Simulation`, `ModApi` o `Presentation`.
- **No debe nunca** guardar IDs enteros en el guardado ni usarlos entre ejecuciones.
- **No debe nunca** poner lógica ni expresiones en `data/`.
- **No debe nunca** modificar el registro de contenido durante la partida.
- **No debe nunca** calcular el hash sobre el texto de los archivos.

## Alternativas consideradas
### Alternativa 1 (elegida): JSONC + JSON Schema (JsonSchema.Net)
- Descripción: ver Decisión.
- Pros: esquema estándar que los editores usan y que sirve a los modders; todos los errores de un archivo de una pasada; `_mundo` en datos; un solo mensaje por error de sintaxis; carga sin conversión (0,89 ms por 9 entradas).
- Contras: una dependencia con 3 transitivas; comas y llaves al editar a mano; mensajes técnicos en inglés (requieren textos propios).
- Elegida por el usuario el 2026-11-30.

### Alternativa 2: TOML (Tomlyn) + el mismo JSON Schema
- Descripción: TOML convertido a árbol JSON y validado con el mismo esquema.
- Pros: más legible (−17 % líneas) y comentarios nativos; mismos resultados de M3, M5–M8.
- Contras: segunda dependencia; errores de sintaxis en cascada (65 mensajes por una comilla); números como `double`; carga 1,9 veces más lenta (despreciable); en TOML la línea de una tabla en línea es la de su clave.
- Por qué no: preferencia del usuario por una sola dependencia y la carga más simple. Cambiar a TOML después solo cambia el lector y convertir los archivos (SP-5, H3).

### Alternativa 3: JSONC + modelo tipado, solo BCL
- Descripción: el esquema son los registros C# más reglas propias.
- Pros: cero dependencias; la carga más rápida (0,27 ms; 19 ms por 1.000).
- Contras: para en el primer error (M4); la clase `_mundo` iría en atributos de C#, no en el esquema (M7, incumple `datos.md`); sin esquema para editores ni modders.
- Por qué no: incumple M7 y no ofrece esquema a los modders.

## Consecuencias
### Positivas
- Un solo esquema sirve al validador, a los editores y a los modders.
- `Simulation` conserva cero dependencias externas; la dependencia se puede sustituir (JsonSchema.Net por otro validador, o JSONC por TOML) tocando solo `Content`.
- Errores de unidades detectables por prueba; dueño único comprobable.

### Negativas (costes aceptados)
- Un ensamblado más y una dependencia con 3 transitivas.
- Hay que escribir textos de error propios y mantener los esquemas.
- Hay que corregir `datos.md`, `vision-general.md` y `.claude/rules/data.md` (frase «sin dependencia nueva» y «TOML o JSON»): lo propone este ADR, lo aplica la sesión principal.
- `sufijo` largo en los nombres (`..._m3_mundo`).

## Riesgos
- Mantenimiento o licencia de JsonSchema.Net (MIT según SP-5, sin verificar) → verificar antes de aprobar; el validador está aislado en `Content` y es sustituible.
- Las dependencias no cargan en el proyecto Godot mono o en el juego exportado → probarlo en la primera historia (SP-5 solo midió en consola .NET).
- Decimales con más de 15 cifras o tablas anidadas profundas no medidos → la historia de esquemas los incluye en sus tests; las cantidades van en enteros (ADR-0004), lo que reduce el riesgo.
- Comas y llaves frustran a los modders → documentación, `$schema` en cada archivo, mensajes con la línea.
- Tiempo de arranque sin presupuesto aprobado → ver Preguntas abiertas.

## Rendimiento
- CPU: nada por tick; el registro es inmutable. Carga y validación: 72 ms por 1.000 entradas (i7-13700HX, mediana de 3, Release).
- Memoria: el árbol `JsonNode` se descarta tras construir el modelo tipado.
- Carga: una vez al arrancar y al activar mods.
- Guardado: el hash del conjunto (32 bytes) y las versiones en la cabecera.

## Determinismo y mods
- Mismos datos y mismo orden de mods ⇒ mismo `ContentSet` y mismo hash; el orden de carga entra en el hash compuesto (SP-5 M6/M8). El hash no depende de comentarios, del formato ni del orden en el texto.
- Un guardado registra el hash, las versiones de esquema y los mods con su versión (ADR-0021 fija los campos).
- Un mod de datos solo cambia el registro por `anadir`, `sustituir` o `parchear`; no modifica el estado de la partida.

## Migración
No cambia código existente (aún no hay `data/` con este formato). Los borradores de datos que existan en otro formato se convierten con la primera historia; la reglas `.claude/rules/data.md` se actualizan por la sesión principal.

## Criterios de validación
- Test: cada archivo de `data/` pasa su esquema; cada esquema declara `x-clase`; los nombres con `_mundo` concuerdan con la clase.
- Test: ninguna clave repetida en `data/`.
- Test: 10 casos de error de SP-5 con archivo, clave y línea; migración v1→v2 con el mismo hash que v2.
- Test: mismo hash en dos ejecuciones y con comentarios añadidos/quitados.
- Test de arquitectura: `Simulation`, `ModApi` y `Presentation` no referencian JsonSchema.Net ni `Content`.
- Carga correcta desde el juego exportado y desde `SimCli`.
- Tiempo de carga dentro del presupuesto de arranque, una vez aprobado.

## Preguntas abiertas
Las de SP-5, con la recomendada propuesta (el usuario las confirma al revisar el ADR):
1. Cerrada (decisión del usuario, 2026-11-30). Errores de un mod con la línea de su archivo: validar cada entrada del mod contra la definición del esquema (`$defs`) **antes** de componer, de modo que el error lleve el archivo y la línea del mod; los errores de la composición llevan el origen sin línea.
2. Cerrada (decisión del usuario, 2026-11-30). Añadir a una lista con un parche. Con el parche de fusión, añadir una etiqueta obliga a repetir la lista: una operación `anadir_a` por campo de lista (con `quitar_de`), definida por el ADR-0021 si entra en el MVP; hasta entonces, repetir la lista.
3. Cerrada (decisión del usuario, 2026-11-30). Textos de error para el modder: tabla propia de mensajes en español por palabra clave del esquema (`required`, `type`, `enum`, `minimum`, `additionalProperties`), con el texto técnico original entre paréntesis.
4. Cerrada (decisión del usuario, 2026-11-30). Esquema a mano o generado: a mano (el SDK fijado es 8; `JsonSchemaExporter` es de .NET 9 y no expresa `x-clase`), con una prueba que compruebe que cada esquema describe su registro tipado.
5. Cerrada (decisión del usuario, 2026-11-30): **se fija JsonSchema.Net 7.4.0**, con licencia MIT, medida en SP-5 y compatible con net8.0. Si algún día hace falta la 9.x, se compila desde el fuente MIT; no se usa su binario de NuGet. Antecedentes: licencia y versión de JsonSchema.Net. Verificado en NuGet el 2026-11-30: el código es MIT; la 7.4.0, medida en SP-5 y compatible con net8.0, es MIT sin condiciones; la página de la 9.7.1, la actual, añade un acuerdo de «maintenance fee» para los binarios precompilados. **El usuario pide estudiar la 9.x antes de decidir** (2026-11-30). Opciones: fijar la 7.4.0, usar la 9.x si el acuerdo lo permite, o compilar la 9.x desde el fuente MIT.
   Lectura del acuerdo de la 9.7.1 («Open Source Maintenance Fee Agreement», 2026-11-30):
   - Afecta solo al binario precompilado de NuGet. Compilar desde el fuente MIT queda fuera: «does not limit User's ability to access, modify, or distribute the Software's source code or self-compiled binaries».
   - Cobra una cuota mensual de importe no indicado a quien use el binario en actividades con ingresos de 10 000 US$ o más al año. Exentos: quien ingrese menos y quien pague soporte aparte.
   - No dice desde qué versión rige ni resuelve el caso de un juego comercial que incluye la DLL.
6. Cerrada (decisión del usuario, 2026-11-30). Presupuesto de tiempo de arranque (M9): 2 s para cargar y validar el juego base y 500 ms por mod, sin contar el arranque de Godot; a confirmar con el hardware objetivo (R-04, sin definir).
7. Cerrada (decisión del usuario, 2026-11-30). Dónde se leen los archivos de `data/` en el juego exportado: carpeta `data/` junto al ejecutable, para que los modders vean los archivos base.

## Notas posteriores
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Estado real: este ADR está **aprobado desde el 2026-11-30**, con las siete preguntas cerradas por el usuario ese día (entre ellas, JsonSchema.Net fijado en la 7.4.0). La frase de «Fecha de la decisión», «el resto de la redacción está pendiente de su revisión», es anterior a la aprobación. Sobre la licencia: «Última verificación», «Compatibilidad» y «Riesgos» siguen diciendo «sin verificar»; la pregunta 5 recoge la comprobación en NuGet del 2026-11-30 (7.4.0, MIT). La revisión de arquitectura del 2026-12-02 (M7) pide comprobar versión, API y licencia de JsonSchema.Net **antes de la primera historia de datos**, por ser la única dependencia externa: queda como tarea de esa historia.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Respuesta de ADR-0021 (aprobado el 2026-12-03) a lo que este ADR le dejaba. (1) **Qué mods entran en el MVP** (D12): ninguno; no hay cargador, carpeta de mods ni gestor y la partida se crea sin mods. El registro admite `anadir`, `sustituir` y `parchear` con capas en memoria. (2) **Pregunta 2, `anadir_a` y `quitar_de`:** no entran en el MVP; llegan con el cargador, en el vertical slice, como dos operaciones sobre un campo de lista de escalares de una entrada existente (`anadir_a` añade al final los valores que no estén, en el orden dado; `quitar_de` quita los que estén; sobre otro tipo de campo, error de validación con archivo y clave). Mientras tanto, repetir la lista. (3) **Versión del formato de datos:** el manifiesto `mod.jsonc` se valida con esquema en `Content`, y un mod de datos declara `modapi_min` como versión del formato y de los esquemas que espera; no se añaden tipos a `ModApi` (D4).
- **2026-12-05 (admin, decisión del usuario; registro-de-contenido 030; sin cambiar el texto anterior).** `IContentTable<T>` tiene además `Count` y `Contains(int id)`, para preguntar si un ID entero existe sin provocar una excepción. Un ID válido va de 0 a `Count` − 1.
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin cambiar el texto anterior).** Mismos mecanismos, nombres en inglés de la tabla de ADR-0026. D1: `version_esquema` → `schema_version`. D5: `anadir`/`sustituir`/`parchear` → `add`/`replace`/`patch`. D7: sufijo `_mundo` → `_world`, `_por_` → `_per_`, valor `mundo` → `world`, símbolos `ud` → `unit` y `grado` → `deg`. D8: `x-clase` → `x-class`, `x-flujo` → `x-flow`, `x-duena` → `x-owner`, `x-cita` → `x-cites` (`x-ref` no cambia). Pregunta 2 y nota del 2026-12-03: `anadir_a`/`quitar_de` → `add_to`/`remove_from`. **Pregunta 3 sin efecto:** los mensajes propios al modder van en inglés, con el texto técnico entre paréntesis como hasta ahora (R8). No hay pasos de migración: `schema_version` sigue en 1 y una copia con las claves viejas falla al cargar (P4 de ADR-0026). Hasta que se cierren las historias M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos.
- **2026-12-12 (admin, decisión del usuario D7; amplía D7 y D8, sin cambiar el texto anterior).** Los datos con reloj «por día de juego, sin `factor_calendario`» llevan una marca propia en el esquema: `"x-clock": "game_day"`. Es el único valor admitido y solo vale en un campo numérico cuyo nombre acaba en una unidad de tiempo, que sigue llevando `x-flow`. No sustituye a `x-class` (que decide el sufijo `_world`): donde está `x-clock`, el factor de calendario no se aplica, sea cual sea la clase. El cargador exige leer esos campos como datos por día de juego (`TryRatePerGameDay`, `TryGameDays`); leerlos como una tasa o duración corriente es un error de programación, y al revés. Hoy la llevan `mud_drying_days_world` y `use_decay_per_day`. `schema_version` sigue en 1: es una anotación, sin cambio de datos.
