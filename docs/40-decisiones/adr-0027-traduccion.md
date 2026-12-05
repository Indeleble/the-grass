---
titulo: ADR-0027 — Textos traducibles
sistema: transversal
estado: borrador
fecha: 2026-12-05
relacionados: [production/informes/decisiones-2026-12-05.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/40-decisiones/adr-0022-avisos.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md]
sustituye: nada
---

# ADR-0027 — Textos traducibles

## Resumen
El juego debe poder traducirse a varios idiomas, con inglés como referencia y respaldo y español desde el principio, sin que la simulación maneje un solo texto. Este ADR compara dónde viven y en qué formato se escriben los textos (CSV de Godot, PO de Godot o archivos propios en `data/` con esquema) y cómo se componen, validan y amplían con mods; recomienda archivos propios cargados por `Content` y entregados a Godot, y deja la elección al usuario.

## Fecha de la decisión
Sin decidir. Decidido por el usuario el 2026-12-05 (I3): inglés como texto de referencia y respaldo, más español. Lo demás es propuesta.

## Última verificación
2026-12-05. API de Godot 4.7 contrastada con Context7 (`/godotengine/godot-docs/4.7`): ver «Compatibilidad con el motor».

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| Decisión I3 del usuario (2026-12-05) | El juego nace con inglés como referencia y respaldo, más español; debe poder traducirse a varios idiomas | Claves de texto, un archivo por idioma, respaldo por clave hasta `en` |
| TR-avisos-007 | Plantillas de texto traducibles con parámetros (números, nombres, identificadores); lo mismo para motivos y actividades de trabajo, necesidades y trazado | Plantillas con parámetros con nombre; la simulación entrega tipo y parámetros |
| TR-datos-007 | Datos de presentación con el mismo formato y validador | En la alternativa recomendada, los textos son datos de presentación de `data/` |
| TR-panel-003 | Esquema de secciones, columnas, filtros y textos del panel | Los textos del panel son claves |
| TR-mods-001, TR-mods-007 | Mods de datos; opciones, acciones y teclas de mods con IDs estables | Un mod trae textos e idiomas con el mismo mecanismo de capas |
| TR-opciones-001 | Ajustes del jugador fuera de la partida y del hash | El idioma elegido es un ajuste del jugador |
| Premisa CLAUDE.md «Arquitectura» | `Simulation` C# puro; `Game` solo presentación | La simulación no tiene textos; componer es de `Presentation`, pintar de `Game` |

`[PREGUNTA: T9]` No hay TR de traducción general (solo TR-avisos-007). Se propone que la principal añada `TR-idioma-002` a `TR-idioma-005`: textos por clave con respaldo a inglés; idiomas y textos ampliables por mods; validación al arrancar; ningún texto visible literal en código ni escenas.

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono (solo en `Game`) |
| Ensamblado | `Content` (carga y validación), `Presentation` (composición), `Game` (entrega al motor) |
| Capa | Presentación |
| APIs de Godot usadas | `TranslationServer` (`set_locale`, `format_number`, dominios con `get_or_add_domain`), `Translation` (`add_message`, `add_plural_message`), `Object.tr` / `tr_n`, traducción automática de `Control`; importadores CSV y PO |
| Verificación | Context7, Godot 4.7: **comprobado** — `Translation.add_message(src, xlated, context)` y `add_plural_message(src, xlated_messages, context)`; `TranslationServer.set_locale`, `format_number(number, locale)` y dominios de traducción (`get_or_add_domain`, `TranslationDomain.add_translation`); CSV con columnas `?context` (desde 4.6), `?plural` y fila `?pluralrule`, y aviso de que **la traducción automática de `Control` no funciona con contexto**; PO con `msgctxt` y plurales; recomendación de parámetros con nombre (`{name}`) para que el traductor cambie el orden; respaldo al idioma de respaldo del proyecto o a `en` si el idioma pedido no existe. **Sin verificar** — qué devuelve `tr()` para una clave sin traducción en el idioma activo cuando sí existe en el de respaldo; cargar un `.po` o un `.csv` en ejecución desde fuera de `res://` (la carpeta `data/` junto al ejecutable y `user://mods/`); pseudolocalización; cómo se nombran en C# (`TranslationServer.SetLocale`, `Tr`, `TrN`); datos de cultura de .NET (`CultureInfo`) en el juego exportado |
| Qué probar antes de dar por buena la decisión | (1) Un `Translation` creado en código con `add_message` traduce un `Label` cuya propiedad `text` es una clave, y se actualiza al cambiar de idioma. (2) Lo mismo en el juego exportado. (3) Tipografía con los glifos de `es` |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0007 (cargador, esquema, capas), ADR-0011 (`Presentation` sin Godot), ADR-0021 (carpeta y capas de mods), ADR-0022 (avisos: tipo y parámetros), todos aprobados; ADR-0026 (claves en inglés), en borrador. Sin DESCONOCIDO |
| Permite | Historias de interfaz con texto; texto de avisos (TR-avisos-007); panel del colono |
| Bloquea | Toda historia que muestre texto al jugador |
| Nota de orden | ADR-0026 debe aprobarse antes. Falta además una especificación de diseño (ver «Especificación que falta») |

## Contexto
### Problema
Hasta ahora no hay ningún texto de jugador en el proyecto (`src/Game` está vacío de interfaz), así que no hay nada que migrar, pero cada historia de interfaz que empiece sin esta decisión escribirá literales. Hay que fijar: qué se traduce; clave o texto literal; dónde viven los archivos del juego y de los mods; el formato; el respaldo; plurales, géneros, números y unidades; quién compone una frase con parámetros; y qué se valida.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `Simulation` y `ModApi` no manejan textos de jugador: publican IDs, tipos y parámetros tipados (ADR-0022 D1: «la simulación entrega tipo y parámetros; `Presentation` compone»).
- `Presentation` no referencia Godot (ADR-0011) y se prueba sin motor.
- Los datos se leen de la carpeta `data/` junto al ejecutable (ADR-0007, pregunta 7) y los mods de `user://mods/<id>/data/` con las mismas rutas (ADR-0021 D4): fuera de `res://`, donde los importadores del editor no actúan.
- El idioma no puede cambiar la simulación: ni el hash de estado, ni el de datos, ni el guardado.
- Los errores técnicos no se traducen (ADR-0026 R8).

### Spike
Sin spike. Si el usuario elige una alternativa que dependa de lo «sin verificar» (B o A), hace falta una prueba corta en el motor antes de aprobar; para la recomendada (C) basta la comprobación (1) y (2) de la tabla, que puede ser la primera historia.

## Decisión
`[PREGUNTA: T1]` El usuario no ha elegido formato. Lo que sigue es común a las tres alternativas (D1–D8, propuesto) y la alternativa recomendada es la C.

### D1. Qué se traduce y qué no
| Se traduce | No se traduce |
|---|---|
| Interfaz: menús, paneles, botones, descripciones emergentes, nombres de acciones y teclas | Errores de carga de datos y de mods, excepciones, registros de diagnóstico (ADR-0026 R8) |
| Nombre y descripción de cada entrada de contenido (recursos, edificios, cultivos, tipos de aviso, capas…) | IDs, claves de `data/`, salida de SimCli |
| Avisos, motivos y actividades: plantillas con parámetros (TR-avisos-007) | Nombres que escribe el jugador (partida, colonos renombrados) |
| Estados del gestor de mods («Con error», «Incompatible») | Símbolos de unidad SI (`m`, `kg`, `L`) |
| Nombres de estación, formato de fecha y hora del mundo | |

`[PREGUNTA: T6]` Los nombres propios de colonos que genera el juego: de listas por idioma (cambian al cambiar de idioma) o de una lista única de contenido, igual en todos los idiomas (recomendada: el nombre es un dato de la partida y sale de una tirada con propósito; no puede depender del idioma del jugador).

### D2. Claves, no texto literal
- Todo texto visible se pide por **clave**; nunca se escribe en código, escenas ni datos de simulación.
- Forma: segmentos ASCII en minúsculas separados por punto. Tres familias:
  - Contenido, **derivadas del ID**: `<table>.<id>.name`, `<table>.<id>.description` (`resources.firewood.name`). No se escriben en la tabla: existen por convención y la validación las exige.
  - Avisos y motivos: `alerts.<type>.title`, `alerts.<type>.body`, `reasons.<system>.<reason>`.
  - Interfaz: `ui.<screen>.<element>` (`ui.main_menu.new_game`).
- La alternativa «el texto inglés es la clave» (estilo gettext) se descarta en las tres opciones: un retoque del inglés rompería todas las traducciones, y dos textos iguales con sentido distinto necesitan contexto, que en Godot desactiva la traducción automática de los controles (comprobado).

### D3. Idiomas, respaldo y elección
- Código de idioma: el de Godot (`en`, `es`; con región solo si hace falta, `pt_BR`).
- **Respaldo por clave:** idioma activo → idioma de respaldo que declare ese idioma (opcional, p. ej. `es_MX` → `es`) → `en`. `en` debe estar completo.
- **Clave que falta también en `en`:** se muestra la propia clave entre marcas (`⟦ui.x.y⟧`) y se anota un diagnóstico; nunca un texto vacío ni una excepción.
- El idioma es un **ajuste del jugador** (TR-opciones-001): fuera de la partida, del guardado y de los hashes. Por defecto, el del sistema si existe; si no, `en`.
- `[PREGUNTA: T7]` Cambio de idioma sin reiniciar (recomendada: sí; `Presentation` recompone sus modelos de vista y Godot retraduce los controles) o solo al arrancar.

### D4. Plantillas, plurales, géneros, números y unidades
- **Parámetros con nombre** (`{count}`, `{settler}`, `{resource}`), nunca posicionales: el traductor cambia el orden (recomendación de la documentación de Godot, comprobada).
- **Tipos de parámetro:** texto del jugador, número, cantidad con unidad, y **referencia a contenido** (un ID, que se resuelve a su nombre en el idioma activo al componer). La simulación entrega IDs y números; nunca un nombre ya traducido.
- **Plurales:** una clave puede tener formas por categoría CLDR (`one`, `other`; otros idiomas, `few`, `many`…), elegidas por un parámetro numérico. Cada idioma declara su regla. `en` y `es` solo necesitan `one` y `other`.
- **Géneros:** `[PREGUNTA: T4]` (a) recomendada para el MVP: las plantillas se redactan sin concordancia con el parámetro («Falta: leña», no «No queda leña suficiente… almacenada»), y el formato reserva la selección por atributo (`select`) sin implementarla; (b) desde el principio: cada nombre de contenido declara atributos gramaticales por idioma (`gender: "f"`) y la plantilla elige forma según el atributo del parámetro, y según el sexo del colono cuando el parámetro es un colono.
- **Números:** separador decimal y de miles, y número de decimales por tipo de cantidad, los declara cada idioma en sus metadatos; el formateo lo hace `Presentation` con esas reglas, no con la cultura de la máquina (así una captura sale igual en cualquier equipo). `TranslationServer.format_number` existe en 4.7, pero vive en `Game` y no serviría a los tests de `Presentation`.
- **Unidades:** símbolos SI sin traducir; el espacio entre número y unidad y el nombre de unidades no SI («piezas», «días») son claves con plural. Sistema de medida: solo métrico (el juego simula en SI); sin unidades imperiales. `[PREGUNTA: T8]` confirmar.
- **Fecha y hora del mundo:** plantillas con parámetros (`{day}`, `{season}`, `{year}`), no formatos de fecha del sistema.

### D5. Reparto por capas
| Capa | Qué hace | Qué no hace |
|---|---|---|
| `Simulation`, `ModApi` | Publica IDs de contenido, tipos de aviso o motivo y parámetros tipados | Ningún texto de jugador, ninguna clave, ningún idioma |
| `Content` | (Alternativa C) lee y valida los archivos de idioma del juego y de los mods y entrega un catálogo inmutable por idioma | No compone frases |
| `Presentation` | `ITextCatalog`: resuelve clave + parámetros → texto, con respaldo, plural y formato de números; compone los modelos de vista (texto de avisos, panel) | No conoce Godot |
| `Game` | Fija el idioma, vuelca el catálogo en `TranslationServer` para que los controles con una clave en `text` se traduzcan solos, y pinta lo que `Presentation` compone | No compone frases con parámetros ni contiene literales |

Dos caminos para un texto, una sola fuente (el catálogo): **estático** (una clave en una escena, la traduce Godot) y **compuesto** (plantilla con parámetros, la compone `Presentation`).

### D6. Mods
- Un mod trae textos en las mismas rutas que el juego dentro de su `data/` (ADR-0021 D4), y se componen como las demás capas: gana el último en el orden efectivo.
- Un mod puede: dar los textos de su contenido; corregir o cambiar textos del juego; **añadir un idioma** entero (una carpeta nueva con sus metadatos); traducir a otro mod (dependiendo de él).
- Las claves de contenido de un mod salen de sus IDs, igual que las del juego; no hay espacio de nombres aparte.
- El manifiesto lleva `name` y `description` literales (en el idioma que quiera el autor; se muestran tal cual) y el mod puede traducirlos con las claves `mods.<id>.name` y `mods.<id>.description`.
- Mods de código: `ModApi` no ofrece API de texto en el MVP; publican avisos con tipo y parámetros como cualquier sistema. `[PREGUNTA: T10]` Si un mod de código necesita componer texto propio, se estudia con la segunda tanda de `ModApi`.
- Contenido de un mod sin nombre en `en`: no bloquea el mod; se ve la marca `⟦…⟧` y el gestor lo lista como diagnóstico.

### D7. Validación al arrancar y tests
Al arrancar (errores con archivo, línea y clave, en inglés):
1. Forma de cada clave y de cada archivo (esquema, en C).
2. `en` completo para el juego base: toda entrada de contenido tiene `name`; toda clave que cite un dato de presentación existe.
3. Los parámetros de cada traducción son un subconjunto de los de `en`; las formas de plural cubren las categorías del idioma.
4. Claves que ningún idioma de referencia tiene (huérfanas): diagnóstico, no error.

Tests (sin Godot salvo el 5):
1. **Cobertura:** `en` y `es` del juego base tienen todas las claves exigibles; falla listando las que faltan.
2. **Parámetros y plurales** coherentes entre idiomas.
3. **Sin literales en escenas:** se leen los `.tscn` como texto; toda propiedad `text`, `tooltip_text`, `placeholder_text` o `title` no vacía debe ser una clave que exista en `en`.
4. **Sin literales en código:** un test recorre `src/Game` y `src/Presentation` y falla con asignaciones de literales a propiedades de texto o con llamadas al catálogo cuya clave no sea una constante conocida. Excepción anotada: textos de depuración.
5. **Pseudoidioma** generado (texto alargado y con marcas) para revisar a ojo, con captura, que nada se corta ni queda sin traducir.
6. **Composición:** tests de `ITextCatalog` con respaldo, plural, parámetro que falta y referencia a contenido.

### D8. Hash, guardado y rendimiento
Los textos no entran en el hash de datos ni en el guardado. El guardado no contiene textos traducidos: avisos e historial guardan tipo y parámetros y se recomponen en el idioma actual.

### Diagrama
```
data/…/locale/<lang>/*  ─┐
mods: data/…/locale/…   ─┤→ Content (lee, valida, compone capas) → catálogo por idioma
                         │
Simulation ── tipo + parámetros ──→ Presentation: ITextCatalog (respaldo, plural, números) ──→ modelos de vista
                                          │
                                          └→ Game: vuelca en TranslationServer (claves de escenas) y pinta
```

### Interfaces
Internas; nada en `ModApi`. Orientativas hasta que se elija alternativa:
```csharp
// Presentation
public interface ITextCatalog
{
    string Language { get; }
    string Text(TextKey key);                       // static text, with fallback
    string Format(TextKey key, TextArguments arguments); // template with named parameters
}
public readonly record struct TextKey(string Value);
```

### Pautas de implementación
- **Debe** pedirse por clave todo texto que vea el jugador; las claves de contenido se derivan del ID (`<table>.<id>.name`).
- **Debe** estar completo `en`; el respaldo es por clave y termina en `en`.
- **Debe** componer `Presentation` toda frase con parámetros, con parámetros con nombre.
- **Debe** entregar la simulación IDs, tipos y números; los nombres se resuelven al componer.
- **Debe** formatear los números con las reglas del idioma del juego, no con la cultura del sistema.
- **No debe nunca** haber un texto de jugador en `Simulation`, `ModApi`, datos de simulación, guardado ni hashes.
- **No debe nunca** escribirse un literal visible en una escena o en código de `Game` o `Presentation`.
- **No debe nunca** construirse una frase concatenando trozos traducidos.
- **No debe nunca** traducirse un error técnico ni un ID.

## Alternativas consideradas
Lo que se compara es **dónde viven los textos y en qué formato**. D1–D8 valen para las tres.

### Alternativa A: CSV de Godot
- **Descripción.** Un `.csv` por ámbito con una columna por idioma; el editor lo importa a recursos `.translation`.
- **Pros.** Lo más directo en Godot; se edita en una hoja de cálculo; desde 4.6 admite contexto, plurales (`?plural`) y regla de plural (`?pluralrule`), comprobado.
- **Contras.** Todos los idiomas en el mismo archivo: un mod que añade un idioma tendría que traer otro archivo con las mismas claves, y dos personas traduciendo chocan en el mismo archivo. La importación la hace el editor: cargar un CSV en ejecución desde `data/` o `user://mods/` está sin verificar y probablemente exija un lector propio. Sin comentarios para el traductor ni esquema; un error de comillas desplaza columnas. `Presentation` no puede leerlo sin Godot, así que la composición y sus tests se irían a `Game`.
- **Consecuencia.** Barato para la interfaz estática; caro justo en lo que el proyecto exige (mods, validación con línea, tests sin motor).

### Alternativa B: PO (gettext) de Godot
- **Descripción.** Un `.po` por idioma; Godot lo carga como `Translation`.
- **Pros.** Un archivo por idioma; plurales con regla por idioma y contexto (`msgctxt`), comprobado; comentarios para el traductor; herramientas estándar (Poedit, Weblate, Crowdin).
- **Contras.** Las herramientas esperan que `msgid` sea el texto original; con claves, el traductor no ve el inglés salvo que la herramienta cruce dos archivos. Cargar un `.po` en ejecución desde fuera de `res://` está sin verificar. Formato y validación distintos de los de `data/`: dos cargadores, dos estilos de error, y los mods aprenden un segundo formato. `Presentation` necesitaría su propio lector de PO para probarse sin Godot.
- **Consecuencia.** Lo mejor para traductores externos; duplica el mecanismo de datos y deja la validación propia a medias.

### Alternativa C (recomendada): archivos propios en `data/`, con esquema, entregados a Godot
- **Descripción.** Archivos JSONC por idioma, validados por `Content` con el mismo cargador, esquema, capas y errores que el resto de `data/` (ADR-0007, TR-datos-007). `Presentation` compone con el catálogo; `Game` lo vuelca en `TranslationServer` con `Translation.add_message` y `add_plural_message` (comprobadas) para que los controles con clave se traduzcan solos.
  ```
  data/locale/en/locale.jsonc     metadatos: nombre del idioma, respaldo, regla de plural, separadores
  data/locale/en/ui.jsonc         { "ui.main_menu.new_game": "New game", … }
  data/locale/en/resources.jsonc  { "resources.firewood.name": "Firewood", … }
  data/locale/es/…                lo mismo en español
  user://mods/<id>/data/locale/<lang>/…   textos de un mod; una carpeta nueva es un idioma nuevo
  ```
  Una clave con plural es un objeto: `{ "one": "{count} settler", "other": "{count} settlers" }`.
- **Pros.** Un solo mecanismo para datos y textos: mismas capas de mods, mismos errores con archivo y línea, misma validación al arrancar. `Presentation` y sus tests no necesitan Godot. Un idioma es una carpeta: añadirlo no toca nada existente. Los comentarios de JSONC sirven de notas al traductor. La validación de D7 es código nuestro sobre un árbol que ya sabemos leer.
- **Contras.** Código propio: selección de plural por categoría CLDR (trivial para `en` y `es`; una tabla por idioma después), formato de números y plantillas. Los traductores no tienen herramienta estándar de entrada (Weblate y Crowdin leen JSON plano, pero no nuestros objetos de plural sin configurar); se puede añadir más adelante una exportación e importación a PO sin cambiar el juego. Hay que comprobar en el motor que un `Translation` creado en código alimenta la traducción automática (comprobación 1). Las operaciones de capa de ADR-0007 son por entrada con `id`: un archivo de textos es un mapa clave → texto y necesita que la capa de un mod se funda por clave `[PREGUNTA: T5]`.
- **Consecuencia.** Más trabajo inicial (una épica pequeña), menos formatos y toda la validación bajo control.

### Alternativa D: C para escribir y B para traductores
- C como fuente de verdad, con una herramienta que exporta a PO y vuelve a importar. No es una alternativa de arranque: es la ampliación natural de C cuando haya traductores externos. Se anota, no se decide ahora.

### Dónde viven dentro de `data/` (solo en C)
`[PREGUNTA: T2]` (a) recomendada: carpeta central `data/locale/<lang>/`, un archivo por ámbito; el traductor recibe una carpeta y un idioma nuevo es una carpeta nueva. (b) Junto a cada sistema (`data/production/resources/locale/es.jsonc`): los textos van al lado de su contenido, pero un idioma queda repartido en decenas de carpetas.

### Formato de las plantillas (solo en C)
`[PREGUNTA: T3]` (a) recomendada: sintaxis propia mínima (`{name}`, formas de plural como objeto, `select` reservado). (b) ICU MessageFormat con una librería .NET: plurales y géneros resueltos y conocidos por los traductores, a cambio de una dependencia externa nueva en `Presentation` o `Content` (exige permiso y verificar licencia, como JsonSchema.Net) y de una sintaxis difícil de validar con esquema.

## Consecuencias
### Positivas
- Ninguna historia de interfaz escribe literales: nace traducible.
- La simulación, el guardado y los hashes no dependen del idioma.
- Con C, los mods traducen y añaden idiomas sin aprender nada nuevo.

### Negativas (costes aceptados)
- Cada texto nuevo son dos entradas (`en`, `es`) y un test que lo exige.
- Con C, una épica propia antes de la primera pantalla con texto.
- Los textos en inglés los escribe el equipo aunque el diseño esté en español: hace falta guía de estilo y glosario de juego (ver «Especificación que falta»).

## Riesgos
- **Un `Translation` creado en código no alimenta la traducción automática de los controles** → comprobación 1 antes de aprobar; si falla, `Game` asigna el texto desde el catálogo al entrar el nodo en escena (más código, mismo resultado).
- **Idiomas con plurales complejos o escritura de derecha a izquierda** → las categorías CLDR ya caben en el formato; RTL y tipografías quedan fuera del MVP y se anotan en la especificación.
- **Textos que no caben** al traducir (el español es más largo que el inglés) → test de pseudoidioma con captura y reglas de maquetación en la especificación.
- **`CultureInfo` en el juego exportado** (sin verificar) → no se usa: separadores en los metadatos del idioma.
- **Claves huérfanas que se acumulan** → diagnóstico en el test de cobertura.

## Rendimiento
- CPU: resolver una clave es una búsqueda en diccionario; componer, solo cuando cambia un modelo de vista, nunca por paso de simulación.
- Memoria: un catálogo por idioma cargado (activo y `en`).
- Carga: dentro del presupuesto de arranque de ADR-0007 (2 s el juego base, 500 ms por mod); los textos no se validan contra esquemas complejos.
- Guardado: no cambia.

## Determinismo y mods
No afecta al determinismo: ningún texto ni idioma entra en `Simulation`, en el hash de estado, en el hash de datos ni en el guardado; el test de arquitectura puede comprobar que `Simulation` no referencia el catálogo. Mods: D6.

## Migración
No hay textos de jugador en el código. Los mensajes en español de `ErrorMessages` no pasan al catálogo: se traducen a inglés fijo en ADR-0026 (M-1). ADR-0022 ya entrega tipo y parámetros: no cambia.

## Especificación que falta
Antes de programar hace falta una especificación de diseño aprobada, que hoy no existe: **`docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md`** (o una ampliación de `partida/opciones-y-mods`; lo decide el usuario con `/design-system`). Debe fijar:
- Idiomas de salida y cómo elige y cambia el jugador el idioma.
- Qué ve el jugador cuando falta un texto.
- Guía de estilo por idioma: tono, tratamiento (tú/usted), mayúsculas, cómo se nombra a los colonos sin marcar género, puntuación.
- Glosario de juego español ↔ inglés (los nombres que ve el jugador; no es el glosario de identificadores de ADR-0026, aunque deben concordar).
- Formato visible de números, cantidades, unidades, fecha y hora del mundo.
- Reglas de maquetación ante textos más largos y cobertura de glifos de la tipografía.
- Criterios de aceptación (`pruebas.md`) de cobertura y de ausencia de literales.

## Criterios de validación
1. Los tests 1 a 4 y 6 de D7 en verde; un texto literal en una escena o una clave sin `es` hacen fallar la suite.
2. Cambiar de idioma no cambia el hash de estado ni el de datos en una ejecución de SimCli con la misma semilla.
3. Un mod de datos de ejemplo añade un idioma y un recurso con nombre sin tocar archivos del juego.
4. Captura con pseudoidioma sin textos cortados ni sin traducir, revisada por el usuario.
5. Carga de textos dentro del presupuesto de arranque.

## Preguntas abiertas
- **T1.** Formato y lugar de los textos: C, archivos propios en `data/` entregados a Godot (recomendada) / B, PO de Godot / A, CSV de Godot.
- **T2.** (Si C) Ubicación: carpeta central `data/locale/<lang>/` (recomendada) / junto a cada sistema.
- **T3.** (Si C) Plantillas: sintaxis propia mínima (recomendada) / ICU MessageFormat con librería externa.
- **T4.** Géneros gramaticales: plantillas sin concordancia en el MVP, con `select` reservado (recomendada) / atributos gramaticales por nombre desde el principio.
- **T5.** (Si C) Capas de mods sobre textos: fusión por clave, gana el último (recomendada) / las tres operaciones de ADR-0007 con cada texto como entrada con `id`.
- **T6.** Nombres propios de colonos generados: lista única igual en todos los idiomas (recomendada) / listas por idioma.
- **T7.** Cambio de idioma: sin reiniciar (recomendada) / solo al arrancar.
- **T8.** Unidades: solo sistema métrico (recomendada) / opción de unidades imperiales.
- **T9.** Añadir `TR-idioma-002` a `005` al registro TR: sí (recomendada) / apoyarse solo en TR-avisos-007 y la decisión I3.
- **T10.** API de texto para mods de código: fuera del MVP, se estudia con la segunda tanda de `ModApi` (recomendada) / incluirla ya.
- **T11.** Especificación de diseño previa: nueva `interfaz/idioma-y-textos` (recomendada) / ampliar `partida/opciones-y-mods`.
