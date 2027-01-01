# Revisión previa: `sesion/r1090-pasarela-borrar` (caminos 040)

Revisión independiente (`r1092-revision-borrar`), 2026-12-28. Primera vuelta: `main...a3ae77241`. Primer repaso: `a3ae77241..0838b849a`. Segundo repaso: `0838b849a..7e8a8510f`. En los repasos, solo lo cambiado.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Todos los hallazgos están arreglados. La simulación no ha cambiado desde la primera vuelta y sigue bien.

## Cerrados en el segundo repaso
- **m4, marcas que se perdían con más de 85 pasarelas:** arreglado en `7e8a8510f`. `BuildMesh` abre una superficie por material y recorre dentro todos los tableros, así que el número ya no depende de cuántas pasarelas haya. Se conservan el orden (relleno, borde y línea) y la altura de cada tablero, y no se abre ninguna superficie vacía. Leído, sin captura.
- **m5, el disco de un nodo dentro del tablero inclinado:** arreglado en `1ea9fc5b6`. El disco sube hasta lo más alto que llega cada tablero del nodo dentro de su radio. El test (`5750381e4`) va antes que el arreglo.
- **Límite que descarto de m5:** solo se miran los tableros que tocan el nodo. Si uno mide menos que el radio del disco (3,2 m con el ancho máximo de 4 m; la separación mínima entre nodos es 2 m) y le sigue otro que sube, la punta del disco puede quedar tapada. Lo descarto porque hacen falta dos tramos cortos seguidos, anchos y en cuesta, y el centro del disco se sigue viendo.

## Cerrados en el primer repaso
- **M1 (medio), la marca bajo el tablero:** arreglado en `725d63c64`. `RoadShape` lleva las alturas de los dos nodos y la marca sigue la misma rampa que `FootbridgeMesh`: mismas alturas, misma distancia por el eje y mismas unidades. Vale para las cuatro capas y para los textos. Los caminos en el suelo se dibujan como antes. Falta la captura.
- **m1, pasarela con caminos en su nudo:** test nuevo, con guardado, carga y mismo hash.
- **m2, parámetros que no distinguían nada:** quitados; no se pierde ninguna comprobación.
- **m3, documentos:** corregidas la ficha 040 y la cita de la 010d. La fila de `production/epics/edicion-de-caminos.md` la cambia la principal al integrar, así que no cuenta. La ficha 040 ya remite a esa fila: hay que cambiarla en esa integración.
- **Deuda del resaltado y la selección bajo el tablero:** pagada con M1 para los tramos. Lo de los nodos era m5, ya cerrado.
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
En el segundo repaso, sobre `7e8a8510f`: `dotnet build TheGrass.sln` sin avisos y los 24 tests de `RoadEditSight` y `RoadShapePieces` en verde. No he pasado la batería de rápidas, y la ficha no recoge ninguna posterior a estos arreglos: los cubre la batería completa de la principal.

En el primer repaso: `comprobar-historia`, sin problemas; `comprobar-deuda`, EXACTA solo la TD-465. No he repetido la batería, las lentas ni el hash: constan en la ficha, y `src/Simulation` no cambia desde ellos.

## Deuda
Solucionable pendiente: ninguna.

Anotada que no se puede pagar ahora: TD-465 (caminos 035, espera a la 032) y la obra de desmantelar con recuperación de madera (faltan obras con duración; destino, la fila de pasarelas de `edicion-de-caminos.md`).

## Pendiente del usuario
- Captura en el valle, con la cámara alta y con la cámara inclinada: marcar, confirmar y ver que desaparecen tablero y pilares. También la selección de un tramo y de un nodo.
- Visto bueno a los 10 archivos de producción (tope, 6). Los tres añadidos son el arreglo de M1.
