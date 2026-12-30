# Historia 088d3a: El perfil de la presa, su altura con las teclas y el material del muro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: `sesion/r1026-088d3a`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r1016: parte 1 de 2 de la [088d3](historia-088d3-muro-libre-en-el-valle.md))

## Contexto
Decisión del usuario (2026-12-24): «mantenga la altura inicial y siempre bajar hasta el suelo. Que sea sencillo al jugador y entender a primera vista como va a funcionar la presa». Aquí va todo lo que se puede probar sin motor; la [088d3b](historia-088d3b-muro-libre-en-el-valle.md) lo monta en el valle y enciende el botón. Muro **sigue apagado** (`ToolSelector.NotMadeYet`): los tests ponen la subherramienta en `ToolOptions`, como los de la 088d2.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 7, 18 y 23. **Requisitos**: TR-terra-011, TR-trazado-010.
**Ensamblados**: Presentation y Content · **APIs de Godot**: ninguna

### Quién da a `WallOptions` el material y su altura máxima
`WallLimits` pide el índice del material y su altura máxima en metros (088d2). Presentation y Game no pueden nombrar `TerraformingParameters` (estado de trabajo), así que lo resuelve **Content**: un método de `BaseGameContent` busca `default_wall_material` (datos de las herramientas) entre los materiales de muro de la terraformación y devuelve un registro de valores simples (su posición, que es el índice que usa el evaluador, y su `max_wall_height_m`), como hace `ToolRegion`. La 088d3b solo lo pasa a `WallLimits` con `height_step_m`.

## Criterios de aceptación
- [ ] CA-H088d3-1: una función pura (`WallProfile`, test antes que la implementación) da, a lo largo de todos los trazos, los puntos de suelo y una sola coronación = suelo de la celda del primer punto del primer trazo + altura: cota superior constante, inferior la del suelo, y ningún paño donde el suelo alcanza la coronación. Marca los paños donde coronación − suelo pasa de la altura máxima del material, que recibe como entrada (D100). Como la simulación, la coronación y esa marca usan el **suelo de la celda** (`TerrainHeightSampler.HeightAt` en su centro), no el interpolado; el borde inferior dibujado sigue el terreno que se ve. El test incluye dos trazos con suelos de partida distintos, un paño que pasa del máximo y un paño en ladera donde el suelo de la celda pasa del máximo y el interpolado no (queda marcado). Las dos alturas (de celda y dibujada) entran como funciones; no reserva memoria por fotograma cuando nada cambia. Da tramos de `WallStation` (punto en metros, suelo, coronación), definido aquí; el muestreo de una polilínea con una coronación dada es una función pública, que la [088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md) reutiliza con los muros construidos.
- [ ] CA-H088d3-2 (la parte sin motor; en pantalla, en la 088d3b): `WallSight` entrega el alzado del plano de muro con `WallProfile`, de la coronación al suelo, también con el tramo fantasma hasta el cursor, con la altura y el máximo de `WallOptions`; solo lo entrega cuando cambia (sin reservar por fotograma si no cambia), vacío sin plano de muro o sin herramienta abierta, y marcado como pendiente con otra herramienta abierta, como `TrenchSight` (096). `[PREGUNTA: aplicada la recomendada: el alzado sigue la misma visibilidad que la banda de la zanja (regla 7).]`
- [ ] CA-H088d3-3 (la parte sin motor): cada paño lleva su clase. Si el plano es No construible, todos llevan la de no construible; con `wall_too_high`, solo los que marca `WallProfile` (D100). `[PREGUNTA: aplicada la recomendada: si además hay otro motivo, todo el muro sale no construible.]`
- [ ] CA-H088d3-4: AvPág y RePág (las acciones `height_step_up` y `height_step_down`) suben y bajan la altura con Muro; la rueda de ancho no hace nada. `TerrainToolKeys.Listens` vale también con Muro si hay `WallOptions` (de él dependen la etiqueta de altura y el fantasma).
- [ ] CA-H088d3a-material: el método de `BaseGameContent` da, con los datos del juego, la posición de `default_wall_material` entre los materiales de muro y su altura máxima; con otro material por defecto (`wood`), los de ese.

## Archivos
Producción: 4 (≤ 5), contados contra `sesion/r1010-088d2` (`32d7defdc`).
- src/Presentation/Tools/WallProfile.cs (nuevo: perfil, `WallStation` y muestreo)
- src/Presentation/Tools/WallSight.cs (nuevo: qué alzado se enseña y con qué clase, como `TrenchSight`)
- src/Presentation/Tools/TerrainToolKeys.cs (Muro en `Listens` y en `Apply`)
- src/Content/BaseGameContent.cs (material por defecto del muro: índice y altura máxima)

Un sexto archivo: parar y consultar. Tests: `WallProfileTests.cs` y `WallSightTests.cs` (nuevos), `TerrainToolKeysTests.cs` y uno de `tests/Simulation.Tests/Content/`.

## Fuera de alcance
La malla, montarlo en el valle, el clic, encender el botón y la captura ([088d3b](historia-088d3b-muro-libre-en-el-valle.md)).

## Dependencias
- Depende de: [088d2](historia-088d2-muro-libre-en-la-herramienta.md) integrada (su revisión previa puede cambiar `WallOptions`: recontar al empezar).
- Desbloquea: 088d3b.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (`08ecfb2c5`, con firmas que compilan): 22 de 83 en Presentation y 2 de 2 en Content. `APanelOverTheTallestWall_IsMarked`: `Expected: [False, True] / Actual: []`; `Walling_TheHeightKeys…`: `Assert.True() Failure, Expected: True, Actual: False`; `ToolWall_OfTheBaseGame…`: `Expected: { Material = 0, MaxHeightM = 3 } / Actual: { Material = 0, MaxHeightM = 0 }`. Los de `WallSight` fallaban porque `Take` no daba alzado.
**Verde final** (`8db4a8384`): rápidas de la solución en verde (Presentation 3262, Simulation 11023 y 1 omitida); lentas en Release: Content 381, Session 33, SimCli 27. Hash con río (semilla 1, día 1 12:00): `1622e6deff71784a`, sin cambios. `comprobar-antes-de-revisar.ps1`: 0 using sin uso, sin premisas; 17 deudas de CARPETA en `src/Content`, de validadores y bindings que la rama no toca (ningún disparador cumplido: el único cambio es el método `ToolWall`).

### Decisiones aplicadas
- `[PREGUNTA: aplicada la recomendada]` El alzado sigue la visibilidad de la banda de la zanja (regla 7).
- `[PREGUNTA: aplicada la recomendada]` Con `wall_too_high` y otro motivo a la vez, todo el muro sale no construible.
- `[PREGUNTA: aplicada la recomendada]` El tramo fantasma no está evaluado: sale sin clase, salvo lo que pasa de la altura máxima, que ya sale no construible.
- `[PREGUNTA: aplicada la recomendada]` No hay paño si el suelo de la celda alcanza la coronación, ni si el suelo que se ve la alcanza en sus dos extremos (salvo que esté marcado como demasiado alto).

### Arreglos de la revisión previa (`previa-r1026-088d3a.md`)
1. `WallSight` usa `WallProfile.Of`; test de dos trazos con suelos distintos y una coronación.
2. `TakeDrawing()` y `TakeGhost(cursor)` por separado.
3. El perfil mira todas las celdas que toca el muro (a lo largo de un borde, extremo en un borde y esquina), como la simulación.
4. y 6. Tests de cobertura (suelo visto sobre la coronación, borde inferior recortado, teclas que no deben cambiar nada); pasaban con el código que había.
5. `WallSight.Refresh()` cuando cambia el suelo.

**Fallo inicial de los arreglos**: 10 de 59 (hallazgos 2, 3 y 5), p. ej. `AStretchEndingOnAnEdge_IsMarkedByTheCellBeyond`: `Expected: [False, True] / Actual: [False]`; los de `TakeGhost`, `NullReferenceException` sobre la firma vacía.

**Repaso (`a71c579d1`, tras `git merge main`)**: dos tests más, de la coronación del fantasma y de las teclas de Muro con un relleno pendiente. Como el código ya era correcto, su fallo se comprobó rompiendo `src/` de forma temporal: `TheGhost_KeepsTheCrownOfTheFirstStroke`, `Expected: 0,25 / Actual: -3,75`; `Walling_WithAPendingFill…`, `Expected: (1200000, 2500) / Actual: (1202500, 2500)`.
**Verde final de los arreglos** (`a71c579d1`): `WallProfileTests`, `WallSightTests` y `TerrainToolKeysTests`, 48 de 48. Solo lo tocado (vía corta); `src/` de la rama sin cambios desde `772c53b68`, así que el hash no se vuelve a pasar.

### Para la 088d3b
Anotado en la [ficha de la 088d3b](historia-088d3b-muro-libre-en-el-valle.md#para-la-088d3b-lo-que-el-montaje-debe-llamar).

## Revisión de código
Repaso propio de la sesión que la escribió (no es la revisión independiente, que queda pendiente), commits `08ecfb2c5`..`8db4a8384`. Comprobado: la coronación y la marca usan el suelo de la celda con la misma cuenta en unidades enteras que el evaluador; `WallSight` no reserva memoria si nada cambia (test); 4 archivos de producción; `Presentation` no nombra los parámetros de la terraformación. Sin defectos abiertos conocidos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible; las capturas son de la 088d3b.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
