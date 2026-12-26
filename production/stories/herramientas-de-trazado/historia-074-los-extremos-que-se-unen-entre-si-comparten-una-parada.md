# Historia 074: Los extremos del plano que se unen entre sí comparten una parada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r769: recontados contra `main` `f39cc591`, siguen 4 y ninguno lo reclama otra sesión; comparte `SectionResolver.cs` y `RoadPlanTopology.cs` con la 075: en serie, la 074 primero)

## Contexto
**Origen**: repaso r573 de la previa de la 069 (`production/informes/revisiones/previa-r566-069.md`), riesgo residual de m4; TD-531. Cuando un extremo del plano se une al extremo de otro tramo del plano, y ese otro extremo se une a un tercer tramo del plano (o al primero), se usa el punto dibujado y no la parada resuelta: `separacion_nodos` a 0 m (cruce en X con imán sobre una calle nueva oblicua) o a ~1 m (extremos cercanos sin imán). Rechazo seguro, sin red corrupta.
**Especificación**: `interfaz/herramientas-de-trazado` regla 11 «Unión de extremos» (aprobada). **ADR**: ADR-0016 D10 (aprobado).

## Criterios de aceptación
- [x] CA-H074-1: cruce en X con dos trazos sobre una calle nueva oblicua del plano, con el imán activo → una sola parada compartida, plano construible. Test en los dos órdenes de trazos.
- [x] CA-H074-2: dos extremos del plano a menos de 1,5 m sin imán → una sola parada, construible. Test en los dos órdenes.
- [x] CA-H074-3: prioridad fija de la parada del grupo: red; después, pie sobre un tramo del plano; después, punto dibujado. En el empate, el menor (sección, extremo), con las secciones ordenadas por lo dibujado y no por el orden de los trazos (previa r785, 8).
- [x] CA-H074-4: el resultado no depende del orden en que se resuelven los tramos; aritmética entera; hash del día 1 sin cambios.

## Archivos
Producción: 4, contados contra `main` en `9b27c417`:
- `src/Simulation/Roads/SectionEnds.cs`
- `src/Simulation/Roads/SectionResolver.cs`
- `src/Simulation/Roads/RoadPlanTopology.cs` (la pasada de grupos va entre la resolución de los extremos y `Resolve`, líneas 59-61)
- `src/Simulation/Roads/PlanEndGroups.cs` (nuevo: unión de conjuntos)

**Lo que falla hoy**: `SectionEnds.cs:186-192` resuelve el extremo ajeno sin el plano (`withThePlan: false`), así que, si ese extremo se une a su vez a otro tramo del plano, devuelve el punto dibujado y `OnThePlan` (`:170-182`) usa dos paradas distintas. Con dos extremos cercanos, cada uno toma el punto dibujado del otro.

## Fuera de alcance
El pie a 1 mm sobre un tramo propio oblicuo de la 043.

## Dependencias
- Depende de: 069 (integrada).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
- **Fallo inicial** (`faf99e0d`, `RoadPlanEndGroupTests`, 8 de 12 en rojo por aserción): cruce en X sobre la calle oblicua, `Expected: (… Z = 104563) Actual: (… Z = 104564)` (la calle pasa a 1 mm de donde acaban los trazos); dos extremos a 1 m, cada uno en el punto dibujado del otro (`Expected X = 100000, Actual X = 101000`); rama unida a un extremo que toca la calle, `Expected (110000, 100000) Actual (110000, 100500)`.
- **Verde final**: rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 9487 (1 omitido), Presentation 2409, 0 fallos. Lentas de `Roads`: 4/4. `dotnet format --verify-no-changes` y `comprobar-premisas.ps1` sin hallazgos.
- **Hash del día 1** (semilla 1): 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`, idénticos con la rama y con `82291af3` (`data_hash` `09525fbc…`). El `b8dd4e089ab7259d` de `sesiones.md` está desfasado.

## Cambios respecto a la ficha
- Archivos de producción: 5, no 4: `RoadPlanEndJoins.cs` también, para buscar el pie en el interior de un tramo aunque lo más cercano sea un extremo (sin ello CA-H074-1 falla).
- `RoadPlanJunctionsTests.TwoSectionsOfThePlan_ThatTouchWithoutACommonNode_Overlap`: dos paralelas cuyos extremos se tocan ahora comparten el arranque y se rechazan por `junction_angle` y `node_spacing`, no por `overlap` (antes pasaba porque los arranques se intercambiaban y los trazos se cruzaban). La frontera del solape se prueba ahora con un arco que toca la recta por el vientre.

## Decisiones aplicadas
- [PREGUNTA: aplicada la recomendada] Entre puntos dibujados gana el de un extremo que no busca a ningún otro, y solo después el menor (sección, extremo): así un extremo que se engancha al final de un camino no mueve ese camino (069, CU-21).
- [PREGUNTA: aplicada la recomendada] No se toma el pie sobre un tramo que tiene un extremo en el propio grupo (ese extremo retrocedería hasta el medio de su propio tramo, recortándolo); ese grupo usa el punto dibujado.
- [PREGUNTA: aplicada la recomendada] La transitividad tiene tope (previa r785): los grupos se forman del par más cercano al más lejano; ninguno reúne los dos extremos de un tramo ni arrastra un extremo, a través de otros, más que la distancia de unión (media suma de anchos). La unión **directa** no cambia (069): el extremo sigue al que toca adonde vaya, hasta unos 2,5 m con caminos de 1,5 m, como exige la previa r567 m4.
- Si se descarta un pie, el grupo usa el punto dibujado del extremo del tramo donde estaba.
- Dos extremos dibujados a mano, al alcance, que tocan la misma calle con los pies a menos de la separación, comparten el primer pie.
- Dos tramos de un grupo que se cruzan a menos de la separación de la parada común se cruzan en ella, también si es de la red.
- Un tramo que se queda sin longitud da `min_ring` (antes hacía caer al evaluador en el perfil que sigue el terreno).

## Arreglos de la previa r785
- **Archivos**: 6 de producción en total; se añade `TerrainFollowingProfile.cs` (el motivo del tramo sin longitud; `RoadPlanEvaluator.cs` está reclamado por r691-079b).
- **Fallo inicial** (`518f9bd1`): por aserción en los cinco casos, p. ej. los dos extremos de la calle en el mismo punto (`Expected (100000, 107800)`, `Actual (100000, 100000)`), 3 paradas en vez de 2 en la esquina en L, y el pie propio en vez del primero en la X a mano. El test del tramo sin longitud se corrigió después (sus coordenadas no lo producían) y entonces fallaba con `IndexOutOfRangeException`.
- **Cambio de test**: `Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort` ya no arrastra 3,1 m el segundo trazo: se une a la calle donde la toca.
- **Verde final**: `Roads` 942 (1 omitido); rápidas: Simulation 9497 (1 omitido), Presentation 2409, 0 fallos; `dotnet format --verify-no-changes` y `comprobar-premisas.ps1` sin hallazgos. Hash del día 1 (semilla 1) sin cambios: `85950f9b58720786` / `6a4b46b6f363a794`.

### Hallazgos 6 y 7 (repaso r785)
- **6**: una pareja que se toca sobre la misma calle construida se une (`PlanEndGroups.Accepts`), y en una calle del plano gana el pie del extremo que no busca a ningún otro (`SharedBy`). El plano da la misma parada en los dos órdenes. Con la calle construida se unen en los dos órdenes, pero la posición es el pie del primer trazo del plano (desempate que ya fija la X a mano).
- **7**: comentario en `TerrainFollowingProfile.cs`: el 1 de `min_ring` es su parámetro, no milímetros.
- **Fallo inicial** (`55f90d44`, por aserción, 3 de 28): calle construida, las dos paradas distintas (`X = 110000` y `X = 111300`) en ambos órdenes; calle del plano, orden calle, oeste, este: `Expected (111300, 111300)`, `Actual (110000, 111300)`.
- **Verde final**: rápidas: Simulation 9501 (1 omitido), Presentation 2409, 0 fallos; lentas de `Roads` 1/1; `dotnet format --verify-no-changes` y `comprobar-premisas.ps1` sin hallazgos. Sin archivos de producción nuevos.

### Hallazgo 8 (cuarta ronda)
- **Causa, más amplia que el hallazgo**: todos los empates iban al primer trazo del plano, así que el orden cambiaba qué punto se tomaba y, con él, el veredicto.
- **Arreglo**: `RoadPlanTopology.Resolve` resuelve los tramos en un orden dado por lo dibujado (puntos, anclas, alturas, arcos y ajustes) y devuelve el resultado en el orden pedido; `PlanEndGroups.SharedBy` toma el primer punto de su clase (red, pie, dibujado) que aceptan todos, y en la red compara cada lugar con el elegido. Sin archivos de producción nuevos.
- [PREGUNTA: aplicada la recomendada] El desempate deja de ser «el primer trazo del plano» (CA-H074-3 y decisión 2 de la 069, también recomendada aplicada): gana el primero según lo dibujado, en la práctica el que arranca más al oeste (menor X, después menor Z). Cambian los valores esperados de cuatro tests.
- **Fallo inicial** (`cdcb56e4`, `RoadPlanEndGroupOrderTests`, 6 de 6 en rojo por aserción): en la cadena T, U, W, 16 de 24 órdenes con dos paradas; planos de 300 por familia cuyo veredicto dependía del orden: cadenas 53 (calle del plano) y 133 (construida), abanicos 100 y 103. Con el arreglo, 0 en las cuatro.
- **Alcance del test**: 2 a 4 trazos rectos junto a una calle recta, terreno llano, un solo tipo, anchos de 1,5 y 3 m, sin imán. No prueba arcos, anclas ni pendientes.
- **Verde final**: `Roads` 952 (1 omitido), con las lentas; rápidas: Simulation 9503 (1 omitido), Presentation 2409, 0 fallos; `dotnet format --verify-no-changes` y `comprobar-premisas.ps1` sin hallazgos.
- **Hash del día 1** (semilla 1) tras `93e2da85`: 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`, sin cambios.

## Revisión de código
Autorrevisión (2026-12-25, sin subagentes) sobre `git diff 82291af3 -- src tests`, tras el filtro sin modelo (`comprobar-premisas.ps1` sin hallazgos, rápidas en verde). No sustituye a la revisión independiente previa a la integración.

- **Arquitectura y determinismo**: solo `src/Simulation/Roads`; sin Godot, azar ni reloj; aritmética entera; grupos nombrados por su extremo de menor índice y recorridos en el orden de lo dibujado (hallazgo 8). Sin números de diseño.
- **Arreglado en la rama**: `OnThePlan` con 6 parámetros (ahora 3); `i / 2` repetido (`SectionOf`); rama inalcanzable para dos paradas de red en un grupo; la exclusión del pie sobre un tramo propio no tenía test.
- **Para el revisor**: la igualdad de cuerdas paralelas (1,5 m) deja los extremos lejanos sin unir por la regla «solo se une el arranque» de 069; el plano se rechaza igual.

Veredicto: APROBADA

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
