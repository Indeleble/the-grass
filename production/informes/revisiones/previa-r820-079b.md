# Revisión previa de r820-079b (herramientas 079b, 079b-4, 079b-6)

> **Fecha**: 2026-12-26 (quinta ronda; primera, 2026-12-25) · **Revisor**: r827-previa-r820 (solo lectura) · **Revisado hasta**: `e2147bd1` (esta ronda, `2548cf3c`..`e2147bd1`, y de nuevo `PlatformOutline` entero)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

## Qué se ha comprobado en esta ronda
- **Sin `dotnet`** (dos sesiones compilando): de build, formato, pruebas y punto del día 1 valen las evidencias de la ficha (12.271 rápidas, 1.947 rápidas y 38 lentas de `Roads` y `Geometry`, `85950f9b58720786`).
- `comprobar-historia.ps1`: 5 historias, sin problemas. `comprobar-premisas.ps1` sobre `Geometry` y `Roads` de la rama: sin hallazgos. Los tests (`c9a832f4`, `eb0d022b`) van antes que sus arreglos (`8f636ecd`, `fa41a74e`).
- **Archivos**: 6 de producción en la 079b-6, los que dice la ficha. En el límite, no lo pasa.

## ¿Termina siempre `PlatformOutline`? Sí, y con memoria acotada
- **Corte**: ya no hay rondas. Cada arista se corta una vez, en los vértices y cruces redondeados cuya celda atraviesa. Los trozos no vuelven a cruzarse ni dejan un vértice en medio de otro: si un trozo pasa por el centro de una celda, la arista original pasaba por ella y ya se cortó ahí. La celda de `GoesThrough` y el redondeo de `CellOf` usan los mismos bordes.
- **Recorrido**: sin trozos superpuestos, cada paso tiene un único anterior y vuelve al inicio en 2 pasos por arista como mucho. Si un cambio futuro lo rompe, lanza `InvalidOperationException` en vez de agotar la memoria.
- **Memoria**: con E aristas, como mucho E² + 2E puntos de corte, y cada arista se parte solo en los suyos.
- **Prueba**: corte y recorrido pasados a Python con enteros exactos, 18.354 juegos (bandas casi iguales y contornos al azar en rejilla pequeña): ningún cruce restante, ningún recorrido sin cerrar, 121 trozos como máximo. El caso de 318 rondas queda en 22 trozos y 12 pasos. El tiempo en C# no está medido.

## Hallazgo abierto

### M7 (medio, deuda solucionable): la plataforma sigue sin cubrir toda la calle entre nodos a partir de unos 40°
`src/Simulation/Geometry/SideBySideRoads.cs:60-85`, llamado desde `JunctionBuilder.cs:143-145`. La regla 4 y CA-H079b6-8 dicen «entera, también cuando forman ángulo», pero el test solo abre hasta 30° con un camino siempre a 90°.
- **Causa 1, el arco**: `ClearOfTheRoadBetween` devuelve la esquina tal cual si sus dos extremos pasan el borde de la calle, sin mirar que el arco se hunde entre ellos. Dos T de 1,5 m a 3 m, caminos a 90° y 130°: falta un 15 % de la media calle de ese lado, unos 33 cm de los 75 en el punto peor.
- **Causa 2, el salto a 45°**: `LevelWithTheRoadBetween` devuelve null si el camino sale a menos de 45° de la calle, y entonces vale la esquina de antes, que puede quedar detrás del nodo. Caminos a 120° y 134°: cubierta. A 120° y 136°: falta un 28 %, y la plataforma se estrecha hasta por debajo del eje de la calle. Al mover el ratón 2° el fantasma da un salto.
- **De dónde sale**: el defecto es anterior a la rama (sin la regla 4 falta lo mismo o más), pero está en el código que la rama toca y contradice su criterio.
- **Alcance de la medida**: modelo en Python de `Between`, `WhereEdgesMeet`, `WithFillet` y `PlatformRing` con los valores de `data/` (radio 2 m, tangente 3 m). En él las piezas no se solapan, así que se dibujarían; no se ha ejecutado en C#. No mira los límites de ángulo, pero los ejemplos dejan 40° o más entre caminos de un mismo nodo.
- **Arreglo**: enderezar la esquina también cuando el arco entra en la calle, y dar nivel a los caminos a menos de 45°, al menos cuando la esquina queda por debajo del borde.
- **Test**: ampliar `Merge_RoadsSideBySideAtAnAngle_CoverTheRoadBetweenTheirNodes` con esos tres planos (90/130, 120/134, 120/136), mirando la cobertura de la calle y no solo los vértices, y a 4 m entre nodos, donde el modelo da hasta un 60 % (90/135). Si se decide limitar la regla a un ángulo, la ficha tiene que decirlo y dar destino al resto.

- **Relación**: TD-242 (tramo interior no cubierto si es curvo o quebrado) es de la misma familia, pero no recoge este caso, con la calle recta. Su disparador, «el evaluador de caminos», ya existe: la principal debería darle historia.

## Uniones sin cabos: lo demás es correcto
- Hasta 3 mm de desvío, la esquina de los paralelos exactos (regla 3), con test a los dos lados del límite, abriéndose y cerrándose.
- La fórmula de `LevelWithTheRoadBetween` es correcta para los dos lados y con anchos distintos. Con un solo nodo o caminos superpuestos no se aplica.

## Cerrados

| Hallazgo | Cómo queda |
|---|---|
| M6 (medio) | Arreglado, `8f636ecd`: un solo corte por celdas y tope en el recorrido. Test directo con el caso de 318 rondas y 400 al azar. |
| m6 (menor) | Arreglado, `c9a832f4`: CA-H079b6-7 y test sin cabos; la ficha separa las reglas 3 y 4. |
| m7 (menor) | Arreglado, `c9a832f4`: `<=`, con los cuatro caminos sueltos. |
| M5 (medio) | Arreglado, `ce7c2fc5` (079b-6): la plataforma es el contorno de todas las bandas. Barrido de uno a cinco cabos. |
| m3 (menor) | Arreglado, `ce7c2fc5`: `WedgeMm` ya no existe; vale el margen de 20 mm, también en el arranque de la banda. |
| m4 (menor) | Arreglado, `496ef841`: 20° y 25° con 1,5 m; con un camino ancho el mínimo es 30°. |
| m5 (menor) | Arreglado, `ce7c2fc5`: `AloneOver` desaparece y la unión fundida con un solo camino se dibuja (CA-H079b6-3). |
| M3 (medio) | Arreglado, `9537e245`: el contorno rodea las puntas de los dos cabos. |
| M4 (medio) | Arreglado, `9537e245`, para uniones de un nodo: la tira empieza en el nodo y los cabos van en `Hidden`. |
| S1 (serio) | Arreglado, `d6541e72`, con los escenarios A y B y guarda con sitio (CA-17). |
| S2 (serio) | Arreglado en la 079b-4; borrar sigue permitido, con su `[PREGUNTA]`. |
| M1 (medio) | Destino escrito: 079b-5, `Lista`; la 079 depende de ella. |
| M2 (medio) | Arreglado, `fbede3b3`, con CA-5b. |
| m1 (menor) | Destino escrito: CA-H079-7d quita los cuatro `Skip`. |
| m2 (menor) | Descartado con motivo: no se reproduce en 112 planos; guarda en CA-10. |

## Criterios abiertos
CA-1, CA-1b y CA-3 (a 2 y 2,6 m) pueden quedar abiertos: los cierran CA-H079-7d y la 079b-5.

## Queda apuntado (no se puede resolver ahora)
- Capturas del cruce a 35°, del cabo tras borrar el arco y de tres cabos vecinos: las mira el usuario; las fichas dicen qué mirar.
- `[PREGUNTA]` de la 079b-4 (borrar permitido y cabo dibujado) y de la 079b-5: las confirma el usuario.
- Tamaño de `RoadPlanJunctions.cs` y `RoadPlanEvaluator.cs` (TD-497): historia 090, que espera a esta y a la 079.
- TD-533: la principal la cierra al integrar (CA-4 en verde); cita `CurveNodeContact.cs`, que ya no existe.
