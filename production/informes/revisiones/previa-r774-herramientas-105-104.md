# Revisión previa: sesion/r774-herramientas-105-104 (b508f070, herramientas 105 y 104)

Sesión r777, 2026-12-25, solo lectura, sin subagentes ni `dotnet`. Diff `main...b508f070`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

Lo que piden las fichas está bien hecho. 1 y 2 son anteriores a la rama, 3 lo introduce la rama y 4 está en un archivo que toca. Los cuatro salen de leer el código; ninguno se ha reproducido.

## Hallazgos
1. **Medio. Empalmar con un camino largo sigue leyendo suelo sin capturar** (`src/Presentation/Tools/RoadPlanController.cs:217`, `ChunksOf`).
   - Causa: si el plano acaba sobre un tramo existente que sigue el terreno, `HeightOnSection` (`src/Simulation/Roads/TerrainFollowingProfile.cs:449`) rehace el perfil del tramo **entero**. La región solo cubre lo que rodea al trazo: de 85 a 117 m, según dónde caiga en el trozo.
   - Escenario: camino recto de 300 m ya construido y un ramal corto en T a 20 m de un extremo. La consulta falla con «does not hold chunk» y el camino no se puede confirmar. En `main` pasa antes (32-64 m).
   - Arreglo: añadir a la región los trozos del eje de los tramos con los que empalma el plano, con la red ya publicada. Test: T sobre un tramo más largo que la región, con `CaptureReaders` y el evaluador real.
2. **Medio. En los caminos, las horas de preparar acopios siguen frenando la confirmación** (`src/Simulation/Roads/RoadPlanSurface.cs:86`).
   - Causa: el coste del camino suma `segment.Work`, que en los cortes incluye la preparación (`WorkOrderValidation.cs:382`). Lo comparan `PlanConfirmation.Settle` y también el dueño (`BuildRoadHandler.cs:36`). Es lo que la 104 quita solo en la zanja; la regla 4 es de todas las herramientas.
   - Escenario: entre la vista y la confirmación se llena un acopio, cambia cuántos hay que hacer y el camino da `Differs`; si cambia después de enviarlo, el dueño lo rechaza.
   - Arreglo: toca `Simulation` y no cabe en la 104. Historia de arreglo en esta rama (≤ 5 archivos): la preparación se enseña, pero no entra en la huella que comparan la vista y el dueño.
3. **Menor. El coste de la región ancha no está medido y su destino no lo recoge** (ficha 105, revisión, punto 2).
   - La ficha lo deja a las historias 056 y 076, pero ninguna mide la captura: miden piezas, ensamblado y malla. ADR-0016 (D7, criterio 5) pide captura ≤ 0,5 ms en el hilo principal.
   - Arreglo: medir `CaptureBuilder.Build` con un camino de 1 km, la primera vez y tras añadir un punto, y anotarlo en la ficha. Si no cabe, descontar del alcance los 32 m que ya da `tool_region_margin_chunks`: hoy se suman los dos.
4. **Menor. La zanja declara la caja entera de cada trazo** (`src/Presentation/Tools/TerrainPlanController.cs:215`, `ChunksOf`).
   - Un trazo diagonal de 1 km pide unos 800 trozos; partido como el camino serían unos 300. La rama ya tiene la solución en `RoadPlanController.AddAround`.
   - Arreglo: llevar ese corte por tramos a `ChunkBoxes` y usarlo en las dos herramientas.

## Coste de los ~54 m (cálculo a mano, no medida)
- Alcance real del camino: 0,75 + 50 + 2 = 52,75 m a cada lado, más un trozo de margen.
- Camino recto de 1 km: unos 235 trozos, frente a unos 100 antes (×2,3). Está dentro de los 100-300 que prevé ADR-0016.
- Primera copia: unos 4,6 KB por trozo sin rellenos, cerca de 1,1 MB en total, en el hilo principal. Después solo se copian los trozos nuevos o cambiados, y la simulación solo publica esos.
- La lista de trozos se calcula por versión del plano, no en cada fotograma. El riesgo está en el primer cálculo de un tramo muy largo, no en el trazado continuo; falta la medida del hallazgo 3.

## Comprobado
- **No hay sexto archivo.** Producción: 5 (`TerrainPlanController`, `RoadPlanController`, `RoadToolFeed`, `HostedGame` y `ChunkBoxes`, nuevo). La 104 solo toca el primero.
- CA-H105-1 y CA-H104-1 a 3: `OrderFingerprint` cubre motivo, trabajo sin preparación, celdas, volúmenes y muros; quitar los totales no deja pasar ningún cambio real. El coste que se enseña no cambia.
- CA-H105-2: el plano devuelto se recoge antes de declarar la región, como en terreno. CA-H105-3: cubierto para el talud del propio trazo, también a mitad de un tramo largo.
- Los tests van antes que el código y fallan por aserción; el refactor va aparte. `comprobar-premisas`, `comprobar-historia` y `comprobar-deuda`: sin hallazgos. Árbol de la r774 limpio.
- Verde tomado de las fichas (2417 en Presentation y 9473 en Simulation, rápidas), no repetido.

## Para la principal
- La 096 y la 106 siguen esperando a esta rama. Al integrar: cerrar la línea 308 de `hallazgos-abiertos.md` solo para la zanja; en la 319, los taludes quedan resueltos y el empalme es el hallazgo 1; 104 y 105 pasan a `Implementada` en la épica.
