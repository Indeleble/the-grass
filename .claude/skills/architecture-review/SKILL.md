---
name: architecture-review
description: "Revisa la arquitectura completa: matriz de trazabilidad (requisito TR → ADR, y opcionalmente → historia → test), huecos, conflictos entre ADRs, orden de dependencias, premisas del proyecto y Godot/C#. PASS / CONCERNS / NOT ASSESSED / FAIL. Ejecútala en una sesión distinta de la que escribió los ADRs."
argument-hint: "[full | cobertura | consistencia | motor | sistema <sistema>/<subsistema> | rtm]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion, Bash(git hash-object *), Bash(git log *)
model: opus
---

# Architecture Review

Comprueba que el conjunto de decisiones de arquitectura cubre todos los requisitos técnicos, que es coherente y que respeta las premisas y el motor. Es la puerta entre la arquitectura y las épicas (§15a, paso 5).
**No lanza agentes:** la mirada del especialista de Godot y C# está en `references/lente-motor.md` y la aplicas tú.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/docs.md` y `.claude/rules/simulation.md` antes de empezar.
- Si los ADRs se escribieron en esta misma sesión, avisa: la revisión no es independiente. Recomienda una sesión nueva.
- No adivines: si no está claro si algo es un requisito técnico o una preferencia de diseño, pregunta.
- Muestra la matriz completa antes de pedir permiso para escribir. Una sola pregunta, con la lista de archivos y qué cambia en cada uno.
- El veredicto es orientativo: el usuario decide si sigue a pesar de CONCERNS o FAIL.

## Modos
- `full` (por defecto): todas las fases.
- `cobertura`: solo trazabilidad.
- `consistencia`: solo conflictos entre ADRs.
- `motor`: solo la fase 5.
- `sistema <s>/<sub>`: la cobertura de un solo subsistema.
- `rtm`: amplía la matriz con historias y tests.

## Fase 1: Cargar
**Comprobación de cambios** (no se aplica en `rtm`, que siempre se reconstruye): el último informe es el `docs/20-arquitectura/revision-arquitectura-*.md` más reciente. Compara sus huellas (`git hash-object`) con las actuales de: ADRs, `requisitos-tecnicos.md`, `vision-general.md`, especificaciones de origen, el manifiesto de control y esta skill (`SKILL.md` y `references/`).
- Si el informe anterior era de otro modo o de otro subsistema, no cubre esta ejecución: revisa como se ha pedido.
- **Nada ha cambiado:** ofrece quedarte con el informe anterior o repetir la revisión.
- **Solo han cambiado algunas especificaciones o ADRs:** nómbralos y recomienda `sistema <…>` para esos. Un ADR nuevo merece una revisión completa.
- **Ha cambiado el registro, la visión general o esta skill:** revisión completa.

**Denominadores:**
- Glob `docs/**/adr-*.md` → N_adr.
- Filas de `requisitos-tecnicos.md` con estado `activo` → N_tr.
- Glob `docs/10-sistemas/**/especificacion.md` → N_esp.
Informa de los tres. Una sección que no aparece en la búsqueda no es un documento que no existe.

**ADRs, solo estas secciones:** la cabecera YAML (`estado`, `sustituye`, `sustituido_por`), `## Requisitos que cubre`, `## Decisión`, `## Compatibilidad con el motor`, `## Dependencias entre ADRs`, `## Rendimiento` y `## Determinismo y mods` (Grep de cabeceras y lectura por rangos).
- Si hay ADRs pero ninguno tiene esas secciones, el problema es de **formato**, no de falta de arquitectura: remite a `/architecture-decision retrofit`. No informes de cobertura cero.
- Lee entero un ADR solo cuando juzgar un conflicto necesite su razonamiento.

**Especificaciones:** solo las secciones citadas en los orígenes de los TR, más Dependencias, Fórmulas y Pendiente de arquitectura.
**Arquitectura:** `requisitos-tecnicos.md`, `vision-general.md`, los documentos temáticos de `docs/20-arquitectura/` y el manifiesto de control si existe.

## Fase 2: Requisitos
- **Registro:** `requisitos-tecnicos.md` es la fuente. Los IDs no cambian nunca.
- **Requisitos nuevos:** recorre las especificaciones aprobadas y busca requisitos técnicos que no estén en el registro. Tipos: estructuras de datos, rendimiento, determinismo, persistencia, hilos y pasos de tiempo, comunicación entre sistemas, mods, capacidades de Godot.
  - Si coincide con un TR existente, se queda ese ID.
  - Si es nuevo, toma el siguiente número libre de su sistema.
  - Si la coincidencia es dudosa, pregunta: "¿Es el mismo requisito que TR-…?".
- **Requisitos muertos:** un TR cuyo origen ya no existe o ha cambiado se propone como `obsoleto` o `sustituido por TR-…`, siempre con confirmación.
- Si el registro no se puede editar porque está aprobado, los cambios se dejan propuestos en el informe para aplicarlos en modo admin.

## Fase 3: Matriz de trazabilidad
Por cada TR activo, busca en `## Requisitos que cubre` de los ADRs su TR-ID. Si solo aparece en el texto de `## Decisión`, cuenta como parcial.
| Estado | Significado |
|---|---|
| ✅ Cubierto | lo cubre un ADR `aprobado` |
| 🟡 Cubierto (borrador) | lo cubre un ADR en `borrador` o `en-revision`. **No es un aprobado:** limita el veredicto a CONCERNS. La salida es `/architecture-decision aprobar ADR-NNNN` |
| ⚠️ Parcial | cobertura ambigua o incompleta |
| ❌ Hueco | ningún ADR lo cubre |
| ❓ Sin evaluar | el ADR no se puede leer o no tiene estado |
Un ADR `sustituido` no cubre nada. Si una historia apunta a él, es un hallazgo.
```
| TR-ID | Origen | Requisito | ADR | Estado |
```
Totales: cubiertos, en borrador, parciales, huecos y sin evaluar.

**Modo `rtm`:** añade columnas.
- **Historia:** las de `production/` que citan el TR-ID (con Grep).
- **Test:** los archivos que la historia declara como evidencia; comprueba con Glob que existen en `tests/`.
- **Estado de la cadena:** COMPLETA, FALTA TEST, SIN HISTORIA (hay ADR pero no hay historia) o SIN ADR.

## Fase 4: Conflictos entre ADRs
Hay conflicto cuando dos ADRs:
- reclaman ser **dueños del mismo estado** (en The Grass, solo un sistema escribe cada estado; los demás envían comandos);
- definen **contratos distintos** para la misma interfaz o la misma API de ModApi;
- suman **presupuestos de rendimiento** que superan el total (tick, memoria, tamaño del guardado);
- fijan **órdenes contradictorios** (de arranque, dentro del tick, de carga de mods);
- usan **patrones distintos** para la misma comunicación;
- tienen supuestos **incompatibles de determinismo** (uno exige igualdad exacta y otro usa GPU sin referencia en CPU, R-04 D2).
```
## Conflicto: ADR-A frente a ADR-B
Tipo · Qué dice A · Qué dice B · Qué se rompe si se implementan los dos · Opciones de resolución
```

**Grafo de dependencias**, hecho a mano a partir de las tablas `## Dependencias entre ADRs`:
1. Lista explícita de aristas (A → B). Los ADRs sin tabla y los que dicen `DESCONOCIDO` se listan aparte: **no tienen "ninguna dependencia", tienen dependencias desconocidas.** Es un hueco estructural, no un grafo limpio.
2. Ciclos: busca caminos que vuelvan al punto de partida y enumera cada ciclo con sus aristas. Un ADR que solo espera a un ciclo está bloqueado, no forma parte de él.
3. Dependencias no aprobadas: si A depende de B y B no está aprobado o no existe, se señala.
4. Orden de implementación recomendado, por capas, empezando por la Base.

## Fase 5: Premisas, motor y C#
- **Premisas** (§15a): ¿algún ADR mete Godot en Simulation o en ModApi, valores de diseño fuera de `data/`, escritura de estado sin comandos, mods con acceso a lo interno, o agua solo cerca de la cámara? Cada caso es un bloqueo.
- **Compatibilidad:** ¿todos los ADRs tienen la sección? ¿Coinciden en la versión (Godot 4.7.2 mono)? ¿Hay APIs de Godot "sin verificar"? Si Context7 está configurado, contrástalas.
- Aplica `references/lente-motor.md` a los ADRs que tocan `src/Game`, rendimiento o hilos.
- **Hacia el diseño:** si un hallazgo de motor contradice algo que da por hecho una especificación, apúntalo en una tabla `Especificación | Supone | Realidad (ADR o motor) | Acción`. La acción, si la especificación está aprobada, es `/propagate-design-change`.

## Fase 6: Documentos de arquitectura
Sin `vision-general.md`: "Cobertura del documento: NOT ASSESSED", que aparece como línea propia en el informe. Con él: ¿todos los subsistemas del mapa de sistemas tienen capa? ¿El flujo de datos cubre las comunicaciones entre sistemas de las especificaciones? ¿Las fronteras soportan las integraciones? ¿Hay arquitectura huérfana, sin especificación?

## Fase 7: Informe
```
## Revisión de arquitectura
Fecha · Modo · Especificaciones: N · ADRs: N · TR activos: N
Huellas: (se toman al escribir, fase 8)
### Trazabilidad: ✅ X · 🟡 Y · ⚠️ Z · ❌ W · ❓ V
### Huecos (TR, origen, ADR sugerido "/architecture-decision <título>", capa)
### Conflictos entre ADRs
### Orden de dependencias (y dependencias desconocidas, ciclos y dependencias no aprobadas)
### Premisas
### Motor y C#
### Avisos hacia las especificaciones
### Cobertura de los documentos de arquitectura
### Cambios propuestos en el registro TR
### Verdict: [PASS / NOT ASSESSED / CONCERNS / FAIL]
### Bloqueos (si FAIL) · ADRs que faltan, de la Base hacia arriba
```
- **PASS:** todo TR cubierto por ADRs **aprobados**, sin conflictos, premisas respetadas y todas las secciones evaluadas.
- **CONCERNS:** huecos o parciales que no son de la Base ni del Núcleo, cobertura que depende de ADRs en borrador, o dependencias desconocidas.
- **FAIL:** huecos en la Base o el Núcleo, conflictos que bloquean, premisas violadas o ciclos.
- **NOT ASSESSED** (por delante de PASS y por detrás de CONCERNS y FAIL): no hay ADRs o no se pueden leer; no hay registro TR ni especificaciones de las que sacar requisitos; un ADR no tiene estado; o en modo `full` no se pudo ejecutar la fase 6. No haber encontrado huecos sin buscarlos no es PASS.

## Fase 8: Escribir (una sola pregunta)
- `docs/20-arquitectura/revision-arquitectura-<AAAA-MM-DD>.md`: el informe, con las huellas `git hash-object` de todo lo leído, tomadas **al final**, después de cualquier otra escritura.
- `docs/20-arquitectura/trazabilidad.md`: la matriz (y la RTM en modo `rtm`), con resumen de cobertura, huecos y un historial de porcentajes por fecha. Es un documento derivado: se regenera en cada revisión.
- `requisitos-tecnicos.md`: altas y bajas de TR, solo si no está aprobado. Si lo está, los cambios van en el informe.
En modo `sistema`, solo se actualizan las filas de ese subsistema.

## Fase 9: Siguiente paso
1. Los 3 ADRs más urgentes, de la Base hacia arriba (en una sesión nueva).
2. ADRs en borrador que cubren requisitos: `/architecture-decision aprobar ADR-NNNN`.
3. Antes de `/gate-check`: ADRs de la Base y el Núcleo aprobados, `/create-control-manifest` hecho, y el esqueleto técnico de la Fase B (solución .NET, `tests/Simulation.Tests`, `tools/SimCli`). Lo que falte se ofrece en lugar de `/gate-check`.
4. "Vuelve a ejecutar `/architecture-review` después de cada ADR nuevo."
