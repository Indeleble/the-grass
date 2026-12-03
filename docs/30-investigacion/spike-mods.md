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
resultado: pendiente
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

## Resultados
Pendiente.

## Hipótesis del análisis propio
| Hipótesis | Estado | Dato |
|---|---|---|
| H1. `Assembly.LoadFile` (la documentación de Godot) basta para un mod que solo referencia ModApi | NO PROBADA | |
| H2. En el juego lanzado desde el editor, el ensamblado del juego no vive en el contexto por defecto, así que un contexto cuyo `Load` devuelve `null` no encuentra ModApi o lo duplica | NO PROBADA | |
| H3. Un contexto coleccionable se descarga dentro de Godot si el anfitrión no guarda referencias | NO PROBADA | |
| H4. Un mod que tarda no se puede cortar de forma preventiva en .NET 8 y un corte por reloj no es determinista | NO PROBADA | |
| H5. Un `.pck` puede traer GDScript que se ejecuta al instanciar una escena (código fuera de ModApi) | NO PROBADA | |
| H6. JsonSchema.Net 7.4.0 y sus transitivas cargan en el exportado sin configuración extra | NO PROBADA | |

## Conclusión
Pendiente.

## ADR propuesto
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.
