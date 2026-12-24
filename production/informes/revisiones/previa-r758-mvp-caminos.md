# Revisión previa de `sesion/r758-mvp-caminos` (caminos 033 y 036)

Fecha: 2026-12-24 · Revisor: sesión `r762-previa-r758` (solo lectura, sin `dotnet`) · Diff: `main...20331e9e` (repaso de `462642d6..20331e9e`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Hallazgos de la primera pasada, cerrados
1. **Menor · rampa en recta rechazada por la curva posterior.** Cerrado en `0722faf7`: `RampEdges.cs` sabe por el trazo qué cuerda es línea y en ella no copia el giro del arco. Tests en `82fb41ff`, con arco y con quiebro suave.
2. **Menor · altura del borde leída donde no es.** Cerrado en `0722faf7`: `RampEdges.Beside` usa la dirección interpolada a lo largo de la cuerda. Test con plataforma inclinada en curva, en los dos sentidos.
3. **Menor · faltaba la batería rápida de la solución.** Cerrado: anotada en las fichas 033 y 036 (Simulation 9336 y 1 omitido, Presentation 2385, 0 fallos).
4. **Menor · 036, qué radio vale con dos tipos.** Cerrado en `53ae9198` y en CA-H036-1: manda el mayor de las dos ramas. Tests en el plano y en caminos construidos.

**Deuda:** TD-532 se ha pagado en la rama (historia 036).

## Comprobado en el repaso, sin defectos
- **Filtro:** `comprobar-premisas.ps1` sin hallazgos y `git diff --check` limpio. Verde tomado de las fichas, no repetido.
- **Orden:** los tests (`82fb41ff`) van antes que los dos arreglos; el refactor (`ee9d8269`) va aparte.
- **Giros:** la unión entre dos arcos, la de línea y arco tangentes y el extremo de un arco dan la tangente correcta.
- **036:** `PlanEdge.TypeId` sale de la sección del plano; el de un camino construido, de `IRoadNetworkReader.Section`.
- **Deuda (`comprobar-deuda.ps1 -Rama`):** las EXACTA tienen destino: TD-467 (historia 075), TD-497 (090), y TD-494, TD-530 y TD-532 pagadas. En las CARPETA no he visto disparador cumplido por este cambio.

## Para la principal
- Cerrar en el registro TD-494 (pagada en la 072), TD-530 y TD-532.
- Soak por tanda (la 033 cambia la simulación) y fila de la 036 en la tabla de la épica.

## Necesita al usuario
- **Orden de TDD:** `caea4258` va antes que `e24e5faf`. Ya anotado; el usuario decide el `-SinEvidencias`.
