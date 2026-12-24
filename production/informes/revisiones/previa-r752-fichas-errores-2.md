# Previa de `sesion/r752-fichas-errores-2` (r755, solo lectura)

Primera pasada: 16 fichas en `5d9be774`. **Repaso: solo lo cambiado en `68f73bbf`** (13 fichas, sin código), contrastado leyendo `src/`, `tools/` y las especificaciones en `b43e3ae9`. No se ha ejecutado código.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 1 (TD-304, TD-306 y TD-441 sin destino seguro, hallazgo 11)

## Hallazgos abiertos (todos salen de los arreglos del antiguo hallazgo 6)
8. **Medio: terraformación 049, el criterio contradice la regla 3.** CA-H049-1 dice que «un corte en el mismo encargo» va antes que el muro que espera piedra. La regla 3, punto 2, solo exceptúa el corte **de roca** (y el muro de piedra); un corte de tierra que toca la línea sigue yendo después.
   - Escenario: muro de piedra que espera, un corte de roca y otro de tierra junto a su línea. Con el criterio actual, un orden que adelante los dos pasa el test y quita el suelo junto al muro antes de levantarlo.
   - Arreglo: «corte de roca» en CA-H049-1 y un criterio con los dos cortes (roca, muro, tierra). `PlannedSegment` no dice si da roca (`SegmentPlan.cs:21`): el parámetro nuevo tiene que llevar también qué cortes la dan. Sigue siendo un archivo.
9. **Medio: hidrología 033b, TD-439 no cabe en los archivos contados.** `SessionLoad.cs` no basta: el valor de la cabecera viaja en `SessionRequest`, que está en `Session/GameSession.cs:30-45` (como `SavedTime`), y quien monta el suelo es `Session/SessionWater.cs` (033a). Salen 7 archivos, no 5, y `GameSession.cs` lo tiene reclamado r323.
   - Arreglo: sacar TD-439 a una ficha propia (`SessionLoad.cs`, `GameSession.cs`, `SessionWater.cs`), bloqueada por la 033a, y dejar la 033b como estaba. La 038 enlazaría a esa ficha.
10. **Medio: herramientas 088d, el ajuste del trazo deja huecos y no se vería.**
    - «Gira cada tramo desde su primer punto»: en una línea con quiebros, el final girado de un tramo ya no coincide con el principio del siguiente, y la presa queda abierta en el quiebro. Arreglo: cada tramo empieza en el final ya ajustado del anterior, con un test de dos tramos a 30° cuyas celdas quedan unidas.
    - «El dibujo muestra la línea ya ajustada»: `TrenchMarks.cs:65-77` dibuja `plan.Strokes`, que es el trazo sin ajustar, y la ficha dice que no cambia. Arreglo: que `TerrainPlanController.cs` (ya contado) ponga en el plano los puntos ajustados, con su test, y que se diga qué enseña el tramo hasta el cursor (`Ghost`, líneas 47-60).
11. **Menor: geometría 026, el disparador no salta.** `comprobar-deuda.ps1` solo mira si la rama toca `JunctionElevation.cs` o su carpeta. Una malla en `Game` o `Presentation` que solo llame a `HeightOnStrip` no toca ninguna y no hay aviso. La épica `caminos` tampoco tiene fila de la malla. Arreglo: quitar esa frase y nombrar como destino la fila de la malla en `production/epics/caminos.md`, que crea la principal al integrar.

## Cerrados en este repaso
- **1** (necesidades): ahora es la 021, con sus `CA-H021-n`; sin citas al número viejo.
- **2** (terraformación 048): usa `GoesWith`, excluye cancelados y suma CA-5 y CA-6. El diseño vale: la huella guardada conserva las celdas que `OwnCells` quita (`WorkOrderValidation.cs`, `surface.Footprint.Cells`).
- **3** (caminos 035): purga los caminos sin tramos, con CA-H035-5. Un `RoadId` ausente da una lista vacía (`OwnerIndex.cs:61`), así que el rechazo sin excepción es viable.
- **4** (ciclo 040): entra `AgeTable.cs` con CA-H040-5; anota que espera al reclamo de r748.
- **5** (ciclo 041): cabe en 5, porque la 040 abre `RatioMath.Reduced` (CA-H040-6).
- **6**, en parte: TD-486 (montaje 039) y TD-517 (montaje 040) tienen ficha con disparador; TD-420 queda como pregunta en generación 030, ya bloqueada por el usuario. El resto son los hallazgos 8 a 11.
- **7** (terraformación 046): rutas en `Preview/` y comentario siempre corregido.

## Queda apuntado porque no se puede hacer hoy
- TD-486: `Game` no carga partidas. TD-517: ningún sistema lee esos datos. TD-420: decisión del usuario sobre CA-12d.
- Para la principal al integrar: filas de épica de las fichas nuevas (también montaje 039 y 040, terraformación 049 y necesidades 021) y la de la malla de caminos.
