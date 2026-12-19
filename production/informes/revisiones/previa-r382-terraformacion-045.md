# Revisión previa: sesion/r382-terraformacion-045 (historia 045, CA-H045-1 y CA-H045-2)

> **Fecha**: 2026-12-19 · **Revisor**: r384-previa-r382 (solo lectura, Opus) · **Diff**: `main...sesion/r382-terraformacion-045` (5 commits, `9a03a10a..242a22d3`)
> **Alcance**: H4 y M1 de `2026-12-19-terraformacion-revision-independiente.md`. CA-H045-3 y CA-H045-4 van a la 045b (no es hallazgo).

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `EarthReservations.cs` y `CommittedEarth.cs` de la rama: sin hallazgos.
- Último registro de batería: `baterias/2026-12-19-bateria-b.md` (PASS, `cc04f63f`). No se compiló ni se pasaron tests (otra sesión compila); la ficha anota la rápida en verde (8706) y las lentas de `World` y `Session`.

## Lo que está bien
- TDD: `test` antes de `fix` en los dos puntos (`9a03a10a`→`1c83b140`, `84bcda66`→`905b97f6`); Fallo inicial con aserción (null, 800 en vez de 1200, `IndexOutOfRange`). 2 archivos de producción.
- Nunca se reserva más de lo que hay: `SourcesOf` (`EarthReservations.cs:210-224`) saca `Units × 400` cm³ de las piezas en orden, cada una como mucho su cantidad; la última puede quedar parcial. Comprobado con 1,5+1,5, varios cortes en un sitio, un corte ya consumido en parte (el registro ya viene rebajado) y variantes distintas (no se unen).
- Arregla de paso un fallo previo: `StockpileSurplus.cs:152` añade un registro por llegada sin unir, así que un corte puede tener dos registros del mismo sitio y variante. Antes `Take` restaba la segunda fuente del primer registro (cantidad negativa); ahora las piezas siguen el orden de los registros y cada una se agota antes de pasar a la siguiente, que es justo lo que `IndexOfRecord` busca.
- Comprometidos de menos de una unidad filtrados (`:205`); ya no salen fuentes ni capas de 0.
- `AvailableEarthCm3` y `Reserve` comparten `CandidatesFor`: la coherencia con comprometidos y con acopios mojados a la vez la da la construcción (falta un test que junte los dos casos, pero no es un defecto).
- Atomicidad de `Take`: cuando lanza, el almacén ya está reservado y los registros de las fuentes anteriores ya se han rebajado. Se acepta porque es un invariante roto y ningún controlador de órdenes captura la excepción (`grep catch` en `src/Simulation`). No es hallazgo.

## Hallazgos

### R1 (medio) · Unir piezas cambia el orden entre cortes y el hash en partidas normales
- `EarthReservations.cs:185-206`: `Joined` deja el candidato unido donde aparece la primera pieza. Si el mismo sitio y variante reaparece en un corte posterior después de otra variante del mismo tipo de suelo, la del corte posterior se adelanta.
- Escenario: un encargo con dos cortes sobre sustratos mezclados; el corte 2 deja en A `silt` desnudo y `gravel` desnudo, el corte 3 deja `silt` desnudo en A. Antes, el orden desnudo era silt(c2), gravel(c2), silt(c3); ahora es silt(c2+c3), gravel(c2). Un relleno que pide menos del total toma otra proporción de sustratos, así que cambian las capas, el terreno y el hash. Pasa aunque todo sea múltiplo de 400 cm³.
- Contradice CA-H045-5 («sin cambio de hash en los casos normales») y la ficha («el orden entre cortes se conserva»), y la doc de `Reserve` (`:53`, «por corte ascendente»). Ningún test lo cubre.
- Arreglo: test con ese escenario (fuentes en orden de corte) y conservar el orden. Una forma: un candidato por pieza en orden de corte cuyas unidades sean `floor(acumulado/400) − floor(acumulado anterior/400)` dentro de su sitio y variante, y las fuentes sacadas de las piezas del grupo en orden. Otra: que el usuario acepte el orden nuevo, y entonces se cambian la doc, la ficha y CA-5.

### R2 (menor) · El H4 sigue abierto entre comprometido y libre del mismo lote
- `EarthReservations.cs:169-178`: el resto comprometido y el libre del mismo sitio y variante se truncan por separado. La ficha lo deja como decisión consciente.
- Escenario: un relleno pide 2 unidades; en A hay 600 cm³ comprometidos y 200 libres (800 en total). Salen 1 + 0 unidades y `Reserve` devuelve `null`; `ReleaseIfUnwanted` no libera porque el propio relleno espera, y `WantedEarth` pide solo 200 de cortes futuros. Si no hay más cortes, el relleno espera sin fin: es el escenario de H4.
- Arreglo: añadir el libre del mismo sitio y variante como última pieza (`Cut = default`) del candidato comprometido; `SetAside` y `Take` ya tratan las piezas sin corte. Basta con que el libre complete la unidad, sin adelantarlo entero. Test del escenario.

### R3 (menor) · `Take` no detecta un registro con menos de lo que se toma
- `CommittedEarth.cs:111-117`: solo lanza si falta el registro; si `records[at].Quantity < taken.Quantity`, guarda una cantidad negativa en silencio. CA-H045-2 pide un error con nombre «si el invariante se rompe».
- Arreglo: `if (at == records.Count || records[at].Quantity < taken.Quantity) throw …`, con su test.

### R4 (menor) · Duplicación `Return` / `IndexOfRecord`
- `CommittedEarth.cs:157-162` repite el bucle de `IndexOfRecord` (`:132-141`). Arreglo: que `Return` use `IndexOfRecord`, en un commit `refactor` aparte.

## Ficha
- `Estado: En curso` con Evidencias y `## Revisión de código` (autorrevisión) de CA-1 y CA-2: correcto para la partición en 045a/045b. Al cerrar R1, corregir la frase «el orden entre cortes se conserva».

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
