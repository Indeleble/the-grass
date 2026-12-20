# Revisión previa: sesion/r413-historias-caminos

> **Estado**: borrador · **Fecha**: 2026-12-19, repasos 2026-12-20 · **Revisor**: r419-previa-r413 (Opus, solo lectura); repaso y criterios (`qa-tester`): r427-repaso-r413; segundo repaso: r431-repaso2-r413; tercer repaso: r433-repaso3-r413 (Opus, solo lectura) · **Diff**: `main...sesion/r413-historias-caminos` (18 fichas 038-054, `analisis-caminos-2026-12-19.md` y `## Destino` de dos prototipos); arreglos en `0f66c30e..27cd49b9` y `a07618f2`, `c47dcc0b`
> **Filtro sin modelo**: rama solo de documentos: no hay código para `comprobar-premisas.ps1` ni batería. Segundo repaso, sobre el worktree de la rama en `c47dcc0b`: `validar-docs.ps1` 0 errores y 0 avisos (1055 archivos); `comprobar-spikes.ps1` 43 hallazgos, **ninguno** de `geometria-uniones` ni `alineacion-trazado` (todos de spikes ajenos a la rama). Lo de abajo se ha comprobado contra el código y las fichas de `main` (`72ba9d09`).

## Afirmaciones del informe de análisis (punto 7): ciertas
`RoadPlanJunctions.FindCauses` (`RoadPlanJunctions.cs:131-154`) descarta `junction.Pieces`; `PublishedRoadSection` sin piezas; `RoadPlanAssembler` todo `Straight` y sin ancla (`:30,36-38`); `PlanDrawing` con tira por trazo; citas de línea correctas (primera pasada).

## Hallazgos de la primera pasada
1. **Serio, 047 con 6 archivos: CERRADO** (050 con 5, 051 con 3; sin archivos ocultos).
2. **Medio, 043 oculta archivos: CERRADO** (2 archivos; anclas y `Reopen` en la 050).
3. **Medio, 038 sin `RoadPlanEvaluator.cs`: CERRADO** (listado; borde público con `SharedVertexList` interno).
4. **Medio, criterios de la 038 frente al prototipo: CERRADO** (lo de `ladera10` pasó a C1, cerrado abajo).
5. **Medio, nombres de la 042: CERRADO.** 6. **Medio, motivo de la 041: CERRADO** (`min_radius`).
7. **Medio, CA-H039-3 y CA-4: CERRADO** (precedencia «primero el ángulo»; N1 cerrado abajo).
8. **Medio, propuestas sin destino: CERRADO** en `c47dcc0b`:
   - G4, G7 y G15 citan CA-H023c-7, CA-H023b-11 y CA-H023c-8, que **existen** en `main` (`historia-023c-…md:35,36`, `historia-023b-…md:37`) y dicen lo que la fila pide (contorno de las piezas publicadas; aspecto C de K8; unión con tramo curvo).
   - L8 y CA-H049-5 citan «Modo libre en la herramienta de caminos» de «Para desbloquear» (`production/epics/herramientas-de-trazado.md:129` en `main`). L15 partida: L15a en `pasarelas` (épica aplazada, existe); L15b con la fila «Guías al mover un nodo» (`:128`). G6 en B con «Cota en las piezas» (`:127`).
   - Las tres filas pendientes están en `main`, no en la rama: el texto «que pega la principal desde el informe de r413» de G6 y L15b queda viejo, pero no rompe nada (no es hallazgo).
9. **Menor, dependencias: CERRADO.** 10. **Menor, CA-H049-5: CERRADO** (destino en la fila del modo libre).

## Repaso r427 y criterios (qa-tester): estado tras `a07618f2` y `c47dcc0b`
**N1. Menor, CA-H039-3 mide un ángulo con una longitud: CERRADO.** CA-H039-2 define «alineado» como desviación lateral respecto a la cuerda de los vecinos ≤ `tolerancia_geometrica_m`, con su test (un punto a la tolerancia, otro al doble); CA-H039-3 usa la misma medida. El salto de línea entre CA-4 y CA-5 está arreglado.
**C1. Medio, 038 y la cota: CERRADO.** CA-H038-1 dice que la salida es solo planta y manda la cota a la fila pendiente; el test vacío de `ladera10` se ha quitado (CA-H038-4 explica por qué no se prueba); «Fuera de alcance» y la 052 (CA-H052-6) avisan de que las piezas van sin altura; G6 en B.
**C2. Medio, determinismo sin I8: CERRADO.** CA-H038-7: orden A, B frente a B, A con el escenario de CA-H038-2, mismo hash de I7, ids provisionales libres.
**C3. Menor, escenario de `caminomal2.png` sin datos: CERRADO.** Coordenadas comprobadas: cinco tramos de 20 m, rumbos 0°, 30°, −30°, 60° y −90° (desvíos 30°, 60°, 90° y 150°), sin cruces entre ellos; el trazo de 1,5 m mide 20 m a 60° y corta el primer tramo en su punto medio (110; 100). Deja el hallazgo nuevo N2.
**C4. Menor, id estable y posición: CERRADO** (CA-H038-9: trazo lejano «al final»; insertar antes cambia los ids por D4).
**C5. Menor, pasarelas: CERRADO** (CA-H038-11: tira «pasarela» sin plataforma sobre el agua, test tramo–pasarela–tramo con I9; recomendada aplicada y marcada).
**C6. Medio, 052 sin entrada para la red: CERRADO.** CA-H038-12 da `RoadPlanPieces.OfNetwork(lector, tramos, reglas)` sobre el mismo núcleo, uniones completas y compuestas enteras, ids definitivos; tests: red entera = dos conjuntos (mismo hash, sin repetir uniones) y red confirmada = plano por `Of`. Va en `RoadPlanPieces.cs`, ya listado: la 038 sigue en 3 + 2 condicionales (≤ 5).
**C7. Medio, 052 estados con pieza: CERRADO.** CA-H052-1 lista los siete no finales y los cuatro finales; casan con `RoadSectionState.cs:9-19` y `RoadSectionTransitions.IsFinal` (`:12`). Las transiciones de CA-H052-2 existen en la tabla (`ConfirmedNotStarted → Cancelled`, `Built → Dismantled`, `Split`, `Replaced` desde `BeingReplaced`; `RoadSectionTransitions.cs:34-41`).
**C8. Medio, T junto a una unión compuesta: CERRADO.** CA-H052-2 añade la T a menos de `union_distancia_min_m`; CA-H052-3 define el conjunto rehecho (tramos tocados, uniones de sus extremos antes y después, su compuesta entera con las tiras de sus ramas) y lo prueba con contador.
**C9. Menor, trozos y comparación: CERRADO** (CA-H052-4: la pieza que cruza el borde sale entera en los dos trozos con el mismo id; CA-H052-6 compara por el hash de I7).
**C10. Menor, `Reopen` por el inicio: CERRADO** (CA-H050-6: puntos y anclas al revés, flechas con el signo cambiado, misma huella ± tolerancia; test recta–arco–recta y deshacer que devuelve el original).

Recuentos sin cambios: 038 ≤ 5, 039 sin archivos nuevos, 050 = 5, 052 = 4 (5 condicional). Ids y enlaces: `validar-docs.ps1` limpio.

## Hallazgo nuevo del segundo repaso
**N2. Menor (CERRADO, ver tercer repaso), 038: el cruce del escenario queda justo en el umbral de fusión** (`historia-038-…md:18`, CA-H038-2). El cruce X en (110; 100) está a **10,000 m** del quiebro de 30° en (120; 100), y `union_distancia_min_m` con 4 m es 10 m (`data/logistics/roads/junctions.jsonc:28-31`). `CompoundJunction.AreClose` compara con `<` estricto (`CompoundJunction.cs:307-308`) y `FusingDistance` toma además el máximo con los núcleos dibujados (`:291-294`): que el X y el quiebro se fusionen o no depende de esa desigualdad y del tamaño de los núcleos, no de lo que el escenario quiere probar. La ficha dice «los quiebros están a 20 m … para que no se fusionen» pero no tiene en cuenta el cruce. Escenario: la implementación pasa CA-H038-2 con dos plataformas; un ajuste legítimo (`≤`, o un núcleo de 60° algo mayor) las funde en una compuesta y cambian las piezas, los ids provisionales de CA-H038-7 y la base de CA-H038-12 sin que nadie haya roto nada. Arreglo (una línea): alejar el cruce, p. ej. empezar el zigzag en (80; 100) (primer tramo de 40 m) y el trazo de 1,5 m de (95; 91,34) a (105; 108,66), cruce en (100; 100), a 20 m del quiebro y del extremo libre; o decir en la ficha que el X y el quiebro de 30° se funden y que el test lo afirma.

## Tercer repaso (r433-repaso3-r413, Opus, solo lectura): N2 CERRADO en `e0032f01`
- **Aritmética de CA-H038-2** (`historia-038-…md:21` en la rama): el trazo de 1,5 m de (95; 91,34) a (105; 108,66) tiene Δ = (10; 17,32), longitud √(100 + 300) = **20 m**, rumbo atan(17,32/10) = **60°**; su punto medio (100; 100) es el del primer tramo (80; 100)–(120; 100), que ahora mide **40 m**. El cruce X queda a **20 m** del quiebro de 30° y del extremo libre, el doble de `union_distancia_min_m` ≈ 10 m (`caminos/especificacion.md:512`): ya no depende de `<` frente a `≤` ni del tamaño de los núcleos.
- **Resto del escenario, coherente:** los otros cuatro tramos siguen midiendo 20 m con rumbos 30°, −30°, 60° y −90° (desvíos 30°, 60°, 90° y 150°); los extremos del trazo fino quedan a ≥ 17,3 m del quiebro y no son uniones. No quedan coordenadas viejas: `git grep` en la rama de `91,34`, `108,66`, `137,32` y `(100; 100)` solo da CA-H038-2; las demás citas del escenario (`historia-038:50`, CA-H038-7, `historia-040:19,23`) lo nombran sin números, y los prototipos no lo citan.
- **G6 y L15b** (`geometria-uniones/README.md:142`, `alineacion-trazado/INFORME.md:86`) remiten ya a las filas «Cota en las piezas» y «Guías al mover un nodo» de la sección «Para desbloquear» de la épica, que existe (`production/epics/herramientas-de-trazado.md:126-128`); desaparece el texto viejo «que pega la principal».
- `validar-docs.ps1`: 0 errores, 0 avisos (1038 archivos).

## Sin hallazgo
051 (CA-1 a 6, 3 archivos); 053 (3 archivos, captura con «qué debe mirar») y 054 (3); 045 CA-2 coherente con CA-H043-2; 040 con `RoadToolSetup` para la 048; D-1 y D-2 anotadas. CA-H052-1 «una unión con menos de 2 ramas con pieza desaparece (o pasa a extremo libre)» se lee bien (1 rama: extremo libre; 0: desaparece); no se abre.

Veredicto: APROBADA
Hallazgos abiertos: 0
