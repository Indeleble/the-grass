---
titulo: Spike — carga de mods con Godot 4.7.2 mono (SP-10)
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/mods.md
  - docs/20-arquitectura/datos.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0022-avisos.md
origen: SP-10 de vision-general.md (paquete R-07)
resultado: concluyente
---

# Spike: carga de mods con Godot 4.7.2 mono (SP-10)

## Pregunta
¿Puede un juego Godot 4.7.2 mono, **exportado para Windows**, cargar un mod de código que solo referencia `TheGrass.ModApi`, su `.pck` de recursos y un mod de datos JSONC compuesto sobre `data/`, y aislar un mod que falla o tarda sin cambiar el estado? Cinco partes (lista cerrada del encargo):
1. Contexto de carga: `Assembly.LoadFile`/`LoadFrom` frente a `AssemblyLoadContext` coleccionable, en el juego lanzado desde el editor y en el exportado. ¿Se descarga? ¿Conflictos de versión de dependencias?
2. Mod de código que solo referencia un `TheGrass.ModApi` de prueba (sin Godot ni Simulation): se carga, recibe un gancho de la fase 4 y emite un comando como dato.
3. `.pck` con `ProjectSettings.LoadResourcePack` en el exportado: orden, `replace_files = false`, carpeta propia por mod.
4. Aislamiento: excepción (capturada, aviso, comandos descartados) y mod que tarda (tiempo por llamada; ¿se puede cortar?; ¿es determinista?).
5. Mod de datos JSONC con añadir, sustituir y parchear (RFC 7396) sobre `data/`, validado con JsonSchema.Net 7.4.0 dentro del exportado (pregunta abierta 3 de `datos.md`: API, licencia y transitivas).

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-mods-001 | Mods de datos, de recursos y de código, cargados y versionados por `TheGrass.ModApi` | descripción, transversal técnico |
| TR-mods-002 | Los mods de código solo referencian ModApi; envían comandos, no escriben estado | CLAUDE.md |
| TR-mods-003 | Manifiesto, descubrimiento en la carpeta de mods, orden con dependencias (F2), ensamblado antes que su `.pck` | opciones y mods, reglas 14–18 |
| TR-mods-005 | Excepción o tiempo excedido: aviso y comandos pendientes descartados sin cambiar el estado; límites; reintento | opciones y mods, regla 21 |
| TR-mods-006 | Azar derivado de la semilla y gancho de guardado (solo se toca el determinismo del corte por tiempo) | partida/tiempo |
| TR-datos-006 | Capas de contenido: añadir, sustituir, parchear | `datos.md` |

TR-mods-004, 007 y 008 (versionado, opciones y teclas, puntos de extensión) no se miden: son de superficie, no de carga. Se citan en la recomendación.

## Decisiones que alimenta
ADR-0021 `TheGrass.ModApi`, carga y aislamiento de mods (Fable, vertical slice; no bloquea el MVP, decisión 13 de `vision-general.md`). Cierra la fila «`AssemblyLoadContext` coleccionable para mods de código — sin verificar» de `vision-general.md` y la pregunta abierta 3 de `datos.md` y 1 de `mods.md`.

## Restricciones
- Premisas de CLAUDE.md: los mods de código solo referencian ModApi (nunca Godot ni `Simulation`); un mod envía comandos; datos con esquema validado e IDs de texto.
- ADRs vigentes: ADR-0003 D10 (comandos de una llamada a un mod retenidos; solo pasan a la cola si la llamada termina bien), ADR-0007 (JSONC + JSON Schema 2020-12 con JsonSchema.Net 7.4.0 en `Content`; RFC 7396, listas enteras), ADR-0011 (ModApi no referencia Godot, `Simulation` ni `Presentation`; el cargador de mods es de `Game`), ADR-0012 (sección `mod:<id>`, no se toca aquí), ADR-0022 D9 (`fallo_de_mod` lo emite el anfitrión con clave (mod, día); el determinismo del fallo por tiempo lo decide ADR-0021).
- Determinismo exigido: misma semilla, mismos datos y mods → mismo resultado. Un corte por **reloj** que cambie el estado (descartar comandos) solo es aceptable si es determinista; se comprueba.
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: Windows 11 Home x64, .NET SDK 8.0.428 (runtime del juego: el que fija `Godot.NET.Sdk/4.7.2`, net8.0). **Otra sesión (spike de acequias) puede estar midiendo a la vez**: los tiempos son orientativos; este spike mide funcionamiento.
- Arranque: normal (SP-10 está en la lista de `vision-general.md`; no bloquea el MVP).
- Base de spikes: **v1.1**, parte `godot` (`BASE-VERSION.txt`); se quitan terreno, cámara y captura, que no hacen falta.
- Plantillas de exportación: no estaban instaladas. Se instalaron las oficiales de 4.7.2 mono (`Godot_v4.7.2-stable_mono_export_templates.tpz` de la release de GitHub), solo las de Windows x86_64, en `%APPDATA%\Godot\export_templates\4.7.2.stable.mono`. [PREGUNTA: aplicada la recomendada — instalarlas fuera del repo; sin ellas la parte «exportado» no se puede medir]

## Opciones
### Contexto de carga (parte 1)
- **A. `Assembly.LoadFile(ruta)`.** Lo que muestra la documentación de Godot 4.7 para mods con `.pck` («before loading the resource pack, you need to load its DLL: `Assembly.LoadFile("mod.dll")`», https://github.com/godotengine/godot-docs/blob/4.7/tutorials/export/exporting_pcks.rst). Cada archivo va a un contexto anónimo propio; las dependencias no se buscan en la carpeta del mod. Ganaría si basta y la identidad de los tipos de ModApi se conserva. Se descarta si no resuelve ModApi o las dependencias privadas del mod, o no se puede descargar (no se puede).
- **B. `Assembly.LoadFrom(ruta)`.** Contexto por defecto; resuelve dependencias en la carpeta del archivo. Mismo criterio que A.
- **C. `AssemblyLoadContext` coleccionable propio por mod** con `Load` que devuelve el ModApi del anfitrión (identidad compartida) y resuelve lo demás con `AssemblyDependencyResolver` en la carpeta del mod (https://github.com/dotnet/docs/blob/main/docs/standard/assembly/unloadability.md: descarga cooperativa; `Load` que devuelve `null` delega en el contexto por defecto). Ganaría si carga en editor y exportado, aísla versiones y se descarga. Se descarta si Godot no lo tolera.
- **C0. Igual que C pero con `Load` que devuelve siempre `null`** (la versión mínima de la documentación de .NET). Se mide como diagnóstico: análisis propio H2.

### Corte de un mod lento (parte 4)
- **T1. Reloj de pared tras la llamada** (`Stopwatch`): mide y avisa; no corta.
- **T2. Hilo aparte con `Join(límite)`**: el anfitrión deja de esperar; ¿el hilo se puede parar? (`Thread.Abort` no existe en .NET 5+, a comprobar).
- **T3. Presupuesto de operaciones** (propuesta nueva): ModApi cuenta las llamadas del mod a la API (lecturas y comandos) y corta al pasar el límite; determinista, pero no ve bucles que no llaman a la API.

### `.pck` (parte 3) y datos (parte 5)
Una sola opción cada una: `ProjectSettings.LoadResourcePack(ruta, replace_files)` y JsonSchema.Net 7.4.0 con composición RFC 7396 propia (ADR-0007). No hay alternativa que comparar; se comprueba que funcionan en el exportado.

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
Criterios funcionales (sí/no) salvo M6 y M9. Contextos de ejecución: **CON** (consola .NET, sin Godot: lo que usarían los tests y SimCli), **ED** (el juego lanzado con el binario del editor, `--path`, como F5 o el MCP) y **EXP** (juego exportado Windows x86_64 release, `--headless`). Máximo 3 pasadas por medida; todo sale de un único script `scripts/medir-mods.ps1`.

| Id | Métrica | Unidad | Cómo se mide | Escala | Criterio («sirve») | Origen |
|---|---|---|---|---|---|---|
| M1 | Carga del mod y `IMod` asignable al ModApi del anfitrión | sí/no por opción y contexto | la batería instancia `IMod` del mod y llama a `Initialize` | A, B, C, C0 × CON, ED, EXP | sí en ED **y** EXP | encargo (parte 1) |
| M2 | Descarga del contexto | sí/no y n.º de pasadas de GC | `Unload` + `WeakReference` del contexto, hasta 10 `GC.Collect` | C × CON, ED, EXP | sí (informativo: no hace falta en el MVP, `mods.md`) | `mods.md`, contexto de carga |
| M3 | Conflicto de versiones | versión de `SharedDep` que ven anfitrión y mod | anfitrión con `SharedDep` 1.0.0, mod con 2.0.0 | A, B, C × CON, ED, EXP | cada uno ve la suya sin error | encargo (parte 1) |
| M4 | Gancho de fase 4 y comando como dato | n.º de comandos en la cola tras N pasos | mod `ok`: un comando por llamada; 3 pasos | C × CON, ED, EXP | cola = 3 comandos del emisor `mod:ok`, con sus datos | ADR-0003 D10, ADR-0022 D9 |
| M5 | Excepción | capturada, aviso, comandos de esa llamada descartados, anfitrión sigue | mod `falla`: emite un comando y lanza | C × CON, ED, EXP | todo sí; la cola no tiene comandos de `falla` | TR-mods-005, regla 21 |
| M6 | Tiempo por llamada | µs (mediana y máx) | `Stopwatch` alrededor de cada llamada; 20 llamadas | `ok` y `lento` × CON, ED, EXP | dato (sin presupuesto aprobado: [PREGUNTA] límite, `mods.md` p. 3) | `mods.md` |
| M7 | ¿Se puede cortar? | sí/no por técnica | T2: `Thread.Abort` y si el hilo sigue vivo tras `Join`; T3: corte al pasar el presupuesto | `lento` y `bucle` × CON | dato | encargo (parte 4) |
| M8 | Determinismo del corte | n.º de llamadas cortadas por pasada | 3 pasadas con trabajo cercano al límite: T1 por reloj frente a T3 por operaciones | `lento` × CON | determinista = mismo recuento en las 3 pasadas | ADR-0022 D9 (lo decide ADR-0021) |
| M9 | `.pck` | carga; contenido de una ruta repetida con `replace_files` verdadero y falso; orden; carpeta propia | dos `.pck` (`mod_a`, `mod_b`) con `res://mods/<id>/…` y una ruta común `res://compartido/colision.txt` | ED, EXP | carga sí; `true` sustituye, `false` conserva; lo propio de cada mod accesible | encargo (parte 3) |
| M10 | Código dentro de un `.pck` | sí/no | escena del `.pck` con un GDScript que escribe una marca | ED, EXP | dato (riesgo: código que no pasa por ModApi) | análisis propio H5 |
| M11 | Datos | resultado de añadir, sustituir y parchear; errores de un mod inválido; hash de la composición | batería de datos con JsonSchema.Net 7.4.0 | CON, ED, EXP | resultado esperado, mismo hash en los tres contextos, el mod inválido da sus errores con archivo y clave | `datos.md`, ADR-0007 |
| M12 | Coste de la exportación | n.º de DLL y MB de la carpeta `data_*` | listado tras exportar | EXP | dato | `datos.md` p. 3 (transitivas) |

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: `modapi/` (ModApi de prueba, sin dependencias), `dep/v1` y `dep/v2` (`SharedDep` en dos versiones), `host/` (anfitrión en .NET puro: cargador A/B/C/C0, gancho de fase 4 con comandos retenidos, aislamiento, composición de datos con JsonSchema.Net), `mods/` (`ok`, `falla`, `lento`, `dep2`), `consola/` (batería sin Godot), `godot/` (la misma batería más `.pck`, en ED y EXP), `pcks/` (proyectos Godot de `mod_a` y `mod_b`, flujo del modder con `--export-pack`), `datos/` (base, mod válido, mod inválido) y `scripts/medir-mods.ps1`.
- Se corta: UI y gestor, manifiesto completo y orden F2 (solo id y versión), guardado, azar con clave, registro de opciones y teclas, Linux y macOS.
- Orden: primero M1 en ED y EXP (puede descartar opciones), después el resto.
- Tiempo máximo: una sesión. [PREGUNTA: aplicada la recomendada — sin usuario delante, el límite es esta sesión; si se agota, cierre parcial]
- Código: `prototypes/spike-mods/` · Salidas: `prototypes/spike-mods/resultados/`.

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-12-03 12:17 | a4a8aea | `scripts/medir-mods.ps1` | Windows 11 x64, Godot 4.7.2 mono; otra sesión podía estar midiendo | Abortada en el paso de `.pck` (fallo del script, `Latin1` no existe en PowerShell 5); salidas borradas |
| 2026-12-03 12:18 | a4a8aea + arreglo | ídem | ídem | CON y ED completos (pasada 1); EXP falló: la exportación .NET pide un `.sln` |
| 2026-12-03 12:19 | a4a8aea + arreglos | ídem | ídem | CON, ED y EXP completos (pasada 2 de CON y ED, única de EXP); commit de resultados c01ac38 |

## Resultados
Archivos: `prototypes/spike-mods/resultados/2026-12-03-1218-*` y `2026-12-03-1219-*`. CON = consola .NET sin Godot; ED = juego lanzado con el binario del editor (`--path`); EXP = exportado release Windows x86_64.

**Dato previo que lo explica casi todo:** Godot no carga el ensamblado del juego en el contexto por defecto, ni en el editor ni en el exportado.
| | CON | ED | EXP |
|---|---|---|---|
| Contexto del juego (y de ModApi y del anfitrión) | `Default` | `PluginLoadContext` de Godot | `IsolatedComponentLoadContext` (hostfxr carga el juego como componente) |
| `Default` contiene ModApi | sí | no | no (pero lo encuentra en la carpeta `data_*` si se le pide: carga una **segunda copia**) |
| Runtime | .NET 8.0.34 | **.NET 10.0.15** (el binario del editor usa el runtime más nuevo instalado) | .NET 8.0.34 (autocontenido, en `data_*`) |

| Métrica | Opción | CON | ED | EXP |
|---|---|---|---|---|
| M1 carga y `IMod` idéntico | A `LoadFile` | sí | **no**: `FileNotFoundException` de `TheGrass.ModApi` | **no**: carga, pero el mod ve otra copia de ModApi en `Default`; `IMod` no es el del anfitrión |
| | B `LoadFrom` | sí | **no** (ídem) | **no** (ídem) |
| | C0 contexto, `Load` → `null` | sí | **no** (ídem) | **no** (ídem) |
| | **C contexto coleccionable que comparte ModApi** | **sí** | **sí** | **sí** |
| M2 descarga (C) | | sí, 2 pasadas de GC (×2) | sí, 2 (×2) | sí, 2 |
| M3 SharedDep: anfitrión 1.0.0, mod 2.0.0 | C | mod ve 2, anfitrión 1 | ídem | ídem |
| | C0 / A / B | C0 y A: `FileNotFoundException` SharedDep 2.0.0; B: `FileLoadException` (ya hay 1.0.0 en `Default`) | no llega (M1) | no llega (M1) |
| M4 fase 4 → cola | C | 3 comandos `mod:ok:colocar_edificio(x=día,y=12)` | ídem | ídem |
| M5 excepción | C, `falla` + `ok` | capturada; 3 avisos `fallo_de_mod(falla,día)`; la cola solo tiene `mod:ok`; el anfitrión sigue | ídem | ídem |
| M6 µs por llamada (mediana / máx, n = 20) | `ok` | 0,2 / 3,1–3,5 | 0,1–0,7 / 4,2–4,9 | 0,2 / 4,3 |
| | `lento` (2000 lecturas) | 692 / 713–747 | 672–690 / 688–701 | 723 / 800 |
| M7 cortar | T2 hilo + `Join` + `Abort` | `Join` vence; `Thread.Abort` → `PlatformNotSupportedException`; `Interrupt` no lo para; **el hilo sigue vivo** | NO MEDIDO (solo CON, según la ficha) | NO MEDIDO (ídem) |
| | T3 presupuesto de operaciones | corta en la lectura 1001; comando descartado; 1,6 ms | — | — |
| M8 llamadas cortadas por pasada (3 pasadas × 20, límite = mediana medida) | T1 reloj | [20,20,20] y [20,20,20] | **[7,8,8] y [14,20,20]** | **[16,14,9]** |
| | T3 operaciones (límite 1000) | [20,20,20] ×2 | [20,20,20] ×2 | [20,20,20] |
| M9 `.pck` | | — | `true`: `colision.txt` pasa de `base` a `a`; `false` (mod_b): sigue `a`, y `res://mods/mod_b/hola.txt` sí se lee; recargar mod_b con `true` → `b`; `.tres` del mod carga | idéntico a ED |
| M10 GDScript dentro del `.pck` | | — | **se ejecuta** al instanciar la escena | **se ejecuta** |
| M11 datos | | composición esperada (adobe añadido, piedra sustituida, mijo parcheado con lista sustituida y `descripcion` borrada por `null`); hash `CCFD1B777E9DE09F`; mod inválido: 4 errores con archivo y clave | idéntico, mismo hash | idéntico, mismo hash |
| M12 exportación | | — | — | carpeta `data_SpikeGodot_windows_x86_64`: 190 DLL, 77 MB (runtime autocontenido). JsonSchema.Net 304 KB + JsonPointer.Net 25 KB + Json.More 54 KB + Humanizer 348 KB ≈ 0,7 MB; sin satélites de Humanizer; `System.Text.Json` es el del runtime (8.0.34) |

Otros datos:
- **Un `.pck` hecho con `--export-pack` (flujo normal del modder) trae, además de sus archivos, `project.binary`, `.godot/uid_cache.bin` y `.godot/global_script_class_cache.cfg`** (`resultados/…-pck-mod_a-rutas.txt`). Con `replace_files = true` sustituyen los del juego en `res://`. No se midió qué rompe (fuera de la lista cerrada; va a «Preguntas nuevas»).
- JsonSchema.Net 7.4.0 (versión de ensamblado 7.0.0.0): licencia MIT; transitivas JsonPointer.Net 5.3.1, Json.More.Net 2.1.1 y Humanizer.Core 2.14.1, todas MIT (nuspec de la caché de NuGet; https://github.com/json-everything/json-everything). Cargan en el exportado sin configuración (H6).
- Las plantillas de exportación no traen el envoltorio de consola en release con este preset: el exportado se lanzó con `SpikeGodot.exe --headless` y el informe se escribe a archivo.

NO MEDIDO: M7 en ED y EXP (la ficha lo fijó solo en CON; el mecanismo es del runtime, no de Godot). Linux y macOS (cortado en el plan). Lo que rompe un `project.binary` ajeno cargado con `replace_files = true` (pista nueva).

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| H1. `Assembly.LoadFile` (la documentación de Godot) basta para un mod que solo referencia ModApi | **REFUTADA** | Solo en CON. En ED no encuentra ModApi; en EXP carga otra copia y `IMod` deja de ser el del anfitrión (M1). La receta de la documentación vale para un mod sin API compartida |
| H2. En el juego lanzado desde el editor, el ensamblado del juego no vive en el contexto por defecto, así que un contexto cuyo `Load` devuelve `null` no encuentra ModApi o lo duplica | **CONFIRMADA, y más amplia** | ED: `PluginLoadContext`, no lo encuentra. **También en EXP** (`IsolatedComponentLoadContext`): lo duplica |
| H3. Un contexto coleccionable se descarga dentro de Godot si el anfitrión no guarda referencias | **CONFIRMADA** | 2 pasadas de GC en CON, ED y EXP (M2) |
| H4. Un mod que tarda no se puede cortar de forma preventiva en .NET 8 y un corte por reloj no es determinista | **CONFIRMADA** | `Thread.Abort` no existe; el hilo sigue vivo (M7). Mismo trabajo, distinto recuento por pasada: [7,8,8], [14,20,20], [16,14,9] (M8) |
| H5. Un `.pck` puede traer GDScript que se ejecuta al instanciar una escena (código fuera de ModApi) | **CONFIRMADA** | ED y EXP (M10) |
| H6. JsonSchema.Net 7.4.0 y sus transitivas cargan en el exportado sin configuración extra | **CONFIRMADA** | Mismo resultado y mismo hash en CON, ED y EXP; ≈ 0,7 MB (M11, M12) |

## Conclusión
Resultado: **CONCLUYENTE** (veredicto para ADR-0021: **SUFICIENTE**). Las cinco partes tienen respuesta en el exportado de Windows; los datos separan las opciones de carga sin ambigüedad.

1. **Contexto de carga.** Solo sirve **C: un `AssemblyLoadContext` por mod, coleccionable, cuyo `Load` devuelve el ensamblado de ModApi del anfitrión (`typeof(IMod).Assembly`) y resuelve el resto con `AssemblyDependencyResolver` en la carpeta del mod.** `LoadFile`, `LoadFrom` y el contexto mínimo funcionan en una consola (tests, SimCli) pero fallan en Godot, en el editor y en el exportado, porque Godot no carga el juego en `Default`. Que funcionen en los tests y no en el juego es la trampa: el test de integración de carga tiene que ir en el juego exportado o simular un contexto no por defecto. C se descarga (2 GC) y aísla versiones: el mod usa su SharedDep 2.0 con el anfitrión en 1.0.
2. **Mod de código.** Un mod que solo referencia ModApi (sin copiarlo a su carpeta) se carga, recibe la fase 4 y emite comandos como datos que entran a la cola con emisor `mod:<id>` (ADR-0003 D10, ADR-0022 D9).
3. **`.pck`.** `LoadResourcePack` funciona en el exportado tal como dice la documentación: `true` sustituye, `false` conserva lo ya montado y añade lo nuevo; el orden manda. Carpeta `res://mods/<id>/` por mod y `replace_files = false` dan aislamiento entre mods. Como los mods de código no referencian Godot (CLAUDE.md), la regla «ensamblado antes que su `.pck`» de la documentación (que es para scripts C# dentro del pack) no hace falta por ese motivo; se mantiene el orden por simplicidad. Dos riesgos medidos: el `.pck` del modder trae `project.binary` y cachés de `.godot/`, y **un `.pck` puede traer GDScript que se ejecuta** (código fuera de ModApi, sin comandos ni aislamiento).
4. **Aislamiento.** La excepción se aísla bien con captura por llamada y comandos retenidos. Un mod lento **no se puede cortar** de forma preventiva en .NET 8 (sin `Thread.Abort`; un hilo abandonado sigue consumiendo CPU). **Un corte por reloj que descarta comandos no es determinista** (mismo trabajo, recuentos distintos entre pasadas y entre ED y EXP): rompería la regla de que la misma semilla y los mismos mods dan el mismo mundo. Un **presupuesto de operaciones** contado en ModApi sí es determinista ([20,20,20] en todo), pero no ve un bucle que no llama a la API, que cuelga el paso.
5. **Datos.** Añadir, sustituir y parchear (RFC 7396, listas enteras, `null` borra) con JsonSchema.Net 7.4.0 dan el mismo resultado y hash en consola, editor y exportado; los errores salen con archivo y clave. Licencias MIT; 3 transitivas (ninguna sorpresa de `System.Text.Json`).

Hallazgo lateral: el juego lanzado desde el editor corre en **.NET 10.0.15** y el exportado en **.NET 8.0.34**. Afecta a la comparación de hashes entre el juego del editor y el exportado (`determinismo.md`), no a los mods.

Recomendación (la decisión es del usuario), por los datos:
- Carga: **C** (única que pasa M1 en ED y EXP). Sin alternativa real; `LoadFile` queda descartado para mods que referencian ModApi.
- Corte de tiempo: (1, recomendada) **medir por reloj solo para avisar** (aviso informativo, sin descartar comandos) y **cortar de forma determinista por presupuesto de operaciones** de ModApi, cuyo exceso sí descarta los comandos y emite `fallo_de_mod`; un bucle sin llamadas a la API se documenta como límite de la opción A (confianza en el modder). (2) Corte por reloj con descarte: más simple pero no determinista; exigiría que un fallo por tiempo no entre en el hash, lo que no cabe en ADR-0003 D10. (3) Ejecutar los mods en un proceso aparte: el único corte preventivo real; no medido y caro (IPC por paso).
- `.pck`: `replace_files = false` siempre para mods y contenido bajo `res://mods/<id>/`; la sustitución de recursos del juego, solo por datos (capas de `datos.md`), no por rutas de `res://`. Decidir qué se hace con GDScript dentro de un `.pck` (ver preguntas).
- Datos: confirma ADR-0007 tal cual en el exportado.

## ADR propuesto
- Título: ADR-0021 `TheGrass.ModApi`, carga y aislamiento de mods · Ubicación: `docs/40-decisiones/` (transversal) · TR: TR-mods-001, 002, 003, 005, 006 (determinismo del corte); TR-datos-006; cita TR-mods-004, 007, 008 · Alternativas para el contexto: C (recomendada) frente a `LoadFile`/`LoadFrom`/contexto mínimo (descartadas por M1); para el corte: operaciones + aviso por reloj, reloj con descarte, proceso aparte; para `.pck`: `replace_files = false` con carpeta por mod frente a sustitución libre de rutas.
- Lo que el spike deja fijado para el ADR (con la recomendada aplicada): [PREGUNTA: aplicada la recomendada — contexto C, un `AssemblyLoadContext` coleccionable por mod que comparte solo ModApi]; [PREGUNTA: aplicada la recomendada — el exceso de presupuesto de operaciones es el único corte que descarta comandos; el tiempo de reloj solo avisa]; [PREGUNTA: aplicada la recomendada — `replace_files = false` y `res://mods/<id>/` para todo `.pck` de mod].

## Preguntas nuevas
- [PREGUNTA] GDScript dentro de un `.pck` de mod: se ejecuta sin pasar por ModApi (M10). ¿Se rechaza al instalar (inspeccionar el `.pck` y negar `.gd`/`.gdc`/`.cs`), se permite como «código de presentación» con aviso, o se acepta por la opción A (confianza)? Recomendada: rechazar scripts en el `.pck` en la primera versión; el código entra solo por el ensamblado y ModApi.
- [PREGUNTA] El `.pck` de `--export-pack` trae `project.binary` y cachés de `.godot/`. Con `replace_files = false` no sustituyen nada; falta medir si basta o si el instalador debe rechazar rutas fuera de `res://mods/<id>/` (spike corto o criterio de la historia del cargador).
- [PREGUNTA] Valor del presupuesto de operaciones por llamada y del umbral de aviso por reloj (sin presupuesto de fotograma aprobado; M6 da 0,1–0,7 µs para un mod trivial y ~0,7 ms para 2000 lecturas). Política de reintento: el mod que falla, ¿sigue llamándose el día siguiente? (el spike lo siguió llamando; regla 21).
- [PREGUNTA] El runtime del juego lanzado desde el editor (.NET 10) no es el del exportado (.NET 8): ¿se fija el runtime del editor (`DOTNET_ROLL_FORWARD`/`global.json`) o se acepta que el hash de ED y EXP pueda diferir? Para `determinismo.md` y la ficha de versión del motor.
- [PREGUNTA] Test de carga de mods: como en consola todo «funciona», ¿el criterio de la historia del cargador exige una prueba en el exportado (o en un contexto no por defecto)?

## Revisión
Autorrevisión (sin agentes: el encargo no los pide y la sesión va sin subagentes).
- ¿Medición justa? Sí para lo funcional: la misma batería, los mismos mods y los mismos datos en los tres contextos, desde un único script; las opciones de carga se prueban en el mismo proceso en orden fijo (primero las aisladas; `LoadFrom` al final, porque contamina `Default`). Límite: los tiempos de M6 y M8 se tomaron con otra sesión posiblemente midiendo; por eso M8 compara recuentos y no tiempos. El límite de M8 (la mediana medida justo antes) es a propósito el caso más sensible; con un límite holgado el reloj cortaría menos, pero no sería más determinista.
- ¿La conclusión se sigue de los datos? Sí: C es la única que pasa M1 en ED y EXP; el no determinismo del corte por reloj se ve en los propios recuentos. La recomendación del corte por operaciones añade una propuesta de diseño (T3) que el spike midió solo con un mod que llama a la API; su hueco (bucles sin llamadas) está dicho.

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario al aprobar ADR-0021 (2026-12-03).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| P1 | Contexto C: un `AssemblyLoadContext` coleccionable por mod que comparte solo `ModApi`; `LoadFile` descartado | `docs/40-decisiones/adr-0021-modapi-y-mods.md` D3 (línea 120) | registro-de-contenido | 015 (Lista, vertical slice) | A |
| P2 | Mod de código que solo referencia `ModApi`, fase 4 y comandos con emisor `mod:<id>`; excepción aislada con comandos retenidos | `docs/40-decisiones/adr-0021-modapi-y-mods.md` D7 y D8 | bucle-y-hash; comandos | bucle-y-hash 023, 024; comandos 011 | A |
| P3 | Corte por presupuesto de operaciones (descarta y emite `fallo_de_mod`); el reloj solo se mide y se muestra en el gestor | `docs/40-decisiones/adr-0021-modapi-y-mods.md` D8 (línea 243) | bucle-y-hash | 025 (Lista, vertical slice) | A |
| P4 | `.pck`: `replace_files = false`, `res://mods/<id>/`, rutas ajenas y scripts rechazados (antes `[PREGUNTA]`) | `docs/40-decisiones/adr-0021-modapi-y-mods.md` D10 (línea 258) | registro-de-contenido | 017 (Lista, vertical slice) | A |
| P5 | Capas de datos (añadir, sustituir, parchear RFC 7396) con JsonSchema.Net; mismo resultado en consola, editor y exportado | ADR-0007; `docs/40-decisiones/adr-0021-modapi-y-mods.md` D2 | registro-de-contenido | 008, 013 (Lista) | A |
| P6 | Runtime: .NET 8 de referencia; no se fija el del editor; comparación de hash editor/SimCli como ruta crítica (antes `[PREGUNTA]`) | `docs/40-decisiones/adr-0021-modapi-y-mods.md` D11 (línea 270) | registro-de-contenido | 015 (cita D11) | A |
| P7 | El test de carga exige el exportado o un contexto no por defecto (antes `[PREGUNTA]`) | `docs/40-decisiones/adr-0021-modapi-y-mods.md` D13 | registro-de-contenido | 015 (CA-RC015-3 y ruta crítica del exportado) | A |
| P8 | Corte por reloj con descarte y mods en proceso aparte | `docs/40-decisiones/adr-0021-modapi-y-mods.md` «Alternativas consideradas» | — | ninguna | D (motivo: el reloj no es determinista; el proceso aparte no se midió y es caro) |
