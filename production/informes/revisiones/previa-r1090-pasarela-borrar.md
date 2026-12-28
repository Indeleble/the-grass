# Revisión previa: `sesion/r1090-pasarela-borrar` (caminos 040)

Revisión independiente (`r1092-revision-borrar`), 2026-12-28, de `main...a3ae77241` (7 archivos de producción, 11 de test y la ficha).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 1

La simulación está bien. Lo que falla es la vista: la marca de borrar queda debajo del tablero.

## Hallazgos
**M1 (medio). La marca de borrar una pasarela se dibuja en el suelo, tapada por el tablero.**
- `src/Game/Tools/RoadEditMarksDrawing.cs:350-351` (`OnGround`) pone toda marca a la altura del terreno más 0,1 m, y su material respeta la profundidad (`MaterialOf`, `:146`). El tablero es una malla opaca del mismo ancho que la marca, con los extremos a 0,5 m del suelo por defecto y más alto sobre el cauce.
- Escenario: poner una pasarela en el valle, elegir Editar y pulsar Supr sobre ella con la cámara alta. Solo asoma el borde: 12,5 cm por lado a escala 1 (medio contorno de `pattern_tile_m` × 0,25). Con la cámara inclinada, las rayas salen desplazadas, en el lecho. El jugador confirma sin ver bien qué borra.
- Afecta al criterio 4 («la vista previa de borrar la marca como borrable»). Los tests citados solo miran la lista de marcas, no el dibujo.
- Resaltado y selección ya lo hacían antes; la marca de borrar sobre una pasarela terminada es nueva de esta rama. Deducido del código, sin captura.
- Arreglo propuesto: que `RoadShape` lleve, si el tramo es pasarela, las alturas de sus dos nodos y la marca siga la rampa del tablero (`RoadEditSight.cs`, `RoadEditMarksDrawing.cs`, con test de `RoadEditSight`). Vale para las cuatro capas. Después, captura. Como la ficha ya suma 7 archivos, puede ir como historia de arreglo en la misma rama.

**m1 (menor). Ningún test borra una pasarela con caminos unidos a sus extremos.**
`SessionFootbridgeRemovalTests` solo usa pasarelas sueltas. Lo he probado y funciona (ver abajo), pero nada lo protege. Añadir un caso: dos caminos rectos y una pasarela en el mismo nudo; al borrarla queda un solo camino, y guardar, cargar y continuar da el mismo hash.

**m2 (menor). Dos teorías de `RoadEditMarksTests.cs` han quedado con parámetros que no distinguen nada.**
- `ASectionThatCannotEnd_…`: `state` vale siempre `Dismantling`. Quitar el parámetro.
- `AMarkedSectionThatCanNoLongerEnd_…`: `Footbridge` y `Path` siguen ya el mismo camino. Dejar un `Fact`, y renombrar `deck`.

**m3 (menor). Documentos que contradicen el código nuevo o no dicen dónde acaba la desviación.**
- `production/epics/edicion-de-caminos.md:29`: «Desmantelar una pasarela terminada (hoy se rechaza)». Ya no se rechaza. Debe decir que hoy se borra al instante y que falta la obra, con su trabajo y la madera recuperada, cuando haya obras con duración.
- La ficha 040, en «Desviación de la especificación», no enlaza esa fila ni nombra las otras reglas afectadas: `herramientas-de-trazado/especificacion.md:432` (estado Desmantelando) y su CA-48q.
- `historia-010d-pasarela-al-construir.md:55` (CA-H010d-R1) se apoya en que `CanEnd` «ya lo prohíbe». Corregir la cita.

## Lo que se pidió mirar
- **Reservas y encargos:** una pasarela no pide encargo de tierra ni reserva madera en el MVP, así que no queda nada colgado. `CanEnd` sigue rechazando un encargo bloqueado, también el de la obra que reemplaza a un tramo.
- **Acopios:** `FootbridgeStockpileObstacles` consulta la red en cada pregunta y el índice suelta el tramo al llegar a estado final. No hay copia que se quede vieja.
- **Caminos unidos a los extremos:** prueba desechable en la partida montada, con dos caminos en el nudo este y la pasarela a 0 y a 0,5 m. Si forman una recta, se unen en un tramo; si hacen esquina, quedan los dos con su nodo. Guardar, cargar y continuar 5 pasos da el mismo hash en los cuatro casos. A 0,5 m el terraplén de acceso se queda, como pide la especificación (el terreno movido es permanente).
- **Guardado:** el tramo desmantelado y sus pilares siguen en el estado, como los demás tramos finales. Es la TD-465, con historia viva (caminos 035, bloqueada por la 032).
- **Repetición de partidas:** se repite la orden con su resultado y el código es determinista. Solo diferirá una grabación anterior en la que se rechazó borrar una pasarela: ahora se acepta. Es el cambio pedido. Leído en el código, no ejecutado.
- **Vista:** `FootbridgeMesh` filtra por estado y `FootbridgeSight` devuelve una lista vacía al quitar la última, así que la malla se borra.
- **Tests anteriores cambiados:** no se pierde ninguna comprobación alcanzable. Los rechazos que usaban una pasarela terminada usan ahora un tramo en desmontaje. El caso «pasarela en reemplazo» desaparece sin sustituto, pero no se puede dar (una terminada no se mueve) y la rama de código ya no mira el tipo.
- **Los 7 archivos:** son necesarios. Dos solo quitan un parámetro sin uso y dos son textos. Pasa del tope de 6 y está marcado como `[PREGUNTA]` en la ficha.
- **TDD:** el commit de test va antes y el fallo inicial es de aserción.

## Filtro sin modelo
Sobre el worktree de la rama: `comprobar-premisas`, `comprobar-historia` y `validar-docs`, sin hallazgos. `comprobar-deuda`: EXACTA, solo la TD-465. No he repetido la batería, las lentas ni el hash: constan en la ficha.

## Deuda
Solucionable (1): el resaltado y la selección de una pasarela también se dibujan bajo el tablero, desde antes de esta rama; se paga con el mismo arreglo de M1.

Anotada que no se puede pagar ahora: TD-465 (espera a la 032) y la obra de desmantelar con recuperación de madera (faltan obras con duración; destino, la fila de m3).

## Pendiente del usuario
- Captura en el valle, después de arreglar M1: marcar, confirmar y ver que desaparecen tablero y pilares.
- Visto bueno a los 7 archivos.
