# Revisión previa INDEPENDIENTE: r873-ficha-146 (2026-12-26)

Hecha por r875, de solo lectura, sobre `git diff main...sesion/r873-ficha-146`: primera pasada en `15e917a7` y repaso de lo cambiado en `7b55b55e`. Sustituye a la autorrevisión, que la rama ya ha borrado. Sin compilar ni ejecutar tests.

## Hallazgo de la primera pasada: cerrado
| Gravedad | Hallazgo | Estado |
|---|---|---|
| menor | La ficha no trataba el coste que añadía a `RoadFootprints.At`: calcular en cada consulta la franja de todos los tramos empezados sin encargo | Cerrado en `7b55b55e`: CA-H146-7 y nota «Coste» |

No quedan hallazgos.

## Repaso de `7b55b55e` contra el código
- **CA-H146-7 es comprobable:** `StripOf` lee `terrain.Shape` una vez por franja (`RoadFootprints.cs:77`) y nada más en `At` la lee. Sin el arreglo, los tramos sin encargo no calculan franja: el test fallaría por aserción (0 lecturas en lugar de 2).
- **Invalidación:** `RoadNetwork.Revision` sube al cambiar de estado (`TryTransition`) y al cargar. `RememberWorkOrder` y `ForgetWorkOrder` no la suben (`RoadNetwork.cs:114-121`), como dice la nota, que manda mirar el encargo en cada consulta.
- **Cotas:** se leen en cada consulta y solo se guardan las celdas, así que CA-H146-2 no queda afectado. No es estado: ni hash ni guardado.
- **Alcance:** siguen siendo 2 archivos de producción; el test nuevo va en `RoadFootprintsTests`, ya listado.
- **Autorrevisión:** borrada en el mismo commit; en el diff de la rama ya no aparece.
- El resto de la ficha se comprobó en la primera pasada (defecto, CA-H146-1 a 6, archivos, índices) y no ha cambiado.

## Apuntado, fuera de la rama
- El coste general de `At` sigue en `hallazgos-abiertos.md` («m2, m3», disparador TD-463 y TD-469). No se puede cerrar en una rama de documentos: pide una medida antes de tocar código.

## Para la principal
- La cabecera de la ficha dice «criterios revisados como `qa-tester` por r873, sin agente aparte». Esta revisión comprueba que son comprobables y tienen test (CA-H146-7 incluido), pero no es el agente; decidir si basta.
- `validar-docs.ps1` y `comprobar-epicas.ps1` no se han pasado aquí sobre la rama (este worktree no la tiene activa).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
