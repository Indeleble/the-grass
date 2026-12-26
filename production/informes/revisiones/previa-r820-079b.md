# Revisión previa de r820-079b (herramientas 079b, 079b-4, 079b-6)

> **Fecha**: 2026-12-26 (cuarta ronda; primera, 2026-12-25) · **Revisor**: r827-previa-r820 (solo lectura) · **Revisado hasta**: `2548cf3c` (esta ronda, `20addfa0`..`2548cf3c`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

## Qué se ha comprobado en esta ronda
- Leído el diff `20addfa0`..`2548cf3c`. **Sin `dotnet`** (dos sesiones compilando): de build, formato, pruebas y punto del día 1 valen las evidencias de la ficha (12.256 rápidas, 1.970 de `Roads` y `Geometry`, `85950f9b58720786`).
- `comprobar-historia.ps1 -Rama sesion/r820-079b`: 5 historias, sin problemas. El test (`496ef841`) va antes que el arreglo (`ce7c2fc5`).
- **Archivos**: 6 de producción, los que dice la ficha. En el límite, no lo pasa.
- `PlatformOutline` (corte y recorrido) pasado a Python y probado con unos 120.000 juegos de contornos. Son contornos fabricados aquí, no salidos de `LooseEnds`, y los tiempos en C# no están medidos.

## ¿Termina siempre `PlatformOutline`? Sí, pero a veces muy despacio
- **El corte (`Split`) termina.** Un punto solo corta si cae entre los dos extremos y a menos de 1 mm. Con S = largo², a = avance y c = desvío, cada trozo mide (a² + c²)/S, y como a ≤ S - 1 y c² < S, es menor que S. Son enteros que solo bajan.
- **El recorrido (`OuterWalk`) termina.** Sin cortes pendientes no quedan dos aristas que salgan de un vértice en la misma dirección, así que cada paso tiene un único anterior: vuelve al inicio en 2 pasos por arista como mucho. Comprobado en 20.623 juegos: tras los cortes no falla ninguno; antes fallaban 1.433, el mismo fallo que agotó los 32 GB.
- **El bucle de `LooseEnds.Prepare` termina**: cada vuelta quita al menos un cabo.
- **La memoria** ya no crece sin fin: el máximo visto son 621 aristas (un caso extremo se paró por tiempo a las 541 rondas, sin crecer más). El número de rondas es otra cosa (M6).

## Hallazgos abiertos

### M6 (medio, deuda solucionable): cientos de rondas de corte con bordes casi superpuestos
`src/Simulation/Geometry/PlatformOutline.cs:22-25` (sin tope) y `:105-133` (`StopsOn`, todas contra todas, con un arreglo nuevo por pareja en `:115`).
- **Causa**: dos aristas casi paralelas a menos de 1 mm se cortan de milímetro en milímetro, y cada ronda vuelve a comparar todas las parejas.
- **Tamaño**: lo normal son 1-3 rondas (7 como mucho en 10.835 juegos de cabos a 20° o más). Con dos caminos de nodos distintos cuyos bordes casi coinciden (±1 mm, ±0,09°), 7 de 897 juegos pasan de 90 rondas y uno llega a 331, con 2·10⁷ parejas. El peor visto, tres bandas casi iguales desde un nodo, que las reglas de ángulo no admiten: 599 rondas y 8·10⁷ parejas.
- **Consecuencia**: el cálculo se repite con cada movimiento del fantasma, así que puede dar un tirón. Y si un cambio futuro rompe la terminación, el test no falla: vuelve a agotar la memoria.
- **Arreglo**: que las aristas casi superpuestas se junten en pocas rondas, y un tope de rondas y de pasos del recorrido que deje la unión sin dibujar («overlap») o lance, en vez de seguir.
- **Test**: directo sobre `PlatformOutline.Around` (hoy no hay ninguno), rápido, que cuente rondas. Caso de 13 aristas y 318 rondas, tres contornos: (0,0) (-145,-736) (-3934,12) (-3644,1483) (145,736); (0,0) (-145,-736) (-2163,-338) (-1873,1134) (145,736); (0,0) (-143,-737) (-3162,-151) (-2876,1323) (143,737).

### m6 (menor): el cambio en uniones sin cabos no tiene criterio ni test propio
`JunctionBuilder.cs:236-240` y `SideBySideRoads.AreParallel`.
- **El cambio es correcto**: a caminos de nodos distintos desviados hasta 3 mm (en 2 m, 0,09°) les da la esquina que ya tenían los paralelos exactos. Antes se buscaba dónde se cruzan sus bordes, lejísimos, o se dejaba la esquina en el nodo. Con un solo nodo no cambia nada, e `IsPartition` sigue comprobando el resultado.
- **Falta**: solo lo prueba de paso el barrido con cabos, que además se salta los planos que no se dibujan con caminos largos: un rechazo nuevo no se vería. `Merge_AnyConvergingRoads_StillSayOverlap` empieza en 0,1°, justo por encima.
- La ficha se contradice: «Solo cambia algo cuando el corte de un cabo suelto no cabe» y la regla 3, que vale sin cabos.
- **Arreglo**: criterio y test sin cabos, a los dos lados del límite de 3 mm, abriéndose y cerrándose; sacar la regla 3 de ese «Entonces».

### m7 (menor): la unión fundida con los cuatro caminos sueltos no se prueba
`CurveNodeBesideACrossingTests.LooseEndSweep.cs:97`: `loose < 0b1111` deja fuera el caso de todos sueltos, y CA-H079b6-3 dice «cualquier reparto». Es el único sin ninguna tira en una unión de dos nodos. Por lectura funciona.
- **Arreglo**: `<=`.

## Cerrados

| Hallazgo | Cómo queda |
|---|---|
| M5 (medio) | Arreglado, `ce7c2fc5` (079b-6): la plataforma es el contorno de todas las bandas. Barrido de uno a cinco cabos. |
| m3 (menor) | Arreglado, `ce7c2fc5`: `WedgeMm` ya no existe; vale el margen de 20 mm, también en el arranque de la banda. |
| m4 (menor) | Arreglado, `496ef841`: 20° y 25° con 1,5 m; con un camino ancho el mínimo es 30°. |
| m5 (menor) | Arreglado, `ce7c2fc5`: `AloneOver` desaparece y la unión fundida con un solo camino se dibuja (CA-H079b6-3). |
| M3 (medio) | Arreglado, `9537e245`: el contorno rodea las puntas de los dos cabos. Es correcto apartarse del vértice común que proponía esta previa, porque las quitaba. El test mira la cobertura con las cuatro parejas de anchos. |
| M4 (medio) | Arreglado, `9537e245`, para uniones de un nodo: la tira empieza en el nodo y los cabos van en `Hidden`. Tests con uno y dos cabos, y el barrido con un solo camino. |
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
