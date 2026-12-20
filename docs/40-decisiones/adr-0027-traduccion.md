---
titulo: ADR-0027 — Textos traducibles
sistema: transversal
estado: aprobado
fecha: 2026-12-08
relacionados: [production/informes/decisiones-2026-12-05.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/capas.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md]
sustituye: nada
---

# ADR-0027 — Textos traducibles

## Resumen
El juego debe poder traducirse a varios idiomas, con inglés como referencia y respaldo y español desde el principio, sin que la simulación componga ni traduzca un solo texto. Los textos van en archivos PO compatibles con Godot en `data/locale/<lang>/`, las frases usan ICU MessageFormat con una librería externa, hay concordancia de género desde el inicio (la de los colonos, por su sexo) y los mods se funden por clave. `Content` lee los PO, `Presentation` valida y compone, `Game` pinta.

## Fecha de la decisión
2026-12-05: I3 («Tercera ronda»), T1–T11 («Cuarta ronda») y N1–N11 («Quinta ronda») de `production/informes/decisiones-2026-12-05.md`. Varias respuestas no son la opción que este ADR recomendaba (T1, T3, T4; en N1 el usuario decidió algo distinto de las cuatro opciones). Responder no aprueba: **sigue en borrador**.

## Última verificación
2026-12-05. API de Godot 4.7 con Context7 (`/godotengine/godot-docs/4.7`); código fuente de Godot en la etiqueta `4.7.2-stable` (`core/io/translation_loader_po.cpp`, `core/register_core_types.cpp`, `core/string/translation_domain.cpp`); librerías ICU en NuGet y GitHub. El 2026-12-06 se recogió la «Quinta ronda» sin verificaciones nuevas. **No se ejecutó nada** (ver «Compatibilidad con el motor»).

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

[decisión del usuario, 2026-12-05, T9] `TR-idioma-002` a `005` se añaden al registro; ya están en él (comprobado el 2026-12-06).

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
| Nota de orden | ADR-0026 se aprueba antes. Hace falta además la especificación `interfaz/idioma-y-textos` aprobada. La concordancia con colonos (D5) necesita aplicado el cambio de `colonos/ciclo-de-vida` (`propuesta-sexo-y-orientacion-2026-12-06.md`). La librería ICU tiene permiso (N2) y la añade la primera historia que la use |

## Contexto
### Problema
No hay todavía ningún texto de jugador en el proyecto (`src/Game` está vacío de interfaz): no hay nada que migrar, pero cada historia de interfaz que empiece sin esta decisión escribirá literales.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `Simulation` y `ModApi` no componen ni traducen textos: publican IDs, tipos y parámetros tipados (ADR-0022 D1).
- `Presentation` no referencia Godot ni `Content` (`capas.md`; comentario y referencias de `Presentation.csproj`); `Content` no referencia `Presentation`.
- Los datos se leen de `data/` junto al ejecutable (ADR-0007) y de `user://mods/<id>/data/` (ADR-0021 D4): fuera de `res://`.
- El idioma no cambia la simulación: ni el hash de estado, ni el de datos.
- Los errores técnicos no se traducen (ADR-0026 R8).
- Añadir una dependencia externa exige permiso del usuario. [decisión del usuario, 2026-12-05, N2: concedido para MessageFormat 8.0.0, cuando llegue la historia que la use]
- **Los colonos tienen sexo** [decisión del usuario, 2026-12-05, N1]. La especificación aprobada `colonos/ciclo-de-vida` todavía dice lo contrario (marca `puede_gestar` «sin sexo ni género en las reglas»): el cambio está propuesto en `docs/10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md` y lo aplica la principal. Ver D5.

### Spike
Sin spike. Las comprobaciones (1) a (3) de la tabla de compatibilidad deben hacerse antes de aprobar o como primera historia.

## Decisión
Entre corchetes, lo decidido por el usuario (T: «Cuarta ronda»; N: «Quinta ronda»; las dos del 2026-12-05). N12 la decidió el usuario el 2026-12-06 (sexta ronda, S10). No queda ninguna pregunta abierta.

### D1. Qué se traduce y qué no
| Se traduce | No se traduce |
|---|---|
| Interfaz: menús, paneles, botones, descripciones emergentes, nombres de acciones y teclas | Errores de carga de datos y de mods, excepciones, diagnósticos (ADR-0026 R8) |
| Nombre y descripción de cada entrada de contenido | IDs, claves de `data/`, salida de SimCli |
| Avisos, motivos y actividades (TR-avisos-007) | Nombres que escribe el jugador |
| Estados del gestor de mods | Símbolos de unidad SI (`m`, `kg`, `L`) |
| Nombres de estación, formato de fecha y hora del mundo | **Nombres propios de colonos** [decisión del usuario, T6: lista única para todos los idiomas] |

Las listas de nombres siguen siendo contenido de `ciclo-de-vida`, ampliable por mods: son la única excepción a que no haya texto visible en datos de simulación, y la simulación solo copia el nombre, no lo interpreta. [decisión del usuario, N1c y N1d] Son tres listas, de mujer, de hombre y neutra (`female_names`, `male_names`, `neutral_names`), las mismas en todos los idiomas; qué lista toca a cada colono lo decide `ciclo-de-vida` (propuesta citada en «Restricciones»), no este ADR. **Límite:** un idioma con otro alfabeto verá los mismos nombres, y su tipografía debe cubrirlos.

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
- Clave que falta también en `en`: se muestra `[[clave]]` y se anota un diagnóstico; nunca texto vacío ni excepción.
- El idioma es un ajuste del jugador (TR-opciones-001). Por defecto el del sistema si existe; si no, `en`.
- [decisión del usuario, T7: cambio sin reiniciar] Todos los idiomas se cargan y validan al arrancar. Al cambiar, `Presentation` cambia de catálogo y recompone sus modelos de vista; `Game` cambia el idioma del motor y refresca los controles. El historial de avisos se recompone (D10).

### D4. Frases: ICU MessageFormat
[decisión del usuario, T3: ICU MessageFormat con librería externa]
- Parámetros **con nombre** (`{count}`, `{resource}`), en `[a-z0-9_]`.
- Construcciones admitidas: `{x}`, `{x, number}`, `{x, number, integer}`, `{x, plural, …}` (con `=N` entero) y `{x, select, …}`; `other` obligatorio en `plural` y `select`. Todo lo demás (`date`, `time`, `currency`, `selectordinal`, `offset`) es error: depende de datos de cultura o no hace falta.
- **Prohibido `#`** dentro de un `plural`; se escribe `{count, number}`. [decisión del usuario, N6] Motivo: en el código de MessageFormat 8.0.0, `#` se sustituye con `StringBuilder.Append(double)`, que usa la cultura de la máquina y no la que se le pasa (leído, no ejecutado).
- Un apóstrofo seguido de `{`, `}` o `#` abre un literal ICU; un apóstrofo real se puede escribir `''`.
- **Tipos de parámetro:** texto del jugador, número, cantidad con unidad (se entrega ya formateada), **referencia a contenido** (un ID, que se resuelve a su nombre y género al componer) y **referencia a un colono** (su identificador, que se resuelve a su nombre propio y su sexo al componer, D5). La simulación entrega IDs y números.
- **Números:** `Presentation` crea para cada idioma un `CultureInfo` explícito (para la regla de plural) con el formato de número de la cultura invariante y los separadores de `language.po`. Nunca usa la cultura actual. El número que elige la categoría de plural se pasa ya redondeado a los decimales que se enseñan, como `int` o `decimal`.
- **Unidades:** [decisión del usuario, T8: solo métrico] símbolos SI sin traducir; «piezas», «días» y similares son claves con plural.
- **Fecha y hora del mundo:** patrones con parámetros (`{day}`, `{season}`, `{year}`).

### D5. Concordancia de género
[decisión del usuario, T4: concordancia desde el inicio; cada nombre declara su género por idioma y la frase elige forma, también según el sexo del colono]
- Cada idioma declara sus valores en `language.genders` (`es`: `masculine feminine`; `en`: `none`). Los valores son identificadores en inglés.
- **Dónde declara su género un nombre:** en una entrada propia, `<key>.gender`, en el mismo idioma. [decisión del usuario, N4]
  ```
  msgid "resources.firewood.name"
  msgstr "Leña"
  msgid "resources.firewood.name.gender"
  msgstr "feminine"
  ```
- Todo `<table>.<id>.name` de un idioma con géneros exige su `.gender`. `en` no lleva ninguno.
- **Cómo elige la frase con un nombre de contenido:** por cada parámetro que es una referencia a contenido (`{resource}`), el compositor entrega además `{resource_gender}`:
  ```
  {resource_gender, select, feminine {{resource} agotada} other {{resource} agotado}}
  ```
  Una traducción puede usar `X_gender` aunque `en` no lo use. Si el nombre no tiene género (idioma sin géneros, o `.gender` ausente), el valor es `other`.
- **Número del nombre:** un `.name` puede ser él mismo un patrón `{count, plural, one {Caseta} other {Casetas}}`; el compositor le pasa `count` (1 si la frase no da otro). [decisión del usuario, N5]
- **Colonos: concuerdan por su sexo.** [decisión del usuario, N1: los colonos tienen sexo y los textos se personalizan por él] El sexo sale de la ficha del colono (`ciclo-de-vida`, que lo publica también de los fallecidos). Por cada parámetro que es un colono (`{settler}`), el compositor entrega además `{settler_sex}` (forma general `X_sex`), con tres valores fijos e iguales en todos los idiomas: `female`, `male` y `other`.
  ```
  {settler_sex, select, female {{settler} está agotada} other {{settler} está agotado}}
  ```
  - No se usa `X_gender` para los colonos: el género gramatical es de cada idioma (`language.genders`) y el sexo no. Cada traducción decide qué hace con él; `en` también puede usarlo (`she`, `he`).
  - **`other` se conserva** y es obligatorio en el `select`: es el valor cuando la presentación no tiene el dato (un colono que el texto no identifica, un aviso agrupado de varios colonos, un parámetro que un mod no entrega).
  - Un colono con nombre de la lista neutra concuerda por su sexo, como los demás. [decisión del usuario, 2026-12-06, S10 (N12)]
  - El nombre propio de un colono no lleva `.gender`: no es una clave ni se traduce (D1).
  - **Depende de** que se aplique el cambio de `colonos/ciclo-de-vida` (aprobada): hasta entonces no hay sexo en la ficha que leer.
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

[decisión del usuario, N3] Los PO los lee un lector propio en `Content`, no el cargador de Godot: hacen falta errores con archivo y línea, fusión de mods definida y tests sin motor. [decisión del usuario, N11] Carpetas nuevas autorizadas: `src/Content/Locale/` y `src/Presentation/Text/`; las crea la historia que las use, una vez aprobado el ADR.

### D8. Mods
- Mismas rutas dentro del `data/` del mod (ADR-0021 D4).
- [decisión del usuario, T5: fusión por clave, gana el último] La unidad es (idioma, clave), en el orden efectivo de carga, el juego base primero. Una entrada sin traducir (`fuzzy` o vacía) no sustituye a nada.
- Un mod puede dar los textos de su contenido, corregir textos del juego, añadir un idioma entero (carpeta con `language.po`; sin él el idioma no se ofrece) y traducir otro mod.
- `<key>.gender` se funde como cualquier clave: un mod que cambia un nombre sin redeclarar su género **hereda el anterior**, que puede no concordar; se anota un diagnóstico. [decisión del usuario, N7: hereda y diagnostica]
- El manifiesto lleva `name` y `description` literales y el mod puede traducirlos con `mods.<id>.name` y `mods.<id>.description`.
- [decisión del usuario, T10: sin API de texto para mods de código en el MVP] Publican avisos con tipo y parámetros y traen sus textos como PO.
- Contenido de un mod sin nombre en `en`: no bloquea el mod; se ve `[[…]]` y queda en el diagnóstico.
- **Guardado:** un mod de solo textos es un mod: se registra en el guardado y sus `.po` están en `data/**`, así que entran en su huella (ADR-0021 D9). Actualizar una traducción sin cambiar de versión hará avisar «el contenido del mod ha cambiado», y quitar el mod se trata como cualquier mod ausente. [decisión del usuario, N9: los `.po` cuentan en la huella; ADR-0021 no cambia]

### D9. Validación al arrancar
Errores en inglés, con archivo, línea y clave.

**En `Content` (forma):** sintaxis PO; cabecera y `Language`; construcciones prohibidas de D3; forma de la clave; clave repetida en un origen.

**En `Presentation` (significado):**
1. Metadatos: `language.name` presente; respaldo existente y sin ciclos; separadores; `language.genders` y `language.plural_categories`.
2. **Patrones:** cada `msgstr` se recorre entero, también las ramas anidadas (la librería analiza cada rama solo al usarla), con su analizador público; solo las construcciones de D4; sin `#`.
3. **Huecos:** los parámetros de cada traducción son un subconjunto de los de `en` para esa clave, más los `X_gender` de sus nombres y los `X_sex` de sus colonos.
4. **Plurales:** las claves de rama son categorías CLDR declaradas en `language.plural_categories` o `=N`; `other` presente. Un idioma declara las categorías que exige (`en` y `es`: `one other`); las demás de CLDR (`many` en `es`) son opcionales y caen en `other`.
5. **Géneros y sexo:** cada `.gender` es un valor de su idioma; las ramas de un `select` sobre `X_gender` son valores declarados u `other`; las de un `select` sobre `X_sex` son `female`, `male` u `other`. Los sufijos `_gender` y `_sex` quedan reservados: ningún otro parámetro puede terminar así.
6. **`en`:** toda entrada de contenido tiene `name`.

**Qué pasa con un error:** en el juego base bloquea el arranque, como un dato inválido. En un mod, un error de forma (`Content`) marca el mod con error, como cualquier archivo suyo; un error de significado descarta solo esa entrada (se usa el respaldo) y queda en el diagnóstico. [decisión del usuario, N8: según el fallo] Una traducción que falta nunca es error al arrancar: la exigen los tests. En ejecución, un parámetro que falta muestra `[[clave]]` y anota un diagnóstico.

Los PO no tienen JSON Schema: este validador hace ese papel. Es una excepción a «todo en `data/` con esquema validado» (CLAUDE.md). [decisión del usuario, N10: se valida por código y la excepción se anota] La anotación va en `CLAUDE.md` o en `.claude/rules/data.md`; la escribe la principal, con aprobación, al aprobar este ADR.

### D10. Hash, guardado y rendimiento
Los textos no entran en el hash de datos ni en el de estado. El guardado no contiene textos traducidos: avisos e historial guardan tipo y parámetros y se recomponen en el idioma actual.

### Librería ICU para .NET
[decisión del usuario, N2: MessageFormat 8.0.0, con permiso para añadirla cuando llegue la historia que la use] **No se ha añadido ninguna dependencia** y este ADR no la añade: lo hace esa historia, solo en `Presentation`, con la versión fijada. Datos de NuGet y de los repositorios a 2026-12-05; ninguna librería se ha ejecutado.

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
| Veredicto | **Elegida (N2)** | No sirve hoy: sin `MessageFormat` público | No sirve: API insuficiente y dependencia nativa |

Condiciones de uso de MessageFormat: versión fijada (la 8.0.0 cambió su API pública), cultura siempre explícita, `#` prohibido por el validador y un test que compruebe las categorías que devuelve para cada idioma (un idioma que no conozca cae en silencio en las reglas raíz, solo `other`). **Sin verificar:** su ejecución, su coste, que los tipos del analizador sirvan al validador tal como se supone, su comportamiento en el juego exportado y `System.Globalization` allí. No evaluadas: bifurcaciones y envoltorios menores vistos en la búsqueda de NuGet.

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
- **Debe** entregarse `X_sex` con cada colono que sea parámetro de una frase, leído de su ficha; `other` solo cuando no hay dato.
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
5. **Composición:** respaldo, plural, género de contenido, sexo del colono (`female`, `male` y sin dato), `other`, parámetro que falta, cambio de idioma, y resultado idéntico con la cultura de la máquina cambiada.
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
- **Frases sin concordancia, con `select` reservado (era la recomendada; descartada).** **Se pierde:** textos y validación más simples, y no depender del sexo del colono (que el usuario añadió después, N1, cambiando `colonos/ciclo-de-vida`).

### De dónde sale el sexo del colono (N1)
- **Los colonos tienen sexo en su ficha y poder gestar es su consecuencia (decidido por el usuario; no era ninguna de las opciones del ADR).** La concordancia lee un dato real de la simulación.
- Descartadas: un sexo sin efecto en las reglas (era la recomendada); derivarlo de `puede_gestar`; género anotado en cada nombre de la lista; sin concordancia con colonos. **Se pierde** con la decisión: no tocar una especificación aprobada y su decisión del 2026-11-27 («sin sexo ni género en las reglas»).

### Convivencia de PO e ICU
- **ICU dentro del `msgstr`, sin plurales PO (diseño de este ADR; N5 y N6 lo dan por bueno).** Una sola regla de plural.
- Plurales PO (`msgid_plural`) para número e ICU para `select`: dos reglas (la fórmula `Plural-Forms` y CLDR) y no se pueden anidar plural y género.

### Dónde se declara el género
- **Clave `<key>.gender` (elegida por el usuario, N4).** Funciona en cualquier herramienta y se funde como las demás.
- `msgctxt "gender"` con el mismo `msgid`: pareja explícita, pero obliga a admitir contexto y a una clave de fusión doble.
- Comentario junto al nombre: Godot lo ignora y las herramientas no dejan al traductor editarlo.
- Marca dentro del `msgstr` (`[f] Leña`): viaja con el nombre al sustituirlo un mod, pero ensucia el texto y rompe la compatibilidad con Godot.

### Quién lee el PO
- **Lector propio en `Content` (elegida por el usuario, N3).**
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
- La concordancia con colonos obliga a cambiar `colonos/ciclo-de-vida` (aprobada) y, con ella, `partida/inicio-y-fin`, el panel del colono y sus pruebas (inventario en la propuesta citada en «Restricciones»). Una historia de texto sobre colonos queda bloqueada hasta que ese cambio se aplique.
- Cada frase sobre un colono, en un idioma con concordancia, lleva un `select` más.
- Actualizar la traducción de un mod sin subir su versión hace avisar de que el mod ha cambiado (N9).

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
- Concordancia con colonos por su sexo (N1): qué textos nombran a un colono, la redacción de sus ramas `female`, `male` y `other` en cada idioma, y cuándo llega `other` (colono sin identificar, avisos agrupados como `colono_fallecido` con varios difuntos).
- Trato de los colonos con nombre de la lista neutra (N12, abierta).
- Si el panel del colono muestra el sexo y la orientación, y con qué textos (pregunta 5 de la propuesta de `ciclo-de-vida`).
- Que los nombres propios no se traducen ni se declinan, y qué glifos deben cubrir las tipografías para las tres listas.
- Qué ve el jugador cuando un mod cambia un nombre y hereda un género que no concuerda (N7), y cuando una entrada de un mod se descarta (N8).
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
Abierta (la primera opción es la recomendada):
- **N12.** Cerrada el 2026-12-06 (S10): concuerda por su sexo. Concordancia de un colono con nombre de la lista neutra (homosexual o bisexual, N1d): concuerda por su sexo, como los demás (N1: «los textos se personalizan por sexo») / el compositor entrega `other` y los textos lo tratan sin sexo (en español, la rama `other` suele ser la forma masculina o una redacción sin marca).

Cerradas el 2026-12-05 («Quinta ronda», decisiones del usuario):
- **N1.** Los colonos tienen sexo, poder gestar es consecuencia del sexo femenino y los textos se personalizan por sexo (no era ninguna de las opciones). Con N1b, N1c y N1d (parejas, tres listas de nombres y orientación), que son de `colonos/ciclo-de-vida`. Aquí: `X_sex` (D5).
- **N2.** MessageFormat 8.0.0, con permiso para añadirla cuando llegue la historia que la use (frente a esperar a ICU4N o evaluar otra).
- **N3.** Lector de PO propio en `Content` (frente al cargador de Godot en `Game`).
- **N4.** Género de un nombre en la clave `<key>.gender` (frente a `msgctxt "gender"` y a una marca dentro del texto).
- **N5.** El `.name` puede ser un patrón `plural` con `count` (frente a solo singular y a una clave aparte).
- **N6.** `#` prohibido en `plural` (frente a admitirlo fijando la cultura del hilo).
- **N7.** Un mod que cambia un nombre sin redeclarar su género lo hereda y se diagnostica (frente a error y a perder el género).
- **N8.** Errores de texto en un mod: de forma, mod con error; de significado, se descarta la entrada (frente a que cualquier error marque el mod).
- **N9.** Los `.po` cuentan en la huella del mod; ADR-0021 no cambia (frente a excluir `data/locale/`).
- **N10.** PO sin JSON Schema, validado por código y anotado como excepción (frente a un modelo intermedio con esquema).
- **N11.** Carpetas `src/Content/Locale/` y `src/Presentation/Text/` autorizadas.

Cerradas el 2026-12-05 («Cuarta ronda», decisiones del usuario):
- **T1.** PO de Godot. **T2.** `data/locale/<lang>/`. **T3.** ICU MessageFormat con librería externa. **T4.** Concordancia de género desde el inicio. **T5.** Textos de mods fundidos por clave, gana el último. **T6.** Lista única de nombres de colonos. **T7.** Cambio de idioma sin reiniciar. **T8.** Solo métrico. **T9.** Se añaden `TR-idioma-002` a `005`. **T10.** Sin API de texto para mods de código en el MVP. **T11.** Especificación nueva `interfaz/idioma-y-textos`.

## Notas posteriores
- **2026-12-06 (admin, decisión del usuario: «quiero nota»; resultado de `spike-traduccion-motor`; sin tocar el texto anterior).** Verificado por ejecución en Godot 4.7.2 mono, en el editor y en el exportado de Windows (`docs/30-investigacion/spike-traduccion-motor.md`, resultado concluyente, todas las comprobaciones con criterio en PASS). Las filas de «Compatibilidad con el motor» que estaban «Sin verificar» pasan a **«Comprobado por ejecución»**:
  - Traducción automática de un `Control` con un `Translation` creado en código y su refresco al cambiar de idioma con `SetLocale`, sin recargar la escena (comprobación 1: `Label` y `Button` con clave idénticos a su referencia literal, en `en` y en `es`).
  - Nombres en C# (`TranslationServer.SetLocale`, `Translation.AddMessage`, `TranslationServer.AddTranslation`): compilan y se ejecutan (comprobación 1).
  - Qué traducción gana entre dos del mismo idioma: la primera añadida, en los dos órdenes y en los 4 procesos de la tanda de referencia (comprobación 3). Es lo observado, no una garantía del motor.
  - Carga de un PO fuera de `res://` con `ResourceLoader.Load` de una ruta absoluta: carga y traduce, en el editor y en el exportado (comprobación 4). El diseño (D7) no la usa.
  - `CultureInfo` de `en`, `es` y `pt-BR`, con ICU, y formato `1,234.5` y `1.234,5` con un `NumberFormatInfo` explícito, también en el exportado (comprobación 5).
  - Tipografía por defecto (Open Sans SemiBold) con todos los glifos de `es` (comprobación 7).

  Hechos nuevos, sin cambiar ninguna decisión:
  1. Entre dos `Translation` del mismo idioma gana el primero añadido. Por eso, al recomponer un idioma (mods, recarga), `Game` llama a `RemoveTranslation` antes de `AddTranslation`; añadir otro encima no cambia lo que se ve. Sigue siendo un `Translation` por idioma (D6).
  2. Si una clave no existe en ningún idioma, Godot devuelve la propia clave, sin error (comprobación 2); con la clave en el idioma de respaldo del proyecto devuelve ese texto. La marca `[[clave]]` (D3) la pone `Presentation` al volcar, no el motor.
  3. `CultureInfo.GetCultureInfo("pt_BR")` no lanza excepción pero devuelve en silencio otra cultura. El código de carpeta (`pt_BR`) se normaliza a BCP 47 (`pt-BR`) antes de crear el `CultureInfo`; un test debe cubrirlo. Godot sí usa `pt_BR`.

  Siguen sin medir: la librería ICU (MessageFormat 8.0.0) en el exportado, que se mide en un spike aparte (`spike-icu-messageformat`, en curso), y `TranslationServer.RemoveTranslation` con el refresco de los controles al recomponer.

- **2026-12-06 (admin, segunda nota; decisión del usuario «Opción 1a»; resultado de `spike-icu-messageformat`, CONCLUYENTE; sin tocar el texto ni la nota anterior).** MessageFormat 8.0.0 verificada por ejecución en Godot 4.7.2 mono, en el editor (.NET 10.0.15) y en el exportado de Windows (.NET 8.0.34) (`docs/30-investigacion/spike-icu-messageformat.md`):
  1. **Cambio en D4.** La construcción `{x, number, integer}` **sale del subconjunto**. Queda `{x}`, `{x, number}`, `{x, plural, …}` y `{x, select, …}`, y el validador rechaza `{x, number, integer}`. Motivo: `{x, number}` con un entero ya agrupa los miles, y con `integer` la librería no pone separador de miles.
  2. **Resultado de la medida.** Librería mantenida; licencia MIT según el repositorio (el paquete no la declara ni la incluye); sin dependencias en `net8.0`; 2,5–2,9 µs por frase con caché; salida independiente de la cultura de la máquina cuando la cultura se pasa explícita (idéntica con siete culturas de máquina y entre editor y exportado); reglas de plural CLDR correctas en `en`, `es` (incluida `many`), `pt-BR`, `pt-PT` y `ru`. `#` con `double` sale con la cultura de la máquina.
  3. **El validador de D9 es obligatorio.** La librería compone sin error `date`, `time`, `selectordinal`, `offset`, `percent`, `currency` y `#`, además de nombres en mayúsculas y claves de plural inventadas; solo el validador de `Presentation` los rechaza.
  4. **Motor.** Tras `RemoveTranslation` + `AddTranslation` de un idioma activo, el `Label` sigue pintando el texto viejo: hay que llamar a `GetTree().Root.PropagateNotification((int)Node.NotificationTranslationChanged)` (comprobado). Lo mismo si se añaden traducciones con la interfaz ya construida y el idioma ya activo. `SetLocale` al mismo idioma no notifica.
  5. **Precisiones para la historia que añada la librería:**
     - `PackageReference Include="MessageFormat" Version="[8.0.0]"` (versión exacta entre corchetes); anotar en el registro de terceros que el `.nupkg` no lleva licencia y que la MIT sale del `LICENSE` del repositorio en el commit `dae6f0b`.
     - Una instancia de `MessageFormatter(useCache: true)` y cultura explícita en cada llamada (`FormatMessage(pattern, args, culture)`); nunca el estático `MessageFormatter.Format` (bloqueo global) ni cultura `null`. La cultura se construye con `new CultureInfo(<bcp47>, useUserOverride: false)` y un `NumberFormat` clonado de la invariante con los separadores de `language.po`; `pt_BR` se convierte a `pt-BR` antes.
     - La caché guarda por texto de patrón (también cada rama) sin límite: los patrones vienen siempre del catálogo; nunca se construye un patrón con valores dentro.
     - Diseño probado del validador: `new PatternParser().Parse(new StringBuilder(msgstr))` en cada nivel; las ramas de `plural`/`select` con una clase que herede de `BaseFormatter` y llame a `ParseArguments` (`protected internal`); comprobación propia de `#` (llaves a profundidad 0 y apóstrofos como en `ReplaceNumberLiterals`), de nombres (`[a-z0-9_]+`), de claves de plural (categoría CLDR o `=` + entero) y de `other`. Los errores de la librería en ramas anidadas traen línea y columna 0: el validador añade archivo, línea y clave.
     - Al componer, capturar `VariableNotFoundException`, `MessageFormatterException`, `FormatterNotFoundException`, `UnsupportedFormatStyleException` **y** `FormatException` (valor de tipo equivocado en `plural`) para pintar `[[clave]]` y anotar el diagnóstico (D9). La jerarquía de excepciones no se comprobó: un test debe fijarla.
     - Tests que deja el spike: las categorías por idioma (incluido `es` `many`), la salida idéntica con `CurrentCulture`/`CurrentUICulture` cambiadas y los patrones inválidos.
  6. En «Librería ICU para .NET», «Sin verificar» pasa a «Comprobado por ejecución» salvo la jerarquía de excepciones. Siguen sin medir: el uso desde varios hilos (D6 compone en el hilo de presentación) y el coste de `PropagateNotification` con una interfaz grande.

- **2026-12-06 (admin, tercera nota; decisión del usuario «Las notas a ADR aprobados»; resultado de `revision-arquitectura-2026-12-06.md`, M1 y M2; sin tocar el texto ni las notas anteriores).**
  1. **Aprobado el 2026-12-06.** Las menciones a «sigue en borrador» del cuerpo («Fecha de la decisión», «Dependencias» sobre ADR-0026) quedan sin efecto: ADR-0026 también está aprobado.
  2. **N12 cerrada.** La entrada «N12, abierta» de «Especificación que falta» y el encabezado «Abierta» de «Preguntas abiertas» quedan sin efecto: N12 se cerró el 2026-12-06 (S10) con «concuerda por su sexo». La especificación `interfaz/idioma-y-textos` ya no tiene esa pregunta pendiente.
  3. **Excepción de PO.** Los PO de `data/locale/` no se validan con JSON Schema sino por código (D9, N10); la excepción queda anotada en `.claude/rules/data.md` y en el manifiesto de control.
  4. **Roce con ADR-0026 (M-6).** La marca `[[clave]]` (D3) se planteó como un literal no ASCII en `src/Presentation`, que el test de restos de ADR-0026 rechazaría. **Cerrada (2026-12-20, admin):** la marca implementada es `[[clave]]`, solo ASCII; no hace falta escape ni excepción en el test (la marca `⟦clave⟧` de la redacción original se sustituyó por `[[clave]]` el 2026-12-11).

- **2026-12-08 (admin, cuarta nota; decisiones del usuario al cerrar textos-traducibles 023 y 024; precisa D9, sin tocar el texto ni las notas anteriores).**
  1. **Inglés de un mod que pierde un hueco.** La reescritura `en` de un mod que pierde un hueco del inglés del juego base (p. ej. `{resource}`) se descarta: el inglés del juego base manda como referencia, no el ya fundido con los mods. Las traducciones sí pueden omitir huecos (D9, punto 3). `LocaleMerger` conserva las entradas sustituidas para poder usar el «texto anterior» (textos-traducibles 023; TD-135 y TD-200).
  2. **Metadatos de idioma de un mod.** Los metadatos de `language.po` (géneros, categorías de plural, separadores, respaldo y demás) erróneos o incompatibles se descartan, quedan los del juego base, se anota en el informe del mod y el juego base siempre arranca (textos-traducibles 024; TD-216):
     - En un idioma del juego, un mod solo puede **añadir** géneros o categorías de plural: no puede quitarlos ni dar géneros a un idioma que no los tiene.
     - Un respaldo erróneo (vacío, no instalado o en ciclo) devuelve el que declara el juego base.
     - Con varios mods, un valor erróneo deja el último válido anterior (de otro mod o del juego).
     - Si los separadores en vigor quedan iguales entre sí, los de todos los mods de ese par vuelven a los del juego base.
     - Un idioma que solo traen mods y tiene metadatos erróneos sin valor válido anterior queda inutilizable; los demás idiomas y mods no se ven afectados.
