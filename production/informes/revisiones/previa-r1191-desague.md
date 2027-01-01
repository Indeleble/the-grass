# Revisión previa: sesion/r1191-desague (obras hidráulicas 046)

Revisor: r1194-revisar-046 (solo lectura, 2026-12-30) · Diff: `main...242b26cf7`, 6 commits, 4 archivos de producción.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Primera ronda (r1194, `242b26cf7`): con defectos, 3 hallazgos menores; cerrados en el repaso del final.

Los tres son menores y de tests o limpieza. **No hay ningún defecto en el comportamiento.** 1 y 2 no tocan producción; 3 es un refactor.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/Water`: sin hallazgos. `comprobar-historia.ps1`: sin problemas.
- `comprobar-deuda.ps1`: ninguna EXACTA; TD-434, TD-452 y TD-485 (CARPETA) sin disparador cumplido.
- Test antes que implementación: sí (`35f596d18` y `176759285`, luego `88d87dc7f`).
- Pasado por el revisor en la punta de la rama: rápidas de `Simulation.Tests.Water`, 914 superados (incluyen los 53 de las tres clases tocadas).
  Arnés de GPU: `channel-water-open-end`, `-open-end-shut`, `-mouth-in` y `-shut`, PASS.
- No repetido (evidencia de la ficha): solución entera, lentas y hash `53c88b320adbd892`. Son anteriores a `f81394317`, que solo evita
  buscar caras en un paso sin cambios; las cubre la batería de la principal.

## Lo que se pidió mirar
1. **Determinismo al cargar: correcto.** Tras cargar, `Every` (`WaterProcesses.cs`) deduce todas las caras abiertas de la rejilla, y el
   caudal guardado de cada una se conserva porque su cara está en la tabla del primer paso. Que dé lo mismo que la vía de cambios
   depende del alcance de `FacesNear` (`:192`): una cara abierta depende de su celda, de las vecinas de esta y de los canales de esas
   vecinas; todo cambio cae en una de ellas, y se miran las caras de la celda cambiada y de sus vecinas. Alcanza justo. `_sent` y los
   `HashSet` no llevan su orden al resultado (`ByFace` y `SortedSet`). El planificador no ve como nuevas las caras del guardado.
2. **Balance exacto: correcto.** La cara abierta pasa por `ChannelFlux.Move`, con el tope de un cuarto de la celda para lámina y canal
   juntos, así que ni con tres caras abiertas se saca más de lo que hay. Los tests lo comprueban a la unidad en cada paso.
3. **Compuerta cerrada y cara abierta: correcto, sin test** (hallazgo 1). La compuerta cierra su cara, no la celda: lo que hay entre ella
   y el extremo se vacía y de aguas arriba no pasa nada. La fila cerrada sigue contando en `CanalsAround`, así que cerrar una en un
   tramo recto no lo convierte en extremo. Concuerda con ADR-0020 D1 y la regla 3. Queda como `[PREGUNTA]` para el usuario.
4. **Ladera ancha, 0,973: es el umbral, no un defecto.** Medido con la gemela contra sí misma, con 1 unidad más al empezar, sin GPU:
   - La ladera ancha tiene unas 73 celdas mojadas y una pareja simétrica que oscila entre 200 y 201 unidades; el umbral es «más de 200».
     Si en un comprobado las dos caen a lados distintos en cada solver, el IoU es 71/73 = **0,973**, justo lo que vio la sesión.
   - Con menos de unas 330 celdas mojadas, una sola que cambie ya baja de 0,997: el mínimo no admite ninguna.
   - La diferencia era de 1 unidad por celda (0,025 mm); la gemela contra sí misma llega a 2. Una fórmula distinta se vería en
     `OneStep`, que da 0 unidades y 1,3e-8 m²/s en la vaguada.
   - Bajar el umbral no sirve: a 150, 100, 80, 60, 40 o 20 unidades siempre queda alguna celda a 1 o 2 del borde.
   No hay que tocar el 0,997. La vaguada vale para la comparación larga, pero deja sin cubrir la ladera (hallazgo 2).

## Hallazgos
1. **[MENOR] La decisión de la compuerta y otras dos ramas no tienen test.** `DitchOpenEnds.cs:46-52` y `:139`.
   - Escenario: si se quita `OpeningPermille = FullyOpenPermille` (`:49`), la cara abierta hereda la apertura 0 de una compuerta cerrada
     y el extremo queda tapado; toda la batería sigue en verde, porque el `Rig` construye siempre con apertura 1.000
     (`DitchOpenEndsTests.cs:364`). Igual con `IsConduit` (`:50`) y con la cara de menor índice en un codo de dos anchos (`:139`).
   - CA-61 dice «WHEN corre el agua», y el codo solo se prueba sin agua (`Corner_OpensItsTwoOuterFaces`, `:88`).
   - **Arreglo**: en `DitchOpenEndsTests`, (a) compuerta cerrada en la última cara: la celda de extremo se vacía y la de aguas arriba no
     pierde una unidad; (b) compuerta cerrada en un tramo recto: ninguna cara abierta; (c) codo con dos anchos; (d) codo con agua: sale por
     la esquina. El conducto, con una línea en la tabla de caras.
2. **[MENOR] La GPU no se prueba en ladera, que es lo que piden el criterio («`channel-water-open-end` (ladera)») y CA-58.**
   `tests/WaterGpu.Harness/ChannelWaterMaps.cs:189`.
   - En la vaguada el agua no se abre a los lados: el paso de cara abierta a lámina que se extiende queda sin comparar.
   - **Arreglo**: añadir el caso ancho con **100 pasos** (`OpenEnd(100, wide: true)`), con el mismo umbral de 200. En los pasos que se
     comprueban (1, 50 y 100) la celda más cercana al umbral queda a 61, 83 y 10 unidades, y ya hay agua en la ladera (34 celdas de más
     de 200, 21 en la acequia). La vaguada sigue para los 600 pasos.
3. **[MENOR] Limpieza.** `FacesAroundACell = 4` está ahora tres veces en `Water` (`DitchCells.cs:30`, `DitchOpenEnds.cs:13`,
   `WaterProcesses.cs:107`): dejarla `internal` en `DitchCells`, junto a `FacesAround`, que es quien fija el tamaño del búfer. Y
   `FacesNear` (`WaterProcesses.cs:192`) pasa de 40 líneas y hace dos cosas: separar las celdas de partida de sus caras.

## Casos parecidos buscados, sin defecto
- **Muros**: subir o quitar uno entra en las celdas cambiadas, así que tapa y abre la cara en el paso siguiente.
- **Tapar y volver a abrir**: la cara se quita con su caudal en los dos solvers (`ForgetChannelFlow`, `StillSlots`).
- **Otra acequia por la cara abierta y su demolición**: una sola orden por cara y paso; manda el canal construido.
- **Bajar más el terreno de fuera** con la cara ya abierta: cambia su solera relativa, no la absoluta; el calado no cambia.
- **Celda de fuera sin zanja**: su fondo es su propia cota, y `DitchLevel.Surface` da el nivel de siempre.
- **Extremo que cruza a otro bloque de celdas**: `FirstChunks` despierta también los vecinos.
- **Registro de la GPU**: la solera negativa cabe (24 bits con signo) y la profundidad de la zanja no cambia.

## No son hallazgos
- Decisiones para el usuario: cara siempre abierta del todo aunque la compuerta esté cerrada; qué cuenta como esquina.
- Para la principal: `open_end` en el glosario, el soak de la tanda y la batería completa.

## Repaso de los arreglos (r1197-repaso-046, 2026-12-30, `3b4846e0e`..`9fbcffe45`)
1. **Cerrado.** Tests de compuerta cerrada en la última cara (se vacía el extremo; aguas arriba, exacto en cada paso) y en un tramo recto,
   apertura 0 y 400, conducto, codo de dos anchos (la cara menor, primera o última de la celda) y codo con agua. Además, la boca por sus dos lados.
2. **Cerrado.** Caso `channel-water-open-end-slope`: ladera ancha, 100 pasos, umbral sin tocar. La vaguada sigue con 600.
3. **Cerrado.** Una sola `FacesAroundACell` en `Water`, en `DitchCells`; `CellsOf` sale de `FacesNear`.

**El refactor no cambia comportamiento**: misma constante, mismas celdas de partida en el mismo orden y mismo `SortedSet` de caras. `DitchOpenEnds`
solo cambia de constante. La ficha recoge los casos nuevos; no hay hallazgos nuevos.

Pasado en `9fbcffe45`: rápidas de `Simulation.Tests.Water`, 923 superados, 0 con error; arnés de GPU `channel-water-open-end`, `-open-end-slope`,
`-open-end-shut`, `-mouth-in` y `-shut`, PASS (IoU 1,0; 0 unidades en un paso); `comprobar-premisas` y `comprobar-historia`, limpios.
No repetido: solución entera, lentas, hash con río ni los seis cambios a propósito de la ficha (habría que escribir fuentes). `Session` y `SimCli`
lentas son anteriores al refactor: las cubre la batería de la principal.
