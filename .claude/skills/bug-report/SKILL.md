---
name: bug-report
description: "Informe de bug estructurado a partir de una descripción o del análisis de un archivo; verificar y cerrar bugs. La reproducción se expresa con semilla y día de SimCli siempre que se pueda."
argument-hint: "[descripción] | analyze <ruta> | verify <BUG-ID> | close <BUG-ID>"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion, Bash(dotnet test *), Bash(dotnet run --project tools/SimCli *), Bash(git log *), Bash(git rev-parse *)
model: sonnet
---

# Bug Report

Solo borradores. Escribe informes en `production/informes/bugs/`. Si la causa está en Godot, en Terrain3D u otro tercero, se añade un borrador para su tracker en **Notas** y ahí se para: nunca se abre ni se comenta una incidencia en su repositorio. Lo envía el usuario.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/tests.md` antes de empezar. Un bug confirmado se reproduce primero con un test que falla y luego se arregla.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".
- En "Informa" va el nombre que dé el usuario, o `—`. Nunca un correo ni un identificador de la sesión.

**Subagente:** si te ejecuta un agente (qa-tester), no tienes `AskUserQuestion`. Devuelve la pregunta con sus opciones y para.

## Modos
- Descripción → informe nuevo.
- `analyze <ruta>` → leer el código y proponer posibles bugs, con el escenario que los dispara.
- `verify <BUG-ID>` → comprobar que la corrección funciona.
- `close <BUG-ID>` → cerrar un bug verificado.

## Plantilla
```markdown
# BUG-NNNN: [título]
**Gravedad**: S1-Crítica / S2-Alta / S3-Media / S4-Baja
**Prioridad**: P1-Ya / P2-Pronto / P3-Pendiente / P4-No se arregla (riesgo aceptado)
**Estado**: Abierto
**Fecha**: … · **Informa**: …
## Clasificación
- Categoría: Simulación / Determinismo / Datos / Presentación / UI / Rendimiento / Cuelgue / Mods
- Sistema: <sistema>/<subsistema> (el que hay que cambiar; los demás, en relacionados)
- Frecuencia: Siempre / A menudo / A veces / Rara
- Regresión: Sí / No / Desconocido
## Entorno
- Commit · Hash de data/ · Mods cargados · SO
## Reproducción
- **Con SimCli (preferente):** `dotnet run --project tools/SimCli -- --seed <n> --days <n>` → qué se observa y en qué día
- **En el juego:** precondiciones y pasos exactos
- **Esperado / Real**
## Contexto técnico
- Archivos probables · sistemas relacionados · causa posible
## Evidencias (logs, hash de estado, captura)
## Relacionado (especificación, ADR, historia, otros bugs)
## Notas
```

## Descripción
Analiza la descripción, busca en el código los archivos relacionados y rellena la plantilla. Si es un bug de simulación, intenta reproducirlo con SimCli y anota la semilla y el día. Si no se reproduce, se dice.

## analyze
Lee los archivos y busca: nulos, errores por uno, condiciones de carrera, casos límite sin tratar, fugas, transiciones de estado incorrectas, **rupturas de determinismo** (orden de `Dictionary`, `Random` global, `DateTime`) y **referencias a Godot en la simulación**. Un informe por hallazgo, con su escenario y la corrección recomendada.

## verify
Busca `production/informes/bugs/BUG-*.md` por número. Si no existe: **BLOCKED**.
1. Comprueba si el camino de código causante sigue existiendo.
2. Ejecuta el test de regresión del bug (`dotnet test tests/Simulation.Tests --filter <nombre>`). Si no existe, es un hueco (`/regression-suite`).
3. Si se reprodujo con SimCli, repite la misma semilla y el mismo día.
4. Si no hubo test ni SimCli, o el bug es visual o de UI: pregunta al usuario si lo ha comprobado en una build con la corrección, y en cuál. Opciones: `Ya no ocurre`, `Sigue ocurriendo` o `No probado`. Un camino de código cambiado nunca vale como respuesta del usuario.
Veredicto:
- **VERIFIED FIXED**: todo lo aplicable pasa.
- **STILL PRESENT**: el test o SimCli falla, o el usuario dice que sigue ocurriendo. Se reabre.
- **CANNOT VERIFY**: falta qué comprobar; di qué.
Pide permiso para actualizar el estado y una línea **Verificado por**.

## close
Solo si el estado es Verificado. Muestra el registro de cierre (fecha, resolución, commit, verificado por, test de regresión) y pide permiso. Después pone **Estado: Cerrado**.

## Guardar
ID: el número más alto de `production/informes/bugs/BUG-*.md` más 1, con 4 cifras (BUG-0001 si no hay ninguno). Varios informes en una ejecución llevan IDs consecutivos. Pide permiso nombrando cada archivo.
Verdict: **COMPLETE** o **BLOCKED** (el usuario no aprobó la escritura).

## Siguiente paso
- Arreglarlo: primero un test que falle (`.claude/rules/tests.md`), luego la corrección, en una historia o rama propia.
- Tras arreglarlo: `/bug-report verify <ID>`, luego `close`, luego `/regression-suite update`.
