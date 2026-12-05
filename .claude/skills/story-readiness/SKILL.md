---
name: story-readiness
description: "Comprueba si una historia está lista para implementarse: criterios comprobables, especificación y ADR aprobados, manifiesto al día, dependencias hechas, 6 archivos o menos y sin preguntas abiertas. Solo lectura. READY / NEEDS WORK / BLOCKED / NOT ASSESSED."
argument-hint: "<ruta-de-historia> | <épica> | todas"
user-invocable: true
allowed-tools: Read, Glob, Grep, AskUserQuestion
model: sonnet
---

# Story Readiness

Comprueba que la historia tiene todo lo que hace falta antes de escribir código: sin preguntas de diseño a mitad, sin adivinar y sin criterios vagos.
**Solo lectura:** no escribe ni edita nada. Informa, y si el usuario quiere, redacta los arreglos en la conversación.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/production.md` antes de empezar.

## Veredictos (gana el primero que se cumple)
1. **BLOCKED:** un motivo externo a la historia. La especificación no está `aprobado`; un ADR citado no existe, está en borrador o está `sustituido`; una dependencia no está Hecha; o hay una `[PREGUNTA]` sin respuesta.
2. **NEEDS WORK:** falla algo de la lista que se puede arreglar en la propia historia.
3. **NOT ASSESSED:** no se pudo evaluar: el archivo no se lee, un ADR no tiene estado legible o el documento citado no existe. Di qué faltaba. Nunca es READY.
4. **READY:** todo pasa, o es N/A con motivo.

## Fase 1: Alcance
Una ruta, una épica (`production/stories/<epica>/`) o `todas`. Sin argumento, pregunta. **Si no hay historias en el alcance, para:** `NOT ASSESSED — no hay historias en <ruta>`, y remite a `/create-stories`. Nunca un resumen "Listas: 0 / Por arreglar: 0", que parece un resultado limpio.
Di "Revisando N historias."

## Fase 2: Datos (una vez por ejecución)
- Cada historia entera.
- Las cabeceras (`estado`) de las especificaciones y los ADRs citados.
- La versión de `docs/20-arquitectura/manifiesto-de-control.md`.
- Las filas de los TR citados en `requisitos-tecnicos.md`.
- El estado de las historias de las que depende.

## Fase 3: Lista de comprobación
**Diseño**
- [ ] **Origen:** cita su `especificacion.md` (que debe estar `aprobado`) y una sección o caso CA concreto, no solo el archivo.
- [ ] **Autosuficiente:** los criterios dicen qué es "hecho" sin tener que abrir la especificación.
- [ ] **Comprobable:** cada criterio es una condición concreta y observable (un número, un estado o un evento). "Funciona bien" no lo es. Si la historia toca la simulación, hay un criterio de determinismo.
- [ ] **Tipos de valor y parseo:** si la historia crea o cambia un tipo de valor o un parser, los criterios fijan el tipo de excepción de cada error, los formatos admitidos y los rechazados y qué vale `default`. Si no hay ninguno, N/A.
- [ ] **Sin juicios:** "se siente fluido" falla en Lógica, Integración, UI y Datos. En Visual vale si nombra la evidencia (una captura con revisión del usuario).

**Arquitectura**
- [ ] **ADR:** cada ADR citado está `aprobado`. Si está en borrador: BLOCKED, `/architecture-decision aprobar ADR-NNNN`. Si está `sustituido`: BLOCKED, apuntar al nuevo. Si no existe: BLOCKED. Sin estado legible: NOT ASSESSED.
- [ ] **ADR citado o N/A con motivo.** En blanco falla.
- [ ] **TR válido:** cada TR-ID existe en el registro y está vigente. `resuelto` (por un ADR aprobado) y `activo` (sin ADR) valen para empezar; `parcial` vale si lo que la fila dice que falta no afecta a la historia. Si la historia depende de algo en `[PREGUNTA]` (o `parcial [PREGUNTA]`): BLOCKED. Uno `obsoleto` o `sustituido por TR-…` necesita arreglo: apuntar al requisito vigente.
- [ ] **Versión del ADR:** coincide con la `## Última verificación` (o `## Fecha de la decisión`) actual del ADR. Si el ADR ha cambiado, las notas de la historia pueden estar desfasadas: hay que releerlo y actualizar las notas.
- [ ] **Manifiesto al día:** si la versión de la historia es anterior a la del manifiesto, hay que arreglarlo, aunque las reglas nuevas parezcan no afectar. Hay que decir qué cambió y seguir los tres pasos: revisar las reglas nuevas, actualizar las de la historia y poner la versión actual.
- [ ] **Ensamblado y APIs:** dice en qué ensamblado trabaja. Si es Simulation o ModApi, no hay APIs de Godot. Las APIs de Godot sin verificar llevan un paso de verificación.

**Alcance**
- [ ] **Estimación** (S, M o L), no el texto de la plantilla.
- [ ] **Archivos previstos: 6 o menos, sin contar los de test.** Si son más, hay que dividir la historia (`CLAUDE.md`).
- [ ] **Fuera de alcance** dicho.
- [ ] **Dependencias** listadas, o "Ninguna".
- [ ] **Rama** nombrada.

**Preguntas abiertas**
- [ ] Sin `[PREGUNTA]`, `TBD`, `TODO` ni `UNRESOLVED` (en mayúsculas y como palabra suelta). Un `?` dentro de una fórmula no cuenta.
- [ ] Las dependencias existen y están Hechas; si no, BLOCKED.

**Datos y assets**
- [ ] Los valores nuevos tienen archivo y clave de `data/`, con la unidad en el nombre.
- [ ] Los assets que usa la historia (no los que va a crear) existen y tienen licencia anotada.

**Definición de hecho**
- [ ] **Criterios suficientes:** Lógica e Integración, 2 o más; Visual y UI, 1 o más; Datos, 1 o más.
- [ ] **Rendimiento:** si toca el tick, el render o la generación, dice un presupuesto o "sin impacto esperado — <motivo>".
- [ ] **Tipo** declarado.
- [ ] **Evidencias:** la sección dice dónde va: test xUnit, `/soak-test` o captura con revisión del usuario.
- [ ] **Definición de hecho de `CLAUDE.md`** copiada.

## Fase 4: Informe
Una historia:
```
## Preparación: <título>
Archivo · Verdict: READY / NEEDS WORK / BLOCKED / NOT ASSESSED
### Pasan (N de total): Diseño … · Arquitectura … · Alcance … · Preguntas … · Datos y assets … · Definición de hecho …
### Huecos
- <comprobación>: <qué falta>. Arreglo: <texto que lo resuelve>
### Bloqueos
```
Nombra siempre los seis grupos. Un grupo sin nada que pase dice "ninguna — ver Huecos". En Huecos solo van comprobaciones que fallan.
Varias historias: primero el resumen (`Listas · Por arreglar · Bloqueadas · Sin evaluar`) y después el bloque de cada historia que no esté READY.

## Fase 5: Cierre
- Si es una sola historia: hasta 3 historias más que se podrían empezar (Listas, con las dependencias Hechas, de la misma épica).
- Pregunta si se redactan los arreglos (en la conversación; los escribe el usuario o `/create-stories`).
- Si no hay especificación y el cambio es pequeño, `/quick-design`. Si el alcance ha crecido, dividir la historia.
```
Siguiente paso: /dev-story <ruta> si está READY | arreglar los huecos y repetir /story-readiness
Archivos cambiados: ninguno
```
