---
name: create-architecture
description: "Fase de arquitectura (§15a del paquete): extrae los requisitos técnicos de la descripción y de las especificaciones aprobadas (registro TR-ID), propone los spikes necesarios y redacta en borrador los documentos de docs/20-arquitectura/ con la lista de ADRs que hacen falta. No decide nada vinculante sin el usuario."
argument-hint: "[full | requisitos | capas | flujo | fronteras | adrs] "
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion, Agent
model: sonnet
---

# Create Architecture

Traduce la descripción del juego y las especificaciones aprobadas a un plano técnico. Va entre el diseño y la implementación, y tiene que existir antes de las épicas.
**No es `/architecture-decision`:** los ADRs recogen decisiones sueltas; esta skill hace el plano completo que les da contexto y dice qué ADRs y spikes hacen falta.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/docs.md` y `.claude/rules/simulation.md` antes de empezar.
- **La arquitectura se deriva del diseño, nunca al revés** (`CLAUDE.md`). Cada requisito técnico enlaza al párrafo del que sale, y cada decisión cita los requisitos que la motivan.
- **Premisas que no se tocan en silencio** (§15a): simulación en C# puro sin Godot; contenido y parámetros en `data/`; mods solo a través de `TheGrass.ModApi` y mediante comandos; agua simulada en todo el mapa. Se pueden refinar. Si la descripción o una especificación las contradice, se marca `[PREGUNTA]` y no se cambian.
- **No eliges el ECS** ni ninguna decisión con coste (guardado, agua en CPU o GPU, formato de datos…): propones opciones con pros y contras, y cada una acaba en un ADR que aprueba el usuario.
- Todo nace con `estado: borrador`. Lo ambiguo: `[PREGUNTA]`.
- Antes de escribir: "¿Puedo escribir…?", con la lista de archivos y qué cambia en cada uno, en una sola pregunta.

## Modos
`full` (por defecto) recorre todas las fases. `requisitos`, `capas`, `flujo`, `fronteras` y `adrs` hacen solo la fase correspondiente y actualizan solo su sección o documento.

## Fase 0: Contexto
1. **Entrada obligatoria** (§15a): `docs/00-vision/descripcion-del-juego.md` y las especificaciones de los sistemas núcleo con `estado: aprobado`. Cuenta cuántas especificaciones hay y cuántas están aprobadas. Si no hay ninguna aprobada, para: "La arquitectura parte de especificaciones aprobadas. Faltan: [lista]." Si solo están aprobadas algunas, pregunta si se sigue con esas y anota en el documento qué falta.
2. `docs/10-sistemas/mapa-de-sistemas.md` (capas, dependencias y prioridad) y la última `revision-cruzada-*.md`. Si su veredicto es FAIL, avisa: la arquitectura heredaría las contradicciones.
3. De cada especificación, solo las secciones Diseño detallado, Fórmulas, Dependencias, Parámetros y Pendiente de arquitectura (Grep de cabeceras, lectura por rangos). Una especificación sin esas secciones se lee entera: está sin estructurar, no vacía.
4. Lo que ya existe: `docs/20-arquitectura/`, `docs/40-decisiones/` y `decisiones/` de cada subsistema (solo cabeceras: `estado`, `titulo` y los TR que citan), y `docs/30-investigacion/`.
5. Investigación previa del paquete, como contexto y no como decisión: las secciones R-01 a R-07 de `C:\GameDev\_arranque\paquete-the-grass.md`, si se pueden leer.
6. **Motor:** Godot 4.7.2 mono (`CLAUDE.md`). Sin referencia del motor en el repositorio: si Context7 está en `.mcp.json`, contrasta con él cada API de Godot que asuma la arquitectura. Si no está, marca esas APIs como "sin verificar" y apúntalas como riesgo.
7. Si ya existen documentos de arquitectura, esta ejecución los **actualiza**; nunca los sustituye sin preguntar. Pregunta qué partes se rehacen.

## Fase 1: Requisitos técnicos (registro TR-ID)
De la descripción y de cada especificación, extrae: estructuras de datos que implican las reglas; rendimiento (tamaño de mapa, número de ciudadanos y entidades, agua continua); determinismo y semillas; persistencia (guardado, semilla más ediciones); hilos y pasos de tiempo (tick, día, evento); comunicación entre sistemas; mods; capacidades del motor.
Formato de `docs/20-arquitectura/requisitos-tecnicos.md` (cabecera YAML con `estado: borrador`):
```
| TR-ID | Requisito | Origen (enlace a la sección) | Dominio | Estado |
|-------|-----------|------------------------------|---------|--------|
| TR-agua-001 | El agua se simula en todo el mapa, también lejos de la cámara | ../10-sistemas/mundo/agua/especificacion.md#reglas | Simulación | activo |
```
- `TR-<sistema>-NNN`. **Los IDs son permanentes:** un requisito que ya está en el registro conserva su ID, y uno nuevo toma el siguiente número libre de su sistema. Nunca se renumera ni se reutiliza un ID.
- Un requisito que deja de existir no se borra: pasa a `obsoleto` o a `sustituido por TR-…`.
- Lo que no está claro: `[PREGUNTA]` en la fila.
- El registro no lleva una columna de ADRs: la cobertura se calcula buscando el TR-ID en la sección `## Requisitos que cubre` de los ADRs (lo hace `/architecture-review`). Así el registro no hay que tocarlo cada vez que se escribe un ADR, y puede estar aprobado.
- **Nunca se trata una sección ausente como un requisito ausente:** di qué especificación no ha aportado nada.
Presenta la lista y pide aprobación antes de seguir.

## Fase 2: Spikes
Para cada requisito que no se puede decidir sin medir, propón un spike. R-01 a R-07 son candidatos, y aplican solo si la descripción y las especificaciones los piden. Para cada uno: pregunta, requisitos TR que lo motivan, qué se mide y en qué ADR acaba. Orden decidido por el usuario en el paquete: R-01 y R-04 primero, juntos. R-02 y R-03 después, pero la arquitectura no debe bloquearlos.
Los spikes se ejecutan con `/spike` (pendiente de escribir) en `investigacion/` del subsistema o en `docs/30-investigacion/`.

## Fase 3: Capas y dueños
Dos vistas. Ninguna se impone sin aprobación.
- **Ensamblados (premisa):** `TheGrass.Simulation` (C# puro), `TheGrass.ModApi` (contratos públicos con versión), `TheGrass.Game` (Godot: solo presentación y entrada), `tools/SimCli` y `tests/`. Indica qué puede referenciar a qué.
- **Capas lógicas dentro de la simulación:** Base (tiempo de juego, RNG con semilla, registro de contenido desde `data/`, comandos, guardado), Núcleo (rejilla del terreno, agua, suelo…), Funcionalidad (economía, ciudadanos, construcción…) y, en `Game`, Presentación. Asigna cada subsistema del mapa de sistemas.
Para cada módulo: qué estado **posee** (dueño único), qué **expone** (lectura y comandos), qué **consume** y qué APIs de Godot usa (solo en `Game`, verificadas o marcadas sin verificar).
Diagrama ASCII de dependencias. Pide aprobación.

## Fase 4: Flujo de datos
Como mínimo:
1. **El tick de simulación:** el orden de los sistemas dentro del tick y qué va por tick, por día o por evento. El orden debe ser determinista.
2. **Comandos:** jugador, mod o sistema → validación → aplicación. Nadie escribe estado ajeno.
3. **De la simulación a la vista:** cómo lee `Game` el estado (instantáneas, chunks sucios, `ITerrainView`) y en qué hilo.
4. **Guardado y carga:** semilla, ediciones, estado, mods y sus versiones, y hash de `data/`.
5. **Arranque:** carga y validación de `data/`, carga de mods (la DLL antes que su `.pck`), generación con semilla.
6. **Hilos:** qué cruza de un hilo a otro.
Pide aprobación de cada escenario.

## Fase 5: Fronteras (API)
Contratos públicos entre módulos, y sobre todo los de `TheGrass.ModApi`: puntos de entrada, invariantes que deben respetar quienes llaman, y garantías del módulo. En C# o en pseudocódigo. Señala qué es API pública con versión y qué es interno.

## Fase 6: ADRs existentes y cobertura
- Por cada ADR existente: ¿cita requisitos TR? ¿choca con las capas o los dueños de esta sesión? ¿sigue siendo válido?
- **Cobertura:** cada requisito TR frente a los ADRs que lo citan en `## Requisitos que cubre`. Cuenta los cubiertos y los huecos. Cada hueco es un ADR necesario.

## Fase 7: ADRs necesarios
Agrupados por prioridad, cada uno con los TR que cubre y el spike del que depende, si lo hay:
- **Antes de programar nada (Base y Núcleo):** por ejemplo, la elección del ECS (paquete §10), el formato de datos (TOML o JSON con esquema), el modelo de guardado del terreno editado, la rejilla del terreno y la librería de ruido determinista.
- **Antes de construir el sistema correspondiente.**
- **Se pueden decidir al implementar.**
Estos ejemplos vienen del paquete. Solo entran si los requisitos los piden.

## Fase 8: Escribir
Muestra un resumen y pregunta una sola vez, con la lista de archivos. Documentos en `docs/20-arquitectura/`, todos en borrador:
- `requisitos-tecnicos.md`: el registro TR (fase 1).
- `vision-general.md`: principios (3-5, derivados de la descripción y de las premisas), ensamblados y capas, dueños, flujo de datos, fronteras, spikes, ADRs necesarios y preguntas abiertas.
- Documentos temáticos de §7b y §15a (`capas.md`, `determinismo.md`, `datos.md`, `rendimiento.md`, `generacion-procedural.md`, `rejilla-del-terreno.md`, `mods.md`): **solo los que esta ejecución tenga contenido para llenar.** Se propone la lista y el usuario elige.
Cada documento lleva la cabecera de `.claude/rules/docs.md`, y en `relacionados` la descripción y las especificaciones de las que sale.

## Fase 9: Revisión
Si existen los agentes, lanza a la vez `technical-director` (¿cubre todos los requisitos? ¿respeta las premisas? ¿hay decisiones tomadas sin ADR?) y `lead-programmer` (¿se puede implementar con TDD, por historias de 6 archivos o menos?). Que no editen archivos.
Veredictos: APPROVE, CONCERNS o REJECT, y FEASIBLE, CONCERNS o INFEASIBLE. NOT ASSESSED no es una aprobación. Si un veredicto es REJECT o INFEASIBLE, no se ofrece aceptar: primero se revisa lo señalado.
Si no hay agentes, dilo y aplica tú las dos miradas de forma explícita.
Anota los veredictos en `vision-general.md`, pidiendo permiso.

## Fase 10: Siguiente paso
```
## Arquitectura en borrador
Documentos escritos · Requisitos: N (M cubiertos por ADR) · Revisión: …
## ADRs que hay que escribir ahora (los 3 primeros)
1. /architecture-decision "<título>" → cubre TR-…; desbloquea …
## Spikes antes de esos ADRs
## Después
/architecture-review → /create-control-manifest → /gate-check
## Preguntas abiertas
```
Verdict: **COMPLETE** (documentos escritos en borrador), **BLOCKED** o **NOT ASSESSED** (no hay especificaciones aprobadas).
