# Revisión previa: sesion/r1150-demoler-muro (historia herramientas 157, demoler un muro: la orden y la marca)

> **Fecha**: 2026-12-30 · **Revisor**: sesión r1152-revisar-muro (independiente, solo lectura, Opus) · **Diff**: `main...sesion/r1150-demoler-muro` hasta `396964b86`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, `396964b86..b314a48a3`): los cuatro hallazgos están cerrados. Los rechazos usan los textos del terreno, un muro aceptado sigue en cola hasta que cae (test antes, 2 de 18 fallaban), la 157-2 queda partida en 157-2, 157-3 y 157-4, y los textos corregidos. Solo `src/Presentation`, tests y fichas.

Sin defectos serios. La parte de `src/Simulation` está bien; los arreglos caben en la rama, en archivos que ya toca. Los cuatro hallazgos se corrigen antes de integrar; no se cuentan otra vez como deuda.

## Hallazgos
1. **[MEDIO] Varios rechazos de una demolición llegan sin motivo** — `src/Presentation/Tools/WallDemolitionController.cs:106-125` (`TextOf`).
   - `TextOf` solo distingue «no existe», «sin terminar» y «sin apoyo». El resto cae en `tools.rejected.other`, que dice solo «Rechazado».
   - Demoler un muro entero también puede devolver, por `WallDemolition.Evaluate` → `WorkOrderValidation.WhyNot`: `BatterDoesNotLand`, `BuildingInFootprint`, `HydraulicWork` y `OverlapsWorkOrder`. `WallDemolitionTests` ya comprueba tres de ellos (líneas 145, 157 y 192).
   - **Escenario**: un muro con desnivel cuyo talud no aterriza, o cuyo talud pisa una acequia. El jugador confirma, el muro vuelve marcado y el juego no dice por qué.
   - **Arreglo**: antes de `Other`, usar `WorkOrderRejections.IdOf` y `TerrainRejectionTexts.Of`, como ya hace `TerrainToolFeed.ConfirmationStatus`. Los textos existen en inglés y español. Se mantiene el propio de «sin apoyo», que aquí significa otra cosa. Test antes, con esos cuatro motivos.
2. **[MENOR] Un muro ya aceptado se puede volver a marcar durante un paso** — `WallDemolitionController.cs:127-135` (`Settle`).
   - La orden se aplica en un paso y el muro cae en el siguiente (`ValidationModeExecutor` emite los segmentos para el paso siguiente). `Settle` lo quita de `_queued` al aplicarse, cuando `_walls` todavía lo tiene en pie.
   - **Escenario**: si la partida se pausa justo en ese paso, el muro se ve en pie y sin marca. El jugador lo marca y confirma otra vez, y al reanudar recibe un rechazo de un muro que sí ha caído.
   - Contradice el comentario de `Mark`: «one already on its way out is not marked again».
   - **Arreglo**: si se aplica, dejarlo en `_queued` hasta que `Take` deje de verlo en pie. Test: publicar «aplicada» con el muro aún en la lista y llamar a `Mark`. El test actual (`AnOrderApplied_LeavesNothingMarked`) retira el muro antes y no lo ve.
   - Deducido leyendo el código; no se ha reproducido con un test.
3. **[MENOR] La 157-2 está `Lista` sin poder estarlo** — `historia-157-2-demoler-un-muro-en-la-herramienta.md:4` y `:18`.
   - Su propia ficha dice que pasa de 5 archivos y que hay que partirla. La práctica de épica 1 manda partir antes de dar una historia por `Lista`. Tiene además una `[PREGUNTA]` sin opción aplicada (el talud).
   - **Arreglo**: partirla ya en «tecla y envío» y «marca y diálogo», con sus archivos contados, o quitarle el estado `Lista`. Marcar la pregunta del talud como «aplicada la especificación».
4. **[MENOR] Dos textos que no dicen lo que hay**
   - `historia-157-…md:42`: «Después solo se han tocado fichas» ya no es cierto; `396964b86` quita un `using` de un test.
   - `tests/Presentation.Tests/Tools/WallDemolitionControllerTests.cs:14`: cita la historia «157-1», que no existe; es la 157.

## Filtro sin modelo
- `comprobar-antes-de-revisar.ps1 -SinCompilar` en la rama: premisas, historias (2) y documentos sin errores. Un aviso, código posterior a la ficha: es el hallazgo 4. La búsqueda de `using` sin uso no se ha pasado, porque compila la solución.
- `comprobar-deuda.ps1 -Rama`: TD-479, TD-503 y TD-511, solo por carpeta; el diff no toca lo que describen.
- `git diff --check`: limpio.
- Tests en el worktree de la rama, en Debug: Presentation filtrado (`WallDemolitionController`, `BuiltWall`, textos), 258 de 258; Simulation filtrado (`WallDemolition`, `ArchitectureTests`, `WallPublishedLine`, `EarthworksPublisher`), 146 de 146.
- No repetidos: la batería de rápidas, las lentas de `World` y el hash. Sus cifras son las de la ficha.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| Señalar marca; confirmar envía el muro entero | Cumple en la lógica; tecla y marca visible, en la 157-2. |
| Desaparece sin colonos en el paso siguiente | Cumple, en partida montada. El terreno queda igual solo sin desnivel; con él corta el talud (regla 9), y la ficha lo dice. |
| No crea piedra ni madera | Cumple: acopios a 0 y sin fallos de conservación. |
| Sin terminar, rechazado con motivo | Cumple. Otros motivos se quedan sin texto (hallazgo 1). |
| Guardar, cargar y continuar | Cumple: guarda con la demolición aceptada y sin ejecutar, y compara el hash 10 pasos después. |

## Lo comprobado sin hallazgo
- **Hash y guardado**: `StandingWall.Wall` se rellena solo en `StandingWalls.Finished` y no se escribe en ningún sitio. La única comparación por igualdad es la de `EarthworksPublisher`, donde un id estable no provoca publicaciones de más.
- **Muros sin id**: lo publicado sale solo de `Finished`, así que las paredes de roca (id 0) no llegan al controlador ni pueden dar una orden mal formada.
- **Vida de la publicación**: se guarda el `ImmutableArray` de muros, no un búfer reutilizable.
- **Orden y empates**: marcas por id ascendente; a igual distancia, el id menor.
- **Muros guardados sin línea**: se señalan por el centro de su celda, con test.
- **Lista de `ArchitectureTests`**: los tres tipos añadidos son solo valores.
- **TDD**: `test(...)` antes que `feat(...)`, con un fallo inicial por aserción en Simulation.

## Para la principal
- La rama toca `src/Simulation` y la ficha solo anota las lentas de `World`. Por la regla de tiempos faltan las de `Session` y `SimCli`: que las cubra la batería completa antes de cerrar.
- En la tabla de la épica falta la 157-2, y la 157 sigue con el título y el estado antiguos.
- Hasta la 157-2 el jugador no puede demoler. `production/estado.md` no debe darlo por hecho.
