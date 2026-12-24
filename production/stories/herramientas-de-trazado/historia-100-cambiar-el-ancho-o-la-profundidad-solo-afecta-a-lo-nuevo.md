# Historia 100: Cambiar el ancho o la profundidad solo afecta a los trazos nuevos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la 099)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743)

## Decisión tomada (usuario, 2026-12-24)
Cambiar el ancho o la profundidad solo afecta a lo que se dibuje a partir de ahí (regla 6). Parte 2 de 2; la unidad es el trazo (099).

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6 (opciones y pasos de deshacer), 8 («Plano que vuelve»), 9, 18 y 19.
**Requisitos**: TR-trazado-008 (lógica de presentación probada sin Godot).
**ADR**: ADR-0016 (aprobado), D2 (trazos del plano) y D7.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- `PlanStroke` (`PlanStroke.cs:27-64`) solo guarda puntos, anclas y tramos; se compara por referencia. `ToolPlan.FinishStroke` (`ToolPlan.cs:110-116`) lo crea con `_content.CurrentStroke()`.
- `TrenchOptions` (`TrenchOptions.cs`) guarda un ancho y una profundidad; cada cambio es un paso (`ToolPlan.Adjust`).
- `TerrainPlanController.Assemble` y `TrenchSight.PlanOf` dan esos valores a todos los trazos; `ChunksOf` (`TerrainPlanController.cs:215-236`) calcula el alcance con el ancho actual.
- `TerrainConfirmation` guarda los `PlanStroke` de cada orden en cola (`_queued`) y `Plan.Return` los devuelve: hoy vuelven con los valores actuales (`[PREGUNTA]` de la 088b, línea 76).

## Criterios de aceptación
- [ ] CA-H100-1 (`ToolPlanTests`/`TrenchOptionsTests`): al terminar un trazo, este queda con el ancho y la profundidad vigentes en ese momento (`PlanStroke.Size`, nulo en los trazos de caminos). Ensanchar o ahondar después no cambia el de ningún trazo terminado. Test antes que el cambio (firma que compile primero; aserción que falla: el trazo terminado conserva 2 m tras ensanchar a 4 m).
- [ ] CA-H100-2: el trazo en curso usa los valores actuales hasta que se termina: es lo que se está dibujando y lo que dice la etiqueta junto al cursor. `[PREGUNTA: aplicada la recomendada: un cambio a mitad de trazo afecta al trazo en curso entero. Alternativa: que el cambio termine el trazo y empiece otro en el último punto; cambia desde dónde se mide el fondo (regla 19)]`
- [ ] CA-H100-3 (`TerrainPlanControllerTests`): `Assemble` da a cada trazo terminado su valor y al trazo en curso el actual. Con dos trazos de distinto ancho, la consulta y el comando confirmado llevan las celdas de cada banda con su fondo (con el evaluador real de la 099).
- [ ] CA-H100-4 (deshacer, regla 6): deshacer el cambio de opción devuelve el valor a la opción y no toca los trazos terminados antes; deshacer «terminar trazo» lo deja en curso (valores actuales) y rehacerlo lo devuelve con el valor que tenía. `Reversed()` conserva el valor.
- [ ] CA-H100-5 (regla 8): un plano rechazado o retirado vuelve con el ancho y la profundidad con que se envió cada trazo, aunque la opción haya cambiado mientras estaba en cola. Cierra la `[PREGUNTA]` de la 088b, línea 76; cambia el test que hoy fije lo contrario.
- [ ] CA-H100-6: la región declarada cubre la banda del trazo más ancho del plano, no solo la del ancho actual (`ChunksOf`): un plano con un trazo de 6 m y la opción en 2 m declara los trozos del de 6 m.
- [ ] CA-H100-7 (`TrenchSightTests`): el dibujo usa el ancho de cada trazo; el fantasma, el del trazo en curso (el actual). Cambiar una opción con trazos terminados solo redibuja lo que cambia de versión, como hoy.
- [ ] Los trazos de caminos no cambian (`Size` nulo; `ToolPlanTests` y `PlanArcsAndAnchorsTests` en verde sin tocar aserciones).
- [ ] Captura (la revisa el usuario): dos zanjas sin confirmar de distinto ancho en el mismo plano, y la etiqueta del cursor con el valor del trazo en curso. Qué debe mirar: la primera no cambia al ensanchar.

## Archivos
Producción: 5 (≤ 5), contados contra `9c472de5`.
- src/Presentation/Tools/PlanStroke.cs (`Size` opcional; lo conserva `Reversed`)
- src/Presentation/Tools/ToolPlan.cs (sella el trazo al terminarlo con lo que le dé la herramienta; sin tocar `PlanHistory.cs`)
- src/Presentation/Tools/TrenchOptions.cs (da al plano el valor vigente; se registra en su constructor, sin tocar `ValleyView.cs`)
- src/Presentation/Tools/TerrainPlanController.cs (`Assemble` y `ChunksOf`)
- src/Presentation/Tools/TrenchSight.cs (`PlanOf`)
Si hiciera falta `PlanHistory.cs` o `ValleyView.cs`, serían 6 o 7: parar y consultar.
Tests: `ToolPlanTests.cs`, `TrenchOptionsTests.cs`, `TerrainPlanControllerTests.cs`, `TrenchSightTests.cs`.

## Fuera de alcance
- Seleccionar un trazo de terreno y cambiarle el ancho o la profundidad (regla 15): sin historia aún; lo propone la principal en la épica.
- La cota del relleno (089b) y la altura y el material del muro (088d): cuando existan, siguen la misma regla con el mismo sello (lo anota quien las haga; se avisa en el informe).
- Reabrir un trazo de terreno (`ToolPlan.Reopen` solo lo usa caminos).

## Dependencias
Depende de: **099**. En serie con 096, 088e, 089b, 088d y 092 (`TerrainPlanController.cs`), con 096 (`TrenchSight.cs`) y con 089b (`ToolPlan.cs`). Recomendado: tras 096 y 088e (ya escritas contra el controlador de hoy) y **antes de 089b y 088d**, para que la cota y la altura nazcan ya por trazo; si van antes, esta historia recuenta sus archivos. No toca `TerrainToolNode.cs` (compatible con 097 y 088e2) ni `TrenchMarks.cs`.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación; el comando sigue llevando celdas.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
