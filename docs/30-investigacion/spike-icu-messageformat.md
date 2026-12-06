---
titulo: Spike — Librería ICU MessageFormat 8.0.0 (ADR-0027 N2)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/40-decisiones/adr-0027-traduccion.md, docs/30-investigacion/spike-traduccion-motor.md, docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md, prototypes/spike-icu-messageformat/README.md]
origen: nuevo (petición del usuario 2026-12-06, «Mide librería»; «Qué probar» (3) y «Sin verificar» de la librería en ADR-0027)
resultado: concluyente
---

# Spike: librería ICU MessageFormat 8.0.0

## Pregunta
¿Sirve MessageFormat 8.0.0 (`jeffijoe/messageformat.net`) para lo que ADR-0027 D4, D9 y D10 le piden —construcciones admitidas con cultura explícita, reglas de plural CLDR, errores detectables y validables antes de componer, coste ≤ 20 µs por frase y salida independiente de la cultura de la máquina— en Godot 4.7.2 mono, en el editor y en el juego exportado de Windows? Y, del motor: ¿`RemoveTranslation` + `AddTranslation` refresca los controles con clave?

## Requisitos que lo motivan
| TR / decisión | Requisito | Origen |
|---|---|---|
| TR-idioma-002 | Textos por clave con respaldo a inglés | ADR-0027 D2, D3 |
| TR-idioma-003 | Idiomas y textos ampliables por mods (validación de patrones ajenos) | ADR-0027 D8, D9 |
| TR-idioma-004 | Validación de los textos al arrancar | ADR-0027 D9 |
| N2 (2026-12-05) | MessageFormat 8.0.0, versión fijada | ADR-0027 «Librería ICU para .NET» |
| N6 | `#` prohibido en `plural` | ADR-0027 D4 |
| T7 | Cambio de idioma sin reiniciar; recomponer un idioma | ADR-0027 D3, D6 |

## Decisiones que alimenta
ADR-0027 (aprobado): «Librería ICU para .NET» (condiciones de uso y «Sin verificar»), D4, D9 (validador de `Presentation`), «Qué probar» (3). El spike no edita el ADR; propone una nota posterior y precisiones para la historia que añada la librería a `Presentation`.

## Restricciones
- Permiso del usuario (2026-12-06, «Mide librería»): MessageFormat 8.0.0 **solo** dentro de `prototypes/spike-icu-messageformat/`. Ninguna otra dependencia NuGet. Ningún `.csproj` de la solución cambia.
- La caché de paquetes NuGet de la restauración vive dentro del prototipo (`godot/NuGet.config` → `godot/packages/`, ignorada por git): ningún archivo temporal fuera del worktree.
- Diseño aprobado (D4): `Presentation` compone con un `CultureInfo` explícito por idioma, con el formato de número de la invariante y los separadores de `language.po`; el número de la categoría de plural llega como `int` o `decimal`.
- Prototipo desechable; nunca entra en `src/`. Base: copia del proyecto Godot de `prototypes/spike-traduccion-motor/` (base de spikes **v1.1**, parte `godot`; `BASE-VERSION.txt`), sin `Capture.cs`.
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: la del spike anterior (Windows 11 Home 10.0.26300, i7-13700HX, 32 GB, RTX 4070 Laptop; .NET SDK 8.0.428, host 10.0.15; Godot 4.7.2 stable mono; plantillas 4.7.2.stable.mono). El programa anota núcleos, SO y runtime de cada ejecución.
- Sesión sin usuario: los criterios se fijan aquí antes de medir y no se mueven.

## Lectura previa del código (commit `dae6f0b` del paquete, el que declara su `.nuspec`)
Leído, no ejecutado; el spike lo confirma o lo refuta:
- `PluralFormatter.ReplaceNumberLiterals` sustituye `#` con `StringBuilder.Append(double)` (proveedor nulo → cultura actual).
- `=N` se compara con `Convert.ToDouble(clave)` (cultura actual).
- Todos los formateadores tienen `VariableMustExist = true` → parámetro ausente: `VariableNotFoundException`.
- `date`, `time`, `selectordinal` y `offset` **están implementados**: la librería no los rechaza; el rechazo de D4 tiene que hacerlo el validador.
- Un `plural`/`select` sin `other` solo lanza (`MessageFormatterException`) si ninguna rama casa.
- `number` sin estilo usa `{0:#,##0.###}` con la cultura; `number, integer` usa `{0}` (sin separador de miles) y convierte `double`/`decimal` con `Convert.ToInt64`.
- El analizador público es `PatternParser.Parse(StringBuilder)` (nivel superior); las ramas se leen con `BaseFormatter.ParseArguments`, que es `protected internal`: accesible heredando de `BaseFormatter` (clase pública abstracta).
- Cada rama elegida se vuelve a formatear con `FormatMessage`; la caché guarda por texto de patrón (también el de cada rama).

## Opciones
Se verifica una sola, la del ADR (MessageFormat 8.0.0). Las alternativas (ICU4N, icu.net) ya se descartaron en ADR-0027 por documentación y no se miden; la recomendación las cita con su coste.

## Métricas y criterios (fijados el 2026-12-06, antes de medir)
Lista cerrada. `en` y `es` son culturas explícitas como las de D4: `new CultureInfo("en"|"es")` con `NumberFormat` = clon de la invariante con separadores `,`/`.` (`en`) y `.`/`,` (`es`). «Cultura de la máquina» = `CultureInfo.CurrentCulture` y `CurrentUICulture` del hilo. Una pasada por comprobación salvo (6) (3 pasadas tras calentamiento, en un proceso). **ED** = binario del editor con `--path` (runtime .NET 10); **EXP** = exportado release de Windows (runtime .NET 8).

| # | Comprobación | Cómo se mide | Criterio PASS / FAIL |
|---|---|---|---|
| 1 | Instalación y licencia | `dotnet restore` con `PackageReference MessageFormat [8.0.0]`; versión de `obj/project.assets.json`; `.nuspec` y lista de archivos del `.nupkg` restaurado; `LICENSE` del repositorio en el commit del `.nuspec`; dependencias del grupo `net8.0`; `dotnet build` y `--export-release`; el programa anota la versión del ensamblado y el runtime en ED y EXP | **PASS** si se restaura exactamente 8.0.0, la licencia del repositorio es MIT, el grupo `net8.0` no tiene dependencias, compila sin errores y carga en ED y EXP. El `.nupkg` sin licencia se anota (no es FAIL) |
| 2 | Construcciones admitidas, `en` y `es` | Modo `checks`: tabla de casos con salida esperada escrita antes de ejecutar (la de ICU): `{x}`; `{x, number}` (`1234.5` y `1234567`); `{x, number, integer}` (`12345`); `plural` con `=0`, `one`, `other` (0, 1, 2, 1000); `select` `female`/`male`/`other`; `select` con `plural` dentro y `plural` con `select` dentro; `''`, `'{'…'}'` y apóstrofo suelto; parámetros con `_` y dígitos | **PASS** si cada caso da exactamente la cadena esperada. Cada caso que no la dé es **FAIL** de esa construcción (se anota qué da) |
| 3 | Reglas de plural CLDR | Patrón con las 6 categorías que devuelve el nombre de la elegida. `en`: 0,1,2 → other, one, other. `es`: 0,1,2,1 000 000,2 000 000,1 000 001 → other, one, other, many, many, other. `pt-BR`: 0,1,2,1 000 000 → one, one, other, many. `pt-PT`: 0,1 → other, one. `ru`: 1,2,5,11,21,22 → one, few, many, many, one, few. Informativo: cultura invariante (raíz) con 1 | **PASS** si todas las categorías coinciden con CLDR (las esperadas de esta fila). La raíz se anota |
| 4 | `#` y la cultura de la máquina | `{n, plural, other{# u}}` con cultura explícita `en`, `n` = `1234.5` (double) y `1234` (int), con `CurrentCulture` = `en-US`, `es-ES`, `de-DE` y `fr-FR` | **CONFIRMADA** la afirmación de D4 si con `1234.5` la salida cambia con la cultura de la máquina (p. ej. `1234,5` con `es-ES`); **REFUTADA** si es igual en las cuatro. Se anota también el entero |
| 5 | Errores y validación previa | (a) Componer: parámetro ausente; `{d, date}`; `{n, selectordinal, …}`; `{n, plural, offset:1 …}`; `plural` sin `other` con valor que casa y con valor que no; llaves desequilibradas; tipo desconocido `{x, foo}`; anotar excepción y mensaje o salida. (b) Validador del prototipo (`PatternParser` + subclase de `BaseFormatter` para las ramas, recursivo): debe rechazar `date`, `time`, `selectordinal`, `offset`, `#` (también anidado), `plural`/`select` sin `other`, tipo o estilo desconocido y llaves desequilibradas, y aceptar todos los patrones válidos de (2) | **PASS** si (a) parámetro ausente lanza una excepción propia de la librería (capturable para pintar `⟦clave⟧`) y (b) el validador rechaza todos los inválidos y acepta todos los válidos usando solo API pública de la librería (herencia incluida). Lo que la librería no rechaza al componer se anota, no es FAIL |
| 6 | Coste | Modo `bench`: patrón con `plural` (`=0`/`one`/`other` y `{n, number}`) + `select` + `{w, number}`, `es`; diccionario de parámetros nuevo por frase; `n` recorre 0…999; calentamiento de 10 000; 3 pasadas de 100 000 con caché (`new MessageFormatter(true, culture)`) y 3 sin caché (`useCache: false`); `Stopwatch` y `GC.GetAllocatedBytesForCurrentThread` | **PASS** si la mediana de las 3 pasadas **con caché** es ≤ 20 µs por frase en ED y en EXP. Sin caché y bytes por frase: dato |
| 7 | Determinismo e independencia de la máquina | Todos los casos de (2) y (3) en `en` y `es` compuestos con `CurrentCulture`/`CurrentUICulture` = invariante, `en-US`, `es-ES`, `de-DE`, `fr-FR`, `tr-TR` y `ar-SA`; SHA-256 de la concatenación por cultura de máquina | **PASS** si los 7 hashes son iguales en ED y en EXP (y se anota si ED = EXP) |
| 8 | (2), (3), (5) y (7) en el exportado | El mismo programa exportado (`--export-release`), modo `checks` y `bench` | Los mismos criterios. Si la exportación falla: **NO VERIFICADO** con el motivo exacto |
| 9 | `RemoveTranslation` + `AddTranslation` con Godot | `Label` con `Text` = clave en `es`. (a) Se añade un 2.º `Translation` `es` con otro texto sin quitar el 1.º: ¿qué pinta? (b) Se quita el 1.º (`RemoveTranslation`) y se añade uno nuevo: tras 2 fotogramas, ¿el `Label` pinta el nuevo texto (`GetTotalCharacterCount` frente a la longitud esperada y `Tr`)? (c) Solo si (b) no refresca: `SetLocale` al mismo idioma y 2 fotogramas; (d) si tampoco: `PropagateNotification(NotificationTranslationChanged)` desde la raíz | (a) **ANOTADO** (se espera que gane el primero, como en el spike anterior). (b) **PASS** si el `Label` pinta el texto nuevo sin recargar la escena; si no, **FAIL** y se anota cuál de (c) o (d) lo consigue |

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: el proyecto Godot del spike anterior, con `Main.cs` reescrito (modos `checks` y `bench`), `Validator.cs` (validador de D9 con la API de la librería) y `scripts/medir.ps1` que hace toda la tanda (restaurar, compilar, importar, ED `checks` y `bench`, exportar, EXP `checks` y `bench`) y deja cada salida en `resultados/`.
- Se corta: lectura de PO, respaldo de `Presentation`, género por contenido, mods, capturas (la (9) se mide por número de caracteres).
- Orden: (1) y (2)-(5) y (7) en ED; (6); exportado (8); (9).
- Tiempo máximo: una sesión.
- Código: `prototypes/spike-icu-messageformat/` · Salidas: `prototypes/spike-icu-messageformat/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-06 11:28 | 272b775 | `powershell -NoProfile -File "…\prototypes\spike-icu-messageformat\scripts\medir.ps1"` | la de «Restricciones» | ED y EXP iguales. **Dos fallos del prototipo:** (5b) incluía entre los patrones inválidos un error de argumento (`plural-string-arg`: el patrón es válido, el valor no), y en (9) el `Label` entró en el árbol antes de que existiera su traducción y nunca pintó el primer texto. Se corrigen (4fcf531) y se repite la tanda entera; los criterios no se mueven |
| 2026-12-06 11:29 | 4fcf531 | ídem | ídem | Tanda de referencia. Procesos `checks` salen con 1 (por `number, integer` y 9b), `bench` con 0; exportación sin errores; `stderr` del exportado vacío; sin `ERROR` ni `WARNING` del motor |

## Resultados
Archivos: `prototypes/spike-icu-messageformat/resultados/2026-12-06-1129-*` (referencia) y `2026-12-06-1128-*` (las comprobaciones de la librería dan lo mismo en las dos tandas). **ED**: Godot `4.7.2-stable (official)`, binario del editor, runtime .NET 10.0.15. **EXP**: exportado release Windows x86_64, runtime .NET 8.0.34, librería cargada de `data_SpikeGodot_windows_x86_64\Jeffijoe.MessageFormat.dll`. Cultura de la máquina `es-ES`. CPU i7-13700HX (24 hilos), Windows 10.0.26300.

| # | Comprobación | ED | EXP | Prueba |
|---|---|---|---|---|
| 1 | Instalación y licencia | **PASS** | **PASS** | Restaurado exactamente `MessageFormat 8.0.0` (`dotnet list package --include-transitive`: sin transitivos). Ensamblado `Jeffijoe.MessageFormat` 8.0.0.0, `8.0.0+dae6f0b…`, TFM `net8.0` en los dos. `.nuspec`: grupo `net8.0` **sin dependencias** (solo `netstandard2.0` pide `System.Memory`); **sin licencia declarada** y el `.nupkg` no trae `LICENSE` (solo `lib/`, `.nuspec` y firma). Repositorio en el commit `dae6f0b` del `.nuspec`: `LICENSE` = **MIT** («Copyright (c) 2014 Jeff Hansen»); API de GitHub: `spdx_id: MIT`. Compila con `Godot.NET.Sdk/4.7.2` y SDK 8.0.428 sin avisos; exporta y carga |
| 2 | Construcciones con `en` y `es` | **PASS** salvo `integer` | igual | 33 de 35 casos exactos: `{x}`, `{x, number}` (`double`, `decimal`, `int`: `1,234.5` / `1.234,5`, `1,234,567` / `1.234.567`), `plural` con `=0`/`one`/`other` (0, 1, 2, 1000; también `decimal`), `select`, `select` ⊃ `plural`, `plural` ⊃ `select`, `''`, `'{'…'}'`, apóstrofo suelto, `'#'` escapado y nombres con `_` y dígitos. **FAIL `{x, number, integer}`**: `12345` en los dos idiomas (ICU: `12,345` / `12.345`); la librería usa `{0}` sin separador de miles |
| 3 | Reglas de plural CLDR | **PASS** | **PASS** | 21 de 21: `en` other/one/other; `es` other/one/other/**many** (1 000 000 y 2 000 000)/other (1 000 001); `pt-BR` **one** (0)/one/other/many; `pt-PT` other (0)/one; `ru` one/few/many/many/one/few. Anotado: cultura invariante → `other` siempre (raíz, sin aviso); `tlh` → `other` (idioma sin reglas cae a la raíz en silencio); `es-419` y `es-MX` heredan `es` (`many`); `new CultureInfo("pt_BR")` da `many` (hereda `pt`) |
| 4 | `#` y la cultura de la máquina | **CONFIRMADA** | **CONFIRMADA** | `{n, plural, other{# u}}`, idioma `en`: con `1234.5` (double) da `1234.5 u` con máquina `en-US` y `1234,5 u` con `es-ES`, `de-DE` y `fr-FR`. Con `1234` (int) da `1234 u` en las cuatro: no depende de la máquina, pero **no agrupa** miles |
| 5 | Errores y validación previa | **PASS** | **PASS** | (a) Parámetro ausente → `Jeffijoe.MessageFormat.Formatting.VariableNotFoundException`. **Se componen sin error** (la librería los implementa): `date` (`1/2/2026`), `time`, `selectordinal` (`2nd`), `offset:1`, `number, percent` (`50 %`), `number, currency` (`¤3.00`), `{Name}`, clave de plural `onee` o `=1.5`, `#` dentro de `plural` (`2 logs`). `plural`/`select` sin `other`: compone si una rama casa; si no, `MessageFormatterException` («'other' option not found»). Llaves desequilibradas → `UnbalancedBracesException`; tipo desconocido → `FormatterNotFoundException`; estilo desconocido → `UnsupportedFormatStyleException`; texto en un `plural` → `System.FormatException` (no es de la librería). `#` en un `select` dentro de un `plural` sale literal (`# a`), distinto de ICU. (b) El validador del prototipo rechaza los 18 patrones inválidos y acepta los 19 válidos distintos, con `PatternParser` (público) y `BaseFormatter.ParseArguments` (`protected internal`, alcanzable heredando) |
| 6 | Coste (100 000 frases, `es`, plural + select + 2 números, diccionario nuevo por frase) | **PASS**: mediana **2,45 µs**, máx. 4,88 | **PASS**: mediana **2,90 µs**, máx. 7,34 | Con caché: ~3,0 KB asignados por frase (ED 3 043 B, EXP 3 147 B). Sin caché (dato): mediana 3,70 µs (ED) y 4,23 µs (EXP), ~4,4–4,5 KB por frase. El máximo es siempre la 1.ª pasada (compilación por niveles del JIT). Tanda 1: 2,52 / 3,10 µs |
| 7 | Independencia de la cultura de la máquina | **PASS** | **PASS** | Los 7 hashes (invariante, `en-US`, `es-ES`, `de-DE`, `fr-FR`, `tr-TR`, `ar-SA`, cambiando `CurrentCulture` y `CurrentUICulture`) son iguales: `BBBABB0F…7DBD33A`, **el mismo en ED y EXP** (.NET 10 y .NET 8) |
| 8 | (2), (3), (5) y (7) en el exportado | — | **PASS** (con el mismo FAIL de `integer`) | Salida de `checks` de EXP idéntica línea a línea a la de ED salvo la cabecera |
| 9a | Segundo `Translation` `es` sin quitar el primero | **ANOTADO** | **ANOTADO** | Gana el **primero** (`Tr` = «Primero»), como en el spike anterior |
| 9b | `RemoveTranslation` ×2 + `AddTranslation` | **FAIL** | **FAIL** | `Tr` devuelve el texto nuevo («Tercero, recompuesto») pero el `Label` **sigue pintando el anterior** (7 caracteres) tras 2 fotogramas |
| 9c | `SetLocale` al mismo idioma | no refresca | no refresca | El idioma ya era `es`: no hay cambio y no se notifica |
| 9d | `GetTree().Root.PropagateNotification(NotificationTranslationChanged)` | **refresca** | **refresca** | El `Label` pinta el texto nuevo (20 caracteres) |

Dato colateral de la tanda 1 (fallo del prototipo, pero real): un `Label` que entra en el árbol **antes** de que su traducción exista y con el idioma ya activo (`es`, el del sistema) pinta la clave y no se corrige al añadir el `Translation` ni con `SetLocale("es")`; solo con la notificación de (9d).

## Hipótesis del ADR
| Afirmación de ADR-0027 sin verificar | Estado | Dato |
|---|---|---|
| Licencia MIT (`LICENSE` del repositorio; el `.nuspec` no la declara) | **CONFIRMADA** | (1); el `.nupkg` tampoco trae `LICENSE` |
| Sin dependencias en .NET 8 | **CONFIRMADA** | (1) |
| `plural` y `select` con reglas CLDR y herencia de idioma hasta la raíz | **CONFIRMADA** | (3) |
| «Un idioma que no conozca cae en silencio en las reglas raíz, solo `other`» | **CONFIRMADA** | (3): `tlh` e invariante |
| `#` se sustituye con la cultura de la máquina (D4, N6) | **CONFIRMADA** con `double`; con `int` no depende de la máquina pero no agrupa | (4) |
| `=N` se convierte con la cultura actual, inocuo con enteros | **CONFIRMADA** (inocuo) | (7): `=0` igual con 7 culturas; `=1.5` lo rechaza el validador |
| Con cultura explícita la salida no depende de la máquina | **CONFIRMADA** | (7), ED y EXP |
| `date`, `time`, `currency`, `selectordinal`, `offset` «son error» | **REFUTADA como comportamiento de la librería**: los compone sin error; el error lo tiene que dar el validador de D9 | (5a) y (5b) |
| «Los tipos del analizador sirven al validador tal como se supone» | **CONFIRMADA**, con una condición: las ramas solo se leen heredando de `BaseFormatter` | (5b) |
| Su coste | **Medido**: 2,5–2,9 µs por frase con caché | (6) |
| Su comportamiento en el exportado y `System.Globalization` allí | **CONFIRMADO** | (8) |
| `{x, number, integer}` como construcción admitida | **REFUTADA como ICU**: sin separador de miles | (2) |

## Conclusión
Resultado: **CONCLUYENTE** — los datos responden a todas las comprobaciones en el editor y en el exportado. MessageFormat 8.0.0 cumple lo esencial (instalación, licencia, reglas CLDR, determinismo, errores, validación previa y coste de sobra) con **un fallo acotado** (`number, integer` sin separador de miles) y **un hallazgo del motor** que cambia la implementación de «recomponer un idioma» (9b).

### Recomendación
Ordenadas por los datos; la elección es del usuario.
1. **Mantener MessageFormat 8.0.0** (recomendada). Cumple (1), (3)–(8). Coste 2,5–2,9 µs por frase: componer 1 000 frases en un cambio de modelo de vista son ~3 ms. Para el fallo de `integer`, una de estas (sin decidir aquí):
   - **a. Quitar `{x, number, integer}` del subconjunto de D4** (el validador lo rechaza). Como D4 ya pasa el número redondeado como `int` o `decimal`, `{x, number}` con un `int` da `1,234,567` / `1.234.567` (PASS en (2)). Coste: ninguno en código; cambiar una línea de D4. **Recomendada.**
   - b. Mantenerlo y formatearlo con un `CustomValueFormatter` propio (API pública de la librería: `TryFormatNumber`) que agrupe. Coste: una clase pequeña y sus tests; otro punto que mantener.
   - c. Aceptar `integer` sin separador (documentarlo para traductores). Coste: incoherencia visible con `{x, number}`.
2. **Implementación propia del subconjunto de D4** (sin dependencia). Coste estimado: analizador con ramas anidadas y apóstrofos, `plural` y `select`, formato de número, y las reglas CLDR de cada idioma que se publique (tabla generada o escrita a mano) con sus tests; varios cientos de líneas y su mantenimiento. Solo compensa si se quiere evitar la dependencia por política: los datos no lo piden.
3. **ICU4N / icu.net**: siguen descartadas por documentación (ADR-0027): `MessageFormat` interno en ICU4N; API sin parámetros con nombre y binarios nativos en icu.net. No se midieron.

### Precisiones para la historia que añada la librería a `Presentation`
1. `PackageReference Include="MessageFormat" Version="[8.0.0]"` (versión exacta entre corchetes); anotar en el registro de terceros que el `.nupkg` no lleva licencia y que la licencia MIT sale del `LICENSE` del repositorio en el commit `dae6f0b`.
2. Una instancia de `MessageFormatter(useCache: true)` y la cultura explícita en **cada** llamada (`FormatMessage(pattern, args, culture)`); nunca el estático `MessageFormatter.Format` (bloqueo global) ni la cultura `null`. Construir la cultura con `new CultureInfo(<bcp47>, useUserOverride: false)` y `NumberFormat` clonado de la invariante con los separadores de `language.po` (el código de carpeta `pt_BR` se convierte a `pt-BR` antes, según el spike anterior).
3. La caché guarda por texto de patrón (también cada rama) sin límite: los patrones vienen siempre del catálogo; nunca se construye un patrón con valores dentro.
4. El **validador de D9 es imprescindible**, no un extra: la librería compone sin error `date`, `time`, `selectordinal`, `offset`, `percent`, `currency`, `#`, nombres en mayúsculas y claves de plural inventadas. Diseño probado: `new PatternParser().Parse(new StringBuilder(msgstr))` para cada nivel; las ramas de `plural`/`select` con una clase que herede de `BaseFormatter` y llame a `ParseArguments` (`protected internal`); comprobación propia de `#` (llaves a profundidad 0 y apóstrofos como en `ReplaceNumberLiterals`), de nombres (`[a-z0-9_]+`), de claves de plural (categoría CLDR o `=` + entero) y de `other`. Los errores de la librería en ramas anidadas traen línea/columna 0: el validador añade archivo, línea y clave.
5. Al componer, capturar las excepciones de la librería (`VariableNotFoundException`, `MessageFormatterException`, `FormatterNotFoundException`, `UnsupportedFormatStyleException`) **y** `FormatException` (valor de tipo equivocado en `plural`) para pintar `⟦clave⟧` y anotar el diagnóstico (D9). La jerarquía de excepciones no se comprobó: un test debe fijarla.
6. Tests que deja este spike: las categorías por idioma de (3) (incluido `es` `many`), la salida idéntica con `CurrentCulture`/`CurrentUICulture` cambiadas (7), y los patrones inválidos de (5b).
7. Para `Game` (no es de esta historia, pero sale de aquí): tras `RemoveTranslation` + `AddTranslation` de un idioma **activo**, los controles no se refrescan solos: hay que llamar a `GetTree().Root.PropagateNotification((int)Node.NotificationTranslationChanged)`. Lo mismo si se añaden traducciones con la interfaz ya construida y el idioma ya activo (p. ej. el del sistema). `SetLocale` al mismo idioma no notifica.

### Propuesta de nota posterior para ADR-0027 (la aplica la principal en modo admin; este spike no edita el ADR)
> **Nota posterior (2026-12-06, `spike-icu-messageformat`).** MessageFormat 8.0.0 verificado por ejecución en Godot 4.7.2 mono, editor (.NET 10.0.15) y exportado de Windows (.NET 8.0.34) (`docs/30-investigacion/spike-icu-messageformat.md`): licencia MIT del repositorio (el paquete no la declara ni la incluye); sin dependencias en `net8.0`; reglas CLDR correctas en `en`, `es` (incluida `many`), `pt-BR`, `pt-PT` y `ru`; con cultura explícita, salida idéntica con siete culturas de máquina y entre editor y exportado; `#` con `double` sale con la cultura de la máquina (confirma N6); coste 2,5–2,9 µs por frase con caché. La librería **no rechaza** `date`, `time`, `selectordinal`, `offset` ni los demás estilos: los rechaza el validador de D9, que se puede escribir con `PatternParser` y una subclase de `BaseFormatter`. `{x, number, integer}` sale **sin separador de miles** ([decisión pendiente: quitarlo de D4 / formateador propio / aceptarlo]). Motor: tras `RemoveTranslation` + `AddTranslation` del idioma activo, los controles con clave no se refrescan hasta `PropagateNotification(NOTIFICATION_TRANSLATION_CHANGED)` desde la raíz; `SetLocale` al mismo idioma no basta. En «Librería ICU para .NET», «Sin verificar» pasa a «Comprobado por ejecución» salvo la jerarquía de excepciones.

### ADR propuesto
Ninguno nuevo: nota posterior en ADR-0027 y, si el usuario elige 1a, un cambio de una línea en D4 por `/propagate-design-change` (afecta también a `interfaz/idioma-y-textos` si lista `integer`).

## Preguntas nuevas
- [PREGUNTA: aplicada la recomendada, 1a] ¿Se quita `{x, number, integer}` del subconjunto de D4, se formatea con un `CustomValueFormatter` propio o se acepta sin separador de miles? La ficha recomienda quitarlo.
- Para la historia de `Presentation`: jerarquía de excepciones de la librería (¿derivan todas de `MessageFormatterException`?) y uso desde varios hilos (no medido; D6 compone en el hilo de presentación).
- Para la historia de `Game`: ¿cuesta algo `PropagateNotification(NOTIFICATION_TRANSLATION_CHANGED)` con una interfaz grande? (no medido; ocurre solo al recomponer un idioma).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada, 1a] `{x, number, integer}`: quitar de D4, formateador propio o aceptar sin separador (ver «Recomendación»).

## Revisión
Autorrevisión (sesión sin subagentes).
- ¿Medición justa? Sí. Las salidas esperadas de (2) y (3) se escribieron antes de ejecutar con la semántica de ICU y CLDR; el código fuente se leyó antes, en el commit exacto del paquete. Dos fallos del prototipo detectados en la tanda 1 se corrigieron y se repitió la tanda entera; las comprobaciones de la librería dieron lo mismo en las dos tandas y los criterios no se movieron. El banco usa un diccionario nuevo por frase (como hará `Presentation`); se informan mediana y máximo de 3 pasadas tras calentamiento, como pide la skill.
- ¿La conclusión se sigue de los datos? Sí, para Windows x86_64 en esta máquina. El coste se midió en un solo patrón representativo; patrones con más anidamiento costarán más, pero el margen frente a 20 µs es de ~7×. La 9b es FAIL frente al criterio fijado, y la 9d da la vía que funciona.
