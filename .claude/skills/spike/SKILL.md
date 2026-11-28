---
name: spike
description: "Investigación técnica con medición: una pregunta técnica (rendimiento, determinismo, elección de ECS, Terrain3D, carga de mods…), sus requisitos TR, restricciones, opciones, métricas y criterios fijados antes de medir, un prototipo desechable en prototypes/spike-<slug>/ y una conclusión que propone el ADR. Nunca decide ni escribe el ADR. Las preguntas de diseño o de sensación son de /prototype."
argument-hint: "R-0N | \"<pregunta>\" [--sistema <sistema>/<subsistema>] | continuar <ruta> | cerrar <ruta>"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, WebSearch, WebFetch, AskUserQuestion, Agent, Bash(dotnet *), Bash(git rev-parse *), Bash(git status*), Bash(git log *), Bash(powershell -NoProfile -File *nuevo-spike.ps1*), Bash(powershell -NoProfile -File *instalar-terrain3d.ps1*), Bash(C:/GameDev/Godot_4.7/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe *)
model: opus
---

# Spike

Skill propia (paquete §3 y §9): "ficha de investigación técnica (pregunta, restricciones, opciones, prototipo, métricas, conclusión que acaba en ADR)". Cada spike vive en `investigacion/` de su subsistema o, si es transversal, en `docs/30-investigacion/`, y termina en un ADR que aprueba el usuario.

**Reparto:**
- `/prototype` → ¿funciona para el jugador? (diseño, sensación). PROCEED / PIVOT / KILL.
- `/spike` → ¿se puede, cuánto cuesta, cuál de las opciones? (técnica). Datos y una propuesta de ADR.
- `/architecture-decision` → la decisión. Lee la conclusión del spike.
- `/perf-profile` → mide el código que ya existe en `src/`; `/spike` mide alternativas antes de que exista.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/docs.md`, `.claude/rules/codigo.md` y `.claude/rules/shell.md`.
- **El spike informa; el usuario decide.** Ordena las opciones según los datos, pero nunca elige la ganadora de una decisión con coste (ECS, CPU o GPU, Terrain3D o propio, formato de datos…). El ADR lo redacta `/architecture-decision`.
- **Criterios antes que datos.** Las métricas y lo que cuenta como "sirve" se fijan con el usuario antes de medir. No se mueven después para que una opción quede bien; si hay que cambiarlos, se anota el cambio y el porqué.
- **Sin umbrales inventados.** Si falta un presupuesto aprobado (hardware y FPS objetivo siguen abiertos en R-04), el valor medido se informa como dato y el criterio queda `[PREGUNTA]`.
- **Hallazgo frente a análisis propio.** Lo que el paquete marca "análisis propio" es una hipótesis: el spike la da por CONFIRMADA, REFUTADA o NO PROBADA, nunca por buena sin medirla. Todo dato de documentación lleva su URL (Context7 si está en `.mcp.json`; si no, WebFetch).
- **El código del spike es desechable** (`CLAUDE.md`, excepción de TDD para prototipos): no entra en `src/`, no se copia ni se refactoriza hacia allí, y no referencia `src/` (copia lo que necesite).
- Dependencias de terceros (Terrain3D, librerías de ruido, Arch, Friflo…): solo dentro de la carpeta del spike, con licencia, versión, último mantenimiento y compatibilidad con Godot 4.7.2 y el .NET fijado anotados en la ficha. Adoptarlas en `src/` es cosa del ADR. Instalar un paquete pide OK.
- Antes de crear la ficha, la carpeta del código o cualquier archivo: "¿Puedo…?".

## Ahorro de tokens (decisión del usuario, 2026-11-28)
- **Una sola espera.** Las medidas se lanzan desde un único script del spike (`scripts/medir-*.ps1`) que ejecuta toda la tanda y escribe cada resultado en `resultados/`. Se lanza una vez (en primer plano con tiempo máximo, o en segundo plano esperando su único aviso) y se analiza al terminar. **Prohibido** vigilar con monitores, sondear la salida o hacer esperas cortas repetidas: cada despertar recarga todo el contexto.
- **Lista cerrada.** La ficha fija antes de medir la lista de medidas y el número máximo de pasadas por medida (3 por defecto). Lo que no está en la lista no se mide; las pistas nuevas van a «Pendiente», no se persiguen en este spike.
- **Lectura por secciones.** Las fichas y especificaciones previas se leen por encabezado (Grep de `^## `), no enteras, salvo la ficha del spike anterior directo.
- **Commit de cada resultado** en cuanto existe, para no perder nada si la sesión se corta.
- **Antes de abrir otro spike del mismo tema**, la principal pide una síntesis sin medir (una sesión corta que lea las conclusiones y diga qué falta de verdad para decidir). Sin esa síntesis no se lanza el siguiente.

## Modos
- `R-0N`: spike del paquete. Lee su sección de §9 (`C:\GameDev\_arranque\paquete-the-grass.md`; si no se puede leer, pide al usuario la pregunta) como punto de partida: requisitos, hallazgos, análisis propio, spike propuesto y preguntas abiertas.
- `"<pregunta>"`: spike nuevo. `--sistema` dice el subsistema; sin él, pregunta si es transversal.
- `continuar <ruta>`: reanuda desde el `## Registro de ejecución` de la ficha.
- `cerrar <ruta>`: solo la fase 7.

## 0. ¿Toca ahora?
Orden del usuario (§9): **ningún spike arranca antes de tener la descripción del juego y las especificaciones base aprobadas**; R-01 y R-04 van primero y juntos (comparten rejilla del terreno e hidrología); R-02 y R-03, más adelante. Comprueba:
- `docs/00-vision/descripcion-del-juego.md` existe.
- La especificación del subsistema del spike (y las de sus dependencias, según `docs/10-sistemas/mapa-de-sistemas.md`) tiene `estado: aprobado`.
- Si es R-02 o R-03 y R-01/R-04 no están cerrados, dilo.
Si algo falla, dilo y pregunta si sigue igualmente. Si el usuario dice que sí, se anota en la ficha ("Arrancado antes de… por decisión del usuario, <fecha>").

## 1. Pregunta y requisitos
- **Una** pregunta técnica, con forma comprobable: "¿Puede X con Y cumplir Z en W?". Si es de diseño, remite a `/prototype` y para. Si son varias, se parte en varios spikes o en partes con su propia sección (R-04 tiene tres).
- **Requisitos que lo motivan:** TR-IDs de `docs/20-arquitectura/requisitos-tecnicos.md`. Si el registro no existe o no los tiene, cita la sección del paquete o la premisa (§15a) y marca `[PREGUNTA] falta el TR` para `/create-architecture`.
- **Decisiones que alimenta:** los ADRs previstos en `docs/20-arquitectura/vision-general.md` o, del paquete, las D1–D5 de R-04 y similares.

## 2. Restricciones
- Premisas de `CLAUDE.md`: `Simulation` en C# puro sin Godot, RNG con semilla inyectada y sin `DateTime` ni `Random` globales, valores en `data/`, mods vía `TheGrass.ModApi`, agua en todo el mapa.
- ADRs `aprobado` del dominio (cabeceras y `## Decisión`) y `manifiesto-de-control.md` si existe. Una opción que los contradiga se puede medir, pero la ficha lo dice.
- Determinismo: misma semilla y mismos datos → mismo hash en la misma máquina. **No** se exige igualdad entre PCs (respuesta del usuario, R-04 D2); lo que vaya en GPU se compara con una referencia en CPU por tolerancia (conservación de masa, rangos).
- Máquina de medición: SO, CPU, RAM y GPU (de `dotnet --info` y lo que el usuario confirme). El hardware objetivo sigue siendo `[PREGUNTA]` de R-04.

## 3. Opciones
Para cada candidata: en qué consiste, de dónde sale (hallazgo con URL / análisis propio / propuesta nueva), qué la haría ganar, qué la descartaría, y dependencias con su licencia. Incluye siempre la opción más simple que podría bastar. Contrasta en la documentación lo que se pueda antes de construir: un dato documentado que descarta una opción ahorra medirla.

## 4. Métricas y criterios (con el usuario, antes de medir)
Tabla: métrica, unidad, cómo se mide (comando exacto), escala o carga (p. ej. mapas de 4, 8 y 12 km), criterio o umbral y de dónde sale ese criterio. Reglas de medición:
- Build `Release`, calentamiento antes de medir, varias repeticiones; se informa mediana y máximo, no la mejor.
- La misma carga y la misma semilla para todas las opciones. En comparativas (ECS) el trabajo de referencia es idéntico y escrito de forma idiomática en cada opción; si una recibe más esfuerzo de optimización, se anota.
- Determinismo: dos ejecuciones con la misma semilla, hash del estado comparado.
- Memoria: crecimiento relativo dentro de la ejecución.
Pide OK a la tabla con `AskUserQuestion`.

## 5. Plan y tiempo
3–6 puntos: qué se construye, qué se corta (UI, arte, guardado, robustez…), en qué orden (primero lo que puede descartar opciones) y un **tiempo máximo propuesto** que fija el usuario. Si se agota, se cierra con lo medido (fase 7, resultado parcial) en vez de alargarlo en silencio.
Pide OK al plan. Escribe entonces la ficha (`references/plantilla.md`) con `estado: borrador`:
- de subsistema: `docs/10-sistemas/<sistema>/<subsistema>/investigacion/spike-<slug>.md` (si la carpeta del subsistema no existe, para: el árbol lo crea `/desglosar-vision`);
- transversal (ECS, formato de datos…): `docs/30-investigacion/spike-<slug>.md`.

## 6. Construir y medir
**Antes de construir** lee `prototypes/catalogo.md` (piezas reutilizables de spikes anteriores, con sus defectos conocidos y si están en la base) y `prototypes/base/README.md` (limitaciones de cada pieza). Arranca con `prototypes/base/scripts/nuevo-spike.ps1 -Slug spike-<slug> [-Partes banco,valle,godot]`: **copia** la base a la carpeta del spike y escribe `BASE-VERSION.txt`; nunca se referencia en vivo.
- La ficha anota la **versión de la base** copiada (la de `BASE-VERSION.txt`).
- **Un spike no modifica `prototypes/base/`.** Si mejora o corrige una pieza, lo propone en su informe para que la sesión principal la promocione (versión nueva en `prototypes/base/CAMBIOS.md`).
- **Una carga de prueba que el propio spike mide no se usa como entrada** (p. ej. el generador de terreno de la base no sirve si la pregunta es sobre el generador de terreno): se construye otra o se valida aparte, y la ficha lo dice.
- Una pieza del catálogo marcada "no entra en la base" se puede copiar de su spike de origen, pero se anotan sus defectos conocidos en la ficha.

Carpeta: `prototypes/spike-<slug>/` (aprobada por el usuario el 2026-11-19), fuera de la solución y con su propio `Directory.Build.props` que no importe el de la raíz.
- Candidatas de simulación: proyecto de consola .NET **sin referencia a Godot** (así lo medido vale para `Simulation`).
- Candidatas de render o de motor (Terrain3D, compute shaders, carga de `.pck`): proyecto Godot propio, con la versión de `docs/90-referencias/godot/version.md`, ejecutado con el `_console.exe`.
- Cada archivo empieza con el comentario `SPIKE — NO PARA PRODUCCIÓN / Pregunta: … / Fecha: …` en la sintaxis de su lenguaje.
- Parámetros de la medición por argumentos o en un archivo de la carpeta, no repartidos por el código.
- Salidas en bruto en `prototypes/spike-<slug>/resultados/` (una por ejecución, con fecha). La ficha resume; los archivos son la prueba.
- Tras cada ejecución, una línea en `## Registro de ejecución`: fecha, commit (`git rev-parse HEAD`), comando, máquina, resultado. Es lo que usa `continuar`.
- Atasco técnico (no compila, la librería no funciona con Godot 4.7.2): se anota como resultado — a veces es la respuesta — y se pregunta si se sigue con otra opción.

## 7. Cerrar
1. **Resultados:** la tabla de la fase 4 con lo medido, por opción y escala. Lo que no se midió: `NO MEDIDO — <motivo>`, nunca un hueco.
2. **Hipótesis del análisis propio:** cada una CONFIRMADA / REFUTADA / NO PROBADA, con el dato.
3. **Resultado:** CONCLUYENTE (los datos separan las opciones según los criterios), PARCIAL (separan algunas o faltan escalas) o NO CONCLUYENTE (y qué haría falta).
4. **Recomendación:** opciones ordenadas por los datos, con sus costes y riesgos. La elección queda al usuario.
5. **ADR propuesto:** título, ubicación (transversal o del subsistema), TR que cubre y alternativas que llevar. Preguntas nuevas que deja el spike.
6. **Revisión**, si existen los agentes responsables que el paquete propone para ese R (p. ej. technical-director): ¿la medición es justa?, ¿la conclusión se sigue de los datos? Que no escriban archivos. Si no existen, dilo y haz tú esas dos preguntas de forma explícita.
7. Pregunta: "¿Puedo actualizar la ficha a `estado: en-revision`?". Aprobarla es del usuario.

Siguiente paso: `/architecture-decision "<título>" [--sistema <sistema>/<subsistema>]` (leerá esta ficha). Si es NO CONCLUYENTE: otro `/spike` más acotado.
