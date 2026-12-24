# Previa de `sesion/r734-terreno-088c` (r740, solo lectura)

Diff `main...sesion/r734-terreno-088c` (`0d379e3d..d11b9f3d`): historia 088c, 5 archivos de producción, 3 de test, la ficha y 4 capturas.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Repaso de los arreglos (`93ecef6b`..`e41e2371`, 2026-12-24)
Solo lo cambiado: `TrenchSight.cs`, `ValleyView.cs` (una línea), `TrenchSightTests.cs` y la ficha.
- **M1, cerrado.** `TrenchSight` recibe el `ToolSelector` y no dibuja nada con `Active` nulo. Al salir, `TakeDrawing` da un dibujo vacío una vez; con él `TerrainToolNode.DrawPlan` pide la malla vacía y oculta los avisos. Al volver a Terreno los redibuja: el plano se conserva y el resultado sigue en el controlador. El fantasma también se vacía.
- **Cableado:** `ValleyView` pasa el mismo selector que usan la herramienta y su nodo. No hay más usos del constructor en producción.
- **Tests:** cubren la salida (marcas, piezas y avisos) y la vuelta. El commit del test va antes que el del arreglo, y el fallo inicial anotado es de aserción.
- **Sin ejecutar `dotnet` en este repaso:** los resultados en verde son los que anota la ficha. Tampoco se ha visto en el juego.
- **Menor descartado:** el campo `_selector` repite el parámetro del constructor, cuando los demás se usan directamente. Motivo: solo estilo, sin efecto.

## Qué se ha comprobado
- **Filtro:** `comprobar-premisas.ps1`, sin hallazgos sobre la fusión. `comprobar-deuda.ps1 -Rama`: exacta solo TD-534, ya en la render 041.
- **Fusión de prueba con `main` (093 y 093b dentro), ya deshecha:** sin conflictos y build sin avisos. En verde: `Presentation.Tests` de `Tools` (614) y, de `Simulation.Tests`, las rápidas de arquitectura, `Terraforming` y `Preview` (1194) y las 21 de la raíz y la huella (con la temporal). No se ha pasado la batería completa.
- **La zanja se confirma con la huella:** un test temporal, ya borrado, evaluó una zanja con `RoadPlanning.Terraforming`, armó el comando con `OrderFingerprint` y lo envió por `PlayerInbox`. El dueño lo aceptó y la celda bajó.
- **Sin ejecutar el juego:** el MCP de Godot pide una confirmación que en esta sesión nadie puede dar. Lo de `Game` se ha revisado leyendo el código.

## Hallazgo de la primera pasada (cerrado)
**M1 (medio, arreglado en `e4a873e7`). La zanja sin confirmar y su aviso siguen en el mundo sin ninguna herramienta abierta.**
- **Dónde:** `src/Presentation/Tools/TrenchSight.cs:60` y `:69-85`; `src/Game/Tools/TerrainToolNode.cs:270-287`. `Excavates` solo mira la última subherramienta de terreno, que se conserva al salir, y `DrawPlan` no mira `Selector.Active`.
- **Escenario:** trazar una zanja ladera abajo, terminarla con doble clic y salir con Esc (cuando ya no queda punto que deshacer) o por otra vía que llame a `ToolSelector.Exit`. El panel desaparece, pero siguen la banda azul y «Tramo sin excavar (104 m²)», de tamaño fijo en pantalla.
- **Qué incumple:** regla 7 de `interfaz/herramientas-de-trazado`: «Sin ninguna herramienta abierta no se ve ningún plano sin confirmar».
- **Arreglo mínimo:** dibujo y avisos vacíos con `Active` nulo, y de vuelta al abrir una herramienta. Test antes, en `TrenchSightTests`. Cabe en los archivos de la historia.
- **Fuera de esta rama, para la principal:** los caminos hacen lo mismo desde antes (`PlanMarkModel` no mira el selector). Tampoco está hecho que el plano de la otra herramienta se vea tenue y con la marca «pendiente» (regla 7, CA-03d; se nota en la captura 4). No he encontrado historia que lo recoja: hace falta una para las dos herramientas.

## Atención especial
- **Sustratos: correcto.** `SessionRoads.PlanningOf` y `SessionTerraforming.SubstratesOf` sacan la lista igual: `Terrain.SubstrateIds` en orden, resueltos en la misma tabla. No habrá `ResultChanged` por esa causa.
- **Clics e Intro:** solo actúan con `Terrain`/`Excavate`. El clic no consulta caminos ni encargos, así que sobre ellos coloca punto (CA-56c). Con el diálogo abierto, Intro no confirma.
- **Botón Confirmar:** los dos feeds escuchan el panel, pero cada uno exige tener su herramienta abierta. Solo confirma la activa; igual con Deshacer, Rehacer y Descartar.
- **Esc y clic derecho:** pasan por `DialogInputGuard` y `ToolSelector.Back`, sobre el plano activo.
- **Ctrl+rueda:** está en `data/` para el perfil `terrain_excavate`. La cámara resuelve con su propio perfil, donde Ctrl+rueda no existe, así que no hace zoom a la vez. No actúa sobre la interfaz ni con el diálogo abierto.
- **Quién escribe el panel:** correcto en los tres cambios (caminos a terreno, terreno a caminos, salir). El terreno escribe después de la despedida de caminos y no escribe si pasa a caminos.
- **Caminos:** no pierden nada. `RoadToolInput` conserva `Roads`/`Draw` por defecto, `RoadToolNode` y `RoadToolSession` no cambian, y sus tests pasan sin tocarlos.

## Menores descartados
1. **Tamaño y duplicación:** `TerrainToolNode.cs` (359 líneas) y `ValleyView.cs` (333) pasan de 300; `GroundUnder` y el paso a `ToolPanelState` están repetidos. Motivo: la ficha ya prevé extraerlo después y ahora pasaría de 5 archivos. Conviene que la principal escriba esa historia antes de la 089b y la 088d.
2. **Intro con un botón enfocado** no llega a la zanja. Motivo: ya está abierto como M1 de la 018a-1, con la historia 055 `Lista`. Aquí se notará más, porque Excavar se elige con un botón; queda «Confirmar».

## Capturas (las aprueba el usuario)
| Captura | ¿Muestra lo que pide la ficha? |
|---|---|
| 1, antes de confirmar | Sí: celdas azules, quiebro, tramo gris hasta el cursor y etiqueta, sin rejilla. |
| 2, excavada con agua | **En parte.** Coincide con lo dibujado, con taludes fuera, y tiene agua. Pero entre la zanja y el río queda una franja seca de unas 3 o 4 celdas: **no se ve el agua entrar desde el río**, que es lo que pide H3. No he comprobado de dónde sale esa agua. |
| 3, tramo sin excavar | Sí: aviso con superficie y «1 aviso» en el panel. No señala qué parte es. |
| 4, vuelta a caminos | Sí para el panel (coste y «Descartar») y el plano conservado. No enseña cola. La zanja y su aviso se ven a plena intensidad: ver M1. |

## Pendiente, no cuenta como hallazgo
- **Capturas, para una sesión con ventana y el visto bueno del usuario; no son un hallazgo de código:** repetir la 2 con la zanja empezando en la celda seca pegada al río (la actual no cumple «se ve el agua entrar») y tomar la 5, sin banda ni aviso al salir con Esc. La historia sigue `Implementada` hasta entonces.
- Probar en el juego Ctrl+rueda, Esc, «Confirmar» con el ratón y el clic sobre un camino y sobre un encargo.
- Medida del fotograma al confirmar, en reposo.
- Para el usuario: la etiqueta sale «2.0 m» y la ficha pide «2,0 m»; y el sentido de AvPág y RePág (en `data/`, AvPág baja el fondo; la nota de la 088b dice lo contrario).
