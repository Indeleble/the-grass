# Revisión previa: `sesion/r1090-pasarela-borrar` (caminos 040)

Revisión independiente (`r1092-revision-borrar`), 2026-12-28. Primera vuelta: `main...a3ae77241`. Repaso: `a3ae77241..0838b849a`, solo lo cambiado.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

Los hallazgos de la primera vuelta están arreglados. Quedan dos menores, los dos en el arreglo de M1. La simulación no ha cambiado y sigue bien.

## Abiertos
**m4 (menor). Con más de 85 pasarelas marcadas, las últimas se quedan sin marca.**
- `src/Game/Tools/RoadEditMarksDrawing.cs:279-290` (`BuildMesh`) abre superficies nuevas para cada tablero en el mismo `ImmediateMesh`: tres por pasarela marcada (relleno, borde y línea). Antes eran tres en total, porque todas las piezas salían en una sola parte.
- Godot admite 256 superficies por malla. Probado en 4.7.2 con 300: el servidor guarda 256 y da un error por cada una de las demás (`MAX_MESH_SURFACES`).
- Escenario: marcar 86 pasarelas antes de confirmar. La última sale incompleta, las siguientes no se ven y la consola se llena de errores en cada reconstrucción. En la cola, que usa una superficie por tablero, pasa a partir de 257. Es raro, pero lo introduce esta rama.
- Arreglo propuesto: abrir una superficie por material y recorrer dentro todos los tableros, en vez de una por tablero. Así vuelven a ser tres. Hay que conservar el orden actual: relleno, borde y línea.

**m5 (menor). El disco de un nodo queda en parte dentro de un tablero inclinado.**
- `src/Presentation/Tools/RoadEditSight.cs:189-194` pone el disco llano a la altura del nodo, y se dibuja 0,1 m por encima. Su radio es 1,6 × medio ancho: 1,2 m con el ancho mínimo de 1,5 m.
- Escenario: seleccionar el extremo bajo de una pasarela con pendiente. A 1,2 m el tablero ya ha subido 0,1 m con unos 5°, y 0,32 m con los 15° que admite el tipo. En ese caso el disco se hunde a partir de unos 0,37 m del centro. Solo afecta al resaltado y a la selección de nodos: la marca de borrar usa tramos. Calculado, sin captura.
- Arreglo propuesto: que el disco siga la rampa del tablero en el lado del tablero, o subirlo hasta el punto más alto que alcanza un tablero dentro de su radio. Con test en `RoadEditSightTests`.

## Cerrados en el repaso
- **M1 (medio), la marca bajo el tablero:** arreglado en `725d63c64`. `RoadShape` lleva las alturas de los dos nodos y la marca sigue la misma rampa que `FootbridgeMesh`: mismas alturas, misma distancia por el eje y mismas unidades. Vale para las cuatro capas y para los textos. Los caminos en el suelo se dibujan como antes. Falta la captura.
- **m1, pasarela con caminos en su nudo:** test nuevo, con guardado, carga y mismo hash.
- **m2, parámetros que no distinguían nada:** quitados; no se pierde ninguna comprobación.
- **m3, documentos:** corregidas la ficha 040 y la cita de la 010d. La fila de `production/epics/edicion-de-caminos.md` la cambia la principal al integrar, así que no cuenta. La ficha 040 ya remite a esa fila: hay que cambiarla en esa integración.
- **Deuda del resaltado y la selección bajo el tablero:** pagada con M1 para los tramos. Lo que queda de los nodos es m5.
- **TDD:** el test (`2795178e8`) va antes que el arreglo y su fallo inicial es de aserción.

## Lo que se miró en la primera vuelta (sin cambios)
- **Reservas y encargos:** una pasarela no pide encargo de tierra ni reserva madera en el MVP; no queda nada colgado.
- **Acopios:** `FootbridgeStockpileObstacles` consulta la red en cada pregunta; no hay copia que se quede vieja.
- **Caminos unidos a los extremos:** si forman una recta se unen en un tramo; si hacen esquina quedan los dos con su nodo. Guardar, cargar y continuar da el mismo hash.
- **Guardado:** el tramo desmantelado sigue en el estado, como los demás tramos finales (TD-465).
- **Repetición de partidas:** solo difiere una grabación anterior en la que se rechazó borrar una pasarela. Es el cambio pedido. Leído en el código, no ejecutado.
- **Vista:** al quitar la última pasarela la malla se borra.
- **Tests anteriores cambiados:** no se pierde ninguna comprobación alcanzable.

## Filtro sin modelo
En el repaso: `comprobar-historia`, sin problemas; `comprobar-deuda`, EXACTA solo la TD-465. No he repetido la batería, las lentas ni el hash: constan en la ficha, y `src/Simulation` no cambia desde ellos.

## Deuda
Solucionable pendiente: ninguna aparte de m4 y m5, que cuentan como hallazgos.

Anotada que no se puede pagar ahora: TD-465 (caminos 035, espera a la 032) y la obra de desmantelar con recuperación de madera (faltan obras con duración; destino, la fila de pasarelas de `edicion-de-caminos.md`).

## Pendiente del usuario
- Captura en el valle, con la cámara alta y con la cámara inclinada: marcar, confirmar y ver que desaparecen tablero y pilares. También la selección de un tramo y de un nodo.
- Visto bueno a los 10 archivos de producción (tope, 6). Los tres añadidos son el arreglo de M1.
