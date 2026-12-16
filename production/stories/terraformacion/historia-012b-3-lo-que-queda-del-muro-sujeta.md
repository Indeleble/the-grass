# Historia 012b-3: Lo que queda del muro sigue sujetando

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r143-tierra
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Origen**: decisión D75; punto 2 de la revisión de la 012b-1.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9 (el apoyo; demoler) y regla 11
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-94a, CA-94b; ningún CA cubre la demolición parcial con desnivel
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado); ADR-0008 (estado: aprobado), D4
**Resumen del ADR**: la evaluación valida sin mutar y da el motivo del rechazo.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: rechazo atómico.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Lo que dice la especificación
Coincide con D75 y no se cambia: un muro terminado impide el encargo que le quita el apoyo (cortar bajo su base en su celda o en una vecina, o bajo su coronación en una vecina del lado alto, también en diagonal), la demolición no está entre las excepciones, y una demolición cuyo talud quitaría el apoyo a algo no es construible. Quien se desvía es el código: `WallDemolition` descarta todas las secciones del muro, también las que no se demuelen.

No dice cómo terminar el talud junto a un muro que queda.

## Criterios de aceptación
- [x] Demoler secciones contiguas de un muro con desnivel cuyo talud cortaría, junto a una sección que queda, por debajo de lo que la sujeta (vecina del lado alto bajo su coronación, o cualquier vecina bajo su base, también en diagonal) se rechaza con `wall_without_support` y no cambia nada. — `Submit_SomeSectionsOfAWallThatHoldsAStep_IsRejectedAndChangesNothing`
- [x] Demoler secciones contiguas de un muro sin desnivel (lado bajo relleno hasta la coronación) es construible; al ejecutarlo desaparecen solo esas secciones, y un encargo posterior que quite el apoyo a una de las que quedan se rechaza con `wall_without_support`. — `Run_SomeSections_LeavesTheWallWithTheOthers`, `Evaluate_ACutBesideASectionLeftStanding_IsRejected`
- [x] Demoler el muro entero se comporta como hasta ahora (CA-94a y CA-94b, talud de 3,22 m ± una celda). — `Evaluate_AWallThatHoldsAStep_CutsABatterOnTheHighSide` y los demás de muro entero
- [x] Las secciones de otro muro del mismo encargo siguen contando para el apoyo, también si comparten celdas con las que se demuelen y sujetan hacia otro lado. — `Evaluate_AWallBesideAnotherOfItsOrder_KeepsTheSupportOfTheOther` (compartir celda no es posible: ver Desviaciones)

## Notas de implementación
- **D111 (2026-12-14), posterior a esta historia:** con D94 (historia 028), la demolición parcial solo se rechaza si el talud descalza lo que queda (corta bajo su base); en llano se admite. El rechazo «bajo su coronación» del primer criterio y la consecuencia descrita en la nota siguiente ya no rigen.
- `[PREGUNTA: aplicada la recomendada]` Se aplica el texto de la especificación: se rechaza. **Consecuencia:** en un muro con desnivel apreciable, casi ninguna demolición parcial será construible, porque el talud desde las secciones demolidas llega en diagonal a la tierra de las que quedan. La alternativa (un remate del muro: el talud respeta la tierra de lo que queda y se admite un escalón lateral en los extremos del hueco) cambia la regla 9 y la regla 8 y necesita aprobación.
- Solo se excluyen del talud y del apoyo las secciones que se demuelen (encargo, celda y lado alto).
- Los tests de la 012b-1 que demuelen parte de un muro con desnivel y esperan que sea construible (`Evaluate_ContiguousSections_DemolishesOnlyThose`) pasan a rellenar el lado bajo, o a esperar el rechazo. Lo mismo los de la 012b-2 por segmentos.

## Fuera de alcance
- Un segundo muro sobre uno terminado (D76, sin especificar).
- Remates, muros nuevos o cambios de la comprobación de pendientes.

## Archivos
- src/Simulation/World/Terraforming/WallDemolition.cs
- tests/Simulation.Tests/World/Terraforming/WallDemolitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WallDemolitionTests"`
```
Submit_SomeSectionsOfAWallThatHoldsAStep_IsRejectedAndChangesNothing(first: 4, count: 2) [FAIL]  Expected: False  Actual: True
Submit_SomeSectionsOfAWallThatHoldsAStep_IsRejectedAndChangesNothing(first: 0, count: 1) [FAIL]  Expected: False  Actual: True
Submit_SomeSectionsOfAWallThatHoldsAStep_IsRejectedAndChangesNothing(first: 1, count: 9) [FAIL]  Expected: False  Actual: True
Con error: 3, Superado: 23, Total: 26
```
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` 0 avisos y `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"` 7544 + 1303 pasan, 0 fallan; lentas de `Terraforming` 12 pasan.

## Desviaciones
- Criterio 4, «comparten celdas»: un encargo no admite dos muros en una celda (`ConfirmWorkOrder.CheckWalls`), así que se prueba con un muro vecino del mismo encargo. Por lo mismo basta excluir por encargo y celda, sin el lado alto.
- Las pruebas de la 012b-1 y 012b-2 que demolían parte de un muro con desnivel rellenan antes el lado bajo.
- Sin soak (decisión del usuario).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED · Archivos: `WallDemolition.cs`, `WallDemolitionTests.cs`
Sin cambios obligatorios ni sugerencias. La consecuencia de rechazar casi toda demolición parcial con desnivel ya está anotada en Notas de implementación (D81).

## Dependencias
- Depende de: ninguna sin hacer. Implementadas (sin cerrar): production/stories/terraformacion/historia-012b-1-pedir-la-demolicion.md e historia-012b-2-ejecutar-la-demolicion.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
