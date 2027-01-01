# Historia 013: El talud de una zanja no cierra la otra en el cruce

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), regla 8 y «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado)
> **Origen**: `production/informes/revisiones/previa-r1101-zanjas-en-el-valle.md`, «Para una historia»; visto en la captura 03 de la 007.

## Criterios de aceptación
- [x] Una forma vale también en una celda de su banda que está por debajo de su fondo por el talud de otra zanja que sigue en pie, si no se ha rellenado después y su obra ha llegado allí. Test antes, con taludes reales (`TargetSurface`), en grava, limo y arcilla y en los dos órdenes. `DugFieldCrossingTests.Update_With…BankOfADeeperOne…`, `…OnlyConfirmedAcrossABank…`, `…FilledBeforeTheBank…` y `…WhereARoadCutsUnder…`; capturas 01-03.
- [x] No cambian la simulación ni el hash. Sin cambios en `src/Simulation`, `src/ModApi`, `src/Content`, `data/` ni SimCli.
- [ ] Captura revisada por el usuario.

`[PREGUNTA: recomendado]` No avisar de «sin excavar» en celdas que ya bajó otra excavación; toca el evaluador y va aparte.

## Archivos (2 de 2)
`src/Presentation/View/DugHistory.cs`, `src/Presentation/View/DugField.cs` (solo su resumen). Tests: `DugFieldCrossingTests.cs`.

## Dependencias
007.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Rama
`sesion/r1103-talud-cruce`

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~DugFieldCrossingTests"`): fallan los 5 casos de `Update_WithTheShallowOneDugAfterTheBankOfADeeperOne_DrawsBothWhole` y los 5 de `Update_WithTheBankOfADeeperOneDugAfterTheShallowOne_DrawsBothWhole`:
```
Assert.Empty() Failure: Collection was not empty
Collection: ["(26500, 20000): 98000 instead of 93000", "(31500, 20000): 98000 instead of 93000", "(26500, 20500): 98000 instead of 90000", ...
```
`…OnlyConfirmedAcrossABank…` y `…FilledBeforeTheBank…` pasan ya: guardan lo que el arreglo no puede romper.

**Verde final** (2026-12-29): `dotnet build TheGrass.sln -m:1` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 3677 de presentación y 11324 de simulación pasan, 1 omitida, 0 fallan.

**Capturas** (`production/informes/evidencias/suavizado-del-terreno-013/`), en el valle con semilla 1, zanjas de 2 m de ancho en grava: 01 y 02, la de 2 m de honda cavada primero y la de 1 m después; 03, al revés. En las tres se ven las dos enteras. El aviso «Tramo sin excavar (16 m²)» sigue saliendo al trazar la segunda en 01, como dice la `[PREGUNTA]`.

**La regla**: una celda por debajo del fondo de una forma la admite si lo último que la cortó es una zanja (un encargo con formas; un camino no lo es), no se ha rellenado desde ese corte ni desde el encargo de la forma, y la obra de la forma ha llegado allí (como antes). Sustituye a exigir otra banda a la cota de la celda.

## Pendientes
- Captura revisada por el usuario. Qué mirar: que las dos zanjas lleguen enteras al cruce y las pequeñas muescas redondeadas de sus esquinas.
- No jugado en el valle: limo y arcilla (solo tests), cruce con agua y relleno sobre el cruce.
- `[PREGUNTA: aplicada la recomendada — el aviso «sin excavar» no se toca aquí]`: toca el evaluador (`src/Simulation`); necesita historia si el usuario lo quiere.

## Revisión de código
Autorrevisión de la sesión r1103-talud-cruce (2026-12-29) sobre `44944cbda`; falta la previa de la principal. Arquitectura: solo `Presentation`, lee la publicación y no toca la simulación. TDD: test `ff25179dc` antes del arreglo `44944cbda`. Sin números de diseño nuevos. `HoldsBelow`, que recorría las formas vecinas, pasa a `IsCutDown`, que solo consulta lo último que cortó la celda. Sin hallazgos abiertos.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
