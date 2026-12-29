# Revisión previa: sesion/r1112-acequia-trazar (obras-hidraulicas 005)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1114-revision-trazar (solo lectura, Opus) · **Diff**: `main...sesion/r1112-acequia-trazar` (`60b7042a6`..`8889ea2ea`, 5 commits, 5 archivos de producción)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 0

El comando, su codec, los rechazos pedidos por la ficha y la obra al instante funcionan. Lo que falla es lo que el manejador no mira de las celdas: obras de terraformación pendientes, muros y edificios. Nada de esto se da aún en la partida, porque el comando no se monta hasta la 006.

## Hallazgos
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
- `comprobar-premisas.ps1` sobre `HydraulicWorks` de la rama, `comprobar-deuda.ps1 -Rama` y `git diff --check`: sin hallazgos.
- `comprobar-historia.ps1 -Rama`: falla por el hallazgo 5.
- Batería no repetida: la cita la ficha. `comprobar-antes-de-revisar.ps1` no se ha pasado (compila la solución) y la ficha no lo menciona: que lo pase la sesión de arreglo.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| Comando y codec | Cumple |
| Resolución y rechazos | Cumple lo escrito en la ficha; CA-07 queda a medias (hallazgo 3) |
| Trazo sin caras, pendiente negativa | Cumple |
| Soleras fijadas | A medias: por `Pins` sí, por altura de un punto no (hallazgo 4) |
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

## Pruebas del revisor
Programa desechable fuera del repo contra las DLL de Debug de la rama: un control y seis variantes. Del hallazgo 1 se ha ejecutado que la acequia se acepta y que después el editor rechaza excavar la columna; el reenvío en cada paso sale de leer el código.

## Lo que queda apuntado y no se puede hacer aquí
- **CA-05** (rechazo entero o parcial): decisión del usuario, ya marcada en la ficha.
- **Camino de tierra sobre una acequia ya construida**: nada en `src/Simulation/Roads` mira los canales, así que un camino llano se podría trazar encima. No es código de esta rama y no puede pasar hasta la 006. Destino propuesto: historia nueva en caminos, antes de la 016; la escribe la principal.
- **Glosario y tabla de la épica**: `ditches.build`, los ids de `DitchReasons` y el estado de la 005. Los hace la principal.
