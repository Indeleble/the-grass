---
titulo: ADR-0025 — Archivos de guardado
sistema: transversal
estado: aprobado
fecha: 2026-12-06
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/manifiesto-de-control.md, docs/20-arquitectura/capas.md, docs/10-sistemas/partida/guardado/especificacion.md, docs/10-sistemas/partida/guardado/pruebas.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, production/stories/guardado-y-carga/historia-009-escritura-en-temporal-y-renombrado.md]
sustituye: nada
origen: sesión en paralelo adr-guardado (sin usuario delante)
---

# ADR-0025 — Archivos de guardado

## Resumen
ADR-0012 D7 decide que un guardado se escribe en un temporal y se renombra, pero no dónde vive el archivo, cómo se llama, qué pasa con los temporales huérfanos ni en qué ensamblado está el código que comparten `Game` y SimCli. Este ADR presenta las alternativas; **el usuario eligió el 2026-12-05 la recomendada en todos los puntos**. Sigue en borrador: falta su revisión y aprobación.

## Fecha de la decisión
2026-12-05 (respuestas del usuario a las preguntas del borrador, rondas segunda, cuarta y quinta). Aprobación pendiente.

## Última verificación
2026-12-05, frente a la especificación `partida/guardado` (reglas 3, 8, 14, 23 y 24; casos 8, 9, 10, 11 y 14), ADR-0012 (D7, interfaces y pautas), ADR-0011 y el manifiesto de control (versión 2026-12-05).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-guardado-007 | Ruta de la carpeta de partidas, nombre de archivo a partir del nombre visible y limpieza de temporales | D1 (carpeta), D2 (nombre), D3 (escritura), D4 (limpieza), D5 (ensamblado) |
| Premisa `CLAUDE.md`, Arquitectura | `src/Simulation` sin Godot; `src/Game` solo presentación | D5: ni rutas ni carpetas en `Simulation` |
| Premisa `CLAUDE.md`, Datos y mods | Los valores técnicos internos pueden ir en el código con comentario | D2 y D3: extensión, sufijo temporal y topes de longitud |

No cubre: la lista, la rotación, los nombres visibles y los diálogos (`partida/guardado`, Presentación); la causa de un fallo para el mensaje (TR-guardado-011); `partida_id` (TR-guardado-009); el contenido del archivo (ADR-0012).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono solo para resolver la carpeta en `Game`; el escritor es .NET 8 sin Godot |
| Ensamblado | `Content` (D5); `Game` y `tools/SimCli` lo usan |
| Capa | Base |
| APIs de Godot usadas | `OS.GetUserDataDir()` o `ProjectSettings.GlobalizePath("user://…")`; ajustes `application/config/use_custom_user_dir` y `custom_user_dir_name` |
| Verificación | Context7 (godot-docs): ubicación de `user://` en Windows, macOS y Linux con y sin carpeta propia, `get_user_data_dir` y los dos ajustes. Context7 (dotnet/runtime): en Unix, `File.Move(…, overwrite: true)` llama a `rename`. **Sin verificar:** los nombres en C# de las llamadas de Godot; `GlobalizePath` en un juego exportado; la implementación de `File.Move(…, overwrite: true)` en Windows y si es atómica ante un corte de luz; `FileStream.Flush(flushToDisk: true)`; el borrado de un archivo abierto por otro proceso; las rutas largas |
| Qué probar antes de dar por buena la decisión | (1) La carpeta resuelta desde el editor y desde el exportado es la misma. (2) En Windows, sustituir un destino existente y uno abierto por otro programa. (3) El coste de volcar a disco 135–460 MB en la parada del modo congelado |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0012 (aprobado: D7, D9 y `Stream` como frontera), ADR-0011 (aprobado: ensamblados), ADR-0007 (aprobado: `Content`), ADR-0021 (aprobado: `user://mods/`, afectada si cambia la carpeta de usuario) |
| Permite | Historia guardado-y-carga 009; el guardado mínimo en el juego |
| Bloquea | `production/stories/guardado-y-carga/historia-009-escritura-en-temporal-y-renombrado.md` |
| Nota de orden | La historia 015 (SimCli) no espera: escribe en la ruta que recibe (decisión del usuario, 2026-12-03) y adopta el escritor después |

## Contexto
### Problema
- La especificación fija el comportamiento: un archivo por guardado en la carpeta de partidas del jugador (regla 3); si un guardado falla, ninguno anterior se daña ni se borra y el juego no borra archivos para hacer sitio (regla 24); si el juego se cierra a la fuerza o se va la luz mientras guarda, queda el anterior intacto y el archivo a medias no aparece en la lista (caso 10; CA-36); con el disco lleno no se borra ningún archivo (CA-32).
- Deja a arquitectura la ruta (regla 3), el nombre del archivo en disco (regla 8) y la limpieza de temporales.
- El nombre visible admite cualquier texto (hasta 128 caracteres según el rango de `nombre_guardado_max_caracteres`), puede repetirse (los automáticos de una partida comparten nombre, regla 14; copias externas, caso 9) y no identifica al archivo.
- El nombre de archivo sí lo ve el jugador cuando la cabecera o los metadatos están dañados (regla 23, caso 14).

### Restricciones (técnicas, de rendimiento, de las premisas)
- ADR-0012 D7: temporal junto al destino y renombrado al terminar. Pautas: `Simulation` recibe un `Stream`; las rutas y carpetas son de `Game` y de SimCli.
- ADR-0012 D9: un guardado a la vez; en segundo plano, el flujo se escribe después de volver de `RequestSave`, así que el escritor no puede limitarse a una función que escribe y termina en la misma llamada.
- Manifiesto: `Game` «pone rutas y archivos del guardado y entrega un `Stream`». `Content` puede referenciar `Simulation`, `ModApi` y JsonSchema.Net; SimCli, `Simulation`, `Content` y `Presentation` (solo para la semilla).
- `CLAUDE.md`: carpeta o proyecto nuevos se preguntan.

### Spike
Sin spike: no hay una cifra que elija entre las alternativas. El coste del volcado a disco se mide en la historia 015 o en la 009 («Criterios de validación»).

## Decisión
Las opciones descartadas, con sus consecuencias, están en «Alternativas consideradas». La marca de cada punto recoge lo que el usuario respondió; el detalle de debajo (reglas de saneado, topes, pasos, nombres) es la propuesta del ADR y se aprueba con él.

### D1. Carpeta: carpeta de usuario propia, subcarpeta de partidas
[decisión del usuario, 2026-12-05: carpeta de usuario propia, `%APPDATA%\The Grass` (C2)]
[decisión del usuario, 2026-12-05: la subcarpeta se llama `saves` («Cuarta ronda», A2'; sustituye a `partidas` de la «Segunda ronda», A2, por I1: identificadores técnicos en inglés, ADR-0026)]

- `Game` activa la carpeta de usuario propia de Godot (`use_custom_user_dir`, `custom_user_dir_name = "The Grass"`) y guarda en `user://saves/`. En Windows, `%APPDATA%\The Grass\saves\`.
- La ruta se resuelve en `Game` una vez, a ruta absoluta, y se pasa al resto. SimCli no tiene carpeta por defecto: recibe la ruta por parámetro.
- Afecta a todo `user://`, incluidos `user://mods/` (ADR-0021 D4, que no cambia de forma) y el archivo de ajustes. Conviene fijarlo antes de que exista una instalación con datos.
- Plataformas del MVP. [decisión del usuario, 2026-12-05: solo Windows se comprueba]

### D2. Nombre de archivo: nombre visible saneado y contador
[decisión del usuario, 2026-12-05: el nombre visible saneado, con contador si se repite (N1)]
[decisión del usuario, 2026-12-05: extensión `.tgsave`]

- El nombre visible vive en los metadatos; el nombre de archivo solo se deriva de él **al crear** el archivo y no vuelve a leerse como nombre visible.
- Saneado, igual en todos los sistemas operativos (lista propia, no la del sistema anfitrión):
  1. Normalización NFC.
  2. `< > : " / \ | ? *` y los caracteres de control pasan a `_`.
  3. Fuera los espacios de los extremos y los puntos y espacios finales; fuera los puntos iniciales.
  4. Los nombres reservados de Windows (`CON`, `PRN`, `AUX`, `NUL`, `COM1`–`COM9`, `LPT1`–`LPT9`, solos o seguidos de punto) reciben un prefijo `_`.
  5. Recorte a un tope en bytes UTF-8 sin partir un carácter (propuesta: 200 con sufijo y extensión, para dejar sitio al sufijo temporal dentro de 255).
  6. Si queda vacío, `game`. [decisión del usuario, 2026-12-05, «Quinta ronda», A10: `game` (antes `partida`)] Es un nombre de archivo que pone el código, no el jugador, y «partida» es `game` en inglés (ADR-0026).
- **Colisión** (sin distinguir mayúsculas): ` (2)`, ` (3)`… antes de la extensión.
- **Guardar sobre un guardado existente** (guardado actual, «Sustituir», caso 9) reutiliza la ruta de ese archivo; no se deriva de nuevo.
- **Crear un guardado nuevo** nunca pisa un archivo: si el nombre aparece entre la elección y el renombrado, el guardado falla.
- **Guardado actual borrado** (caso 8): se vuelve a crear con el mismo nombre visible, en su ruta anterior si sigue libre.
- La lista, la rotación (F3) y el tipo se leen de los metadatos, nunca del nombre de archivo.
- Extensión `.tgsave`. Extensión, topes y sustitutos son constantes técnicas, en el código y con comentario.

### D3. Escritura: temporal único, volcado a disco y un solo renombrado
[decisión del usuario, 2026-12-05: temporal con volcado a disco y renombrado (E1)]
[decisión del usuario, 2026-12-05: el temporal propio se borra al momento tras un fallo]

1. Se crea la carpeta si falta.
2. Temporal en la misma carpeta que el destino: `<archivo>.tgsave.<token>.tmp`, abierto en modo «crear nuevo» y sin compartir. El token evita chocar con un huérfano o con otra instancia.
3. El coordinador escribe en ese `Stream`.
4. `Commit`: volcar a disco (`Flush(flushToDisk: true)`), cerrar y `File.Move(temporal, destino, overwrite)`; `overwrite` solo cuando se sustituye a propósito.
5. Cualquier salida sin `Commit` correcto cierra y borra **solo su propio temporal** (si no puede, lo deja para D4) y propaga la excepción original sin traducirla (TR-guardado-011 la necesita). El «no se borra ningún archivo» de CA-32 no incluye ese temporal propio.
6. Nunca se borra o se mueve el destino antes del renombrado, ni se borra otro archivo para hacer sitio; no hay reintento automático (el jugador tiene «Reintentar»).

El volcado a disco es lo que sostiene el caso 10 ante un corte de luz: sin él, el renombrado puede llegar al disco antes que los datos y dejar el destino truncado. La durabilidad del propio renombrado queda **sin verificar**.

### D4. Temporales huérfanos: barrido al arrancar el juego
[decisión del usuario, 2026-12-05: los temporales huérfanos se barren al arrancar (L1)]
- Un temporal nunca aparece en la lista: la lista solo toma archivos cuyo nombre **termina** en `.tgsave` (comparación hecha en el código, no solo con el patrón de búsqueda del sistema).
- Al arrancar, `Game` borra en la carpeta de partidas (sin entrar en subcarpetas) los archivos que cumplen el patrón exacto del temporal. Un fallo al borrar uno se ignora.
- SimCli no barre: su carpeta es la que le den.
- Dos instancias a la vez: en el peor caso, el guardado en curso de la otra falla sin dañar nada (comportamiento del borrado de un archivo abierto **sin verificar**).

### D5. Ensamblado: `TheGrass.Content`
[decisión del usuario, 2026-12-05: `Content`, con la carpeta nueva `src/Content/Saves/` (A1)]
El escritor, el patrón de temporales, el barrido y el saneado de nombres van en `Content`, que `Game` y SimCli ya referencian. Es código sin Godot, probado con `dotnet test` (`tests/Simulation.Tests` ya referencia `Content`). `Game` decide la carpeta, cuándo se barre y qué mensaje se enseña. La subcarpeta `src/Content/Saves/` es nueva y queda permitida por esa respuesta; la crea la historia, una vez aprobado el ADR.

### Diagrama
```
 Game ── carpeta (user://saves) ──┐
                                  ├──► Content: SaveFileNames · AtomicFileWrite ──► disco
 SimCli ── ruta por parámetro ────┘                     │ Stream
                                       Simulation: ISaveCoordinator (ADR-0012)
```

### Interfaces
Internas, sin versión; nada es API de `ModApi`. Nombres orientativos.
```csharp
public enum ExistingFilePolicy { Fail, Replace }

public sealed class AtomicFileWrite : IDisposable
{
    public static AtomicFileWrite Begin(string destinationPath, ExistingFilePolicy policy);
    public Stream Stream { get; }
    public void Commit();   // flush to disk, close, rename; throws and leaves the destination untouched
    public void Dispose();  // without a successful Commit, discards its own temporary file
}

public static class SaveFiles
{
    public static string NewFileName(string visibleName, Func<string, bool> isTaken);
    public static bool IsSaveFile(string fileName);
    public static void DeleteOrphanTemporaries(string directory);
}
```

### Pautas de implementación
Obligan cuando el ADR se apruebe.
- **Debe:** todo guardado a disco, del juego o de SimCli, pasar por `AtomicFileWrite`.
- **Debe:** el temporal estar en la carpeta del destino, y volcarse a disco antes de renombrar.
- **Debe:** `Commit` llamarse solo si el coordinador dio el guardado por correcto.
- **Debe:** la lista tomar solo los archivos que `IsSaveFile` acepta.
- **Debe:** el saneado dar el mismo nombre en todos los sistemas operativos.
- **No debe nunca:** haber rutas, carpetas o nombres de archivo en `Simulation`.
- **No debe nunca:** borrarse o moverse el destino antes del renombrado, ni borrarse un guardado para hacer sitio.
- **No debe nunca:** el barrido borrar algo que no cumpla el patrón exacto del temporal, ni entrar en subcarpetas.
- **No debe nunca:** identificarse un guardado, su tipo o su partida por el nombre de archivo.

## Alternativas consideradas

### Carpeta (D1)
| Opción | Consecuencias |
|---|---|
| C1. `user://saves/` sin tocar ajustes | Nada que configurar. En Windows queda en `%APPDATA%\Godot\app_userdata\The Grass\`, difícil de encontrar y mezclado con otros proyectos de Godot; depende de `config/name`: renombrar el proyecto deja atrás las partidas |
| **C2. Carpeta de usuario propia + `saves/` (elegida)** | `%APPDATA%\The Grass\saves\`, estable aunque cambie `config/name`. Cambia `project.godot` y mueve todo `user://`; hacerlo tarde exige migrar |
| C3. Documentos del jugador | Visible y fácil de copiar. Fuera de `user://`, separada de mods y ajustes; carpetas sincronizadas en la nube pueden bloquear el renombrado o pesar mucho (135–460 MB por guardado en el MVP); API de Godot sin verificar |
| C4. Junto al ejecutable (como `data/`) | Instalación portátil. Falla si la carpeta de instalación no permite escribir y una reinstalación puede llevarse las partidas |

### Nombre de archivo (D2)
| Opción | Consecuencias |
|---|---|
| **N1. Nombre visible saneado + contador (elegida)** | Legible al copiar y en «Archivo dañado». Pide reglas de saneado y colisión; el nombre lleva caracteres no ASCII (tildes, «—») |
| N2. Nombre saneado solo ASCII + sufijo aleatorio | Sin problemas de normalización ni casi de colisiones. Nombres feos; en alfabetos no latinos queda casi vacío |
| N3. Nombre opaco (fecha real o identificador), sin derivarlo del visible | Mucho más simple y sin saneado. No cumple el enunciado de TR-guardado-007 (habría que cambiarlo) y «Archivo dañado» no dice qué partida era |

### Escritura (D3)
| Opción | Consecuencias |
|---|---|
| **E1. Temporal + volcado + `File.Move` con sustitución (elegida)** | Una sola llamada para crear y para sustituir. El volcado alarga la parada del modo congelado (sin medir) |
| E2. Igual, sin volcado a disco | Más rápido. Protege de un cierre del juego, no de un corte de luz: el caso 10 queda sin garantía |
| E3. `File.Replace` con copia de seguridad | Deja la versión anterior como respaldo. Exige que el destino exista (dos caminos), ocupa el doble y la copia necesita sus propias reglas de lista y limpieza, que la especificación no tiene |
| E4. Borrar el destino y renombrar | Descartada: deja un momento sin guardado (contradice la regla 24) |

### Limpieza (D4)
| Opción | Consecuencias |
|---|---|
| **L1. Barrido al arrancar (elegida)** | Los huérfanos duran como mucho hasta el siguiente arranque. Borra sin preguntar archivos que el juego creó |
| L2. Barrido antes de cada guardado | Libera sitio justo antes de escribir; más fácil de confundir con «borrar para hacer sitio» (regla 24) y toca disco en cada guardado |
| L3. No limpiar | Nunca borra nada. Cada corte deja cientos de MB invisibles que el jugador no ve ni puede borrar desde el juego |
| L4. Barrer solo huérfanos con cierta antigüedad | Más prudente con dos instancias; depende del reloj, añade un umbral y retrasa la limpieza |

### Ensamblado (D5)
| Opción | Consecuencias |
|---|---|
| **A1. `TheGrass.Content` (elegida)** | Sin proyecto nuevo ni referencias nuevas; ya lee disco. Amplía su papel de «datos y cargador de mods» (hay que anotarlo en `capas.md` y el manifiesto) y arrastra JsonSchema.Net, que sus dos usuarios ya tienen |
| A2. Proyecto nuevo `TheGrass.Storage` (`src/Storage`), solo BCL | Responsabilidad limpia. Un `.csproj`, filas nuevas en la tabla de referencias y el test de arquitectura, para muy poco código |
| A3. `TheGrass.Presentation` | Ya existe y se prueba sin motor. SimCli solo puede usarlo para la semilla (habría que ampliar la excepción) y ADR-0011 deja la lectura y escritura de archivos de ajustes en `Game` |
| A4. Duplicado en `Game` y SimCli (o fuente enlazada) | Sin tocar la tabla de referencias. Duplica código; el de `Game` no se prueba sin motor |
| A5. `Simulation` | Descartada: rutas prohibidas (ADR-0012) |

## Consecuencias
### Positivas
- Un solo camino de escritura para el juego y SimCli, probado sin motor.
- CA-36 y la parte de archivo de CA-32 se comprueban en `dotnet test`.
- El nombre de archivo no es identidad: renombrar o copiar archivos fuera del juego no rompe lista ni rotación.

### Negativas (costes aceptados)
- `Content` gana una responsabilidad de archivos.
- Sobrescribir necesita, mientras dura, sitio para el guardado viejo y el nuevo.
- El volcado a disco puede alargar la parada visible.
- El nombre de archivo puede dejar de corresponder al nombre visible (copias o renombrados externos).

## Riesgos
- Antivirus o sincronización bloquean el renombrado → el guardado falla sin dañar el anterior; «Reintentar» (regla 24).
- El renombrado no es durable o atómico ante un corte de luz en algún sistema de archivos → la verificación de ADR-0012 (D7) detecta el daño al cargar; queda sin verificar.
- Carpeta en un sistema de archivos que no distingue mayúsculas → la colisión se compara sin distinguirlas en todos.
- El barrido borra por error un archivo ajeno → patrón exacto, solo en la carpeta de partidas, con test.

## Rendimiento
- CPU por paso: ninguno fuera de un guardado.
- Guardado: el volcado a disco entra en la parada del modo congelado (~0,5 s a 4 km aceptada sin medir el archivo sin comprimir); **sin medir**.
- Disco: temporal del tamaño de un guardado mientras se escribe.

## Determinismo y mods
No afecta: nada de esto entra en `Simulation`, en su azar ni en el hash; el token del temporal no se escribe dentro del archivo. Los mods no acceden a estos tipos. D1 mueve la ubicación real de `user://mods/`.

## Migración
No hay guardado a disco en `src/`. La historia 015, si se hace antes, cambia después su escritura directa por `AtomicFileWrite`. Con C2 no hay datos de jugadores que mover; sí, a mano, los ajustes o mods de desarrollo que ya estuvieran en la carpeta antigua.

## Criterios de validación
1. **CA-36:** con un guardado válido, una escritura abandonada a mitad (incluido un temporal huérfano puesto por el test) deja cargable el anterior; la lista no toma el temporal y el barrido lo borra.
2. **CA-32 (archivo):** un flujo que lanza «sin espacio» a mitad deja el destino con los mismos bytes y no borra ningún archivo que existiera antes.
3. **Nombres:** tabla de casos del saneado (caracteres prohibidos, reservados, vacío, 128 caracteres multibyte, colisión sin distinguir mayúsculas).
4. **Medida:** tiempo del volcado con un archivo de 135 y de 460 MB.
5. **Manual en Windows:** matar el proceso mientras guarda y volver a arrancar. Es la única plataforma que se comprueba en el MVP (D1).

## Revisión antes de escribir
Sin subagentes (instrucción de la sesión); revisión propia.
- **Godot y C#:** el motor solo resuelve la carpeta; el resto es BCL. APIs sin verificar, en la tabla de compatibilidad. No se ha probado nada.
- **Coherencia:** no contradice ADR-0012 ni ADR-0011. A1 amplía el papel descrito de `Content` sin cambiar referencias. TR-guardado-007 quedaría cubierto entero al aprobar. Veredicto: NOT ASSESSED como aprobación (autorrevisión).
- **Sincronía con las especificaciones:** «carpeta de partidas», «nombre visible», «guardado actual» y las reglas citadas se usan sin renombrar; `AtomicFileWrite` y `SaveFiles` son nombres nuevos.

## Recomendación
C2 con `saves`, N1 con `.tgsave`, E1 borrando al momento el temporal propio, L1, A1 y solo Windows comprobado en el MVP.

## Decisión del usuario
Respondidas las nueve preguntas el 2026-12-05, todas con la opción recomendada (`production/informes/decisiones-2026-12-05.md`, «Segunda ronda», A1 a A9). Después, el mismo día, la subcarpeta (A2) pasó de `partidas` a `saves` («Cuarta ronda», A2') y el nombre de archivo de reserva quedó en `game` («Quinta ronda», A10). Responder no aprueba el ADR: **sigue en borrador** hasta su revisión y aprobación.

## Preguntas abiertas
Ninguna abierta.

Cerradas:
1. D1, carpeta (frente a C1 `user://` por defecto, C3 Documentos y C4 junto al ejecutable). [decisión del usuario, 2026-12-05: C2, carpeta de usuario propia]
2. D1, nombre de la subcarpeta (frente a `partidas`, elegida primero). [decisión del usuario, 2026-12-05, «Cuarta ronda»: `saves`]
3. D2, nombre de archivo (frente a N2 ASCII + sufijo aleatorio y N3 opaco). [decisión del usuario, 2026-12-05: N1, visible saneado + contador]
4. D2, extensión (frente a `.grass` y `.sav`). [decisión del usuario, 2026-12-05: `.tgsave`]
5. D3, escritura (frente a E2 sin volcado y E3 `File.Replace` con respaldo). [decisión del usuario, 2026-12-05: E1, con volcado a disco]
6. D3, CA-32 y el temporal propio tras un fallo (frente a dejarlo para el barrido). [decisión del usuario, 2026-12-05: se borra al momento]
7. D4, limpieza (frente a L2 antes de guardar, L3 nunca y L4 por antigüedad). [decisión del usuario, 2026-12-05: L1, al arrancar]
8. D5, ensamblado (frente a A2 `TheGrass.Storage`, A3 `Presentation` y A4 duplicado). [decisión del usuario, 2026-12-05: A1, `Content`, con `src/Content/Saves/`]
9. Plataformas del MVP (frente a comprobar Windows, Linux y macOS). [decisión del usuario, 2026-12-05: solo Windows se comprueba]
10. D2, nombre de archivo cuando el saneado queda vacío (frente a `save` y a mantener `partida`). [decisión del usuario, 2026-12-05, «Quinta ronda», A10: `game`]

## Notas posteriores
- **2026-12-06 (admin, decisión del usuario «Las notas a ADR aprobados»; resultado de `revision-arquitectura-2026-12-06.md`, M1 y M3; sin tocar el texto anterior).**
  1. **Aprobado el 2026-12-06.** Las menciones a borrador del cuerpo («Sigue en borrador», «Aprobación pendiente», «Fecha de la decisión», «Decisión del usuario» y las pautas que «obligan cuando el ADR se apruebe») quedan sin efecto: el ADR está aprobado y sus pautas obligan.
  2. **Pendiente de las historias.** `src/Game/project.godot` aún no activa `use_custom_user_dir`; lo hace la historia correspondiente, y conviene antes de que exista una instalación con datos. La ruta de la carpeta de datos del jugador sigue sin verificarse en el exportado.
  3. **TR-opciones-002** sigue `parcial`: D1 fija la carpeta del usuario pero no el nombre del archivo de ajustes.
  4. **Efecto en ADR-0021:** `user://mods/` y la caché de huellas pasan físicamente a `%APPDATA%\The Grass\` (nota en ADR-0021).
