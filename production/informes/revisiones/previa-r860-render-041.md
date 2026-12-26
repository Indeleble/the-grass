# Revisión previa: r860-render-041 (`main...sesion/r860-render-041`, `9cc6f748`)

> **Fecha**: 2026-12-26 · **Sesión**: r861 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª, completa
> **Historias**: render 041 (el faldón sigue al borde) y 023c-2 (medida de las teselas de camino), con la cadencia real de los mips (T1 del triaje del 2026-12-26)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 1

(2 medios y 3 menores. La deuda es H3, que ya cuenta entre los hallazgos.)

## Filtro sin modelo
- Sobre el worktree de la rama: `comprobar-premisas.ps1` sin hallazgos; `comprobar-historia.ps1 -Rama`, 2 historias sin problemas; `validar-docs.ps1`, 0 errores.
- `comprobar-deuda.ps1 -Rama`: solo TD-534, que es la que paga la 041.
- Tests y build: **no los he ejecutado** (hay otra sesión compilando). La ficha da rápidas 2526 y 10077, 0 fallan, sin avisos; después de `4225d375` solo hay un commit de documentos.

## Hallazgos

### H1 · medio · Cada reconstrucción del faldón deja la malla anterior sin liberar y mucha basura
`src/Game/Valley/ValleyView.cs:262-269`, `src/Game/Terrain/MapSkirt.cs:99-103, 130-144, 153`
- Al sustituirlo se libera el nodo, pero no su `ArrayMesh` ni su `StandardMaterial3D`: los creó C#, así que su memoria de GPU espera al recolector. Antes daba igual, porque se construía una vez.
- `RibbonBuilder` usa listas sin capacidad inicial y luego las copia con `ToArray`. Con 16 392 vértices y unos 49 000 índices son, por estimación de tamaños, 2-3 MB de matrices grandes por reconstrucción.
- **Escenario:** un relleno largo junto al borde rehace el faldón en muchos fotogramas seguidos (lo prevé la propia 041). Se acumulan mallas y se fuerzan recolecciones completas. Puede ser la causa del pico de 12,8 ms de la ficha (sin comprobar). Con el p99 de CPU de 7,1 ms de `rendimiento.md`, ese pico pasa de 16,7 ms; la ficha solo compara la mediana (4,5 ms).
- **Arreglo (cabe en la rama, los mismos 2 archivos):** conservar nodo, malla, material, índices y normales; recalcular alturas y colores en matrices del tamaño exacto y rehacer la superficie de la misma malla (`ClearSurfaces` y `AddSurfaceFromArrays`). Como mínimo, `Dispose` de la malla vieja, un solo material y capacidad exacta. Repetir la sonda temporal y anotar mediana, máximo y bytes por reconstrucción.

### H2 · medio · El p99 de las teselas es siempre el primer fotograma, en frío
`src/Presentation/View/RoadTileMeasurement.cs:35-61`, `src/Game/Valley/ValleyFrameProbe.cs:296-309`
- La diagonal da 34 fotogramas; con rango más próximo, el p99 de 34 muestras es el máximo. Aquí es el primero (6,50 ms, frente a un p50 de 1,13), que probablemente incluye la compilación en caliente de `RoadFieldTile.Generate`.
- **Escenario:** las tres pasadas en reposo de CA-H023c2-3 arrancan en frío, así que la mediana de los tres p99 compara el arranque con los 2 ms, no la subida sostenida. Puede abrir una historia de arreglo sin motivo. La ficha lo avisa, pero la sonda no da el dato para distinguirlo.
- **Arreglo (cabe en la rama):** una vuelta en frío impresa aparte (llegada y primer fotograma) y después vueltas repetidas, poniendo y quitando la muestra, hasta reunir unos cientos de fotogramas; p50, p99 y máximo sobre estas. Test antes: la vuelta en frío no entra en la serie y al final no queda ninguna tesela.

### H3 · menor · Los 432 B por fotograma quedan sin destino
`production/stories/render-del-terreno-y-camara/historia-023c-2-medida-de-las-teselas-de-camino.md`, «Visto en la pasada»
- La ficha dice «origen sin localizar» y no nombra historia ni disparador. La norma exige un destino seguro. Ya pasó con los 48 B de la 035: su informe pedía una «historia aparte» y no existe ninguna ficha.
- **Arreglo:** escribir la ficha 043 en esta rama (contenido abajo) y enlazarla desde la 023c-2.

### H4 · menor · `OwnsTheTerrainUploads` promete más de lo que hace
`src/Game/Valley/ValleyFrameProbe.cs:101-105`, `src/Game/Valley/ValleyView.cs:388-394`
- El comentario dice que el valle no sube nada mientras se mide. `UploaderDraw` retiene los trozos, pero `ValleyTerrainFeed.Frame` sigue llamando a `_roads.UploadFrame()`.
- **Escenario:** si la partida medida tiene caminos con teselas pendientes, sus subidas caen en los mismos fotogramas y al retirar la muestra se borran las teselas comunes. Hoy no ocurre: la sonda arranca una partida nueva en pausa.
- **Arreglo:** decir en el comentario que solo se retienen los trozos del terreno y que se mide sin caminos en la partida.

### H5 · menor · Fichas desfasadas
- `historia-037-2-mipmaps-de-color-repartidos.md:86` y su revisión siguen diciendo que la sonda mide el coste y no la cadencia, y que `MipmapFrameEveryChunkFrames = 8` duplica el dato. Esta rama lo cambia: falta una nota con enlace a la 023c-2.
- «Última actualización» de la 041 (2026-12-24) y la 023c-2 (2026-12-25) no recoge los cambios del 2026-12-26.

## Los 432 B por fotograma: destino propuesto
- **No los trae esta rama.** La sesión los midió iguales sin la comprobación del faldón, y el diff no reserva nada por fotograma en reposo: `BuildSkirt` lee un `bool` y el delegado de `UploaderDraw` se crea una vez.
- **El arreglo no cabe aquí:** no se sabe el origen y los nodos sospechosos son de `src/Game/Tools`, `src/Game/Water` y `SessionHost`, fuera de estas historias. Sí cabe su ficha (H3).
- **Destino: render 043, «Reservas por fotograma del valle en reposo»** (S, `Lista`), que absorbe también los 48 B y los picos de 17-323 KB de la 035. Criterios: (1) localizar el origen apagando `_Process` nodo a nodo, con una tabla de bytes por nodo; (2) dejar la mediana en reposo en 48 B o menos, o escribir por qué lo que quede es del motor; (3) la sonda avisa si la mediana supera ese valor. Los bytes no dependen de la carga: no hace falta la máquina en reposo.
- **Pistas, sin confirmar:** 432 = 9 × 48, lo que apunta a una reserva repetida por nodo o por llamada al motor. Leídos sin ver reservas en reposo: `StepClock`, `GameClock`, los `Frame` de las dos herramientas, el imán, `PlanMarkModel`, `TrenchSight`, `ClockTextGate`, `RefreshSurface` y `UploadScheduler`. Queda por mirar la frontera con Godot.

## Mirado y correcto
- **041:** los cuatro lados y las esquinas, solo relieve y sustrato; el faldón solo lee celdas del borde, así que basta con esos trozos. La marca de la instantánea completa la consume la primera construcción. Nunca hay dos faldones; la suscripción se deshace en `_ExitTree`.
- **Costura:** el faldón se rehace con la réplica y el terreno sube con tope, así que puede adelantarse algún fotograma. Lo visible sube primero: no es hallazgo; lo confirma la captura.
- **023c-2:** la muestra se retira entera antes de salir; sin `--valley-probe` no se retiene nada; los fotogramas de mips son los que pide la bomba con los topes de `data/`; las series no se desbordan.
- **TDD:** cada `test(...)` va antes de su `feat(...)`, con aserción fallida. Tamaño de `ValleyView.cs` y `ValleyFrameProbe.cs`: excepción justificada en las fichas.

## Para la principal
- **CA-H037-2-6 puede no cumplirse:** con la cadencia real, 19 de 147 fotogramas son de mips (p50 2,76 ms, máximo 3,82), así que el p99 conjunto pasaría de 2 ms. Es Debug y con carga: lo decide la medida en reposo. Hasta entonces, la fila de CA-H028b-6 de `hallazgos-abiertos.md` no debería decir «cumple».
- Al integrar: cerrar TD-534 y la fila «Cadencia real de los mips en la sonda»; actualizar la tabla de la épica con la 041, la 023c-2 y la 043.
- Pendientes que no son hallazgos: captura de la 041, su coste en reposo y CA-H023c2-3 (mejor después de H2).
