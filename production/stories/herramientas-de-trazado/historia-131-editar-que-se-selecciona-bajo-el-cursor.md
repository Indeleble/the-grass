# Historia 131: En Editar, el clic selecciona lo que hay bajo el cursor (la lógica)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-26) · **Rama**: sesion/r880-borrado-131 · **Última actualización**: 2026-12-26 · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: r417 H4 (Editar caminos sin historias de pantalla), primer corte
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15, «Clic en Editar» · **ADR**: ADR-0016 (aprobado) D2; ADR-0010 (aprobado: la vista solo lee publicaciones)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna
> **Cambia la simulación**: no.

## Contexto
La red tiene comandos de edición (`Roads/EditRoadCommands.cs`) y la pantalla no tiene Editar: `RoadToolInput` solo dibuja con `SubTool.Draw`. `PublishedRoadNetwork` ya da nodos, tramos, ejes, caminos e índice por trozo (`SectionsNear`).

## Criterios de aceptación
Entradas: la red publicada, el punto del suelo en milímetros, el radio de selección (lo da quien llama), `separacion_nodos_min_m`, el id del tipo pasarela y la selección actual. Solo cuentan los tramos que no están en estado final (`Cancelled`, `Split`, `Dismantled`, `Replaced`) y sus nodos. Gana la primera que se cumpla.

- [x] CA-H131-1: con un nodo dentro del radio, sale ese nodo; con dos, el más cercano y, a igual distancia, el de id menor.
- [x] CA-H131-2: el cursor sobre un tramo, fuera del radio de todo nodo, en un punto del eje (el más cercano al cursor) a menos de `separacion_nodos_min_m` de un nodo cualquiera de la red, selecciona ese nodo; con dos, el más cercano a ese punto y, a igual distancia, el de id menor. A la separación exacta, no.
- [x] CA-H131-3: con un camino seleccionado (él, uno de sus tramos o uno de sus nodos), el clic sobre uno de sus tramos selecciona ese tramo, también si es una pasarela de ese camino. Con un nodo compartido por varios caminos, cuentan como seleccionados todos los que tienen un tramo vivo en él: test con una T de dos caminos y clic en un tramo de cada uno, los dos dan el tramo.
- [x] CA-H131-4: el clic sobre un tramo de otro camino, o sobre cualquier camino sin selección (el primer clic), selecciona ese camino, no el tramo.
- [x] CA-H131-5: una pasarela de otro camino se selecciona como pasarela (su tramo), detrás de 1 a 4.
- [x] CA-H131-6: en vacío no queda nada seleccionado.
- [x] CA-H131-7: un tramo en estado final bajo el cursor, y sus nodos sin otro tramo vivo, no se seleccionan.
- [x] CA-H131-8: dos tramos de la misma categoría bajo el cursor (dos caminos, o dos tramos del seleccionado): gana el de eje más cercano al cursor y, a igual distancia, el de id menor.

- [x] CA-H131-9 (apuntar para borrar): aparte del clic, otra función da el tramo vivo bajo el cursor con el desempate de CA-8 y **sin** la prioridad del nodo de CA-1 y CA-2. Test: en un tramo de 3 m con `separacion_nodos_min_m` = 2, el clic en el medio da un nodo y esta función da el tramo.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Con el orden de la regla 15, un tramo de menos del doble de `separacion_nodos_min_m` (muchas curvas generadas) nunca se selecciona con el clic: todo él está cerca de un nodo. La regla 15 pide poder borrarlo «apuntando a una curva»: Supr sin nada seleccionado raya el tramo que hay bajo el cursor (CA-9; 140).
- `[PREGUNTA: aplicada la recomendada]` «Dentro del radio» de un tramo: la distancia del cursor a su eje es como mucho el radio más la mitad de su ancho.
- `[PREGUNTA: aplicada la recomendada]` Un camino y una pasarela bajo el cursor: gana el camino (orden de la regla 15).

## Archivos (1)
- `src/Presentation/Tools/RoadEditSelection.cs` (nuevo: función pura y el tipo de la selección)
- Test: `tests/Presentation.Tests/Tools/RoadEditSelectionTests.cs` (nuevo)

## Fuera de alcance
Borrar (133); el clic y el resaltado en el valle (140, 141). La ficha del camino, la selección de nodos del plano y de planos en cola, mover y añadir nodos: épica `edicion-de-caminos`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (firmas que devuelven `default` y `null`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditSelectionTests"` — 34 pruebas, 28 fallan y 6 pasan (los casos en que no debe salir nada: CA-6, los cuatro estados finales de CA-7 y el 1501 mm de CA-9).

```
APointOfTheAxisCloserThanTheSpacingToANode_SelectsTheNode(along: 1999, aside: 0, isNode: True)
   Assert.Equal() Failure: Values differ
   Expected: RoadSelection { Kind = Node, Id = 1 }   Actual: RoadSelection { Kind = None, Id = 0 }
PointingBetweenARoadAndAFootbridge_GivesTheNearer
   Assert.Equal() Failure: Values differ
   Expected: 1   Actual: null
```

**Verde final** (2026-12-26, commit `5ae21870`): `dotnet test TheGrass.sln --filter "Category!=Slow"` — Presentation 2601 pasan; Simulation 10211 pasan y 6 omitidas; 0 fallan; build sin warnings; `dotnet format --verify-no-changes` en los dos archivos, OK. Las 34 pruebas de `RoadEditSelectionTests` pasan. Sin pruebas lentas de lo tocado (Presentation/Tools). `comprobar-premisas.ps1`: sin hallazgos. `comprobar-deuda.ps1` (archivos y rama): sin deuda.

**Cobertura:** CA-1 a CA-9, cada uno con sus casos en `RoadEditSelectionTests` (marcados `// CA-H131-n`).

## Decisiones propias
1. El punto del eje de CA-2 es el del tramo vivo de eje más cercano al cursor (uno solo), aunque haya otros tramos al alcance.
2. «Dentro del radio» de un nodo incluye la distancia exacta; la mitad del ancho se trunca al milímetro.
3. CA-9 da el eje más cercano, sea camino o pasarela: la prioridad del camino sobre la pasarela es solo del clic.
4. La selección es `RoadSelection(Kind, Id)`; las entradas fijas van en `RoadEditRules`.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED · Archivos: `RoadEditSelection.cs`, `RoadEditSelectionTests.cs`
Revisión de la propia sesión (ADR-0010 y ADR-0016: cumple; arquitectura, TDD y umbrales de código: sin hallazgos). No sustituye a la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
