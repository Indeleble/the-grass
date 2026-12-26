# Revisión previa: r850-geo-031 (geometria-compartida 031 y 027)

Fecha: 2026-12-26 · Revisado: `main...sesion/r850-geo-031` hasta `bc8d3f97`, solo lectura, sin `dotnet`. Sustituye a las pasadas anteriores (hasta `d58aa786`).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1 (TD-246)

El código está limpio: los dos hallazgos son de registro, sin tocar `src/` ni `tests/`.

## Comportamiento: sin cambios
- 031: cuerpos movidos con los mismos valores y orden; `Prepare` y `FarthestOn` partidos dan los mismos resultados.
- 027: `Of`, `Between`, `CutsOf`, `CutOf`, `RadiusOf` y `RoundingOf` conservan las condiciones. `OpeningOf` calcula antes unos productos puros. `BranchesOf` mantiene el orden (anillo y luego tomadas enteras).
- `FromRing` y `Prepare` devuelven la pareja con los mismos motivos; `Build` de 4 parámetros devuelve lo mismo.
- Tests: tres llamadas pasan a `BuildOrReason`; las comprobaciones no cambian (excepción a CA-G027-4 anotada en la ficha).
- Batería, build y hashes: los que anotan las fichas; no se repiten.

## Lo pedido
- `FarthestOn`: ya no necesita excepción (`SidesOf`, `FarthestOfSegment`).
- Métodos de 5 parámetros: no queda ninguno en los `.cs` de la rama. `JunctionDraft` y `Round` son registros de datos.
- Archivos: `JunctionBuilder.cs` 248, `JunctionCorners.cs` 259, `LooseEnds.cs` 298, `LooseEndCorners.cs` 108.
- `using` de los siete `.cs` (cinco de producción y dos de tests): no veo ninguno sin uso (leídos, sin compilar).
- m5 y m6 de la pasada anterior: cerrados.
- TD-215 cerrada con razón: `RoadPlanPieces` solo toma las plataformas de `JunctionBuilder` y corta sus propias tiras.

## Hallazgos
- **m7 · menor** · `production/informes/deuda-tecnica.md:252` · TD-246 sigue en «Espera» sobre `CompoundJunction.cs`, que la rama toca, y su disparador («el evaluador de caminos») se ha cumplido: existe `src/Simulation/Roads/RoadPlanEvaluator.cs`. Escenario: se integra y nadie la recoge (el caso de TD-390). La ficha 027 lo deja a la principal, pero se puede cerrar ya. Arreglo: comprobar que el escenario aún se da; si se da, escribir su historia `Lista` (puede llevar la decisión sobre el límite de absorción como `[PREGUNTA]`) y poner la fila en «Lista (historia X)»; si no, cerrarla con el motivo. Si la rama no puede reclamar la ficha nueva, la escribe la principal y el repaso solo lo comprueba.
- **m8 · menor** · `deuda-tecnica.md:253` (TD-247) y la fila TD-214 · siguen citando `JunctionBuilder.cs` (TD-247: «771 líneas»), ya pagado aquí. Escenario: `comprobar-deuda.ps1` avisa de dos deudas a quien toque ese archivo sin que tengan nada en él. Arreglo: quitarlo de sus archivos y anotar en TD-247 que solo quedan `CompoundJunction.cs` y `JunctionElevation.cs` (historia 029). En TD-214, comprobar antes que no le queda nada en ese archivo (029 sí toca `CoreRadius`).

## Queda apuntado (no se puede en esta rama)
- `CompoundJunction.cs` (434 líneas; `OuterRing` pasa de 30): historia 029 (`Lista`, CA-G029-2). Depende de la 028 y, sumada a esta rama, pasa de 6 archivos.
- TD-214: historia 028. TD-242: historia 032 (cambia comportamiento). TD-247: historia 029.

## Para el repaso
Solo las filas de `deuda-tecnica.md` y, si la hay, la ficha nueva. Si no cambia código, no hace falta repetir la batería.
