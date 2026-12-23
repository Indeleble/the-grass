# Previa de `sesion/r722-triaje-deuda-caminos` (r724, solo lectura)

Diff `main...sesion/r722-triaje-deuda-caminos` (`49ba526e`): 8 archivos de `production/` (registro de deuda y fichas 010d, 018b-2c, 071, 075, 076, 080 y 090). Sin código. Contrastado con `052469a5`. Sin `dotnet`, Godot ni SimCli: no se ha ejecutado ninguna prueba.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Repaso de los arreglos (`49ba526e..07ca0c96`, 3 fichas)
Sin ejecutar pruebas: solo lectura, contra las fichas y el código.
1. **Cerrado.** CA-H018b2c-5 cubre el borde y la tecla mantenida. Basta con no llamar a `Tick`: las dos vías solo mueven la cámara ahí (`CameraController.cs:151-157`), no se acumula tiempo y las teclas soltadas siguen entrando por `KeyChanged`. Siguen siendo 4 archivos.
2. **Cerrado.** La 018b-2c va en serie con la 088c.
3. **Cerrado.** Las 360 líneas constan como excepción, y cada registro tiene archivo. El reparto coincide con los usos en `src/Simulation/Roads`: `PlatformCheck` solo se usa en `RoadPlanJunctions`. Siguen siendo 5 archivos.
4. **Cerrado.** El umbral del 10 % lleva su `[PREGUNTA: aplicada la recomendada…]`.

Descartado, sin abrir hallazgo: la 018b-2c dice que la 088b2 también toca `ValleyView.cs`, y la ficha de la 088b2 no lo lista. Solo impide repartirlas a la vez; no lleva a código equivocado.

## Hallazgos de la primera pasada (todos cerrados)
1. **Medio** — `historia-018b-2c…md`, «Fuera de alcance» y CA-H018b-7: con el diálogo abierto la cámara se puede seguir moviendo, y la especificación aprobada dice «La cámara no se mueve» (`camara-y-controles`, regla 15, diálogo modal). Dos escenarios:
   - Desplazamiento por el borde: la ficha lo excluye sin `[PREGUNTA]` ni destino. El adaptador manda `PointerMoved` desde `_Input` (`GodotInputAdapter.cs:43-51`), también encima del diálogo, y `CameraController.Tick` aplica `EdgeMoves` en cada fotograma. Llevar el ratón al borde mueve el valle.
   - Tecla ya mantenida: con W pulsada se hace clic en «Descartar». La guarda solo corta pulsaciones nuevas, así que la cámara sigue avanzando hasta soltar W. Ningún criterio lo cubre: CA-H018b2c-3 solo trata las teclas soltadas.

   Corregir: un criterio que diga que la cámara no se mueve con el diálogo abierto por ninguna de las dos vías (`CameraNode.cs` ya está entre los archivos), o dejar fuera el borde con `[PREGUNTA]` y destino.
2. **Menor** — `historia-018b-2c…md`, «Dependencias»: dice que `ValleyView.cs` va en serie con «las historias de cámara», pero la 088c también lo toca (`Lista`, misma épica). Escenario: se reparten a la vez y chocan. Añadir «en serie con la 088c».
3. **Menor** — `historia-090…md`, CA-H090-1 y CA-H090-2:
   - `RoadPlanChecks` ocupa de la línea 132 a la 481 de `RoadPlanEvaluator.cs`: el archivo nuevo nace con unas 360 líneas, más de las 300 por las que TD-497 señala a `RoadPlanJunctions`. La ficha «cierra TD-497» sin decirlo. Anotar que se acepta o qué queda.
   - «Los registros que solo ella usa» no dice adónde van los compartidos: `PlanEdge` lo usan también `RoadPlanPieces`, `RoadPlanRamps` y `RoadPlanTopology`; `JunctionEdge`, también `PlanJunctionSet` y `RoadPlanPieces`. Nombrar su archivo; caben en los 5.
4. **Menor** — `historia-076…md`, CA-H076-7: el umbral del 10 % decide si TD-481 se cierra o genera una historia, y lo pone la sesión sin marcarlo. Escribirlo como `[PREGUNTA: aplicada la recomendada…]`.

## Comprobado y correcto
- **TD-245, bien cerrada.** `CompoundJunction.ShareBorder` (`:83-118`) da el mismo `border` a las dos tiras y cubre el caso en que la otra unión las absorbe. `CompoundJunctionTests.cs:394-422` compara contornos y celdas desde las dos uniones, y hay otra prueba aleatoria. La geometria-compartida 018 está `Hecha`.
- **TD-314, bien cerrada.** Los cuatro códecs existen (`LifecycleCommandCodecs.cs:55-92`, `NeedsCommandCodecs.cs:12-28`) y están registrados (`SessionCommands.cs:84-85`). Los datos corruptos dan `InvalidDataException`, con pruebas CA-MON001-3. `RequireCodecs` falla si falta alguno. La montaje 001 está `Hecha`.
- **TD-467**: `FindReused` (`RoadPlanTopology.cs:253-266`) exige que todos los puntos del trozo estén cerca. El escenario sigue; el `[PREGUNTA]` está sin aplicar y la 075 sigue en `Borrador`.
- **TD-472**: SimCli no tiene opción de mapa pequeño, y las pruebas de proceso son `Slow`. El disparador de una hora no se ha cumplido: las baterías registradas tardan entre 22 y 27 min.
- **TD-481**: `PointAt` y `HeightOnSection` siguen como dice el triaje.
- **TD-495**: `Split` y `StrokeOf` guardan cuerdas. «Nada visible depende de ello» se sostiene: `AxisBranch.StopsOf` lee esas cuerdas como el arco que eran.
- **TD-497**: 481 y 555 líneas, y `RoadPlanChecks` en tres archivos. La 090 cuenta bien sus 5 archivos y el número está libre.
- **TD-500**: `RouteGrid.RefreshCosts` recorre todas las celdas y nada en `src/` crea `Passability`. La montaje 019c-1b existe (`Bloqueada`) y aún no tiene el criterio de medida; el informe de r722 lo encarga a la principal.
- **TD-502**: `SurfaceOf` devuelve vacío para una pasarela (`RoadPlanEvaluator.cs:218-222`), el manejador guarda el modo pedido y no toca la madera, y la herramienta solo dibuja el tipo 0 (`RoadPlanController.cs:140`). «Rasante fija» concuerda con la regla 9 de caminos.
- **018b-2c**: «Descartar» se activa con plano (`ToolPanel.cs:225`), y `CameraNode` y `RoadToolNode` entregan las teclas sin mirar el diálogo. Los 4 archivos están bien contados. La rueda sí queda tapada.
- **071**: el descarte de CA-H071-2 por el usuario ya constaba en la ficha y en la épica.

## Para la principal (no son defectos de la rama)
- Al integrar: filas 018b-2c y 090 de la épica, y en `hallazgos-abiertos.md` el hallazgo 14 de r322, cuyo «hoy no ocurre» ya es falso.
- TD-494 sigue `Abierta` con la 072 `Implementada`; r722 ya lo avisa.
