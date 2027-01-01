# Revisión previa: sesion/r1112-acequia-trazar (obras-hidraulicas 005)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1114-revision-trazar (solo lectura, Opus) · **Diff**: `main...sesion/r1112-acequia-trazar` (`60b7042a6`..`8889ea2ea`, 5 commits, 5 archivos de producción) · **Repaso**: `8889ea2ea`..`2ae9b783c` (3 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (vía corta, solo texto): hallazgo 6 cerrado en la ficha 014, en `main`.

Los cinco hallazgos de la primera ronda están arreglados y el código queda limpio. Falta un arreglo de texto en la ficha 014, que el arreglo del muro ha dejado contradictoria (hallazgo 6).

## Repaso de los arreglos
| Hallazgo | Resultado |
|---|---|
| 1 (serio, encargo sin terminar) | Cerrado: `ditch_face_under_works`. `IsOverlapped` sin camino equivale a «hay un encargo sin terminar en la celda», también el de una pasarela o uno en cierre; el cancelado no cuenta (con test) |
| 2 (medio, muro) | Cerrado: `ditch_face_in_wall` si la cota efectiva pasa de la del suelo; tests con 1 y 3 celdas, y al lado del muro se acepta |
| 3 (menor, edificio) | Cerrado: `ditch_face_occupied`. Un canal marca `ChannelCell`, no `NoBuilding`, así que una acequia vecina no se rechaza por error |
| 4 (menor, altura de un punto) | Cerrado: `ditch_fixed_beds_unsupported` |
| 5 (menor, ficha) | Cerrado: `comprobar-historia.ps1 -Rama` pasa |

6. **[MENOR, ficha 014, ABIERTO] El evaluador del plano no podrá usar `DitchFaceUse` tal como está escrita la 014.**
   - **Dónde**: `DitchFaceUse.cs`, `WhyOccupied(CellIndex)`, lee ahora `Effective`; `CaptureTerrainReader.cs:33` lanza ahí `NotSupportedException`. El primer criterio de la 014 solo añade `TryGetChannel` y dice que «lo demás sigue lanzando».
   - **Escenario**: hecha la 014 al pie de la letra, evaluar cualquier trazo con una cara libre lanza la excepción. Hoy no pasa: nadie construye `DitchFaceUse` sobre la captura.
   - **Arreglo** (solo texto, en `historia-014-evaluador-del-plano-de-acequias.md`): la captura guarda también el alzado de los obstáculos y `CaptureTerrainReader.Effective` lo da, con su test antes; y el criterio de «mismo motivo» suma edificio, encargo sin terminar y muro. Caben en los cuatro archivos que ya lista. Vale la vía corta.

Los tests nuevos van antes que la implementación (`f12b23265`, `8c38f9f12`). El repaso es de lectura: no se han ejecutado tests; el verde es el que cita la ficha.

## Hallazgos de la primera ronda (cerrados)
1. **[SERIO] Una acequia sobre una obra de terraformación sin terminar la deja parada para siempre.**
   - **Dónde**: `DitchFaceUse.cs:20-30` y `BuildDitchHandler.cs:44-69`: nadie pregunta por los encargos.
   - **Escenario**: en pausa, el jugador confirma una zanja y traza una acequia que la cruza; o la zanja lleva varios pasos en marcha o espera bajo agua. La acequia se acepta y bloquea las columnas. Desde entonces `ApplySegmentHandler.cs:29-35` rechaza el tramo (`CellBlocked`) y `ValidationModeExecutor.cs` lo reenvía en cada paso. El encargo no termina y la acequia aún no se puede demoler.
   - **Por qué es de esta rama**: `WorkOrders.TryGetUnfinishedAt` (`WorkOrders.cs:159`) existe para esto: «what whoever places a building or a stockpile has to ask». Al revés ya está cubierto: un encargo sobre una acequia se rechaza (`HydraulicWork`).
   - **Arreglo**: rechazar si una de las dos celdas de una cara está en un encargo sin terminar, con id propio en `DitchReasons` y test antes. Incluye los encargos de una pasarela: `DitchFaceUse` la deja libre aunque su encargo cambie el terreno.
2. **[MEDIO] Se traza a través de un muro de cualquier grueso, como canal abierto.**
   - **Dónde**: `BuildDitchHandler.cs:154-168`: la cota sale de `terrain.Surface`, que no cuenta el muro, y la marca de conducto va siempre a `false`.
   - **Escenario (ejecutado)**: muro de 3 celdas de grueso y 2 m de alto; la acequia se acepta. En la cara interior la fila guarda la solera a 0,324 m bajo el suelo, pero el agua ve la cota efectiva, 2 m más alta: la misma fila significa otra altura.
   - **Regla**: obras hidráulicas 13 y ADR-0020 D5: solo se admite el cruce recto de un muro de una celda, y como conducto; el resto no se puede trazar. Que los conductos estén fuera de alcance no autoriza a poner un canal abierto en su lugar.
   - **Arreglo**: mientras no haya conductos (OH5), rechazar toda cara con una celda cuya cota efectiva pase de la del suelo, con id propio, igual que se hace con las soleras fijadas. Test antes.
3. **[MENOR] No se rechaza una celda con edificio.**
   - **Dónde**: `DitchFaceUse.cs:29`: solo mira caminos de tierra.
   - **Escenario (ejecutado)**: con las celdas marcadas `NoBuilding`, la acequia se acepta. CA-07 y la regla 3 piden rechazarla, y terraformación ya usa esa marca (`WorkOrderValidation.cs:350`). Hoy ningún sistema la pone, por eso es menor.
   - **Arreglo**: `Occupied` si una de las dos celdas tiene `NoBuilding`. Test antes.
4. **[MENOR] Una altura fijada en un punto del trazo se ignora sin decirlo.**
   - **Dónde**: `BuildDitchHandler.cs:84`: solo mira `Pins`.
   - **Escenario (ejecutado)**: un punto con `HeightTenthMm` se acepta, la solera no la tiene en cuenta y la altura queda guardada en la acequia. Para ADR-0020 D2, las soleras fijadas **son** la altura de los puntos de control.
   - **Arreglo**: rechazarlo también con `ditch_fixed_beds_unsupported`. Test antes.
5. **[MENOR, ficha] Falta `## Revisión de código`**, y `comprobar-historia.ps1 -Rama` falla por ello. De paso, el criterio de los 5 mm dice que `TerrainEditor` «hoy solo exige `LengthMm > 0`»; desde `1f09947cf` ya exige el mínimo, y el rechazo del manejador solo aporta el motivo concreto.

## Filtro sin modelo
- **Repaso** (`2ae9b783c`): `comprobar-historia.ps1 -Rama`, `comprobar-deuda.ps1 -Rama` y `git diff --check`, sin avisos. `comprobar-premisas.ps1` no se ha repetido. La ficha sigue sin mencionar `comprobar-antes-de-revisar.ps1`.
- Lo que sigue es de la primera ronda.
- `comprobar-premisas.ps1` sobre `HydraulicWorks` de la rama, `comprobar-deuda.ps1 -Rama` y `git diff --check`: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: falla por el hallazgo 5.
- Batería no repetida: la cita la ficha. `comprobar-antes-de-revisar.ps1` no se ha pasado (compila la solución) y la ficha no lo menciona: que lo pase la sesión de arreglo.

## Criterios contra tests (tras los arreglos)
| Criterio | Resultado |
|---|---|
| Comando y codec | Cumple |
| Resolución y rechazos | Cumple, con CA-07 entero |
| Trazo sin caras, pendiente negativa | Cumple |
| Soleras fijadas | Cumple, por `Pins` y por altura de un punto |
| Obra al instante, todo o nada | Cumple |
| CA-33 y CA-42 (parte del comando) | Cumple |
| Cara de menos de 5 mm | Cumple |
| Dos comandos en un paso | Cumple |

## Lo comprobado sin hallazgo
- **Orden de los commits**: los tests van antes que la implementación. El `fix` posterior responde a un test de reglas que ya existía.
- **Listas sin inicializar** (ejecutado): `Pins` o `Faces` sin poner las rechaza el registro de comandos al enviar; no llegan al manejador.
- **Validar y aplicar** resuelven lo mismo y nada cambia entre ambos. El editor se comprueba antes de escribir y no he visto motivo para que `Ditches.Add` falle después.
- **Caminos de tierra**: cubre los que tienen encargo, los empezados y los llanos recién confirmados.
- **Desbordamientos**: radio y solera en `Int128`, y arcos fuera de rango rechazados.

## Pruebas del revisor (primera ronda)
Programa desechable fuera del repo contra las DLL de Debug de la rama: un control y seis variantes. Del hallazgo 1 se ha ejecutado que la acequia se acepta y que después el editor rechaza excavar la columna; el reenvío en cada paso sale de leer el código.

## Lo que queda apuntado y no se puede hacer aquí
- **CA-05** (rechazo entero o parcial): decisión del usuario, ya marcada en la ficha.
- **Camino de tierra sobre una acequia ya construida**: nada en `src/Simulation/Roads` mira los canales, así que un camino llano se podría trazar encima. No es código de esta rama y no puede pasar hasta la 006. Destino propuesto: historia nueva en caminos, antes de la 016; la escribe la principal.
- **Glosario y tabla de la épica**: `ditches.build`, los ids de `DitchReasons` y el estado de la 005. Los hace la principal.
