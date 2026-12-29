# Historia 012: En el cruce de zanjas manda el suelo más bajo

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Implementada · **Rama**: `sesion/r1099-cruce` · **Última actualización**: 2026-12-29
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Origen**: ficha 011, «Pendiente» (2026-12-29): `DugFieldTile.Offer` une dos formas por el borde más cercano, no por la que deja el suelo más bajo; 28 y 24 muestras hasta 0,76 m demasiado altas. **Antes de la 007.**

## Criterios de aceptación
- [x] Donde dos formas se solapan o se tocan, el campo da la que deja el suelo más bajo, contando talud y pie. Test antes, en los dos órdenes. (`DugFieldCrossingTests`)
- [ ] (falta que el usuario mire las capturas) `bottoms` y `bottoms-reversed` sin escalón: la escena da sus casillas rellenadas en `Filled`. Captura revisada por el usuario.
- [x] Las zanjas sueltas y los cruces con el mismo fondo quedan igual. (`DugFieldTests` sin cambios en sus valores; la captura `near`, con un cruce de fondos iguales, es idéntica byte a byte)

## Archivos (6)
`DugFieldTile`, `DugField` (una lista reutilizada), `DugTrialShapes`, `TerrainBuildSource` y `DugTileTextures` (la pendiente y el pie pasan a `DugFieldSettings`), `terrain_surface.gdshader`. `DugShape` no hizo falta aquí.

## Decisiones propias
- **Sin surcos entre muestras:** el sombreador mezcla distancia y fondo por separado, y al cambiar de zanja de una muestra a otra saldría un surco. Donde la forma que manda puede cambiar en la muestra de al lado, la distancia no baja del pie del talud: el suelo dibujado en la muestra es el mismo (`DugFieldTile.FlattenBeside`).
- **Sombreador:** la normal del talud cuenta también cómo cambia el fondo; sin eso, el cruce mostraba manchas de luz. Con un solo fondo da lo mismo que antes.
- `[PREGUNTA: aplicada la recomendada]` El sombreador no estaba en la lista de la ficha; se ha añadido para no dejar ese defecto (6 archivos, en el límite).

## Dependencias
006 y 011.

## Pendiente
- Que el usuario revise `production/informes/evidencias/suavizado-012/` (`bottoms`, `bottoms-reversed`).
- Repaso de los arreglos del sombreador por `godot-shaders-specialist` (sesión sin subagentes): lo reparte la principal.

## Evidencias
**Fallo inicial**
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DugFieldCrossingTests" -m:1` (9 casos de la 012 fallan):
```
Update_WithTheDeeperTrenchDugFirst / DugLast / WithBothInOneOrder_GivesTheLowestGroundOfBoth: Assert.Empty() Failure:
["(30500, 14000): 133000 instead of 123104,076400856", "(31000, 14000): 133000 instead of 126639,610306789", ...]
```
`Update_BetweenTheSamplesOfACrossing_NeverGoesBelowThem` pasaba con la regla vieja; con la nueva y sin `FlattenBeside`, sus 4 casos fallan (comprobado).
```
Field_OfTheTrialScene_GivesWhatIsFilledBackAsFilledAndNotAsCut: Assert.Empty() Failure: [CellIndex { Value = 21047 }, ...]
```

**Verde final**
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3627, Simulation 11324 (1 omitida), 0 fallos.
- `dotnet build TheGrass.sln`: 0 avisos; `dotnet format --verify-no-changes` sin cambios en las carpetas tocadas.
- Capturas de la escena repetidas tras el último cambio de código. No toca `src/Simulation` ni `data/`: sin hash ni lentas.

## Revisión de código
**`godot-shaders-specialist` (2026-12-29), `terrain_surface.gdshader`: 1 medio y 1 menor, arreglados.**
- **Medio, normal en el fondo plano:** la pendiente del fondo solo contaba por encima del pie, y `FlattenBeside` deja distancias justo en él: una rampa entre dos fondos se iluminaba como horizontal. Ahora el fondo cuenta siempre y la distancia solo sobre el pie (`dug_field`).
- **Menor, normal según la cámara:** donde cambia el fondo el rayo puede pasarse del suelo, y eso elegía la normal de pared. Ahora la pared se reconoce por el campo en el punto (`dug_is_wall`: no llega nada, o sube más del doble que el talud), no por cómo llegó el rayo. El rayo aún puede pasarse; la bisección lo devuelve al suelo, y el comentario de `dug_step` lo dice.
- **Comprobación:** las 11 capturas de `DugTrial`, antes y después, cambian entre 1 y 32 píxeles de 1,44 millones. No hay regresión, pero la escena tampoco enseñaba el moteado: el arreglo se apoya en la lectura del código.

**Previa de la rama:** pendiente del repaso del revisor (`previa-r1099-cruce.md`, M3 y m1).

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
