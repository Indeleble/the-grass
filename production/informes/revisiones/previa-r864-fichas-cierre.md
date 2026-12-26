# Revisión previa: r864-fichas-cierre (fichas, sin código)

> **Fecha**: 2026-12-26 · **Sesión**: r865 (solo lectura, sin `dotnet` ni subagentes) · **Quinta pasada**: `0cc7289e..2cbd75e7`

Veredicto: APROBADA

Hallazgos abiertos: 0

Deuda solucionable pendiente: 0

## Pasadas anteriores
H1 a H11, N1 a N7, R1 y R2, cerrados. Las `[PREGUNTA]` no se cuentan.

## Quinta pasada
138 y 138b pasan a `edicion-de-caminos` (aplazada) por decisión del usuario: en el MVP se borra por tramos. Las dos épicas y las fichas 133, 137, 138 y 138b lo dicen igual. En las fichas 13x y 14x, ninguna del MVP depende de la 138 ni de la 138b. El motivo de CA-H133-3 llega al jugador por CA-H140-3 y CA-H141-2.

## Apuntado, con destino
**S1 · medio · un extremo del recto cuenta dos ramas mientras dura la obra** (`RoadTerraformingRequest.BranchesAt`, `:113-120`, si el recto y el tramo viejo son de caminos distintos). Ya no afecta al MVP: ese recto solo nace con la 138. Queda como CA-H138-8 en su ficha, con la historia previa (tras la 144) anotada en ella y en la tabla de `edicion-de-caminos`. No se puede resolver ahora: la 138 está aplazada.

## Se resuelve en la `/story-readiness` de cada ficha (no cambia lo que se implementa)
- 138: en CA-138-3, nombrar el cruce con otro camino como `not_buildable` (ya lo implica «como `MoveNodeHandler`»).
- 143: límite a anotar. Las partes de una curva cortada son cuerdas, que CA-143-4 cuenta como rectas: pueden unirse al recto vecino y la curva ya no se borra sola.
- 145: en CA-145-2, escribir que «unión que desaparece» es un nodo de 3 ramas o más que queda con menos de 3.

## Para la principal (fuera de la rama)
- El defecto de la 146 está en `main`: anotarlo en `hallazgos-abiertos.md` con la 146 como destino (hoy `Borrador`, falta `qa-tester`).
- `hallazgos-abiertos.md`: r417 H4 y r357 m10 con las fichas nuevas, al integrar.
- herramientas 112 dice estar bloqueada por `r691-079b`, ya sin reclamo ni worktree: revisarla.
