---
titulo: Spike — Librería ICU MessageFormat 8.0.0 (ADR-0027 N2)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/40-decisiones/adr-0027-traduccion.md, docs/30-investigacion/spike-traduccion-motor.md, docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md, prototypes/spike-icu-messageformat/README.md]
origen: nuevo (petición del usuario 2026-12-06, «Mide librería»; «Qué probar» (3) y «Sin verificar» de la librería en ADR-0027)
resultado: pendiente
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

## Resultados
Pendiente.

## Hipótesis del ADR
Pendiente.

## Conclusión
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.
