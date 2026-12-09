---
titulo: ADR-0021 — TheGrass.ModApi, carga y aislamiento de mods
sistema: transversal
estado: aprobado
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/mods.md, docs/20-arquitectura/datos.md, docs/20-arquitectura/capas.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/manifiesto-de-control.md, docs/30-investigacion/spike-mods.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0022-avisos.md]
sustituye: nada
origen: sesión en paralelo adr-mods (sin usuario delante); el usuario confirmó todas las recomendadas el 2026-12-03
---

# ADR-0021 — TheGrass.ModApi, carga y aislamiento de mods

## Resumen
Fija cómo se cargan, se ordenan, se aíslan y se guardan los mods de datos, de recursos y de código, y qué es `TheGrass.ModApi`. Recomendada: los tipos numéricos exactos viven en `ModApi` y `Simulation` los usa desde ahí; un **anfitrión** dentro de `Simulation` llama a los mods en la fase 4 con comandos retenidos y un **presupuesto de operaciones** determinista; un **cargador** sin Godot en `Content` descubre, valida y carga cada mod en un `AssemblyLoadContext` coleccionable que solo comparte `ModApi`; `Game` monta los `.pck` con `replace_files = false`. En el MVP solo existen la frontera y el anfitrión mínimo; el cargador llega con el gestor en el vertical slice.

**Decidido por el usuario el 2026-12-03:** D1 a D13 con las recomendadas (preguntas 1–20 de «Preguntas abiertas», todas cerradas).

## Fecha de la decisión
2026-12-03 (decisión del usuario).

## Última verificación
2026-12-03, frente al spike SP-10 (`docs/30-investigacion/spike-mods.md`, entero), `mods.md` (entero), `partida/opciones-y-mods` (reglas 14 a 23, F1, F2 y «Pendiente de arquitectura»), y por secciones los ADR aprobados 0002, 0003, 0004, 0005, 0007, 0010, 0011, 0012 y 0022, `capas.md`, `datos.md`, `vision-general.md` y el manifiesto de control. Las APIs de Godot y de .NET que cita son las que midió SP-10 en Godot 4.7.2 mono; lo que no midió está marcado «sin verificar».

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| Premisa `CLAUDE.md`, «Datos y mods» | Mods de datos, recursos y código; los de código solo referencian `ModApi`; un mod envía comandos; el guardado registra mods y versiones | D1 a D10 |
| TR-mods-001 | Tres niveles de mod, cargados y versionados por `ModApi` | D2 (reparto), D4 (manifiesto), D6 (versión) |
| TR-mods-002 | Solo `ModApi`; comandos, no estado | D1, D3 (inspección de referencias), D7 (fachada de comandos) |
| TR-mods-003 | Manifiesto, descubrimiento, orden F2, ensamblado antes que su `.pck` | D4, D5 |
| TR-mods-004 | Versionado semántico y compatibilidad (F1) | D6 |
| TR-mods-005 | Aislamiento: excepción o exceso → aviso y comandos descartados; límites; reintento | D8 |
| TR-mods-006 | Azar derivado de la semilla y gancho de guardado | D7 (azar), D9 (gancho) |
| TR-mods-007 | Opciones, acciones y teclas de mods con IDs estables | D7 (por datos; la ruta de la acción hasta el mod, aplazada) |
| TR-mods-008 | Puntos de extensión de las especificaciones | D7 (tabla: por datos, por código en la primera versión, aplazados) |
| TR-obras-003, TR-edif-008 | Emisor de tramos; colocar y demoler; declarar tipos | D7 (fachadas de comandos y anuncio de tramo terminado; tipos por datos) |
| TR-avisos-005 | Tipos de aviso de mods y emisión por `ModApi` | D7 (`IModAlerts`), D8 (`fallo_de_mod` determinista) |
| TR-capas-004, TR-panel-003 | Capas y columnas publicadas por mods | D7 (por datos en la primera versión; publicador de código aplazado) |
| TR-cult-003, TR-proc-005, TR-ocio-007 | Cultivos, tipos de proceso y actividades por mods de código | D7 (solo por datos; sin comportamiento de mod dentro de esos sistemas) |
| TR-mapa-006 | Sustratos y rasgos del valle por datos; operaciones de mod | D7 y D12 (las tres operaciones, con el cargador) |
| TR-opciones-002 | Ruta de la carpeta de mods | D4 (`user://mods/`) |
| TR-tiempo-013 | Suscriptores externos por identificador estable | D5 (qué gobierna el orden de carga y qué no), D7 |
| TR-datos-006 | Capas añadir, sustituir, parchear | D5 (orden efectivo), D12 (`anadir_a`, `quitar_de`) |

No cubre: el gestor de mods como interfaz (`partida/opciones-y-mods`, ux-designer), el formato del archivo de ajustes del jugador, ni los lectores concretos de cada sistema, que entran con la historia de cada sistema según la regla de D7.

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono (solo el montaje de `.pck` y las rutas `user://`); el resto, .NET 8 sin Godot |
| Ensamblado | ModApi (contratos y tipos numéricos), Simulation (anfitrión), Content (cargador sin Godot), Game (`.pck`, rutas, gestor) |
| Capa | Base (frontera, anfitrión) y Presentación (gestor) |
| APIs de Godot usadas | `ProjectSettings.LoadResourcePack(ruta, replaceFiles: false)`; `ProjectSettings.GlobalizePath("user://mods")` |
| APIs de .NET usadas | `AssemblyLoadContext` (coleccionable), `AssemblyDependencyResolver`, `System.Reflection.Metadata` (inspección sin ejecutar) |
| Verificación | SP-10: contexto C carga y se descarga en consola, editor y exportado (M1, M2, M3); `LoadResourcePack` con `true` y `false` (M9); GDScript dentro de un `.pck` se ejecuta (M10). **Sin verificar:** que no exista API para desmontar un `.pck`; leer la tabla de archivos de un `.pck` sin montarlo; `AssemblyDependencyResolver` sin `.deps.json`; qué hacen `project.binary` y las cachés de `.godot/` de un `.pck` de `--export-pack` con `replace_files = false`; Linux y macOS |
| Qué probar antes de dar por buena la decisión | Los cuatro «sin verificar» anteriores, en la historia del cargador (D13). El hash del juego lanzado desde el editor (.NET 10) frente al de SimCli y el exportado (.NET 8), D11 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002, 0003, 0004, 0005, 0007, 0010, 0011, 0012 y 0022 (todos aprobados) |
| Permite | Las historias `numeros-exactos/011`, `azar-determinista/008` y `registro-de-contenido/014`; los huecos «Bloqueado (ADR-0021)» de las épicas bucle-y-hash, comandos, guardado-y-carga, entidades, publicacion-a-la-vista, recursos-y-materiales y estado-de-la-partida |
| Bloquea | Lo anterior, hasta su aprobación. **D1 afecta además a `numeros-exactos/001` a `009`** (cambia el proyecto y el espacio de nombres donde nacen los tipos): conviene decidir D1 antes de empezar esa épica |
| Nota de orden | D1 choca con el campo «Ensamblado» de ADR-0004 y D2 matiza el reparto de ADR-0011 y `capas.md`; ambos se resuelven con una nota posterior en modo admin (ver «Encaje con los ADR aprobados») |

## Contexto
### Problema
1. **Choque 2 del manifiesto.** ADR-0004 y ADR-0005 dicen que `ModApi` da a los mods `DetMath`, `Ratio`, las cantidades y el azar, pero `ModApi` no puede referenciar `Simulation` (ADR-0011), donde hoy están previstos.
2. **Dónde vive qué.** `capas.md` pone el cargador en `Game` y a la vez dice que los mods se ejecutan dentro de la simulación y que los tests sin ventana los cargan; ADR-0022 D9 pone al anfitrión dentro de `Simulation`. SimCli no referencia `Game`.
3. **Carga.** La receta de la documentación de Godot (`Assembly.LoadFile`) falla con un mod que referencia una API compartida (SP-10, M1).
4. **Aislamiento.** Un mod lento no se puede cortar en .NET 8 y un corte por reloj no es determinista (SP-10, M7 y M8); la regla 21 de opciones y mods habla de «tiempo excedido».
5. **Superficie.** Diez especificaciones piden puntos de extensión; hay que decir cuáles son datos, cuáles código y cuáles no entran todavía.
6. **Guardado.** ADR-0012 dejó el gancho sobre `mod:<id>` y la huella de contenido por mod.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `CLAUDE.md`: mods de código solo contra `ModApi`; comandos, no estado; `Simulation` sin Godot; simulación determinista; valores en `data/`; carpetas y ensamblados nuevos, con permiso del usuario.
- **ADR-0002:** los mods son suscriptores de la fase 4, por identificador de mod y anuncio por anuncio; no declaran procesos de las fases 2 y 3 en el MVP; `paso_mundo_s` y `pasos_por_s_max`, de solo lectura en `ModApi`; el estado de un mod entra en el hash.
- **ADR-0003:** misma cola, origen Mod, emisor = ID del mod (nunca el orden de carga); los comandos de una llamada se retienen y solo pasan a la cola si la llamada termina bien (D10); el emisor consulta el resultado durante el paso en que se aplicaron (D5); nunca se registran comandos de mods; un mod nunca recibe un manejador ni una interfaz de escritura.
- **ADR-0004:** sin `float`, `MathF`, trascendentes de `System.Math`, intrínsecos ni `Vector<T>` en `Simulation` y `ModApi`; los mods reciben cantidades, `Ratio`, acumulador, `DetMath` y distribuciones.
- **ADR-0005:** azar por clave sin estado; propósitos de mod `mod:<id>/<nombre>`, con el prefijo puesto por el juego; el mod no recibe la semilla.
- **ADR-0007:** capas base → mods en el orden efectivo de este ADR; `anadir`, `sustituir`, `parchear`; JsonSchema.Net solo en `Content`; 500 ms por mod al arrancar (a confirmar).
- **ADR-0010:** los mods no leen las publicaciones de la vista; un publicador de mod se registraría por su ID.
- **ADR-0011:** `ModApi` no referencia Godot, `Simulation` ni `Presentation`.
- **ADR-0012:** sección `mod:<id>` de bytes opacos con la versión del mod, dentro del hash; cabecera con ID, versión, orden y huella; al cargar mandan el conjunto y el orden del guardado (D12).
- **ADR-0022 D9:** tipos de aviso de mod por datos; emisión en la fase 4 limitada a sus tipos; `fallo_de_mod` lo emite el anfitrión dentro de `Simulation` con clave (mod, día). El registro de avisos entra en el hash: **un `fallo_de_mod` no determinista rompería el hash**.
- **Opciones y mods:** reglas 16 (mods solo editables en el menú principal), 18 (validación al activar), 19 y 20 (guardado y carga), 21 (fallo = aviso informativo y comandos descartados), 23 (confirmación de código), F1 y F2.
- **Decisión 13 de `vision-general.md`:** en el MVP, solo el registro con parches y la frontera de `ModApi`, sin cargador; el gestor, en el vertical slice.

### Spike
`docs/30-investigacion/spike-mods.md` (SP-10), **SUFICIENTE**. Lo que fija:
- Godot no carga el juego en el contexto por defecto, ni en el editor (`PluginLoadContext`) ni en el exportado (`IsolatedComponentLoadContext`). `LoadFile`, `LoadFrom` y un contexto mínimo funcionan en consola y **fallan en Godot** (M1). Solo sirve un contexto por mod cuyo `Load` devuelve el `ModApi` del anfitrión; se descarga en 2 pasadas de GC (M2) y aísla versiones de dependencias (M3).
- Excepción: captura por llamada y comandos retenidos funcionan (M5). `Thread.Abort` no existe; un hilo abandonado sigue vivo (M7). Corte por reloj: recuentos distintos entre pasadas, [7,8,8], [14,20,20], [16,14,9]; por operaciones: [20,20,20] siempre (M8).
- Coste de una llamada: 0,1–0,7 µs un mod trivial; ~0,7 ms 2.000 lecturas (M6).
- `.pck`: `false` conserva lo montado y añade lo nuevo (M9); un `.pck` de `--export-pack` trae `project.binary` y cachés de `.godot/`; un GDScript dentro de un `.pck` se ejecuta al instanciar la escena (M10).
- El juego lanzado desde el editor corre en .NET 10.0.15 y el exportado en .NET 8.0.34.
- Datos: mismo resultado y mismo hash en consola, editor y exportado (M11): ADR-0007 se confirma.

## Decisión
**Decidida por el usuario el 2026-12-03:** D1 a D13 con las recomendadas (preguntas 1–20).

### D1. Los tipos numéricos exactos viven en `ModApi` (choque 2)
- Los tipos que ADR-0004 dice que reciben los mods —envoltorios de cantidad, `Ratio`, `RationalAccumulator`, `DetMath` y `Distributions`— se implementan en el ensamblado `TheGrass.ModApi`, espacio de nombres `TheGrass.ModApi.Numerics`. `Simulation` ya referencia `ModApi` y los usa desde ahí: hay **una sola implementación** y un solo tipo.
- `Apportion`, `StableHash`, `KeyedRandom`, `WorldSeed` y `RollKey` se quedan en `Simulation` (un mod no los necesita).
- El azar no se mueve: `ModApi` define la interfaz `IModRandom` y `Simulation` la implementa sobre `KeyedRandom` (D7).
- Las prohibiciones de ADR-0004 y ADR-0005 ya valen para los dos ensamblados, así que el test de arquitectura no cambia de regla.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — tipos numéricos en ModApi; las historias 001 a 009 de numeros-exactos pasan de src/Simulation/Numerics a src/ModApi/Numerics]`

### D2. Reparto: anfitrión en `Simulation`, cargador en `Content`, `.pck` y gestor en `Game`
| Pieza | Ensamblado | Qué hace | Qué no hace |
|---|---|---|---|
| **Frontera** | `ModApi` | Contratos (D7) y tipos numéricos (D1) | No referencia nada salvo la BCL |
| **Anfitrión** (`TheGrass.Simulation.Mods`) | `Simulation` | Recibe instancias `IMod` ya creadas con su ID y versión; les da su contexto; las llama en la fase 4 por orden de ID; retiene comandos y avisos; cuenta operaciones; captura fallos; emite `fallo_de_mod`; exporta e importa `mod:<id>` | Ni reflexión, ni archivos, ni contextos de carga, ni reloj |
| **Cargador** (`TheGrass.Content.Mods`) | `Content` | Descubre carpetas, lee y valida el manifiesto, aplica F1 y F2, calcula la huella, inspecciona el ensamblado sin ejecutarlo, lo carga en su contexto y crea la instancia `IMod` | No conoce Godot ni `.pck` |
| **Montaje y gestor** | `Game` | Resuelve `user://mods`, monta los `.pck`, muestra el gestor, la confirmación de código y los diagnósticos | No carga ensamblados por su cuenta |

- El punto de entrada (`Game`, SimCli o un test) llama al cargador de `Content` y entrega al anfitrión las instancias. Así SimCli y los tests cargan mods de datos y de código sin `Game` (paquete R-07); solo los `.pck` necesitan el juego.
- `Content` ya lee las carpetas de mods de datos, ya referencia `ModApi` y ya tiene el validador de esquemas para el manifiesto: no hace falta un ensamblado nuevo.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — cargador sin Godot en Content; matiza «cargador de mods» en la columna Game de ADR-0011 y capas.md]`

### D3. Contexto de carga: un `AssemblyLoadContext` coleccionable por mod
- Un contexto por mod de código, coleccionable, con nombre `mod:<id>`. Su `Load`:
  1. `TheGrass.ModApi` → devuelve **el ensamblado del anfitrión** (`typeof(IMod).Assembly`), sea cual sea la versión que pida el mod (F1 ya la validó).
  2. Cualquier otro `TheGrass.*`, `GodotSharp` o `Godot.*` → error de carga (nunca se delega: en el exportado el contexto por defecto encontraría una segunda copia en `data_*`).
  3. Lo demás → `AssemblyDependencyResolver` sobre la carpeta del mod; si no está, `null` (BCL del contexto por defecto).
- El mod no copia `TheGrass.ModApi.dll` a su carpeta; si está, se ignora.
- **Inspección antes de cargar**, con `System.Reflection.Metadata` y sin ejecutar nada, del ensamblado principal del mod:
  - **Bloquea** (estado Incompatible, regla 18): referencias a `TheGrass.*` distinto de `ModApi`, a `GodotSharp` o `Godot.*`; destino distinto de `net8.0` (D11); versión de `ModApi` referenciada mayor que la del juego.
  - **Avisa** (dato en el detalle del mod, no bloquea): uso de `System.Random`, `DateTime`, `Stopwatch`, `Guid.NewGuid`, `Environment.TickCount`, hilos y tareas, `float`, `MathF` o los miembros de `System.Math` que prohíbe ADR-0004. El texto es un hecho: «usa reloj, azar o coma flotante propios: su partida puede no reproducirse igual».
  - Las dependencias privadas del mod no se inspeccionan (cualquier librería usa `DateTime`).
- **Descarga:** al volver al menú principal o al cargar una partida con otro conjunto, el anfitrión suelta sus referencias y el cargador llama a `Unload`. No se exige que la descarga termine: si el contexto sigue vivo tras 10 recogidas, se anota en el registro de diagnóstico. No hay recarga en caliente durante una partida (regla 16).
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — contexto C del spike; referencias prohibidas bloquean; reloj, azar y float propios solo avisan]`

### D4. Carpeta y manifiesto
- **Carpeta de mods del jugador:** `user://mods/` (TR-opciones-002). Un mod es una carpeta `user://mods/<id>/`; el nombre de la carpeta debe ser el ID. SimCli y los tests reciben una carpeta de mods y una lista ordenada por parámetro.
- **Contenido de la carpeta:**
  ```
  user://mods/<id>/
    mod.jsonc          manifiesto (obligatorio)
    data/              mismas rutas que data/ del juego (opcional: mod de datos)
    <id>.dll           ensamblado y sus dependencias privadas (opcional: mod de código)
    <id>.pck           recursos (opcional: mod de recursos)
  ```
  El tipo del mod (datos, recursos, código) se **deduce** de lo que trae; no se declara.
- **Manifiesto `mod.jsonc`**, validado con un esquema en `Content` (mismo formato que `data/`, ADR-0007):
  | Campo | Tipo | Obligatorio | Notas |
  |---|---|---|---|
  | `version_esquema` | entero | sí | del manifiesto (ADR-0007) |
  | `id` | texto ASCII en minúsculas, dígitos y `_` | sí | estable; igual al nombre de la carpeta; es el emisor de comandos, la clave del azar y el nombre de la sección del guardado |
  | `nombre`, `autor`, `descripcion` | texto | `nombre` sí | lo que muestra el gestor (regla 14) |
  | `version` | MAYOR.MENOR.PARCHE | sí | regla 20 |
  | `modapi_min` | MAYOR.MENOR.PARCHE | sí | F1 |
  | `modapi_max_excl` | MAYOR.MENOR.PARCHE | no | F1; por defecto, `modapi_min.mayor + 1` |
  | `requiere` | lista de `{ id, version_min }` | no | F2; `version_min` opcional |
  | `ensamblado` | ruta relativa | no | por defecto `<id>.dll` si existe |
  | `pck` | ruta relativa | no | por defecto `<id>.pck` si existe |
- Un mod de datos puro también declara `modapi_min`: es la versión del formato de datos y de los esquemas que espera (ADR-0007 dejaba aquí si la versión del formato entra en `ModApi`: entra por esta vía, sin tipos nuevos).
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — user://mods/<id>/ con mod.jsonc y tipo deducido]`

### D5. Orden de carga (F2) y qué gobierna
- **Orden efectivo:** la lista del jugador corregida según F2, con un algoritmo fijo: (1) se detectan los ciclos de `requiere`; sus mods quedan Incompatibles y salen de la lista; (2) se recorre la lista de izquierda a derecha y el primer mod que vaya antes que una de sus dependencias se mueve justo detrás de la última de ellas; se repite hasta que no haya ninguno. Una dependencia que falta, está desactivada o no llega a `version_min` deja al mod Incompatible. El resultado depende solo de la lista y de los manifiestos.
- **El orden efectivo gobierna solo:** las capas de datos (ADR-0007: gana el último) y el montaje de los `.pck`.
- **No gobierna nada de la simulación:** la fase 4, el emisor de los comandos, las filas de avisos y la llamada a `Initialize` van por **comparación ordinal del ID del mod** (ADR-0002 D4, ADR-0003 D4, ADR-0022 D9). El orden de carga solo llega a la partida a través de los datos compuestos, que ya están en el hash de `data/`.
- **Secuencia de arranque o de activación:**
  1. Descubrir carpetas y validar manifiestos (esquema, F1).
  2. Orden efectivo (F2).
  3. Huella de cada mod (D9).
  4. Datos: componer y validar las capas (ADR-0007). Un mod inválido queda Con error.
  5. Código: inspección (D3) y carga en su contexto; se crea la instancia `IMod`. Sin ejecutar nada más del mod.
  6. Recursos: `Game` valida y monta cada `.pck` (D10), después del ensamblado de su mod.
  7. Al crear o cargar una partida: el anfitrión llama a `Initialize` de cada mod por orden de ID; al cargar, después llama a `Load` de su gancho (D9).
- Un mod que falla en los pasos 1 a 6 queda Con error o Incompatible y no se activa (regla 18); los que dependen de él, Incompatibles.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — el orden de carga gobierna datos y .pck; Initialize y fase 4, por ID]`

### D6. Versionado de `ModApi` (F1)
- `ModApi` lleva una versión semántica `MAYOR.MENOR.PARCHE` como constante pública (`ModApiInfo.Version`); es el `modapi_version` de la especificación. La versión de ensamblado es `MAYOR.MENOR.0.0`.
- **MAYOR:** se quita o se cambia una firma, o cambia el significado de algo de forma que un mod existente daría otro resultado. **MENOR:** solo se añade. **PARCHE:** correcciones sin tocar la superficie.
- **Interfaces que implementa el mod** (`IMod`, `IModSaveHook`): congeladas dentro de un MAYOR; lo nuevo va en una interfaz nueva y opcional. **Interfaces que implementa el juego** (lectores, fachadas): pueden ganar miembros en un MENOR.
- Compatibilidad: F1 tal cual. Además el cargador compara la versión de `ModApi` contra la que se compiló el mod (metadatos) con la del juego: si es mayor, Incompatible aunque el manifiesto diga otra cosa.
- **Mientras no exista el cargador (MVP), `ModApi` es `0.x`** y no promete compatibilidad. La `1.0.0` se fija con el primer cargador, en el vertical slice.
- **Test de superficie:** la lista de tipos y miembros públicos de `ModApi` se compara con una lista dorada en el repositorio; cualquier cambio se ve en la revisión y obliga a subir la versión según la regla.
- `DetMath.Version` no es versión de `ModApi`: cambia mundos, no firmas, y la gobiernan ADR-0004 y ADR-0012.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — semántico con lista dorada de la superficie; 0.x hasta el cargador]`

### D7. Superficie y puntos de extensión
**Reglas de toda la superficie:**
- Un mod recibe sus servicios en `Initialize` y solo son válidos **durante una llamada del anfitrión**; usarlos fuera (otro hilo, un temporizador, una referencia guardada usada entre llamadas) lanza una excepción.
- Los lectores devuelven valores: enteros, tipos de `ModApi.Numerics`, IDs de entidad `long` e IDs de contenido en texto. Nunca un tipo de `Simulation` ni una colección viva. Las enumeraciones van en orden estable (por ID).
- El contenido se nombra por su ID de texto; el anfitrión lo traduce. El entero de carga no cruza la frontera (ADR-0005, ADR-0012).
- Un lector de un sistema entra en `ModApi` **con la historia de ese sistema** que lo necesite, como versión MENOR. Este ADR no fija la lista de lectores, sino su forma.

**Puntos de extensión (TR-mods-008):**
| Punto | Requisito | Cómo | Cuándo |
|---|---|---|---|
| Suscripción a anuncios (paso, cierre de día, estación y año) | TR-tiempo-013 | Código: `Subscribe` | Primera versión |
| Lectura del tiempo (`paso_mundo_s`, `pasos_por_s_max`, paso y fecha) | ADR-0002 | Código: `ITimeReader` | Primera versión |
| Comandos de edificios: colocar y demoler | TR-edif-008 | Código: fachada tipada | Primera versión (con el sistema) |
| Emisor de tramos: encargo, cancelación, prioridad; anuncio de tramo terminado | TR-obras-003 | Código: fachada tipada y anuncio | Primera versión (con el sistema) |
| Resultado de los comandos propios | ADR-0003 D5 | Código: `ICommandResults` | Primera versión |
| Azar por clave | TR-mods-006 | Código: `IModRandom` | Primera versión |
| Avisos: emitir tipos propios | TR-avisos-005 | Código: `IModAlerts` | Primera versión |
| Estado propio en el guardado | TR-mods-006 | Código: `IModSaveHook` (D9) | Con el cargador |
| Tipos de edificio, recursos, materiales | TR-edif-008 | **Datos** (capas de ADR-0007) | Con el cargador |
| Tipos de aviso (también críticos) | TR-avisos-005 | **Datos** (ADR-0022 D9) | Con el cargador |
| Capas, vistas, paletas, leyendas | TR-capas-004 | **Datos**, sobre campos ya publicados | Con el cargador |
| Secciones y columnas del panel | TR-panel-003 | **Datos**, sobre campos ya publicados | Con el cargador |
| Cultivos y fases | TR-cult-003 | **Solo datos**: el crecimiento lo calcula el juego | Con el cargador |
| Tipos de proceso | TR-proc-005 | **Solo datos**, con la validación del grafo | Con el cargador |
| Actividades de ocio | TR-ocio-007 | **Solo datos**, con los comportamientos declarables que ofrezca ocio | Con el cargador |
| Lista de necesidades | TR-mods-008 | **Solo datos**; en el guardado, por ID de texto | Con el cargador |
| Sustratos y rasgos del valle | TR-mapa-006 | **Datos**, las tres operaciones | Con el cargador |
| Opciones, acciones y teclas | TR-mods-007 | **Datos** (mismo formato que `data/`); conflictos de teclas validados al activar | Con el cargador |
| Dueño de un tipo de entrada o salida de recursos | ADR-0003 D10 | Código: declaración en `Initialize` | Aplazado (segunda tanda) |
| Acción u opción del jugador que llega a un mod de código | TR-mods-007 | Comando del jugador `accion_de_mod`, entregado como anuncio en la fase 4 | Aplazado (segunda tanda) |
| Capa o columna calculada por código (publicador en la fase 7) | TR-capas-004, TR-panel-003, ADR-0010 | Código: publicador por ID | Aplazado |
| Tipos de comando y manejadores propios | ADR-0003, pregunta 12 | — | Aplazado |
| Procesos de mod en las fases 2 y 3; comportamiento de cultivo, proceso u ocio por código | ADR-0002 | — | **No entra** (lo abriría otro ADR) |

- **Por qué cultivos, procesos y ocio solo por datos:** un comportamiento de mod dentro de esos sistemas sería código ajeno en las fases 2 y 3, que ADR-0002 cierra. Un mod de código que quiera un cultivo nuevo lo declara en datos y actúa sobre él con comandos, como el jugador. Con esto, «el cultivo añadido por un mod de código y su registro en el guardado» (TR-cult-003) no necesita mecanismo propio: es un ID de texto más (ADR-0012 D11).
- **Opciones y determinismo:** los ajustes del jugador no entran en el hash, así que un mod de código **no lee opciones**. Una opción o una acción que deba cambiar la simulación llega como comando del jugador (queda en el registro de órdenes) y el mod guarda el valor en su estado. Es la segunda tanda.
- **Estado del mod:** es privado; lo cambia el propio mod durante sus llamadas y entra en el hash por el gancho (D9). Si una llamada falla, sus comandos y avisos se descartan pero **lo que el mod haya cambiado en su memoria no se deshace**; como el fallo es determinista (D8), el resultado sigue siendo reproducible.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — primera versión: anuncios, tiempo, comandos de edificios y obras, resultados, azar y avisos; contenido por datos; cultivos, procesos y ocio solo por datos]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — existe el anuncio «paso» (una llamada por paso a quien se suscriba), con el mismo presupuesto]`

### D8. Aislamiento
- **Cada llamada** a código de un mod (`Initialize`, un manejador de anuncio, `Save`, `Load`) va envuelta: captura de toda excepción, comandos y avisos **retenidos** durante la llamada, contador de operaciones a cero.
- **Termina bien:** los comandos pasan a la cola (ADR-0003 D10) y las filas de aviso al búfer del paso (ADR-0022 D9), en el orden en que se emitieron.
- **Falla** (excepción o presupuesto agotado): se descartan los comandos y los avisos de **esa llamada**; el anfitrión emite `fallo_de_mod` con clave (mod, día); la partida sigue. Nunca pausa ni aviso crítico (regla 21).
- **Presupuesto de operaciones** (el único corte que descarta): cada llamada del mod a `ModApi` cuesta una operación, y una enumeración, una por elemento devuelto. Al pasar `presupuesto_operaciones_por_llamada`, la llamada a `ModApi` lanza una excepción propia y el contexto queda **marcado como agotado**: toda llamada posterior vuelve a lanzar y, aunque el mod capture la excepción y termine con normalidad, el anfitrión ve la marca y trata la llamada como fallida. Es función de lo que hace el mod, no del equipo: **`fallo_de_mod` es siempre determinista** (cierra la pregunta de ADR-0022 D9).
- **Tiempo de reloj: solo diagnóstico.** `Simulation` no mide. El punto de entrada puede inyectar un observador (`IModCallObserver`) que cronometra cada llamada; lo que mide **no vuelve a la simulación**, no descarta nada y no emite avisos del registro. `Game` lo muestra en el gestor en partida (regla 21: lista de mods activos) como hechos: llamadas, fallos del día, tiempo máximo y medio, y llamadas por encima de `aviso_tiempo_llamada_ms`. SimCli lo imprime.
- **Reintento:** no hay suspensión. Un mod que falla recibe la llamada siguiente con normalidad. El aviso se agrupa por (mod, día) (ADR-0022 D3), así que hay como mucho un aviso por mod y día con su recuento.
- **Fallos fuera de la fase 4:**
  - `Initialize` falla al crear o cargar: la partida no empieza; el mod queda Con error y se dice cuál (reglas 18 y 20).
  - `Load` falla o no reconoce la versión de su estado: la carga se rechaza antes de entrar (no hay carga parcial, ADR-0012 D13).
  - `Save` falla: ese guardado se cancela y se informa (el mensaje es de `partida/guardado`); el anterior no se toca.
- **Límites que no se pueden poner** (opción A del paquete R-07: confianza con aviso claro): un bucle que no llama a `ModApi` cuelga el paso; un desbordamiento de pila o de memoria termina el proceso; no hay límite de memoria por mod. Mitigación del cuelgue: `Game` vigila con el reloj real si un paso lleva más de `mod_sin_respuesta_s` dentro de una llamada a un mod y lo dice con su nombre, ofreciendo cerrar el juego (no se puede cortar el hilo). Es un hecho en curso, no una predicción.
- **Parámetros** (técnicos, en `data/partida/mods`, validados; un mod no los parchea, como `paso_mundo_s`; `presupuesto_operaciones_*` influyen en el resultado y por eso están en el hash de `data/`):
  | Parámetro | Propuesta inicial | Notas |
  |---|---|---|
  | `presupuesto_operaciones_por_llamada` | 10.000 | ≈ 3,5 ms en el peor caso según M6; a calibrar en el vertical slice |
  | `presupuesto_operaciones_inicio` | 1.000.000 | `Initialize` |
  | `aviso_tiempo_llamada_ms` | 2 | solo diagnóstico; fuera del hash |
  | `mod_sin_respuesta_s` | 10 | solo `Game`; fuera del hash |
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — el presupuesto de operaciones descarta y avisa; el tiempo solo se mide y se muestra en el gestor]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — sin suspensión: se sigue llamando al mod; un aviso por mod y día]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — valores iniciales de la tabla, a calibrar en el vertical slice]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — vigilancia de «mod sin respuesta» en Game, con oferta de cerrar]`

### D9. Guardado: gancho sobre `mod:<id>` y huella de contenido
- **Gancho:** un mod con estado registra un `IModSaveHook` en `Initialize`. La sección `mod:<id>` (ADR-0012 D4) contiene: la versión del mod (texto), `StateVersion` (entero del mod) y los bytes que devuelve `Save`. Un mod sin gancho no tiene sección.
- `Save` se llama en la frontera de paso, en el hilo de la simulación, igual que los demás dueños (ADR-0012 D9); también cuando se calcula el hash. Debe ser **pura y canónica**: mismos bytes para el mismo estado (sin recorrer diccionarios en su orden interno, sin fechas). Los IDs de contenido se escriben como texto; los de entidad, como `long`.
- `Load(version, bytes)` recibe la `StateVersion` con la que se guardó; el mod migra las anteriores. Una versión posterior a la que conoce debe lanzar: la carga se rechaza (D8).
- Un mod no ve el archivo, la cabecera ni las secciones de otros (ADR-0012).
- **Huella de contenido por mod** (cabecera, ADR-0012 D3; regla 19): SHA-256 sobre la lista, en orden ordinal de ruta relativa, de `(ruta, longitud, SHA-256 de los bytes)` de los archivos **que el juego carga** del mod: `mod.jsonc`, `data/**`, el ensamblado y sus dependencias privadas, y el `.pck`. Es una huella de bytes: un comentario cambiado la cambia.
- **Al cargar**, mismo ID y misma versión con otra huella: se trata como la «versión distinta, mismo mayor» de la regla 20 (aviso «X: el contenido del mod ha cambiado desde que se guardó»; entrar o cancelar). No bloquea por sí sola; siguen rigiendo ADR-0012 D11 (ID ausente) y D6 (valle).
- La huella se calcula al activar y al arrancar; puede guardarse en una caché de `user://` por (ruta, tamaño, fecha de modificación) para no releer un `.pck` grande. La caché no es estado de la partida.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — gancho de bytes opacos con StateVersion; huella de bytes por mod; huella distinta avisa y deja entrar]`

### D10. `.pck` de recursos
- Todo `.pck` de mod se monta con `replace_files = false` y su contenido va bajo `res://mods/<id>/`. Los recursos del juego no se sustituyen por rutas de `res://`: se sustituyen por datos (la entrada de datos del mod apunta a su recurso).
- **Validación antes de montar** (en `Game`): se lee la tabla de archivos del `.pck` y se rechaza el mod (Con error, con la ruta que falla) si:
  - hay rutas fuera de `res://mods/<id>/`, salvo los tres archivos que añade `--export-pack` (`project.binary`, `.godot/uid_cache.bin`, `.godot/global_script_class_cache.cfg`), que se toleran porque `false` no los deja sustituir a los del juego;
  - hay `.gd`, `.gdc`, `.cs`, `.gdextension` o librerías nativas;
  - el formato del `.pck` no se reconoce o está cifrado.
- **El juego no instancia escenas de un mod en la primera versión.** Carga de un mod solo recursos referenciados desde datos y del tipo que espera (textura, malla, material, sonido). Qué tipos exactos, lo fija el ADR de render que los consuma, dentro de esta regla.
- **Riesgo que queda** (dicho en la confirmación del gestor, no oculto): un recurso puede llevar un script incrustado que la comprobación por extensión no ve. La primera versión no lo analiza.
- **Desmontar:** Godot no ofrece desmontar un `.pck` (sin verificar). Un `.pck` montado se queda hasta cerrar el juego; con carpeta propia y `false` no molesta a otra partida. Si cambia el `.pck` de un ID ya montado en este proceso (mod actualizado sin cerrar el juego), el gestor dice que ese cambio vale al reiniciar.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — replace_files=false y res://mods/<id>/; rutas ajenas rechazadas salvo los tres archivos de --export-pack]`
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — scripts en un .pck rechazados por extensión; sin escenas de mods en la primera versión; el riesgo del script incrustado, documentado]`

### D11. Runtime del editor (.NET 10) frente al exportado (.NET 8)
- **El runtime de referencia es .NET 8:** el del juego exportado, SimCli y los tests. Los mods de código se compilan para `net8.0`; otro destino bloquea (D3).
- **No se fija el runtime del editor.** El hash no debería depender del runtime: `DetMath` solo usa `+ − × ÷` y `Math.Sqrt` (ADR-0004) y el azar es aritmética entera (ADR-0005). Se **comprueba** en vez de suponerlo: una ruta crítica compara el hash de una partida corta con semilla fija entre el juego lanzado desde el editor y SimCli.
- Si esa comprobación falla, es un defecto de determinismo a investigar (y entonces sí se valoraría fijar el runtime del editor con `DOTNET_ROLL_FORWARD` en el lanzador, sin verificar que Godot lo respete).
- Para los mods no cambia nada: el contexto C funciona igual en los dos (SP-10).
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — no fijar el runtime del editor; .NET 8 de referencia y comparación de hash editor/SimCli como ruta crítica]`

### D12. Qué entra en el MVP y qué en el vertical slice (decisión 13)
| | MVP | Vertical slice (con el gestor) | Después |
|---|---|---|---|
| `ModApi` | Tipos numéricos (D1); contratos de la primera versión (D7) en `0.x`; test de superficie | `1.0.0`; `IModSaveHook`; segunda tanda (dueños de recursos, acción del jugador) | Publicador de código; tipos de comando propios |
| Anfitrión (`Simulation`) | Fase 4 por ID, comandos y avisos retenidos, captura de excepción, `fallo_de_mod`; probado con **mods de prueba compilados en la solución contra `ModApi` solo**, sin contexto de carga | Presupuesto de operaciones, observador de tiempo, sección `mod:<id>` | — |
| Datos (`Content`) | Registro con `anadir`, `sustituir`, `parchear`, con capas en memoria (ADR-0007) | Descubrimiento, manifiesto, F1, F2, huella; `anadir_a` y `quitar_de` | — |
| Código | — | Inspección y contexto C; descarga | — |
| Recursos | — | Validación y montaje de `.pck` | Escenas de mods, si se decide |
| Juego | La partida se crea sin mods | Gestor, confirmación de código, diagnósticos, «mod sin respuesta» | — |

- **`anadir_a` y `quitar_de`** (ADR-0007, pregunta 2): no entran en el MVP (no hay mods). Entran con el cargador como dos operaciones más sobre un campo de lista de una entrada existente: `anadir_a` añade al final los valores que no estén, en el orden dado; `quitar_de` quita los que estén; aplicarlas a un campo que no es lista de escalares es un error de validación con archivo y clave. La sintaxis la fija la historia junto al esquema de capas.
- El anfitrión mínimo entra en el MVP porque la retención de ADR-0003 D10 y `fallo_de_mod` de ADR-0022 D9 ya están en épicas de la Base y porque prueban la frontera sin cargador. No contradice la decisión 13: no hay cargador, ni carpeta de mods, ni gestor.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — reparto de la tabla; anfitrión mínimo en el MVP con mods de prueba en la solución]`

### D13. Tests
1. **Anfitrión** (`tests/Simulation.Tests`): mods de prueba en la solución (uno que emite, uno que lanza, uno que agota el presupuesto y captura la excepción, uno con estado). Orden por ID, retención, descarte, `fallo_de_mod`, determinismo del corte, ida y vuelta de `mod:<id>`.
2. **Arquitectura:** los mods de prueba solo referencian `ModApi`; lista dorada de la superficie (D6); `ModApi` sin `Simulation`.
3. **Cargador en consola, con contexto no por defecto:** el test carga una segunda copia del conjunto (`ModApi`, `Simulation`, `Content`) en un contexto propio desde una carpeta que el contexto por defecto no sondea, y ejecuta ahí el cargador. Reproduce lo que hace Godot: una carga con `LoadFile` fallaría igual que en SP-10. Sin esta precaución el test pasaría en consola con cualquier técnica (la trampa de SP-10).
4. **Ruta crítica en el exportado** (fuera de `dotnet test`: necesita las plantillas de exportación, que no están en el repositorio): un guion exporta el juego y pasa la batería de SP-10 convertida en comprobaciones (mod de datos, de código y de recursos; mod que falla; `.pck` con ruta ajena y con script). Obligatoria para cerrar la historia del cargador, en cada `/setup-engine upgrade` y antes de una versión pública. `/smoke-check` la lista como ruta que necesita al usuario.
- `[decisión del usuario, 2026-12-03: confirmada la recomendada — test con contexto no por defecto en la suite normal y ruta crítica en el exportado para la historia del cargador y cada cambio de Godot]`

### Diagrama
```
 user://mods/<id>/  mod.jsonc · data/ · <id>.dll · <id>.pck
        │
        ▼
 Content.Mods (cargador, sin Godot)          Game
   manifiesto · F1 · F2 · huella               valida y monta <id>.pck (replace_files=false)
   capas de datos ──► ContentSet               gestor · confirmación · diagnósticos
   inspección ─► ALC «mod:<id>» ─► IMod
        │ instancias (id, versión, IMod)
        ▼
 Simulation.Mods (anfitrión)
   Initialize por ID ─────────────────────────────────────────────┐
   fase 4: por anuncio, por ID de mod                              │
     llamada ─► [comandos y avisos retenidos · operaciones]        │
        bien ─► cola (origen Mod, emisor ID) · búfer de avisos     │
        fallo ─► descarte · fallo_de_mod (mod, día)                │
   guardado/hash ─► sección mod:<id> (versión, StateVersion, bytes)│
        ▲                                                          │
        └── ModApi (BCL): IMod · IModContext · lectores · fachadas ┘
                          · IModRandom · IModAlerts · IModSaveHook · Numerics
 Referencias:  mod ─► ModApi ◄─ Simulation ◄─ Content ◄─ Game / SimCli / tests
```

### Interfaces
API pública con versión (`TheGrass.ModApi`, `0.x` hasta el cargador). Esbozo: los nombres definitivos se fijan en las historias y quedan en la lista dorada.

```csharp
namespace TheGrass.ModApi;

public static class ModApiInfo { public const string Version = "0.1.0"; }

// Implemented by the mod. Frozen within a major version.
public interface IMod
{
    // Called once per game, in ordinal mod-id order. Register here; do not read the world yet.
    void Initialize(IModSetup setup);
}

public interface IModSetup
{
    string ModId { get; }
    IModContext Context { get; }                       // keep it; valid only inside host calls
    void Subscribe(Announcement kind, Action<AnnouncementInfo> handler);
    ModRollPurpose RegisterRollPurpose(string name);   // host builds "mod:<id>/<name>"
    void RegisterSaveHook(IModSaveHook hook);          // vertical slice
}

public interface IModContext
{
    ITimeReader Time { get; }
    IBuildingCommands Buildings { get; }   // arrives with the buildings system
    IWorkCommands Works { get; }           // arrives with the works system
    ICommandResults Results { get; }
    IModRandom Random { get; }
    IModAlerts Alerts { get; }
}

public enum Announcement { Step, DayClosed, SeasonClosed, YearClosed, WorkSegmentFinished, PlayerAction }
public readonly record struct AnnouncementInfo(Announcement Kind, long Step, long Subject);

public interface ITimeReader
{
    long Step { get; }
    long Day { get; }
    int WorldStepSeconds { get; }      // paso_mundo_s
    int MaxStepsPerSecond { get; }     // pasos_por_s_max
}

// Commands are data; the host turns each call into an internal command with origin Mod.
public readonly record struct CommandTicket(long Value);
public interface IBuildingCommands
{
    CommandTicket Place(string buildingTypeId, long cellX, long cellY, int rotation);
    CommandTicket Demolish(long buildingId);
}
// Works emitter (TR-obras-003). Shape only: names and parameters come with the works story.
public interface IWorkCommands
{
    CommandTicket Order(string workTypeId, long fromX, long fromY, long toX, long toY);
    CommandTicket Cancel(long segmentId);
    CommandTicket SetPriority(long segmentId, int priority);
}
public interface ICommandResults
{
    // Available during the step in which the command was applied (ADR-0003 D5).
    bool TryGet(CommandTicket ticket, out CommandResult result);
}
public readonly record struct CommandResult(bool Applied, string ReasonId, long ResultValue);

public readonly record struct ModRollPurpose(ulong Hash);
public interface IModRandom
{
    ulong Bits(ModRollPurpose purpose, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0);
    ulong Below(ModRollPurpose purpose, ulong bound, ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0);
    bool Chance(ModRollPurpose purpose, ulong numerator, ulong denominator,
                ulong a = 0, ulong b = 0, ulong c = 0, uint index = 0);
}

// Same contract as the internal IAlertSink (ADR-0022), limited to alert types declared by this mod.
public interface IModAlerts
{
    void Appear(string alertTypeId, long subject, long qualifier, in ModAlertData data);
    void End(string alertTypeId, long subject, long qualifier);
}

// Values only; fields mirror the alert row data of ADR-0022 D3 and are fixed with the alerts story.
public readonly record struct ModAlertData(long Value, long Place);

// Maps to the mod:<id> section of the save file (ADR-0012 D4).
public interface IModSaveHook
{
    int StateVersion { get; }
    byte[] Save();                                    // pure and canonical
    void Load(int stateVersion, ReadOnlySpan<byte> data);
}
```

```csharp
namespace TheGrass.ModApi.Numerics;   // D1: implemented here, used by Simulation and by mods
// Volume, Mass, WaterVolume, Duration, Ratio, RationalAccumulator, DetMath, Distributions (ADR-0004)
```

Internas (no son `ModApi`):
```csharp
namespace TheGrass.Simulation.Mods;
public readonly record struct LoadedMod(string Id, string Version, IMod Instance);
public interface IModCallObserver { void CallStarted(string modId); void CallEnded(string modId, bool failed); }
// ModHost: Initialize(mods), RunPhase4(step), ISavableState per mod section.

namespace TheGrass.Content.Mods;
// ModManifest, ModDiscovery, LoadOrder (F1, F2), ModFingerprint, ModAssemblyInspector, ModLoadContext.
```

### Pautas de implementación
**Fronteras**
- Un mod de código **debe** referenciar solo `TheGrass.ModApi` y la BCL (más sus dependencias privadas). **No debe nunca** cargarse un mod que referencie Godot u otro ensamblado `TheGrass.*`.
- `ModApi` **no debe nunca** referenciar `Simulation`, `Content`, `Presentation`, `Game` ni Godot. Los tipos numéricos exactos **deben** implementarse en `TheGrass.ModApi.Numerics` y **no deben** duplicarse en `Simulation`.
- El anfitrión (`Simulation.Mods`) **no debe nunca** usar reflexión, archivos, contextos de carga ni reloj. El cargador (`Content.Mods`) **no debe nunca** referenciar Godot.
- Todo cambio de la superficie pública de `ModApi` **debe** actualizar la lista dorada y la versión según D6.

**Carga**
- Un ensamblado de mod **debe** cargarse en su propio `AssemblyLoadContext` coleccionable, cuyo `Load` devuelve el `ModApi` del anfitrión. **No debe nunca** usarse `Assembly.LoadFile` ni `Assembly.LoadFrom` para un mod.
- **Debe** inspeccionarse el ensamblado sin ejecutarlo antes de cargarlo.
- El orden de carga **debe** gobernar solo las capas de datos y el montaje de `.pck`. **No debe nunca** depender de él el orden de la fase 4, de `Initialize`, de los comandos ni de los avisos: van por comparación ordinal del ID del mod.
- Un `.pck` de mod **debe** montarse con `replace_files = false`, después de validar su tabla de archivos. **No debe nunca** instanciarse una escena de un mod en la primera versión.

**Llamadas**
- Toda llamada a código de un mod **debe** pasar por el anfitrión, con captura de excepción, retención de comandos y avisos y cuenta de operaciones.
- Los comandos y avisos de una llamada que falla **deben** descartarse; `fallo_de_mod` **debe** emitirlo el anfitrión.
- **No debe nunca** depender del reloj una decisión que cambie el estado (descartar, suspender, emitir un aviso del registro). El tiempo de un mod **debe** quedarse en diagnóstico, fuera de `Simulation` y del hash.
- Los servicios de `ModApi` **deben** rechazar su uso fuera de una llamada del anfitrión.
- Un lector **debe** devolver valores e IDs en orden estable; **no debe nunca** exponer un tipo de `Simulation`, una colección viva ni el entero de carga de un ID de contenido.
- Un mod **no debe nunca** recibir la semilla, un manejador de comandos, una interfaz de escritura, los ajustes del jugador ni acceso al guardado de otros.

**Guardado**
- El estado de un mod **debe** ir solo por `IModSaveHook` a su sección `mod:<id>`. `Save` **debe** ser pura y canónica.
- La cabecera **debe** llevar por mod ID, versión, orden y huella de contenido (D9).

## Alternativas consideradas
### Choque 2 (D1)
- **A. Tipos numéricos en `ModApi` (recomendada).** Pros: una implementación, un tipo, sin conversiones; el contexto de carga solo comparte un ensamblado; las prohibiciones ya valen para `ModApi`. Contras: `ModApi` deja de ser solo contratos; esos tipos pasan a ser superficie pública con versión; cambia el proyecto de las historias 001 a 009 y el campo «Ensamblado» de ADR-0004.
- **B. Interfaces en `ModApi` implementadas por `Simulation`** (`IExactMath`, `IRatio`…). Pros: `ModApi` sigue siendo solo contratos; nada se mueve. Contras: los tipos de valor con operadores (`Ratio`, cantidades) no se expresan bien como interfaces (envoltorios, asignaciones); el mod y el juego hablarían con tipos distintos y habría que convertir en cada frontera. Viable solo para `DetMath`.
- **C. Tercer ensamblado `TheGrass.Numerics`** referenciado por `Simulation` y `ModApi`. Pros: `ModApi` limpio; tipos compartidos. Contras: ensamblado nuevo (permiso del usuario); el mod acaba referenciando dos ensamblados del juego, contra la letra de `CLAUDE.md`; el contexto de carga comparte dos.
- **D. Copia de los tipos en `ModApi` con conversión.** Dos implementaciones de `DetMath` que pueden divergir. Descartada.

### Dónde vive el cargador (D2)
- **Cargador en `Content` (recomendada).** Pros: SimCli y tests cargan mods; sin ensamblado nuevo; el manifiesto usa el validador que ya está allí. Contras: `Content` gana una responsabilidad que no es de datos (cargar ensamblados); matiza ADR-0011.
- **Ensamblado nuevo `TheGrass.ModLoader`.** Pros: responsabilidad única. Contras: carpeta y proyecto nuevos; duplica la lectura de carpetas de mods que ya hace `Content`.
- **Todo en `Game`** (letra de ADR-0011). Pros: nada cambia. Contras: SimCli y los tests no pueden cargar mods de código (contra el paquete R-07 y `capas.md`); el cargador solo se probaría con captura.
- **Cargador dentro de `Simulation`.** Mete reflexión y archivos en el núcleo determinista. Descartada.

### Contexto de carga (D3)
- **C. Contexto coleccionable que comparte `ModApi` (recomendada):** única que pasa M1 en editor y exportado.
- **`Assembly.LoadFile` / `LoadFrom` / contexto mínimo:** descartadas por M1 (no encuentran `ModApi` o cargan una segunda copia).
- **Proceso aparte por mod:** único corte preventivo real y límite de memoria real. Contras: comunicación entre procesos en cada paso (hasta 2.400 pasos/s), sin medir; cambia todo el modelo. No recomendada; la API no la impide más adelante.
- **Inspección que bloquea también reloj, azar y `float`:** más garantía de determinismo, pero falsos positivos (un `float` en un texto de depuración) y fácil de rodear por una dependencia privada. No recomendada; se avisa.

### Corte de un mod lento (D8)
- **Operaciones que descartan + reloj que solo informa (recomendada).** Determinista (M8). Contras: no ve un bucle sin llamadas a la API; cambia la letra de la regla 21 («tiempo excedido»).
- **Corte por reloj con descarte.** Más simple y es lo que dice la regla 21. Contras: no determinista (M8); `fallo_de_mod` y los comandos descartados cambiarían el hash entre ejecuciones. Descartada.
- **Hilo aparte con espera.** El hilo no se puede parar (M7). Descartada.

### Reintento (D8)
- **Seguir llamando (recomendada).** Sin estado nuevo; un fallo pasajero no deja al mod fuera. Contras: un mod roto falla en cada paso (coste de una excepción por paso; a velocidad máxima se nota).
- **Sin más llamadas ese día de juego; vuelve al siguiente.** Coste acotado y coincide con la clave (mod, día). Contras: estado nuevo en el hash; el mod pierde anuncios y su estado puede quedar incoherente.
- **Suspender tras N fallos hasta salir de la partida.** Contras: la partida sigue sin una parte de sus reglas, sin que el jugador lo haya decidido.

### Superficie (D7)
- **Fachadas tipadas por sistema (recomendada):** errores al compilar; crece por adición. Contras: cada comando expuesto es superficie pública.
- **Comando genérico por ID de texto y pares clave-valor:** superficie mínima y estable. Contras: errores solo al ejecutar; sin ayuda del compilador.
- **Tipos de comando públicos compartidos con `Simulation`:** ataría el formato interno de los comandos a la versión de `ModApi`. No recomendada.

### Recursos (D10)
- **`.pck` con `false`, carpeta propia y validación (recomendada).**
- **Sustitución libre de rutas (`true`):** un mod pisa archivos del juego y de otros mods, incluidos `project.binary` y las cachés. Descartada.
- **Sin `.pck`: archivos sueltos cargados al vuelo** (imágenes, glTF, audio). Pros: el modder no necesita el editor; no puede traer scripts. Contras: importación en cada arranque, sin texturas comprimidas para GPU, y el paquete R-07 decidió `.pck`. No recomendada ahora; compatible más adelante.
- **Permitir GDScript como «código de presentación»:** código fuera de `ModApi`, sin comandos ni aislamiento. No recomendada.

### Runtime (D11)
- **No fijar y comprobar (recomendada).**
- **Fijar el runtime del editor a .NET 8:** elimina la duda. Contras: sin verificar que Godot lo respete; depende de cada equipo de desarrollo; oculta un posible defecto de determinismo en vez de encontrarlo.
- **Aceptar que el hash del editor difiera:** renuncia a comparar partidas del editor con SimCli. No recomendada.

## Consecuencias
### Positivas
- Se cierra el choque 2 con una sola implementación de los números exactos.
- Misma semilla, mismos datos y mismos mods → mismo mundo, también cuando un mod falla o se excede.
- SimCli y los tests cargan mods de datos y de código; el soak puede correr con mods.
- El orden de carga no puede cambiar la simulación salvo por los datos, que ya están en el hash.
- El MVP no carga con el cargador, pero su frontera queda probada.

### Negativas (costes aceptados)
- `ModApi` contiene implementación (números) y sus tipos son superficie pública con versión.
- La regla 21 cambia de «tiempo excedido» a «presupuesto de operaciones»; el tiempo deja de ser un aviso y pasa al gestor.
- Un mod puede colgar o tumbar el juego (opción A); solo se nombra al culpable.
- Un mod de código no puede añadir comportamiento dentro de cultivos, procesos u ocio, ni calcular capas, en la primera versión.
- Cada lectura de un mod pasa por un contador (coste pequeño y fijo).
- Un `.pck` no se desmonta: actualizar un mod de recursos pide reiniciar.

## Riesgos
- **Un recurso con script incrustado dentro de un `.pck`** → se rechazan las extensiones de script y no se instancian escenas; el resto queda cubierto por la confirmación de confianza. Si se quiere cerrar, analizar los recursos al validar (spike corto).
- **Leer la tabla de un `.pck` depende del formato de Godot** → formato no reconocido = rechazo; se revisa en cada `/setup-engine upgrade` (D13).
- **`project.binary` y cachés de un `.pck` ajeno con `false`** (sin medir) → criterio de la historia del cargador: tras montar, los ajustes del proyecto y la caché de UID del juego no cambian. Si cambian, se rechazan también esos tres archivos.
- **El mod captura la excepción del presupuesto** → marca de agotado en el contexto (D8).
- **Estado del mod a medias tras un fallo** → no se deshace; es determinista; se documenta para el modder.
- **`Save` no canónico** (diccionario recorrido sin ordenar) → hash distinto entre ejecuciones; el soak con mods lo delata; la guía del modder lo dice.
- **Presupuesto mal calibrado** → está en `data/`; se calibra en el vertical slice con mods reales.
- **Mover los tipos numéricos después de empezar la épica de números** → decidir D1 antes de `numeros-exactos/001`.
- **El contexto no se descarga** (el mod deja un hilo o un estático vivo) → se anota; no bloquea; memoria que crece al cambiar de conjunto varias veces sin cerrar.
- **Hash distinto entre .NET 10 y .NET 8** → ruta crítica de D11.
- **Linux y macOS sin medir** → repetir la batería de D13 al abrir cada plataforma.

## Rendimiento
- **CPU por paso:** una llamada vacía a un mod cuesta 0,1–0,7 µs (M6); con el anuncio «paso» y 10 mods, unos µs por paso. El peor caso admitido por llamada lo acota el presupuesto: 10.000 operaciones ≈ 3,5 ms (extrapolado de M6: 2.000 lecturas ≈ 0,7 ms), que a velocidad máxima limita los pasos por segundo; por eso el valor se calibra. El contador añade un incremento y una comparación por llamada a la API.
- **Memoria:** un contexto de carga por mod; sin límite por mod. Diagnóstico opcional de bytes asignados por llamada en el observador.
- **Carga:** inspección de metadatos y huella por mod dentro de los 500 ms por mod de ADR-0007 (a confirmar); un `.pck` grande necesita la caché de huellas.
- **Tamaño del guardado:** una sección por mod con estado; 32 bytes de huella por mod en la cabecera.

## Determinismo y mods
- La partida depende de la semilla, de los datos compuestos (hash de `data/`, que incluye el orden de carga y el presupuesto de operaciones), del conjunto de mods de código y del registro de órdenes. No depende del tiempo que tarde un mod, del equipo ni del orden de carga más allá de los datos.
- Orden de todo lo que hace un mod en la simulación: comparación ordinal de su ID.
- `fallo_de_mod` es determinista: solo lo causan una excepción del mod o el presupuesto de operaciones.
- Azar: solo por `IModRandom`, con el prefijo `mod:<id>/` puesto por el anfitrión. Un mod que use reloj o azar propios rompe su propia reproducibilidad; se avisa al activarlo y lo delata su sección en el hash.
- Lo que no entra en el hash: tiempos, diagnósticos, huella (va en la cabecera), caché de huellas.

## Migración
No hay código que migrar (`src/ModApi` está vacío salvo el esqueleto). Cambios de plan si se aprueba:
- `numeros-exactos/001` a `009`: rutas `src/ModApi/Numerics/` y espacio de nombres `TheGrass.ModApi.Numerics`; los tests siguen en `tests/Simulation.Tests/Numerics/`. El permiso de carpetas pendiente pasa a ser para `src/ModApi/Numerics/`.
- `numeros-exactos/011` queda casi vacía (los tipos ya nacen en `ModApi`): se reduce al test de superficie o se cierra.
- `azar-determinista/008`: `IModRandom` y su adaptador; el gancho de guardado pasa a una historia de guardado-y-carga del vertical slice.
- `registro-de-contenido/014`: se divide (manifiesto y orden; inspección y contexto; `anadir_a`/`quitar_de`; `.pck` en `Game`).

### Encaje con los ADR aprobados
| ADR | Qué toca | Cómo se resuelve |
|---|---|---|
| ADR-0004, «Ensamblado: Simulation (tipos y `DetMath`)» y espacio de nombres del esbozo | D1 los pone en `ModApi` | Nota posterior en modo admin; ninguna decisión numérica cambia |
| ADR-0011 y `capas.md`, «cargador de mods» en `Game` | D2: lo que no necesita Godot va a `Content`; `Game` conserva `.pck`, rutas y gestor | Nota posterior en modo admin |
| ADR-0003 D10, «si falla o excede su tiempo» | D8: «excede su presupuesto de operaciones» | Nota posterior; el mecanismo de retención no cambia |
| ADR-0022 D9 | D8 responde: `fallo_de_mod` es determinista; los avisos de una llamada fallida se descartan | Nota posterior |
| ADR-0012 D3 y D12 | D9 fija la huella y el caso «huella distinta» | Nota posterior; propuesta a la regla 20 |
| ADR-0007, pregunta 2 y «qué mods entran en el MVP» | D12 | Nota posterior |

Ninguno se sustituye.

## Criterios de validación
1. Un mod de prueba que solo referencia `ModApi` recibe la fase 4 y sus comandos entran en la cola con origen Mod y su ID; dos mods se llaman por orden ordinal de ID sea cual sea el orden de carga.
2. Un mod que lanza y uno que agota el presupuesto (aun capturando la excepción) no dejan comandos ni avisos; hay `fallo_de_mod`; la partida sigue.
3. Tres ejecuciones con un mod que trabaja junto al límite dan el mismo hash en cada paso (equivalente a M8).
4. El hash no cambia al invertir el orden de carga de dos mods de código sin datos.
5. Guardar y cargar con un mod con estado da el mismo hash; un `Load` que lanza rechaza la carga sin tocar la partida en curso.
6. Test de arquitectura: `ModApi` sin `Simulation`; los mods de prueba, solo `ModApi`; lista dorada de la superficie.
7. Cargador (vertical slice): el test con contexto no por defecto pasa con el contexto C y falla con `LoadFile`; la ruta crítica del exportado pasa.
8. Un mod que referencia Godot o `Simulation`, uno con un `.pck` con ruta ajena y uno con un `.gd` quedan sin activar, con el motivo.
9. Hash igual entre el juego lanzado desde el editor y SimCli en la partida corta de referencia (D11).

## Decisión del usuario
**2026-12-03.** El usuario confirma D1 a D13 con las recomendadas (preguntas 1–20). Aprobado el 2026-12-03. D1: los tipos numéricos exactos viven en `ModApi` (`src/ModApi/Numerics/`); el piloto `Ratio` se mueve allí en un commit de refactor.

## Preguntas abiertas
Todas cerradas el 2026-12-03 con la recomendada.
1. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D1, choque 2.** ¿Los tipos numéricos exactos (cantidades, `Ratio`, acumulador, `DetMath`, distribuciones) viven en `ModApi` y `Simulation` los usa desde ahí? Recomendada: sí. Alternativas: interfaces en `ModApi`; tercer ensamblado `TheGrass.Numerics`. Afecta a `numeros-exactos/001`–`009`.
2. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D2, cargador.** ¿El cargador sin Godot va en `Content` y `Game` se queda con `.pck`, rutas y gestor? Recomendada: sí. Alternativas: ensamblado nuevo `TheGrass.ModLoader`; todo en `Game` (SimCli y tests sin mods de código).
3. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D3, contexto e inspección.** Contexto coleccionable por mod que comparte solo `ModApi`; referencias a Godot o a otro `TheGrass.*` bloquean; reloj, azar y `float` propios solo avisan. Recomendada: así. Alternativa: bloquear también lo segundo.
4. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D4, carpeta y manifiesto.** `user://mods/<id>/` con `mod.jsonc` y los campos de la tabla; el tipo del mod se deduce. Recomendada: así.
5. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D5, orden.** El orden de carga (F2) gobierna solo datos y `.pck`; `Initialize`, fase 4, comandos y avisos, por ID del mod. Recomendada: así.
6. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D6, versión.** Semántico con lista dorada de la superficie; `0.x` hasta el cargador y `1.0.0` con él; interfaces que implementa el mod, congeladas dentro de un mayor. Recomendada: así.
7. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D7, primera versión.** Anuncios, tiempo, comandos de edificios y de obras, resultados, azar y avisos por código; todo el contenido por datos; cultivos, procesos, ocio y necesidades **solo** por datos; publicador de capas por código, tipos de comando propios y dueños de recursos, aplazados. Recomendada: así.
8. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D7, anuncio «paso».** ¿Un mod puede suscribirse a cada paso (hasta 2.400 llamadas por segundo a velocidad máxima)? Recomendada: sí, con el mismo presupuesto. Alternativa: solo anuncios de día y de sucesos.
9. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D7, opciones y acciones de un mod de código.** Un mod de código no lee los ajustes del jugador; una acción u opción que cambie la simulación llega como comando del jugador (`accion_de_mod`). Recomendada: así, en la segunda tanda.
10. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D8, corte.** El presupuesto de operaciones descarta y emite `fallo_de_mod`; el tiempo de reloj solo se mide y se muestra en el gestor, sin aviso. Recomendada: así (cambia la letra de la regla 21). Alternativa para el tiempo: un aviso de presentación fuera del registro.
11. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D8, reintento.** Recomendada: seguir llamando al mod; un aviso por mod y día. Alternativas: sin llamadas el resto del día de juego; suspender tras N fallos.
12. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D8, valores.** `presupuesto_operaciones_por_llamada` = 10.000, `presupuesto_operaciones_inicio` = 1.000.000, `aviso_tiempo_llamada_ms` = 2, `mod_sin_respuesta_s` = 10. Recomendada: estos como iniciales, a calibrar en el vertical slice.
13. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D8, mod sin respuesta.** ¿`Game` vigila un paso atascado en un mod y ofrece cerrar el juego? Recomendada: sí.
14. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D8, fallos fuera de la fase 4.** `Initialize` que falla impide empezar; `Load` que falla rechaza la carga; `Save` que falla cancela ese guardado. Recomendada: así.
15. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D9, guardado.** Gancho de bytes opacos con `StateVersion`; huella de bytes por mod; misma versión con otra huella avisa y deja entrar. Recomendada: así. Alternativa: que bloquee.
16. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D10, `.pck`.** `replace_files = false`, `res://mods/<id>/`, rutas ajenas rechazadas salvo los tres archivos de `--export-pack`. Recomendada: así; se confirma midiendo en la historia del cargador.
17. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D10, scripts en un `.pck`.** Rechazar por extensión, no instanciar escenas de mods en la primera versión y documentar el riesgo del script incrustado. Recomendada: así. Alternativas: tratar todo mod con `.pck` como «ejecuta código» en la confirmación de la regla 23; analizar los recursos (spike).
18. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D11, runtime.** No fijar el runtime del editor; .NET 8 de referencia; comparar el hash editor/SimCli como ruta crítica. Recomendada: así.
19. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D12, reparto MVP / vertical slice.** MVP: números en `ModApi`, contratos `0.x` y anfitrión mínimo con mods de prueba en la solución. Vertical slice: cargador, presupuesto, gancho, `.pck`, `anadir_a`/`quitar_de`. Recomendada: así.
20. Cerrada (decisión del usuario, 2026-12-03), recomendada confirmada. **D13, tests.** Test del cargador con contexto no por defecto en la suite normal y ruta crítica en el exportado (historia del cargador, cada cambio de Godot, antes de publicar). Recomendada: así.

## Propagaciones (propuestas; no se aplican aquí)
| Destino | Qué |
|---|---|
| `partida/opciones-y-mods` (aprobada) | Regla 21: «tiempo excedido» → «presupuesto de operaciones excedido»; el tiempo, como dato en el gestor. Regla 20: caso «misma versión, contenido distinto» (huella). Regla 22 o detalle: «usa reloj, azar o coma flotante propios». Regla 16/15: un `.pck` actualizado vale al reiniciar. Parámetros de D8. Con `/propagate-design-change` |
| `interfaz/avisos` (aprobada) | `fallo_de_mod`: causas (excepción, presupuesto); sin fallo por tiempo |
| ADR-0003, 0004, 0007, 0011, 0012, 0022 | Notas posteriores de «Encaje con los ADR aprobados» (modo admin) |
| `requisitos-tecnicos.md` | Estados de TR-mods-001 a 008, TR-obras-003, TR-edif-008, TR-avisos-005, TR-capas-004, TR-panel-003, TR-ocio-007, TR-cult-003, TR-proc-005, TR-mapa-006, TR-opciones-002 |
| `mods.md`, `capas.md`, `datos.md`, `vision-general.md` | Tabla «Qué falta decidir», reparto de ensamblados, preguntas 2 y 3 de `datos.md`, filas 20 y SP-10, fila «`AssemblyLoadContext` — sin verificar» |
| Manifiesto de control | Sección `TheGrass.ModApi` y pregunta 2 (`/create-control-manifest`) |
| Épicas e historias | `numeros-exactos/001`–`009` y `011`, `azar-determinista/008`, `registro-de-contenido/014` (ver «Migración»); huecos «Bloqueado (ADR-0021)» de siete épicas |
| `determinismo.md` y ficha de versión del motor | Runtime de referencia y ruta crítica de D11 |
| `/smoke-check` | Rutas críticas de D11 y D13 |

## Revisión
Hecha por la propia sesión (sin subagentes, por encargo); una revisión independiente queda para `/architecture-review` en otra sesión.
- **Godot y C# (lente del godot-csharp-specialist):** el contexto C es el único medido que funciona en editor y exportado; devolver el ensamblado del anfitrión desde `Load` es la forma documentada de compartir un contrato entre contextos. `LoadResourcePack` se usa como midió SP-10. Cuatro puntos quedan «sin verificar» y están en la tabla de compatibilidad y en D13: desmontar un `.pck`, leer su tabla sin montarlo, `AssemblyDependencyResolver` sin `.deps.json`, y los tres archivos de `--export-pack`. La separación se respeta: `Simulation` no gana reflexión, archivos ni reloj; `ModApi` solo la BCL. Riesgo añadido a «Riesgos»: script incrustado en un recurso. Resultado: sin bloqueos; CONCERNS por lo no verificado.
- **Arquitectura (lente del technical-director):** cubre los TR de la fila 20 de `vision-general.md` más TR-cult-003, TR-proc-005, TR-tiempo-013 y TR-datos-006 del encargo. Dos choques con texto aprobado, declarados y con salida (opción 3 de la skill: excepción anotada con nota posterior): el ensamblado de los tipos numéricos (ADR-0004) y el sitio del cargador (ADR-0011). Un cambio de letra en una especificación aprobada (regla 21) que solo puede aplicarse con `/propagate-design-change`. La lista de lectores no se fija: es deliberado, pero deja TR-mods-008 en `parcial` hasta que cada sistema aporte el suyo. Resultado: CONCERNS (nada bloquea el borrador; D1 conviene decidirla pronto).
- **Cobertura del encargo (comprobada al retomar la sesión):** contexto de carga (D3), anfitrión y choque 2 (D1, D2), superficie y F1 (D6, D7), F2 y manifiesto (D4, D5), ganchos y primera versión (D7), aislamiento y reintento (D8), guardado y huella (D9), `.pck` (D10), runtime (D11), MVP y vertical slice (D12), tests (D13). El esbozo de `IWorkCommands`, `IBuildingCommands` y `ModAlertData` es solo de forma: sus campos los fijan las historias de obras, edificios y avisos.
- **Sincronía con las especificaciones:** `modapi_min`, `modapi_max_excl`, `modapi_version`, `fallo_de_mod`, los estados «Con error» e «Incompatible» y la sección `mod:<id>` usan los nombres de las especificaciones y de los ADR. Nombres nuevos de este ADR: `mod.jsonc`, `requiere`, `version_min`, `presupuesto_operaciones_por_llamada`, `presupuesto_operaciones_inicio`, `aviso_tiempo_llamada_ms`, `mod_sin_respuesta_s`, `accion_de_mod`. **Aviso:** la regla 21 dice «tiempo excedido» y este ADR lo cambia por el presupuesto de operaciones. Nombres de comandos de edificios y obras: NOT ASSESSED (sus especificaciones no se leyeron; el esbozo de `IBuildingCommands` es orientativo).

## Notas posteriores
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin cambiar el texto anterior).** Nombres en inglés de la tabla de ADR-0026 (R4). Manifiesto (D4): `nombre`, `autor`, `descripcion`, `requiere`, `version_min`, `ensamblado` → `name`, `author`, `description`, `requires`, `min_version`, `assembly`; no cambian `id`, `version`, `modapi_min`, `modapi_max_excl`, `pck`, `mod.jsonc`, `user://mods/` ni `mod:<id>`. Aviso `fallo_de_mod` → `mod_failure`. `data/partida/mods` → `data/game/mods`. `presupuesto_operaciones_por_llamada` → `operation_budget_per_call`. `anadir_a`/`quitar_de` → `add_to`/`remove_from`. Los nombres que este ADR cita y la tabla no recoge (`presupuesto_operaciones_inicio`, `aviso_tiempo_llamada_ms`, `mod_sin_respuesta_s`, `accion_de_mod`) se derivan con la convención al implementarlos. Hasta que se cierren las historias M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos.

- **2026-12-06 (admin, segunda nota; decisión del usuario «Las notas a ADR aprobados»; resultado de `revision-arquitectura-2026-12-06.md`, M3; sin tocar el texto anterior).** Con ADR-0025 D1 (aprobado), `user://mods/` **cambia de sitio físico**: pasa a `%APPDATA%\The Grass\mods\`, y con él la caché de huellas que estaba en `user://`. La forma de la carpeta, el manifiesto y la huella no cambian. Las menciones a `user://mods/` del cuerpo se leen como esa carpeta; la ruta definitiva la fija la historia que active `use_custom_user_dir`.

- **2026-12-09 (admin; comandos 015, cerrada, `ModApi` 0.3.0; decisión del usuario del 2026-12-09; sin tocar el texto anterior).** «Interfaces»: en el esbozo, `CommandTicket(long Value)` y `CommandResult` se leen `ModCommandTicket(ModId, Sequence)` y `ModCommandResult`, porque los dos primeros nombres ya existen en `Simulation.Commands` con otro sentido (el resultado de validar, no el de aplicar). El ticket lleva el mod que emitió y la secuencia: el de otro mod da falso en `ICommandResults.TryGet(ticket, out ModCommandResult)` y se puede guardar. El resultado lleva `Applied`, `ReasonId` (ID de texto; vacío si se aplicó) y `ResultValue`. `ModCommandBridge` recibe la tabla de motivo a ID de texto; `Emit` y `TryGet` lanzan si se usan fuera de una llamada del mod; el ticket de una llamada descartada se reutiliza en la siguiente emisión (lo descartado no consume secuencia) y el mod debe olvidarlo. Aún no hay fachadas: con la primera de edificios u obras se completa CA-23e y se disparan TD-261 y TD-262.
