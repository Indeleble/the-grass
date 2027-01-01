---
titulo: Auditoría integral 2027-01-01, detalle
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/informes/revisiones/prompt-auditoria-integral.md
  - production/informes/revisiones/auditoria-integral-resumen.md
  - production/informes/revisiones/auditoria-integral-plan.md
  - production/informes/revisiones/auditoria-calidad-2027-01-01-tdd-flujo.md
---
# Auditoría integral: detalle

Sesión `r1317-auditoria-integral`, sobre `596b51ee3`. Solo lectura del proyecto: no se ha compilado, ni pasado tests, ni abierto el juego.

**Cómo se ha hecho.** Lectura de los scripts de `tools/`, hooks, configuración, métricas y memoria; los comprobadores sin compilación; y 18 pruebas de hooks, `preparar-sesion.ps1` e `integrar.ps1 -Comprobar` en un repositorio desechable, ya borrado. Dos agentes de solo lectura revisaron el código (`src/Game` y `src/WaterGpu`; guardado, mods, rendimiento y ADR). De sus hallazgos he comprobado en el código AI-07, AI-08, AI-10 y AI-11; en AI-12 y AI-13, solo una parte; los demás se citan como suyos.

**Etiquetas:** **[P]** probado en el repositorio desechable · **[V]** visto en código, git o registros · **[A]** leído por un agente, sin repetirlo yo · **[S]** sospecha.

## 1. Entorno

### 1.1 Estado de cada capacidad

| Capacidad | Estado | Evidencia |
|---|---|---|
| Reparto en worktrees y ramas | IMPLEMENTADA_Y_VERIFICADA | Más de 1.000 fusiones desde el 2026-12-11 (`auditoria-calidad…tdd-flujo.md`) |
| Reclamos de rutas | IMPLEMENTADA_Y_VERIFICADA, con huecos | [P] bloquea lo no reclamado y los solapes; 108 sesiones con ese bloqueo en los registros. Huecos: AI-06 |
| Dependencias entre historias | PARCIAL | `historias-lanzables.ps1` las lee, pero las fichas con letra (`058a`) no entran en su índice por número (`:28`). Nada impide lanzar una bloqueada |
| Límite de sesiones que compilan | SOLO_DOCUMENTADA | Está en la memoria; ningún script lo cuenta. El 2026-12-24 el sistema paró tres sesiones por memoria |
| Tiempo máximo y cancelación | FALTA | `lanzar-sesion.ps1` no tiene tope de tiempo ni de gasto |
| Recuperación de sesiones cortadas | PARCIAL | Se hace a mano y funciona (015h: cortada el 31 con 7 archivos sin commit e integrada después). No hay lista de cortadas: AI-15 |
| Revisión independiente | IMPLEMENTADA_Y_VERIFICADA, con huecos | 342 `previa-*`. `integrar.ps1` no comprueba quién la escribe ni sobre qué commit: AI-02 |
| Estados de las historias | IMPLEMENTADA_Y_VERIFICADA | `comprobar-epicas.ps1`: sin desfases. Otros 16 estados no los reconoce `contar-historias.ps1` |
| Topes (20 sin cerrar, revisión de módulo) | IMPLEMENTADA_SIN_VERIFICAR | Bloquean desde hoy (`f1194e9fc`). Hoy hay 57 sin cerrar |
| Documentos aprobados protegidos | PARCIAL | [P] bloquea `Edit` y `Write`; la shell no pasa por el hook |
| Aprobación de lo destructivo | PARCIAL | Las reglas `ask` sí paran: 154 rechazos en los registros mirados. Van por el comienzo literal de la orden |
| Pruebas antes de fusionar | PARCIAL | Las pasa la sesión. Nadie prueba el resultado de la fusión: AI-03 |
| Detección de deuda | PARCIAL | `comprobar-deuda.ps1` avisa. `-Vencidas` lista 28 deudas medias con archivos tocados después |
| Copia de seguridad | FALTA (en la práctica) | AI-01 |
| Medida del gasto | PARCIAL | AI-14 |
| Carga de mods de código | FALTA (prevista) | El anfitrión existe; el cargador, no. Hoy no se carga código ajeno |
| LangGraph, bases de datos, Docker, telemetría | NO_APLICA | Git, los worktrees y el registro de reclamos ya cubren cola, estado y trazas para una persona y un PC |
| Integración continua en la nube | NO_APLICA hoy | El problema real es AI-03 y se resuelve en local |

### 1.2 Orquestación
- **Qué funciona:** `integrar.ps1` para antes de tocar nada, aborta la fusión si hay conflicto y libera los reclamos. El registro usa un cerrojo.
- **Un cerrojo olvidado** tras un corte bloquea los reclamos hasta borrarlo a mano; el error lo explica (`reclamos-comun.ps1:78`).
- **Concurrencia:** el límite real es la memoria. El equipo tiene 31,7 GB, con unos 18 ocupados de base según la memoria del proyecto.

### 1.3 Agentes
- **Uso real:** en los 1.562 registros más recientes (desde el 2026-12-19) aparecen 7 de los 16 agentes: sombreadores 14, `qa-tester` 5, Godot C# 2, `technical-director` 2, y `ux-designer`, `world-builder` y `art-director` 1 cada uno. Los otros 9 no aparecen. Encaja con la norma de no usar subagentes.
- **Independencia:** la revisión es otra sesión con el contexto limpio. La diferencia con la revisión de la principal ya está medida: halla algo en el 91 % de las ramas de presentación, frente al 11 %.
- **Duda:** se escribe como `[PREGUNTA: aplicada la recomendada…]`. Una sesión sin ventana no puede preguntar, así que decide y lo cuenta después.

### 1.4 Contexto y conocimiento
- **Siempre cargado:** unos 53 KB: `CLAUDE.md` 6, reglas 38 (27 son `sesiones.md`) y el índice de memoria 9. Buena parte de `sesiones.md` solo la usa la principal.
- **Memoria:** 109 archivos, 390 KB, fuera de git. Ver AI-13.

### 1.5 Quién puede cambiar qué

| Elemento | Freno real hoy | Falta |
|---|---|---|
| ADR y especificaciones aprobadas | Hook al editar; modo admin | La shell. La principal con `-Admin` no deja constancia aparte del commit |
| `tools/`, `.claude/`, `CLAUDE.md` | Reservado a la principal; `integrar.ps1` lo comprueba por el diff | La principal cambia `tools/` sin revisión de otro. Hoy ha cambiado `integrar.ps1` así, con 8 casos de prueba (`f1194e9fc` y memoria) |
| Contrato `ModApi` | Lista dorada y test | `integrar.ps1:321` solo avisa |
| Formato de guardado | Tests | Ninguna aprobación específica; hoy no hay partidas que romper |
| Dependencias (`.csproj`) | Norma escrita | Ningún script avisa de un paquete nuevo |

**Trazabilidad:** buena. De los 3.000 últimos commits de `main`, 2.897 dicen qué modelo los hizo y 103 no; las fusiones nombran la sesión. El porqué está en ficha, previa e informe. Los prompts de las sesiones se quedan en carpetas temporales y no se guardan.

## 2. Proyecto

**Premisa corregida.** El encargo habla de 40 km y miles de colonos. El diseño aprobado dice 4 km en el MVP, 4-8 km después y 500 colonos (presupuesto medido con 1.000) [A: `rendimiento.md`, `map_generation.schema.json:26`]. A 40 km serían 400 millones de celdas y haría falta otra arquitectura. No es un defecto: si se quiere ese tamaño, es una decisión nueva.

### 2.1 Godot, C# y GPU [A]
- **Bien:** cierre normal, bajas de eventos, barreras entre pasadas, hilos de la vista previa y subidas con tope por fotograma.
- **Mal:** los caminos de fallo. Con la máquina sana todo va; si falla la GPU, un recurso o se cierra antes de tiempo, no hay salida ordenada (AI-10 a AI-12).
- **Menores, sin repetir las acequias:**
  - Lecho editado subido celda a celda (`GpuWaterBed.cs:46`) y arreglos nuevos en cada pasada (`GpuCompute.cs:92`).
  - Reparto solo en X: 62.500 grupos a 4 km, con 65.535 garantizados (`GpuCompute.cs:95`). **Impide mapas mayores sin cambiarlo.**
  - `_gpus` no se vacía (`GpuWaterPort.cs:20`); pruebas visuales que pueden colgarse (`DugTrial.cs:100`); cierre sin tope (`ThreadedSimulationRunner.cs:188`).

### 2.2 Guardado, determinismo y mods
- **Guardado:** escritura atómica, detección de corrupción y cabecera completas y con tests. No está conectado al juego (AI-07). Los lectores de versiones anteriores no se alcanzan (K1, ya anotado) y una versión vieja se mostraría como «dañada» [A].
- **Determinismo:** buena base. La igualdad solo se promete en la misma máquina y con el mismo solver, y solo se ha medido en un portátil [A].
- **ModApi 0.5.0:** contrato mínimo, vigilado por lista dorada. Antes de cargar mods ajenos faltan aviso al jugador, inspección, presupuesto y TD-310.

### 2.3 Rendimiento [A, cifras de informes del proyecto]

| Qué | Cifra | Lo que no dice |
|---|---|---|
| Paso con agua en procesador | ~180 ms | Con 0 colonos |
| Paso de agua en GPU, embalse de 30 m | 1.073-1.263 ms | Caso extremo, RTX 4070 |
| Terreno en GPU | 1,04 ms | Sin edificios, plantas ni colonos |
| 1.000 colonos | p99 ≤ 0,4 ms | Carga sintética, sin rutas ni agua |
| Rutas con 500 colonos | p99 de 33 ms frente a 3 | Prototipo |

No se ha medido la tarjeta mínima ni otra CPU. El hash completo se calcula dos veces al día también dentro del juego (`SimulationWorld.cs:95`), sin medida.

### 2.4 Documentos contra código [A]
Muestra de unos 12 ADR: los de agua, bucle, entidades y publicación están en el código; humedad, rutas, avisos, microclima y cargador de mods, en parte o sin hacer, como está previsto. En 0012, 0014, 0020 y 0021 las correcciones están en «Notas posteriores» y el cuerpo, leído solo, engaña.

## 3. Testing

| Tipo | Qué hay | Falta |
|---|---|---|
| Unitarias e integración | 17.502 pasadas hoy en verde (`2027-01-01-bateria.md`) | Cobertura (medida 4, decidida) |
| Godot | Nada sobre `src/Game`. Arnés de GPU y escenarios visuales aparte | La batería no los ejecuta |
| Persistencia | Corrupción, ida y vuelta, escritura atómica | Partidas de muestra de versiones anteriores |
| Soak | 6 informes y línea base | Está caducada y no construye nada: AI-04 |
| Rendimiento | Medidas sueltas; tests de tiempo inestables | Ya en la auditoría de hoy |
| Referencia (golden) | Superficie de ModApi, hashes, 4 entradas visuales esperadas | Partidas de referencia con órdenes |

- **Dependencias externas:** ninguna red en los tests según sus normas. El arnés de GPU necesita tarjeta.
- **Entorno:** `settings.local.json`, el SDK, Godot y Terrain3D no salen del repositorio; las rutas `C:\GameDev\…` van escritas en los scripts. No se ha probado a montarlo en otro PC.
- **¿Puede un agente debilitar un test sin que se note?** Sí, para los scripts (AI-09). He mirado por título los commits que quitan más de 60 líneas netas de un archivo de test desde el 2026-12-20: son 6 y, por lo que dicen, son traslados o reversiones. No he abierto su contenido.

## 4. Hallazgos

Esfuerzo: S (una sesión corta), M (una historia), L (varias).

### CRÍTICO
**AI-01 · Continuidad · Todo el trabajo desde el 9 de diciembre está en un solo disco** [V]
- **Evidencia:** `origin/main` es `a935cb092` (2026-12-09); `git rev-list --count origin/main..main` da 7.728 de 10.527 commits. Fuera de git están la memoria (390 KB) y `uso-de-sesiones.csv`, que `.gitignore` excluye.
- **Consecuencia:** un fallo del disco, un robo o un borrado pierde el 73 % de los commits. Los worktrees no son copia: comparten `.git`.
- **Causa:** «no subir sin permiso» y nadie lo pide periódicamente. Ya se avisó al usuario, según la memoria.
- **Recomendación:** comprobar que el repositorio es privado (no he podido: no está `gh`) y subir `main`. Después, subida o `git bundle` a otro disco cada día de trabajo, con la memoria incluida. **S. Prioridad 1. Necesita permiso.**

### ALTO
**AI-02 · Control · La aprobación de la revisión no está atada a lo revisado** [P]
- **Evidencia:** `integrar.ps1`, `Test-RevisionPrevia`. En el repositorio desechable **dejó pasar** tres casos: previa escrita por la propia rama, previa sin la línea «Hallazgos abiertos» y código cambiado después de la aprobación. Sí paró la falta de previa y los hallazgos abiertos.
- **Consecuencia:** el freno principal depende de la buena fe. No consta que haya pasado: la auditoría de hoy no halló código posterior a la última revisión desde el 20 de diciembre.
- **Recomendación:** exigir `Commit revisado: <sha>` y que no haya cambios en `src`, `data`, `tests` o `tools` después; exigir la línea de hallazgos; exigir que la previa no venga en commits de la propia rama. **S. Prioridad 2.**

**AI-03 · Integración · Nadie compila ni prueba el resultado antes de que esté en `main`** [P, V]
- **Evidencia:** `integrar.ps1` no llama a `dotnet`; una rama con C# que no compila superó la comprobación. Entre las dos últimas baterías hubo 58 fusiones, y un hueco anterior fue de 236.
- **Consecuencia:** dos ramas correctas por separado pueden romper `main`; las siguientes sesiones parten de ahí y hay que buscar la culpable entre decenas.
- **Recomendación:** tras fusionar código, compilar y pasar las rápidas (unos 2 min según `tiempos-2026-12-26.md`) antes de lanzar nada desde ese `main`. Un tope: batería completa como mucho cada 15 fusiones con código. **S. Prioridad 3.**

**AI-04 · Testing · El soak no puede detectar hoy una regresión y no ejercita las obras** [V]
- **Evidencia:** las dos líneas base no coinciden entre sí (`dataHash` `ba4cc911…` y `6ea6364d…`; día 1 12:00 `53c88b32…` y `b51f042d…`), y la referencia vigente es `535b9d6f…` (`sesiones.md`). El último soak dice «SimCli no confirma encargos: no ejercita zanjas, muros ni pasarelas».
- **Consecuencia:** el próximo soak dará diferencia esperada y no distinguirá un defecto. Lo que más se programa (acequias, obras) no pasa nunca por una partida larga.
- **Recomendación:** renovar la línea base con permiso cuando cierren 056-059, y una partida de referencia con órdenes. SimCli ya lee grabaciones (`--recording`), así que puede bastar con preparar una. **M. Prioridad 4.**

**AI-07 · Proyecto · El juego no guarda ni carga** [V, anotado]
- **Evidencia:** las llamadas a `AtomicFileWrite.Begin`, `SaveFileWriter.Write` y `SessionLoad.Load` no aparecen en `src/` ni en `tools/` fuera de su propia definición. Historia guardado 015 `Lista`; TD-525 y TD-486.
- **Consecuencia:** cada sistema nuevo añade estado a un guardado que nadie usa; los fallos saldrán todos juntos.
- **Recomendación:** adelantarlo: 018, 015 (SimCli) y luego el juego. Da además partidas de muestra para AI-04. **L. Prioridad 6.**

**AI-08 · Rendimiento · Un paso de agua entero va a la GPU en un fotograma** [V, anotado]
- **Evidencia:** `WaterProcesses.cs:728` pide `Advance(int.MaxValue)`. TD-485 y TD-490; 1.159 ms con embalse de 30 m.
- **Consecuencia:** tirones de más de 1 s con agua honda. **[S]** En una tarjeta más lenta podría pasar del límite de Windows (unos 2 s) y caer el juego: esto no estaba anotado.
- **Recomendación:** hidrología 046b, ya `Lista`, antes que agua nueva. **M. Prioridad 5.**

### MEDIO
| Id | Hallazgo y evidencia | Consecuencia | Recomendación | Esf. |
|---|---|---|---|---|
| **AI-05** Orquestación | [P] `preparar-sesion.ps1` da por bueno un directorio que existe sin ser worktree: responde «se reutiliza» y git ve la rama `main`. Hay 21 carpetas así | Una sesión con un nombre repetido trabajaría sobre `main`, tomada por principal. Puede que falle antes por no encontrar `.mcp.json` [S] | Comprobar `.git` en la carpeta y parar. Borrar las 21 carpetas tras mirarlas | S |
| **AI-06** Seguridad | [P] Los hooks dejan pasar `src/Simulation/../../CLAUDE.md`, no ven lo escrito por shell y, si fallan, permiten (registro roto). Todas las sesiones corren con `bypassPermissions`. Las reglas `ask` miran el comienzo: por su texto, `git -C <ruta> reset --hard` o `git checkout -- .` no encajan | `integrar.ps1` frena lo que llega por la rama, pero no lo escrito directamente en la raíz o en `.git`, que comparten todas | Normalizar la ruta en el hook; fallar cerrado si el registro no se lee; un hook de shell corto para órdenes destructivas de git y borrados fuera del worktree. La copia (AI-01) es la red de verdad | S-M |
| **AI-09** Testing | [V] Ningún script compara aserciones, `Skip`, `Explicit`, tolerancias ni líneas base entre la rama y `main` | Un test aflojado depende solo de que el revisor lo vea | Aviso en `comprobar-antes-de-revisar.ps1` y lista obligatoria en la previa | S |
| **AI-10** Proyecto | [V] Si falla la creación del agua en GPU no se pasa al procesador: `GpuWaterPort.cs:126` solo captura `NotSupportedException`; falta de memoria o compilación del sombreador lanzan otra [A] | El juego no arranca en esas máquinas | Excepción propia de «GPU no disponible», con aviso | S-M |
| **AI-11** Proyecto | [V] `ValleyView._Process` vuelve a llamar a `Start` mientras `_feed` sea nulo; si `Start` falla a medias se repite cada fotograma y deja un hilo cada vez [A] | Cielo vacío sin aviso | Capturar, avisar y salir | S |
| **AI-12** Proyecto | [V] Cerrar mientras se crea la partida: `SessionHost.cs:86-92` no espera ni libera el agua. [S] posible caída | Fuga y posible caída al salir | Cancelar o esperar con tope | S |
| **AI-13** Conocimiento | [V] `estado.md` se llama «fuente única» y mezcla fotos del 2026-12-11 al 30 y «sin commit en main» del 17. El índice de memoria marca dos notas distintas como «LEER PRIMERO» y mantiene juntas «lanzar siempre», «no lanzar» y «sin tareas nuevas». `tests/README.md` dice que no hay remoto | Cada sesión principal decide qué orden manda; una equivocada lanza o para trabajo | Reescribir `estado.md` en una página; una sola nota de órdenes vigentes; archivar lo cerrado | S |
| **AI-14** Coste | [V] El CSV suma 3.291 USD en 2.140 lanzamientos (27 días), pero unas 200 filas traen un coste imposible para sus tokens (2 turnos, 9 s, 10,39 USD): parecen acumulados de sesiones reanudadas. No incluye la principal ni las sesiones cuya salida no se pudo leer | No se sabe cuánto cuesta una historia. El exceso que recalculo ronda 460-480 USD, con precios de la memoria y uno supuesto para Sonnet | Guardar el identificador de sesión y calcular la diferencia; anotar también los fallos | S |
| **AI-15** Recuperación | [V] Seis ramas paradas con 22 commits sin integrar y sin reclamo: `r748` (12), `r1021-056` (4), `r754` (3), `r323`, `r1032` y `r487` (1 cada una) | Trabajo hecho que envejece; volver a unirlo cuesta más cada día | Decidir una a una: terminar, archivar o descartar. Aviso en `estado.md` con ramas de más de 3 días | S |
| **AI-16** Orquestación | [V] `lanzar-sesion.ps1` no tiene tope de tiempo ni de gasto, y si la salida no es JSON no deja fila | Una sesión colgada ocupa memoria hasta que alguien mira | Parámetro de tiempo máximo y fila con el motivo | S |
| **AI-17** Determinismo | [A] El juego usa la GPU; SimCli, tests y soak, el procesador. Las grabaciones no dicen cuál. Nunca se ha comparado en otra máquina | Un fallo de agua del jugador puede no repetirse en SimCli | Anotar el solver en la grabación; ejecutar un día en otra CPU | S |
| **AI-18** Guardado | [V] `StateSectionSet.FromCopies` solo exporta. [A] El hash que exige el pie se calcula aparte, sobre el mundo vivo: si avanza un paso, el archivo nace incargable | Latente hasta guardar en segundo plano | Calcularlo sobre la copia, antes de AI-07 | S |
| **AI-19** Rendimiento | [A] Ninguna medida con colonos reales. Lo bajo de ALTO a MEDIO: el MVP va sin colonos (D129). Tampoco se ha medido el hash dentro del juego | El presupuesto de población es teórico | Medir en la primera historia que monte fundadores; medir el hash ya | S-M |

### BAJO e INFORMATIVO
| Id | Hallazgo | Recomendación |
|---|---|---|
| **AI-20** BAJO | 9 de 16 agentes sin uso desde el 19 de diciembre | Retirarlos del listado; git los conserva |
| **AI-21** BAJO | 28 deudas medias con archivos tocados después de anotarse; el aviso no distingue si su disparador se cumplió | Una pasada de triaje junto al próximo cierre |
| **AI-22** BAJO | Cambiar `ModApi` sin subir versión solo avisa | Que `integrar.ps1` ejecute el script y pare |
| **AI-23** BAJO | ADR con el cuerpo corregido solo en notas (0012, 0014, 0020, 0021) | Resumen vigente al principio, con permiso |
| **AI-24** BAJO | Menores de GPU y recursos del apartado 2.1 | Una historia de limpieza; el reparto en X, antes de mapas mayores |
| **AI-25** BAJO | Los prompts de sesión no se guardan | Copiarlos junto al informe |
| **AI-26** INFORMATIVO | Coste de revisar: las sesiones con «previa», «repaso» o «revision» en el nombre son unas 650 y suman 775 USD, el 24 % del CSV. Con un 91 % de ramas con hallazgos, compensa | Mantenerlo |

**Discrepancias con las auditorías de hoy:** ninguna de fondo. Aquel informe dice que la revisión aprobada se cumple casi al 100 %: es cierto por costumbre, pero AI-02 muestra que el script no lo garantiza.

## 5. No mirado
- Nada en ejecución: juego, SimCli, tests, arnés de GPU, pérdida de dispositivo ni el montaje en otro PC.
- El sombreador del terreno entero, `PoEntryMapper`, las escenas de prueba y el arnés.
- 17 ADR, solo de pasada o nada; el contenido de las especificaciones; la calidad de cada skill.
- Las reglas `ask` se juzgan por su texto y por los rechazos registrados; no se ha lanzado una orden destructiva.
- El registro de deuda (532 identificadores) y `hallazgos-abiertos.md`, solo por búsqueda.
