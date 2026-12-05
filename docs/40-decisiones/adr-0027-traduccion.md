---
titulo: ADR-0027 — Textos traducibles
sistema: transversal
estado: borrador
fecha: 2026-12-05
relacionados: [production/informes/decisiones-2026-12-05.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/capas.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md]
sustituye: nada
---

# ADR-0027 — Textos traducibles

## Resumen
El juego debe poder traducirse a varios idiomas, con inglés como referencia y respaldo y español desde el principio, sin que la simulación componga ni traduzca un solo texto. Los textos van en archivos PO compatibles con Godot en `data/locale/<lang>/`, las frases usan ICU MessageFormat con una librería externa, hay concordancia de género desde el inicio y los mods se funden por clave. `Content` lee los PO, `Presentation` valida y compone, `Game` pinta.

## Fecha de la decisión
2026-12-05: I3 («Tercera ronda») y T1–T11 («Cuarta ronda») de `production/informes/decisiones-2026-12-05.md`. Varias respuestas no son la opción que este ADR recomendaba (T1, T3, T4). El diseño que las desarrolla, la elección de la librería y las preguntas nuevas están pendientes. Responder no aprueba: **sigue en borrador**.

## Última verificación
2026-12-05. API de Godot 4.7 con Context7 (`/godotengine/godot-docs/4.7`); código fuente de Godot en la etiqueta `4.7.2-stable` (`core/io/translation_loader_po.cpp`, `core/register_core_types.cpp`, `core/string/translation_domain.cpp`); librerías ICU en NuGet y GitHub. **No se ejecutó nada** (ver «Compatibilidad con el motor»).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| Decisión I3 del usuario (2026-12-05) | Inglés de referencia y respaldo, más español; traducible a varios idiomas | D2, D3 |
| TR-idioma-002 (nuevo) | Textos por clave con respaldo a inglés | D2, D3 |
| TR-idioma-003 (nuevo) | Idiomas y textos ampliables por mods | D8 |
| TR-idioma-004 (nuevo) | Validación de los textos al arrancar | D9 |
| TR-idioma-005 (nuevo) | Ningún texto visible literal en código ni escenas | D2, tests 3 y 4 |
| TR-avisos-007 | Plantillas traducibles con parámetros; lo mismo para motivos, actividades, necesidades y trazado | D4, D6 |
| TR-datos-007 | Datos de presentación con el mismo formato y validador | **Solo en parte:** los textos viven en `data/`, pero en PO y con validador propio (consecuencia de T1) |
| TR-panel-003 | Textos del panel | Claves |
| TR-mods-001, TR-mods-007 | Mods de datos; opciones, acciones y teclas de mods con IDs estables | D8 |
| TR-opciones-001 | Ajustes del jugador fuera de la partida y del hash | El idioma es un ajuste del jugador |
| Premisa CLAUDE.md «Arquitectura» | `Simulation` C# puro; `Game` solo presentación | D7 |

[decisión del usuario, 2026-12-05, T9] `TR-idioma-002` a `005` se añaden al registro; los escribe la principal.

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono (solo en `Game`) |
| Ensamblado | `Content` (lee y funde), `Presentation` (valida y compone), `Game` (entrega al motor y pinta) |
| Capa | Presentación |
| APIs de Godot usadas | `Translation` (`add_message`), `TranslationServer` (`add_translation`, `set_locale`), traducción automática de `Control` |
| Verificación | Tabla siguiente |
| Qué probar antes de dar por buena la decisión | (1) Un `Translation` creado en código traduce un `Label` cuyo `text` es una clave y se actualiza al cambiar de idioma sin reiniciar. (2) Lo mismo en el juego exportado. (3) `CultureInfo` de cada idioma y la librería ICU en el exportado. (4) Tipografía con los glifos de `es` |

| Afirmación | Estado |
|---|---|
| `Translation.add_message(src, xlated, context)`, `TranslationServer.set_locale` y dominios de traducción | Comprobado en la documentación (Context7) |
| El cargador de PO se registra en el núcleo del motor, no solo en el editor | Comprobado leyendo el código de `4.7.2-stable` |
| El cargador de PO abre la ruta que recibe con `FileAccess`, sin exigir `res://` | Comprobado leyendo el código. **Sin ejecutar:** que `ResourceLoader.load` de una ruta absoluta fuera de `res://` funcione, en el editor y exportado |
| El cargador usa de la cabecera solo `Language` y `Plural-Forms`; admite `msgctxt` y `msgid_plural` (este exige `Plural-Forms`); un comentario que contenga `fuzzy` descarta la entrada siguiente | Comprobado leyendo el código |
| Si el idioma activo no tiene la clave o la tiene vacía, `tr` prueba **un solo** idioma de respaldo, el del proyecto | Comprobado leyendo el código |
| Qué traducción gana entre dos del mismo idioma cargadas por separado | Sin verificar (se guardan en un conjunto); el diseño no depende de ello |
| Traducción automática de un `Control` con un `Translation` creado en código, y su refresco al cambiar de idioma | **Sin verificar** |
| Nombres en C# (`TranslationServer.SetLocale`, `Translation.AddMessage`) | **Sin verificar** |

**Prueba headless no hecha.** Se intentó una prueba desechable en la carpeta temporal del sistema y el permiso de la sesión bloquea escribir fuera de las carpetas de trabajo. La carga de PO desde fuera de `res://` queda **sin verificar por ejecución**. El diseño elegido (D7) no la necesita: Godot no lee los PO del juego.

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0007 (cargador, capas), ADR-0011 (`Presentation` sin Godot), ADR-0012 y ADR-0021 (mods en el guardado, carpeta y capas), ADR-0022 (avisos: tipo y parámetros), todos aprobados; ADR-0026 (claves en inglés), en borrador. Sin DESCONOCIDO |
| Permite | Historias de interfaz con texto; texto de avisos (TR-avisos-007); panel del colono |
| Bloquea | Toda historia que muestre texto al jugador |
| Nota de orden | ADR-0026 se aprueba antes. Hace falta además la especificación `interfaz/idioma-y-textos` aprobada, y el permiso para añadir la librería ICU |

## Contexto
### Problema
No hay todavía ningún texto de jugador en el proyecto (`src/Game` está vacío de interfaz): no hay nada que migrar, pero cada historia de interfaz que empiece sin esta decisión escribirá literales.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `Simulation` y `ModApi` no componen ni traducen textos: publican IDs, tipos y parámetros tipados (ADR-0022 D1).
- `Presentation` no referencia Godot ni `Content` (`capas.md`; comentario y referencias de `Presentation.csproj`); `Content` no referencia `Presentation`.
- Los datos se leen de `data/` junto al ejecutable (ADR-0007) y de `user://mods/<id>/data/` (ADR-0021 D4): fuera de `res://`.
- El idioma no cambia la simulación: ni el hash de estado, ni el de datos.
- Los errores técnicos no se traducen (ADR-0026 R8).
- Añadir una dependencia externa exige permiso del usuario.
- **Los colonos no tienen sexo ni género:** `colonos/ciclo-de-vida` (aprobada) fija la marca `puede_gestar` «sin sexo ni género en las reglas». Ver D5.

### Spike
Sin spike. Las comprobaciones (1) a (3) de la tabla de compatibilidad deben hacerse antes de aprobar o como primera historia.

## Decisión
Entre corchetes, lo decidido por el usuario; lo marcado `[PREGUNTA: aplicada la recomendada]` es diseño de este ADR sin confirmar.

### D1. Qué se traduce y qué no
| Se traduce | No se traduce |
|---|---|
| Interfaz: menús, paneles, botones, descripciones emergentes, nombres de acciones y teclas | Errores de carga de datos y de mods, excepciones, diagnósticos (ADR-0026 R8) |
| Nombre y descripción de cada entrada de contenido | IDs, claves de `data/`, salida de SimCli |
| Avisos, motivos y actividades (TR-avisos-007) | Nombres que escribe el jugador |
| Estados del gestor de mods | Símbolos de unidad SI (`m`, `kg`, `L`) |
| Nombres de estación, formato de fecha y hora del mundo | **Nombres propios de colonos** [decisión del usuario, T6: lista única para todos los idiomas] |

La lista de nombres sigue siendo contenido de `ciclo-de-vida` (parámetro `nombres`, ampliable por mods): es la única excepción a que no haya texto visible en datos de simulación, y la simulación solo lo copia, no lo interpreta. **Límite:** un idioma con otro alfabeto verá los mismos nombres, y su tipografía debe cubrirlos.

### D2. Claves, no texto literal
- Todo texto visible se pide por **clave**; nunca se escribe en código, escenas ni datos de simulación (salvo los nombres propios, D1).
- Forma: segmentos ASCII (minúsculas, dígitos, `_`) separados por punto:
  - Contenido, **derivadas del ID**: `<table>.<id>.name`, `<table>.<id>.description`.
  - Avisos y motivos: `alerts.<type>.title`, `alerts.<type>.body`, `reasons.<system>.<reason>`.
  - Interfaz: `ui.<screen>.<element>`.
  - Metadatos del idioma: `language.<field>`.
  - Género gramatical de un nombre: `<key>.gender` (sufijo reservado, D5).

### D3. Archivos, idiomas y respaldo
[decisión del usuario, T1: archivos PO de Godot] [T2: carpeta central `data/locale/<lang>/`]
```
data/locale/en/language.po    metadatos del idioma
data/locale/en/ui.po
data/locale/en/resources.po
data/locale/es/…
user://mods/<id>/data/locale/<lang>/*.po      textos de un mod; una carpeta nueva es un idioma nuevo
```
Subconjunto de PO admitido (todo archivo del juego es además un PO válido para Godot):
- `msgid` es la **clave**; `msgstr` es el texto o patrón ICU en el idioma del archivo. `en` es el original: un traductor necesita una herramienta que admita PO monolingüe para ver el inglés al lado.
- Cabecera obligatoria con `Language` igual a la carpeta y `charset=UTF-8`.
- Comentarios (`#`, `#.`) como notas al traductor. Una entrada `#, fuzzy` o con `msgstr` vacío cuenta como **sin traducir**. Un comentario normal no debe contener la palabra `fuzzy` (Godot la interpretaría).
- **Prohibidos** `msgid_plural`, `msgstr[n]`, `msgctxt` y los `.mo`. Los plurales son solo de ICU: dos mecanismos para lo mismo darían dos reglas de plural distintas. **Se pierde** el editor de plurales de las herramientas PO: el traductor escribe el bloque ICU dentro del `msgstr`.
- Una clave no puede repetirse dentro de un mismo origen, aunque esté en dos archivos.

Metadatos (`language.po`): `language.name`, `language.fallback` (opcional), `language.genders`, `language.plural_categories`, `language.decimal_separator`, `language.group_separator`.

- Código de idioma: el de la carpeta (`en`, `es`, `pt_BR`).
- **Respaldo por clave:** idioma activo → su `language.fallback` (sin ciclos) → `en`. `en` debe estar completo. El respaldo lo resuelve `Presentation`, no Godot (que solo admite un nivel).
- Clave que falta también en `en`: se muestra `⟦clave⟧` y se anota un diagnóstico; nunca texto vacío ni excepción.
- El idioma es un ajuste del jugador (TR-opciones-001). Por defecto el del sistema si existe; si no, `en`.
- [decisión del usuario, T7: cambio sin reiniciar] Todos los idiomas se cargan y validan al arrancar. Al cambiar, `Presentation` cambia de catálogo y recompone sus modelos de vista; `Game` cambia el idioma del motor y refresca los controles. El historial de avisos se recompone (D10).

### D4. Frases: ICU MessageFormat
[decisión del usuario, T3: ICU MessageFormat con librería externa]
- Parámetros **con nombre** (`{count}`, `{resource}`), en `[a-z0-9_]`.
- Construcciones admitidas: `{x}`, `{x, number}`, `{x, number, integer}`, `{x, plural, …}` (con `=N` entero) y `{x, select, …}`; `other` obligatorio en `plural` y `select`. Todo lo demás (`date`, `time`, `currency`, `selectordinal`, `offset`) es error: depende de datos de cultura o no hace falta.
- **Prohibido `#`** dentro de un `plural`; se escribe `{count, number}`. [PREGUNTA: aplicada la recomendada] Motivo: en el código de MessageFormat 8.0.0, `#` se sustituye con `StringBuilder.Append(double)`, que usa la cultura de la máquina y no la que se le pasa (leído, no ejecutado).
- Un apóstrofo seguido de `{`, `}` o `#` abre un literal ICU; un apóstrofo real se puede escribir `''`.
- **Tipos de parámetro:** texto del jugador, número, cantidad con unidad (se entrega ya formateada) y **referencia a contenido** (un ID, que se resuelve a su nombre y género al componer). La simulación entrega IDs y números.
- **Números:** `Presentation` crea para cada idioma un `CultureInfo` explícito (para la regla de plural) con el formato de número de la cultura invariante y los separadores de `language.po`. Nunca usa la cultura actual. El número que elige la categoría de plural se pasa ya redondeado a los decimales que se enseñan, como `int` o `decimal`.
- **Unidades:** [decisión del usuario, T8: solo métrico] símbolos SI sin traducir; «piezas», «días» y similares son claves con plural.
- **Fecha y hora del mundo:** patrones con parámetros (`{day}`, `{season}`, `{year}`).

### D5. Concordancia de género
[decisión del usuario, T4: concordancia desde el inicio; cada nombre declara su género por idioma y la frase elige forma, también según el sexo del colono]
- Cada idioma declara sus valores en `language.genders` (`es`: `masculine feminine`; `en`: `none`). Los valores son identificadores en inglés.
- **Dónde declara su género un nombre:** en una entrada propia, `<key>.gender`, en el mismo idioma. [PREGUNTA: aplicada la recomendada]
  ```
  msgid "resources.firewood.name"
  msgstr "Leña"
  msgid "resources.firewood.name.gender"
  msgstr "feminine"
  ```
- Todo `<table>.<id>.name` de un idioma con géneros exige su `.gender`. `en` no lleva ninguno.
- **Cómo elige la frase:** por cada parámetro que es un nombre (`{resource}`, `{settler}`), el compositor entrega además `{resource_gender}`, `{settler_gender}`:
  ```
  {resource_gender, select, feminine {{resource} agotada} other {{resource} agotado}}
  ```
  Una traducción puede usar `X_gender` aunque `en` no lo use. Si el género falta, el valor es `other`.
- **Número del nombre:** un `.name` puede ser él mismo un patrón `{count, plural, one {Caseta} other {Casetas}}`; el compositor le pasa `count` (1 si la frase no da otro). [PREGUNTA: aplicada la recomendada]
- **Colonos: el dato no existe hoy.** `ciclo-de-vida` no da a los colonos sexo ni género. El formato y el compositor aceptan `{settler_gender}`, pero **entrega `other` hasta que se decida de dónde sale** [PREGUNTA N1]. Mientras tanto, en español las frases sobre un colono usan la rama `other`: la parte de T4 sobre el sexo del colono **no se cumple** sin cambiar una especificación aprobada.
- **Límites** de elegir solo por género: «el agua» (femenino con artículo masculino) exige un valor propio en la lista de géneros o redactar sin artículo; los idiomas con casos gramaticales no quedan cubiertos; dos nombres en una frase multiplican las ramas; las listas («leña, agua y comida») se componen con claves de separador, sin concordancia del conjunto.

### D6. Quién compone
- **Texto estático** (clave en una escena): `Presentation` compone una vez por idioma todos los patrones sin parámetros, con su respaldo ya resuelto, y `Game` vuelca el resultado en un `Translation` por idioma creado en código (`add_message`), para que los controles se traduzcan solos.
- **Texto con parámetros:** lo compone `Presentation` en el modelo de vista; `Game` lo pinta con la traducción automática desactivada para ese control.

### D7. Reparto por capas
| Capa | Qué hace | Qué no hace |
|---|---|---|
| `Simulation`, `ModApi` | Publica IDs de contenido, tipos de aviso o motivo y parámetros tipados | Ninguna clave, patrón, idioma ni referencia a la librería ICU |
| `Content` | **Lee** los PO del juego y de los mods con un lector propio del subconjunto de D3, valida la forma, funde las capas por clave y entrega por idioma una lista de entradas (clave, texto, origen, archivo y línea) en tipos de la BCL | No interpreta patrones ICU ni compone |
| `Presentation` | Recibe las entradas, **valida** patrones, plurales, géneros y metadatos (D9) y **compone** (`ITextCatalogue`). Es el único que referencia la librería ICU | No referencia Godot ni `Content`; no lee archivos |
| `Game` | Pasa las entradas de `Content` a `Presentation`, fija el idioma, vuelca los textos estáticos en el motor y pinta | No compone frases ni contiene literales |

Comprobado en `capas.md`: `Presentation` referencia solo `Simulation` y `ModApi`, y no debe referenciar nunca Godot ni `Content`; `Game` referencia a ambos, así que el enlace es suyo. Los tests de `Presentation` pueden referenciar `Content` para probar el recorrido entero.

[PREGUNTA: aplicada la recomendada] Los PO los lee `Content`, no el cargador de Godot: hacen falta errores con archivo y línea, fusión de mods definida y tests sin motor. Carpetas nuevas propuestas: `src/Content/Locale/` y `src/Presentation/Text/`.

### D8. Mods
- Mismas rutas dentro del `data/` del mod (ADR-0021 D4).
- [decisión del usuario, T5: fusión por clave, gana el último] La unidad es (idioma, clave), en el orden efectivo de carga, el juego base primero. Una entrada sin traducir (`fuzzy` o vacía) no sustituye a nada.
- Un mod puede dar los textos de su contenido, corregir textos del juego, añadir un idioma entero (carpeta con `language.po`; sin él el idioma no se ofrece) y traducir otro mod.
- `<key>.gender` se funde como cualquier clave: un mod que cambia un nombre sin redeclarar su género **hereda el anterior**, que puede no concordar; se anota un diagnóstico. [PREGUNTA: aplicada la recomendada]
- El manifiesto lleva `name` y `description` literales y el mod puede traducirlos con `mods.<id>.name` y `mods.<id>.description`.
- [decisión del usuario, T10: sin API de texto para mods de código en el MVP] Publican avisos con tipo y parámetros y traen sus textos como PO.
- Contenido de un mod sin nombre en `en`: no bloquea el mod; se ve `⟦…⟧` y queda en el diagnóstico.
- **Guardado:** un mod de solo textos es un mod: se registra en el guardado y sus `.po` están en `data/**`, así que entran en su huella (ADR-0021 D9). Actualizar una traducción sin cambiar de versión hará avisar «el contenido del mod ha cambiado», y quitar el mod se trata como cualquier mod ausente. [PREGUNTA: aplicada la recomendada: no tocar ADR-0021]

### D9. Validación al arrancar
Errores en inglés, con archivo, línea y clave.

**En `Content` (forma):** sintaxis PO; cabecera y `Language`; construcciones prohibidas de D3; forma de la clave; clave repetida en un origen.

**En `Presentation` (significado):**
1. Metadatos: `language.name` presente; respaldo existente y sin ciclos; separadores; `language.genders` y `language.plural_categories`.
2. **Patrones:** cada `msgstr` se recorre entero, también las ramas anidadas (la librería analiza cada rama solo al usarla), con su analizador público; solo las construcciones de D4; sin `#`.
3. **Huecos:** los parámetros de cada traducción son un subconjunto de los de `en` para esa clave, más los `X_gender` de sus nombres.
4. **Plurales:** las claves de rama son categorías CLDR declaradas en `language.plural_categories` o `=N`; `other` presente. Un idioma declara las categorías que exige (`en` y `es`: `one other`); las demás de CLDR (`many` en `es`) son opcionales y caen en `other`.
5. **Géneros:** cada `.gender` es un valor de su idioma; las ramas de un `select` sobre `X_gender` son valores declarados u `other`.
6. **`en`:** toda entrada de contenido tiene `name`.

**Qué pasa con un error:** en el juego base bloquea el arranque, como un dato inválido. En un mod, un error de forma (`Content`) marca el mod con error, como cualquier archivo suyo; un error de significado descarta solo esa entrada (se usa el respaldo) y queda en el diagnóstico. [PREGUNTA: aplicada la recomendada] Una traducción que falta nunca es error al arrancar: la exigen los tests. En ejecución, un parámetro que falta muestra `⟦clave⟧` y anota un diagnóstico.

Los PO no tienen JSON Schema: este validador hace ese papel. Es una excepción a «todo en `data/` con esquema validado» (CLAUDE.md). [PREGUNTA: aplicada la recomendada: anotar la excepción en CLAUDE.md o en `.claude/rules/data.md`]

### D10. Hash, guardado y rendimiento
Los textos no entran en el hash de datos ni en el de estado. El guardado no contiene textos traducidos: avisos e historial guardan tipo y parámetros y se recomponen en el idioma actual.

### Librería ICU para .NET
[PREGUNTA N2: aplicada la recomendada, MessageFormat 8.0.0] **No se ha añadido ninguna dependencia**; hacerlo exige el permiso del usuario. Datos de NuGet y de los repositorios a 2026-12-05; ninguna librería se ha ejecutado.

| | **MessageFormat** (`jeffijoe/messageformat.net`) | **ICU4N** (`NightOwl888/ICU4N`) | **icu.net** (`sillsdev/icu-dotnet`) |
|---|---|---|---|
| Qué es | Implementación de ICU MessageFormat en C# | Port parcial de ICU4J 60.1 | Envoltorio de ICU4C (nativo) |
| Versión | 8.0.0 (2026-02-23) | `60.1.0-alpha.440`; solo prelanzamientos | 3.0.2 |
| Licencia | MIT (archivo `LICENSE` del repositorio en la etiqueta 8.0.0; el `.nuspec` **no declara** licencia) | Apache-2.0 | MIT |
| Mantenimiento | Activo; autor principal único; 0 incidencias abiertas; unos 4,1 millones de descargas | Repositorio activo; su README dice haber portado ~50 % y no prever más funciones | Activo (SIL) |
| `plural` y `select` | Sí; reglas CLDR 48.1 generadas (cardinales y ordinales), con herencia de idioma hasta la raíz | La clase `MessageFormat` es **interna** («until implementation is completed») | La API pública solo ofrece `Format(double, string, string)`: sin parámetros con nombre |
| Dependencias en .NET 8 | **Ninguna** | `ICU4N.Resources`, `J2N`, `Microsoft.Extensions.Caching.Memory` | `Microsoft.Extensions.DependencyModel`, `System.ValueTuple` y binarios nativos de ICU |
| Determinismo | Las reglas van compiladas en la versión; con cultura explícita, salvo `#` (D4). `=N` se convierte con la cultura actual (inocuo con enteros) | No evaluado | Depende de la versión de ICU nativa; `MessageFormatter` lanza en ARM64 |
| .NET 8 | Compila para `net8.0` | Compila para `net8.0` | Compila para `net8.0` |
| Veredicto | **Recomendada** | No sirve hoy: sin `MessageFormat` público | No sirve: API insuficiente y dependencia nativa |

Condiciones si se aprueba MessageFormat: versión fijada (la 8.0.0 cambió su API pública), cultura siempre explícita, `#` prohibido por el validador y un test que compruebe las categorías que devuelve para cada idioma (un idioma que no conozca cae en silencio en las reglas raíz, solo `other`). **Sin verificar:** su ejecución, su coste, que los tipos del analizador sirvan al validador tal como se supone, su comportamiento en el juego exportado y `System.Globalization` allí. No evaluadas: bifurcaciones y envoltorios menores vistos en la búsqueda de NuGet.

Riesgo de dependencia única: si se abandona, la sintaxis es estándar y el subconjunto de D4 es pequeño: se puede sustituir por otra librería o por código propio sin tocar los textos.

### Diagrama
```
data/locale/<lang>/*.po  ─┐
mods: data/locale/…/*.po  ─┤→ Content: lee PO, valida forma, funde por clave
                          │        │ entradas (BCL), pasadas por Game
Simulation ─ tipo + parámetros ─→ Presentation: valida significado, compone (librería ICU)
                                   ├→ textos estáticos ─→ Game: Translation por idioma
                                   └→ modelos de vista ─→ Game: pinta
```

### Interfaces
Internas; nada en `ModApi`. Orientativas.
```csharp
// Content: plain data, no knowledge of Presentation
public sealed record PoEntry(string Key, string Text, string Origin, string File, int Line);

// Presentation (Game maps PoEntry to TextEntry)
public sealed record TextEntry(string Key, string Text, string Origin, string File, int Line);
public readonly record struct TextKey(string Value);

public interface ITextCatalogue
{
    string Language { get; }
    void SelectLanguage(string language);
    string Text(TextKey key);
    string Format(TextKey key, TextArguments arguments);
    IReadOnlyDictionary<TextKey, string> StaticTexts(string language);
}
```

### Pautas de implementación
- **Debe** pedirse por clave todo texto que vea el jugador; las claves de contenido se derivan del ID.
- **Debe** estar completo `en`; el respaldo es por clave y termina en `en`.
- **Debe** componer `Presentation` toda frase; `Content` lee y funde.
- **Debe** declarar su género, en cada idioma con géneros, todo nombre que pueda ser parámetro.
- **Debe** pasarse siempre una cultura explícita a la librería ICU.
- **No debe nunca** usarse `msgid_plural`, `msgctxt` ni `#`.
- **No debe nunca** haber texto traducible, claves de idioma ni la librería ICU en `Simulation` o `ModApi`.
- **No debe nunca** escribirse un literal visible en una escena o en código de `Game` o `Presentation`.
- **No debe nunca** construirse una frase concatenando trozos traducidos.
- **No debe nunca** traducirse un error técnico ni un ID.

### Tests
1. **Cobertura:** `en` y `es` del juego base tienen todas las claves y géneros exigibles; falla listando las que faltan.
2. **Coherencia:** huecos, plurales y géneros entre idiomas (D9); cada idioma obtiene de la librería categorías que declara.
3. **Sin literales en escenas:** toda propiedad `text`, `tooltip_text`, `placeholder_text` o `title` no vacía de los `.tscn` es una clave de `en`.
4. **Sin literales en código:** `src/Game` y `src/Presentation` no asignan literales a propiedades de texto ni piden claves que no sean constantes conocidas. Excepción anotada: depuración.
5. **Composición:** respaldo, plural, género de contenido, `other`, parámetro que falta, cambio de idioma, y resultado idéntico con la cultura de la máquina cambiada.
6. **Lector PO:** subconjunto admitido, cada error con su línea, fusión de capas.
7. **Pseudoidioma** generado, revisado con captura.
8. **Arquitectura:** `Presentation` sigue sin Godot ni `Content`; `Simulation` y `ModApi`, sin la librería ICU.

## Alternativas consideradas
### Formato de los textos (T1)
- **PO (elegida por el usuario).** Un archivo por idioma, comentarios para el traductor, herramientas estándar (Poedit, Weblate, Crowdin). Contras: segundo formato junto a JSONC, lector y validador propios, sin JSON Schema, PO monolingüe.
- **Archivos JSONC propios en `data/` con esquema (era la recomendada; descartada).** **Se pierde:** un solo mecanismo para datos y textos (mismo cargador, esquema, capas y errores, TR-datos-007), validación declarativa, ningún lector nuevo, autocompletado en el editor y un formato que los mods ya conocen.
- **CSV de Godot (descartada).** Todos los idiomas en un archivo; mal para mods y sin comentarios.

### Plantillas (T3)
- **ICU MessageFormat con librería (elegida).** Sintaxis conocida por traductores; plurales CLDR y `select` resueltos.
- **Sintaxis propia mínima (era la recomendada; descartada).** **Se pierde:** no tener dependencia externa, control total del formato de números y plantillas que se validan sin analizador ajeno.

### Géneros (T4)
- **Concordancia desde el inicio (elegida).** Frases naturales en español; cada nombre lleva un dato más por idioma y las plantillas son más largas.
- **Frases sin concordancia, con `select` reservado (era la recomendada; descartada).** **Se pierde:** textos y validación más simples, y no depender de un sexo del colono que hoy no existe.

### Convivencia de PO e ICU
- **ICU dentro del `msgstr`, sin plurales PO (elegida en este diseño).** Una sola regla de plural.
- Plurales PO (`msgid_plural`) para número e ICU para `select`: dos reglas (la fórmula `Plural-Forms` y CLDR) y no se pueden anidar plural y género.

### Dónde se declara el género
- **Clave `<key>.gender` (aplicada).** Funciona en cualquier herramienta y se funde como las demás.
- `msgctxt "gender"` con el mismo `msgid`: pareja explícita, pero obliga a admitir contexto y a una clave de fusión doble.
- Comentario junto al nombre: Godot lo ignora y las herramientas no dejan al traductor editarlo.
- Marca dentro del `msgstr` (`[f] Leña`): viaja con el nombre al sustituirlo un mod, pero ensucia el texto y rompe la compatibilidad con Godot.

### Quién lee el PO
- **Lector propio en `Content` (aplicada).**
- Cargador de Godot en `Game`: ningún código de lectura, pero sin números de línea propios, orden entre mods sin verificar, sin los metadatos de cabecera y `Presentation` necesitaría otro lector para probarse.

## Consecuencias
### Positivas
- Ninguna historia de interfaz escribe literales: nace traducible.
- Formatos estándar para traductores.
- La simulación y los hashes de estado y de datos no dependen del idioma.

### Negativas (costes aceptados)
- Segunda dependencia externa (hoy JsonSchema.Net es la única): `capas.md` y el manifiesto cambian.
- Lector PO y validador propios; los textos no comparten esquema ni mensajes con el resto de `data/`.
- Cada texto nuevo son dos entradas (`en`, `es`), y cada nombre en `es`, además su género.
- La concordancia con colonos no funciona hasta resolver N1.

## Riesgos
- **Un `Translation` creado en código no alimenta la traducción automática de los controles** → comprobación 1; si falla, `Game` asigna el texto desde el catálogo al entrar el nodo en escena.
- **La librería cambia o se abandona** → versión fijada; subconjunto pequeño de D4.
- **Salida distinta según la máquina** → cultura explícita, `#` prohibido y test 5 con la cultura cambiada.
- **Géneros de mods incoherentes** → diagnóstico (D8).
- **Textos que no caben** → pseudoidioma con captura y reglas de maquetación en la especificación.
- **Plurales complejos o escritura de derecha a izquierda** → CLDR cubre los plurales; RTL y tipografías, fuera del MVP.

## Rendimiento
- CPU: resolver una clave es una búsqueda; componer, solo cuando cambia un modelo de vista, nunca por paso de simulación.
- Memoria: las entradas de todos los idiomas cargados.
- Carga: se leen y validan todos los idiomas dentro del presupuesto de arranque de ADR-0007 (2 s el juego base, 500 ms por mod). **Sin medir.**
- Guardado: no cambia.

## Determinismo y mods
No afecta al determinismo de la simulación: la composición es presentación y la librería ICU no entra en `Simulation`. Mods: D8.

## Migración
No hay textos de jugador en el código. Los mensajes de `ErrorMessages` no pasan al catálogo: quedan en inglés fijo (ADR-0026, M-1). ADR-0022 ya entrega tipo y parámetros.

## Especificación que falta
[decisión del usuario, T11] Especificación nueva `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md`, aprobada antes de programar. Debe fijar:
- Idiomas de salida y cómo elige y cambia el jugador el idioma.
- Qué ve el jugador cuando falta un texto.
- Guía de estilo por idioma: tono, tratamiento, mayúsculas, puntuación y variante del inglés del juego.
- Lista de géneros de cada idioma y casos como «el agua».
- Concordancia con colonos (según N1).
- Glosario de juego español ↔ inglés (los nombres que ve el jugador).
- Formato visible de números, cantidades, unidades métricas, fecha y hora.
- Maquetación ante textos más largos y glifos de la tipografía.
- Criterios de aceptación (`pruebas.md`).

## Criterios de validación
1. Tests 1 a 6 y 8 en verde; un literal en una escena o una clave sin `es` hacen fallar la suite.
2. Cambiar de idioma en caliente no cambia el hash de estado ni el de datos.
3. Un mod de datos de ejemplo añade un idioma y un recurso con nombre sin tocar archivos del juego.
4. Captura con pseudoidioma revisada por el usuario.
5. Carga de textos medida dentro del presupuesto de arranque.
6. Comprobaciones (1) a (4) de «Compatibilidad con el motor» hechas en el motor y en el exportado.

## Preguntas abiertas
Abiertas (la primera opción es la recomendada):
- **N1.** [PREGUNTA] De dónde sale el sexo del colono para la concordancia: (a) la ficha gana un sexo sin efecto en las reglas, por tirada propia (cambia `ciclo-de-vida`, aprobada, el estado y el hash) / (b) derivarlo de `puede_gestar` (convierte en sexo una marca que la especificación declara sin sexo ni género) / (c) género gramatical anotado en cada nombre de la lista (la lista deja de ser neutral) / (d) sin concordancia con colonos. No se ha aplicado ninguna: `{settler_gender}` vale `other`.
- **N2.** [PREGUNTA: aplicada la recomendada] Librería ICU: MessageFormat 8.0.0 / esperar a que ICU4N publique `MessageFormat` / otra a evaluar. Falta además el permiso para añadirla.
- **N3.** [PREGUNTA: aplicada la recomendada] Quién lee los PO: lector propio en `Content` / cargador de Godot en `Game`.
- **N4.** [PREGUNTA: aplicada la recomendada] Género de un nombre: clave `<key>.gender` / `msgctxt "gender"` / marca dentro del texto.
- **N5.** [PREGUNTA: aplicada la recomendada] Número de un nombre: el `.name` puede ser un patrón `plural` con `count` / solo singular y las frases lo evitan / clave aparte para el plural.
- **N6.** [PREGUNTA: aplicada la recomendada] Prohibir `#` en `plural` / admitirlo fijando la cultura del hilo al componer.
- **N7.** [PREGUNTA: aplicada la recomendada] Mod que cambia un nombre sin redeclarar el género: hereda y diagnostica / es error / el nombre nuevo pierde el género (`other`).
- **N8.** [PREGUNTA: aplicada la recomendada] Errores de texto en un mod: de forma, mod con error; de significado, se descarta la entrada / cualquier error marca el mod.
- **N9.** [PREGUNTA: aplicada la recomendada] Los `.po` cuentan en la huella del mod (ADR-0021 sin cambios) / excluir `data/locale/` de la huella (nota posterior en ADR-0021).
- **N10.** [PREGUNTA: aplicada la recomendada] PO sin JSON Schema, validado por código, anotado como excepción / generar un modelo intermedio con esquema.
- **N11.** [PREGUNTA: aplicada la recomendada] Carpetas nuevas `src/Content/Locale/` y `src/Presentation/Text/` / otras.

Cerradas el 2026-12-05 («Cuarta ronda», decisiones del usuario):
- **T1.** PO de Godot. **T2.** `data/locale/<lang>/`. **T3.** ICU MessageFormat con librería externa. **T4.** Concordancia de género desde el inicio. **T5.** Textos de mods fundidos por clave, gana el último. **T6.** Lista única de nombres de colonos. **T7.** Cambio de idioma sin reiniciar. **T8.** Solo métrico. **T9.** Se añaden `TR-idioma-002` a `005`. **T10.** Sin API de texto para mods de código en el MVP. **T11.** Especificación nueva `interfaz/idioma-y-textos`.
