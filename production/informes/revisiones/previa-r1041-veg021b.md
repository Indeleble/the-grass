# Revisión previa: sesion/r1041-veg021b (vegetación 021b, la hierba empieza en su objetivo)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1046-previa-r1041 (solo lectura, Opus) · **Diff**: `main...sesion/r1041-veg021b` (`c0b0d080e` y `9af7c19ca` test → `5e5253c0e` feat → `d700924b3` docs → `2d55bde4e` using → `f8ba5af65` docs)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-27, `c8e8852d3`): comentario del publicador corregido; coste anotado (arranque 6,52 ms, límite 15); el hallazgo 3 corregido en la ficha 021.

Los tres hallazgos son menores, de texto o de evidencia, y caben en la vía corta. No he encontrado errores de comportamiento.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Vegetation y Session) y `comprobar-historia.ps1`: sin hallazgos. Árbol limpio y fusión con `main` sin conflictos (`git merge-tree`).
- No he compilado ni pasado tests: el verde y el hash son los que cita la ficha; el resto sale de leer el código.

## Hallazgos
1. **[MENOR, comentario] El publicador dice algo que deja de ser cierto.** `src/Simulation/Vegetation/HerbaceousPublisher.cs:85-86`: en la foto completa «nothing has changed that was not sent, except in a game just loaded».
   - **Escenario**: ahora una partida recién creada también llega a `Deliver` con hierba sin enviar, y sus trozos verdes salen con versión 0, igual que los que siempre estuvieron pelados. Quien se fíe del comentario puede quitar ese recálculo al crear, y la ribera saldría pelada hasta el primer cierre de día.
   - **Arreglo**: «except in a game just created or loaded», con el paso en que está. El código es correcto: la réplica aplica la foto con `afterStep: -1` (`ViewMirror.cs`), así que la versión 0 llega a la vista.
2. **[MENOR, evidencia] No consta cuánto tarda el arranque.** Ficha, línea 66: 15,8 ms con carga y «en tres repeticiones pasaron los dos», sin cifras. El criterio de rendimiento (línea 32) está marcado sin el dato que permite juzgar el margen.
   - **Arreglo**: anotar los `start_ms` de las repeticiones, o de una pasada sin otra compilación, junto a los `growing_ms` y `withering_ms` de la misma pasada. No hay que subir el límite.
3. **[MENOR, documento] La 021 espera de la 021b algo que no hace falta.** `historia-021-la-partida-lee-la-humedad.md:29`: «soltarla tras la hierba inicial es de la 021b». Con fuente real la cercanía no se crea (`SessionVegetation.cs:42-45`), así que no hay nada que soltar.
   - **Escenario**: quien haga la 021 da por hecho que la 021b suelta esa memoria cuando la foto de H aparezca después de montar, y nadie lo hace.
   - **Arreglo**: quitar el paréntesis y dejar en la 021 que la cercanía no se crea si hay fuente real. Lo escribe la principal: la rama no tiene esa ficha entre sus archivos.

## Lo que se pidió comprobar
| Punto | Resultado |
|---|---|
| Determinismo | Cumple. Sin azar ni reloj; una partición por fila de trozos, según el mapa y no los hilos, y cada una escribe solo sus celdas. Los caminos, obras y montones se preguntan antes de repartir (`FreeSoilMap.Refresh`). Test con 1 y 8 hilos. |
| Cargar no lo repite | Cumple. `SessionLoad` monta con `GameSession.Build` y entrega; solo `SettlementStep` llama a `StartGrass`. El test guarda una partida sin arrancar, que delataría la repetición. Con el paso ya avanzado, se rechaza. |
| Sin río | Cumple. `StartGrass` está fuera del `if (river)`: 10 % y 0 en todas las celdas. Test con la creación real y con el paso suelto. |
| Fórmula diaria | Sin duplicar. Comparten la tabla `_goals` por `GoalOf`, `FollowMoisture` y `MoistureToday`. Con el camino entero (1) y una capa nueva, la humedad es exacta. Un día después nada se mueve (`Start_OnAnyGround_IsWhereTheDaysLeaveItStill`). |
| Orden | Agua asentada → estados de celda → hierba → entrega. Los cambios del terreno del paso 1 solo traen lo que se edita, así que no borran la hierba inicial. |
| Hash | Coherente: solo cambia `vegetation.herbaceous`, con el mismo valor a las 12:00 y a las 24:00, lo esperable si el día no mueve nada. Una sola ejecución. |
| TDD | Test antes, con firmas vacías y fallo por aserción. 4 archivos de producción. |

## Los dos bancos que pasaron de 15 ms
Es carga, no un límite ajustado, al menos en el paso diario:
- **Paso diario (028)**: 20,6 ms con otra sesión compilando. La 028 ya midió 7 ms por día normal y 10 con un cuarto del mapa lleno de seca, y avisó de 23 y hasta 50 ms con la CPU ocupada. El margen es de un tercio a la mitad. La rama solo le cambia la búsqueda de la meta por `GoalOf`, que es la misma cuenta.
- **Arranque**: 15,8 ms en la misma pasada en que el día dio 20,6. Por el trabajo que hace por celda debería costar como un día, pero sin su cifra en reposo es una estimación mía (hallazgo 2).
- **En el juego no se nota**: el arranque ocurre una vez, al crear la partida.
- **Al pasar la batería completa**: sin otra sesión compilando, o estos dos bancos pueden fallar sin que haya regresión.

## Deuda de los archivos tocados
Las tres EXACTA siguen abiertas, y ninguna se puede pagar ahora:
- **TD-437** (`GameSession.cs`): los sistemas repiten los números de sus motivos; espera a la tanda B5 y a los ids que apruebe el usuario. Destino: montaje 043 (Bloqueada).
- **TD-445** (`GameSession.cs`): esfuerzo S, pero cambia el formato del guardado, el hash y la línea base; necesita el OK del usuario. Destino: guardado 019 (Bloqueada).
- **TD-517** (`SessionCreationSteps.cs`): su disparador es leer el punto de inicio, las plantas o las formas. La hierba inicial solo lee agua, suelo y ocupación: no se cumple. Destino: montaje 040 (Bloqueada).
- Las CARPETA (TD-439, 440, 447, 475 y 486) no cumplen su disparador: la rama no toca la carga ni los puertos.

## Para la principal
- **Línea base**: `baseline-s1-d10.json` queda desfasada desde el primer punto. Renovarla necesita el OK del usuario, y el soak va con ella. El punto del día 1 12:00 de `sesiones.md` (`1622e6deff71784a`) pasa a `d0dd847bbbbb5eac`.
- **Al integrar**: en `vegetacion.md`, la 021b a Implementada; la 038 se desbloquea.
