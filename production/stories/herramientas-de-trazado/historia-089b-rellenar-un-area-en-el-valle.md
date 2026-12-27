# Historia 089b: Rellenar un área en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación (Game)
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: sesion/r992-089b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r992: implementada)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23 (rellenar por área, después de la zanja). Las partes sin motor van en [089b0](historia-089b0-un-area-cruzada-se-parte-en-piezas-simples.md), [089b1](historia-089b1-cada-trazo-de-terreno-sabe-con-que-se-dibujo.md), [089b2](historia-089b2-el-relleno-se-evalua-y-se-confirma.md) y [089b3](historia-089b3-el-area-a-rellenar-se-dibuja.md); aquí solo se conectan.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 17, 18 y 19. **Pruebas**: CA-58 y CA-97 (captura).
**Requisitos**: TR-trazado-010. **ADR** (aprobados): ADR-0016, D6 y D7; ADR-0011; ADR-0029 (composición).
**Ensamblado**: Game · **APIs de Godot**: las que ya usa el nodo, y `Node3D.TopLevel`

### Qué había antes (`26b60c9bc`)
- El clic, Intro, las teclas y el texto junto al cursor solo valían con Excavar (`TerrainToolNode.cs`).
- `TerrainTool.Fill` no se ponía en ningún sitio; el perfil `terrain_fill` y el botón «Rellenar» ya existían.

## Criterios de aceptación
- [x] CA-H089b-1: con Rellenar, el clic coloca vértices, el doble clic cierra el área e Intro y el botón confirman. Con Excavar, nada cambia. (Jugado; capturas 01, 03 y 04.)
- [x] CA-H089b-2: RePág sube la cota y AvPág la baja a pasos de 0,25 m; la rueda y las teclas de ancho no hacen nada con Rellenar. Con un diálogo abierto o un campo de texto activo, ninguna actúa. (`TerrainToolKeysTests`; las teclas, jugadas. El corte por diálogo abierto o campo de texto es el que ya tenía el nodo para las teclas de la herramienta: `TerrainToolNode.TryResolve` y `TextFieldHasFocus`.)
- [x] CA-H089b-3: el montaje da a `FillOptions` el paso, el área mínima y el ancho mínimo de trazo de `data/` y la altura del suelo, y `TerrainTool.Fill` queda siempre puesto. Sin números de diseño en el código. (`ValleyTools.FillOptionsOf`; jugado.)
- [x] CA-H089b-4: el nodo no decide reglas (lo hacen 089b1 y 089b2), no reserva memoria por fotograma si nada cambia, y ningún archivo tocado pasa de 300 líneas, salvo `ValleyView.cs` si ya las pasaba. (Lectura del código; `ValleyView.cs` no se toca.)
- [x] CA-H089b-5 (jugado con el MCP, semilla 1): un relleno en la orilla, confirmado, sube el terreno; una zanja pendiente se confirma con el botón estando en Rellenar; con ella pendiente, el clic de Rellenar no coloca nada.
- [ ] Capturas (las revisa el usuario): área a medias con el cursor, área cruzada con hueco, y relleno antes y después de confirmar. **Qué debe mirar**: que el área siga la forma dibujada sin casillas, que se lea la cota, y que el relleno llegue a ella. El color de la tierra puede no ser el de alrededor: sale con el primer sustrato del mapa que no es roca (`SessionTerraforming.cs:193-197`, `[PREGUNTA]` de terraformación); no es un defecto de esta herramienta. **Tomadas, pendientes de su revisión.**

## Archivos
Producción: 10 (los tres últimos, por la previa r993).
- src/Presentation/Tools/PlanMarkModel.cs (`PlanMark.LabelMetres`)
- src/Presentation/Tools/TrenchMarks.cs (lo da a las áreas)
- src/Presentation/Tools/AreaLabelPoint.cs (nuevo)
- src/Game/Tools/TerrainToolNode.cs (Rellenar como destino del clic; teclas y texto; el cursor se sigue antes de dibujar el plano)
- src/Game/Tools/TerrainToolSetup.cs (entrega `TerrainToolKeys`)
- src/Game/Valley/ValleyTools.cs (monta `FillOptions`)
- src/Presentation/Tools/TerrainToolKeys.cs (nuevo: qué hacen las teclas en cada subherramienta)
- src/Presentation/Tools/TrenchSight.cs (`CursorText`)
- src/Game/Tools/PlanDrawing.cs (arreglo: los textos no se van con la malla)
- src/Game/Tools/PlanLabels.cs (nuevo: sale de `PlanDrawing.cs`, que pasaba de 300 líneas)

Tests: tests/Presentation.Tests/Tools/TerrainToolKeysTests.cs (nuevo) y AreaSightTests.cs.

## Fuera de alcance
- Escribir la cota (N), el cuentagotas (P), la diferencia mínima y máxima con el terreno, rectángulo, borde con muro, nivelar y excavar por área `[PREGUNTA: aplicada la recomendada: fuera de H3]`.
- El mensaje del clic ignorado: [092](historia-092-mensaje-del-clic-ignorado-en-terreno.md).

## Pendientes de la ficha anterior
M4, M5 y M6: 089b1 (CA-4) y 089b3 (CA-2). **M8**: 089b1 (CA-3). **M9** y **M10**: 089b2 (CA-5 a CA-7). D37: 089b3 (CA-1).

## Deuda
`comprobar-deuda.ps1 -Rama sesion/r992-089b`: resultado en «Revisión de código».

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: 097 y 089b3. 089a, 088a, 088c, 098, 099, 100 y 100b, integradas.
- En serie con: 088d3 y 092 (`TerrainToolNode.cs`).

## Evidencias
**Tipo**: Visual · **Exigido**: partida jugada con el MCP y capturas revisadas por el usuario; las rápidas en verde.
**Fallo inicial**: la conexión no tiene test (no hay `Game.Tests`), pero las teclas y el texto junto al cursor van a Presentation y sí. `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainToolKeysTests|FullyQualifiedName~AreaSightTests"`: 11 fallan, 15 pasan; `Assert.Equal(listens, _keys.Listens)` cae con `NotImplementedException` en `get_Listens`, y `Assert.Equal("120,75 m", filling)` en `TrenchSight.CursorText`.
**Verde final** (`3bafda86b`, tras los arreglos de la previa): más el `using` retirado del test nuevo; `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; rápidas: Presentation 3147 pasan, Simulation 10908 pasan y 1 omitido, 0 fallan; lentas de `Presentation.Tests` en `Tools`, en Release: 5 pasan. `comprobar-antes-de-revisar`: su aviso de `using` en el test nuevo, arreglado; el de la ficha, con estas evidencias. Sin cambios en `Simulation` ni en `data/`: sin hash ni soak.
**Verde final anterior** (`26b414fb0`): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3138 pasan, Simulation 10804 pasan y 1 omitido, 0 fallan; `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Tools"`: 5 pasan. Sin cambios en `Simulation` ni en `data/`: sin hash ni soak. En una pasada anterior con la otra sesión compilando, `PlanTriangulationSpeedTests` (recta de 600 m) dio 129,94 ms contra 100 ms; es una medida de tiempo de código que esta rama no toca.
Tras los arreglos de la previa se volvió a jugar (capturas 05 y 06).
**Capturas** (semilla 1, 1600x900, en `production/informes/evidencias/herramientas-de-trazado-089b/`; la revisión es del usuario):
1. `01-area-a-medias-con-cursor.png`: tres vértices, fantasma y cota junto al cursor.
2. `02-area-cruzada-con-hueco.png`: el hueco no se rellena.
3. `03-relleno-antes-de-confirmar.png`.
4. `04-relleno-confirmado-terreno-subido.png`: la tierra sigue la forma; el borde queda algo dentado por las casillas del terreno. El plano sin confirmar sale recto; lo ya construido sí sale dentado, y lo recoge la épica [suavizado-del-terreno](../../epics/suavizado-del-terreno.md) (S1 y S2), aplazada. En **Qué debe mirar**, el «sin casillas» vale para el plano, no para lo construido.
5. `05-area-40m-a-20m.png`, `06-area-40m-a-150m.png`, `07-area-40m-a-1100m.png` (CA-H149b-2): el rayado se lee. Es un área que no cambia el terreno (roja): la construible es de color liso, sin rayado, por diseño de `PlanMaterials`. La 05 y la 06 se repitieron tras la previa r993: el motivo sale sobre el área (centrado en ella en la 06).

**Arreglos de la previa r993** (`previa-r992-089b.md`): el motivo de un área se escribe en un punto interior de su forma (`AreaLabelPoint`); el comentario de `_Process` ya no promete que no haya parpadeo; el borde dentado tiene destino (punto 4); los tres tests de tiempo del hilo de vista previa deciden con la pasada más rápida y siguen escribiendo el percentil 95.
**Fallo inicial de los arreglos** (`39dd9249b`): `AreaLabelPointTests`, 5 fallan y 1 pasa; `Assert.Equal(new Vector2(20, 15), mark.LabelMetres)` recibe `null` y `Assert.NotNull(point)` cae en las áreas cóncava, cruzada y con hueco.

**Jugado además:** RePág sube 0,25 m por pulsación y con Ctrl no hace nada; con la cota igual al suelo sale «El plano no cambia el terreno»; con una zanja pendiente, el clic y las teclas de Rellenar no hacen nada y el botón la confirma; con un relleno pendiente y Excavar no se escriben medidas junto al cursor; Deshacer quita el plano de relleno en espera, Rehacer lo devuelve e Intro lo confirma.

## Desviaciones
- **7 archivos de producción, sobre los 5 de la ficha y los 6 de `CLAUDE.md`, sin usuario delante para consultarlo.** Los cinco primeros son la historia (teclas y texto a Presentation para probarlos con test). Los dos del dibujo son un arreglo de un fallo encontrado al jugar y el corte que exige «Antes de integrar, todo lo solucionable»; van en commits propios (`fix` y `refactor`).
- **Arreglo de un fallo anterior a esta historia:** al llegar la malla, `PlanDrawing` movía su nodo y se llevaba los textos fuera de la vista hasta el siguiente redibujado. Sin test (es dibujo): visto al jugar y comprobado después.
- **Parpadeo del relevo (previa r977-089b3), no dado por resuelto:** `_Process` dibujaba el plano antes de seguir el cursor; ahora ambos se piden en el mismo fotograma, pero cada `PlanDrawing` recoge su malla por su lado y pueden llegar en fotogramas distintos, y el fantasma toma la clase recordada en el fotograma anterior. Se dedujo leyendo el código; una captura no puede confirmarlo: **que lo mire el usuario al jugar**.
- **Tres archivos de producción más por la previa r993:** `PlanMarkModel.cs`, `TrenchMarks.cs` y `AreaLabelPoint.cs` (nuevo); son 10 en total.
- Las dependencias están `Implementada`, no `Hecha`.

## Revisión de código
Repaso propio (`ca14013ba`..`26b414fb0`), sin defectos abiertos. `comprobar-antes-de-revisar`: 0 `using` sin uso, premisas sin hallazgos, documentos sin errores; `comprobar-deuda -Rama sesion/r992-089b` sin deuda. Encontrados y arreglados en la rama: los textos de las marcas que se iban con la malla (`b2f89515b`), `PlanDrawing.cs` por encima de 300 líneas (`254280aaa`) y un `using` de `Simulation.Geometry` en `Game` que rompía `Game_NamesNoWorkingStateOfTheSimulation` (`26b414fb0`). Pendiente la revisión independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (obligatoria)
- [ ] /revisar-codigo aprobado.

**Decidido por el usuario el 2026-12-27:** las siete recomendadas del relleno (confirmar desde cualquier subherramienta; el plano rechazado avisa al momento y vuelve al terminar o descartar el relleno; no cambia de subherramienta; cada área conserva su altura; la siguiente empieza a la de la anterior; línea fina hasta el cursor tras el primer clic; escribir la cota, cuentagotas, rectángulo y muro, para después). Las `[PREGUNTA: aplicada la recomendada]` sobre ellas quedan resueltas.

**Añadido por la previa r960-149b:** captura, que revisa el usuario, de un área de relleno de 40 m a 20, 150 y 1000 m: el rayado del relleno se sigue leyendo (CA-H149b-2, que no se podía tomar antes de poder rellenar). Hecha: capturas 05 a 07.

**Añadido por la previa r977-089b3:** con un relleno pendiente y Excavar elegido no se escriben ancho ni profundidad junto al cursor (`TerrainToolNode.FollowCursor`); y al jugar, mirar si parpadea el relevo entre el fantasma y las piezas. Hecho: ver «Jugado además» y «Desviaciones».

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
