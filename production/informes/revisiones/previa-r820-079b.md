# Revisión previa de r820-079b (herramientas 079b, 079b-4, 079b-6)

> **Fecha**: 2026-12-26 (sexta ronda; primera, 2026-12-25) · **Revisor**: r827-previa-r820 (solo lectura) · **Revisado hasta**: `dc358d89` (esta ronda, `e2147bd1`..`dc358d89`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

## Qué se ha comprobado en esta ronda
- **Sin `dotnet`** (dos sesiones compilando): de build, formato, pruebas y punto del día 1 valen las evidencias de la ficha (12.280 rápidas, 42 lentas de `Geometry` y `Roads`, `85950f9b58720786`).
- `comprobar-historia.ps1`: 5 historias, sin problemas. `comprobar-premisas.ps1` sobre `Geometry` y `Roads`: sin hallazgos.
- **Archivos**: 6 de producción en la 079b-6, los que dice la ficha. En el límite, no lo pasa.

## ¿Termina siempre `PlatformOutline`? Sí, y con memoria acotada
- El archivo **no ha cambiado** desde la quinta ronda y su garantía no depende de la entrada: vale también ahora que pasan por él todas las uniones fundidas.
- **Corte**: una sola vez por arista, sin rondas. Con E aristas, como mucho E² + 2E puntos de corte.
- **Recorrido**: como mucho 2 pasos por trozo; si un cambio futuro lo rompe, lanza `InvalidOperationException` en vez de agotar la memoria.
- **Prueba** (quinta ronda, en Python con enteros exactos): 18.354 juegos, ninguno sin cerrar, 121 trozos como máximo.
- El bucle de `LooseEnds.Prepare` también termina: cada vuelta absorbe al menos un cabo o sale.
- **Coste sin medir**: antes el contorno solo lo pagaban las uniones con cabos; ahora, toda unión fundida del fantasma. Lo tiene que medir la 076 (presupuesto del fantasma), que espera a la 079.

## Hallazgos abiertos

### M8 (medio, deuda solucionable): la plataforma puede sacar una lengüeta por el otro lado de la calle
`src/Simulation/Geometry/LooseEnds.cs:218-233` (`KeptOffTheFarSide`), de `c819ffef`.
- **Causa**: los puntos del arco que caen detrás de la calle se llevan a la línea entre los nodos solo si están entre los dos. Los que pasan de un nodo (`along <= 0 || along >= whole`) se dejan donde están, y el contorno los toma como plataforma.
- **Escenario**: dos T de 1,5 m a 4 m, caminos a 116° (este) y 134° (oeste): sale un pico de 0,25 m² hasta 1,4 m más allá del borde sur, donde no hay camino. A 132° y a 136° no está: al girar el ratón 2° aparece y desaparece. A 7,5 m, 106°/140°: 0,69 m² y 3,2 m. Con calle de 4 m a 9,5 m, 100°/140°: 0,5 m² y 2,8 m.
- **Frecuencia**: con todo a 1,5 m, 246 de 29.820 planos (cada 2° y 0,5 m, de 2 a 7,5 m).
- **Por qué no lo ven los tests**: `LeftOut` mira si falta calle y `GroundNearTheRoad` solo el lado de los caminos; nada mira si sobra plataforma. El barrido llega a 6 m, pero los nodos se funden hasta casi 8 m (1,5 m de ancho) y 10 m (4 m). El giro grado a grado no pasa por estos planos: CA-H079b6-9 («la superficie no salta») no se cumple en todos.
- **Alcance de la medida**: modelo en Python de `WhereEdgesMeet`, `WithFillet`, `Arc` y `SectorOf` con los valores de `data/`; no se ha ejecutado en C#.
- **Arreglo**: en el extremo del arco con alcance negativo, llevar al nodo también los puntos que lo pasan. No en el otro extremo: si el camino sale hacia ese lado, su esquina está ahí con razón.
- **Test**: los tres planos de arriba, comprobando que no hay plataforma fuera de las bandas al otro lado de la calle; esa comprobación también en el barrido, hasta la distancia de fusión; y el giro grado a grado a 4 m desde 116°.

### m8 (menor, deuda solucionable): comentarios que ya no son ciertos
- `JunctionBuilder.cs:491`: `Covered` dice que es null en una unión sin cabos; ahora toda unión fundida lo lleva, con cabos o sin ellos.
- `LooseEnds.cs:91`: `CoveredBy` dice «because of the loose roads», y se usa también sin cabos.

## Uniones sin cabos: lo demás es correcto
- Caminos casi paralelos desde nodos distintos: hasta 3 mm siguen con la esquina de los paralelos (`Between`, regla 3), con test a los dos lados del límite. Pasado el límite, la calle la cubre `BetweenNodes`, sin depender de la esquina.
- El corte junto a un borde vecino que gira (`6bd41aac`, `IsBeside`) solo puede alargar el corte. Correcto.
- Quitar `ClearOfTheRoadBetween` y dejar `PrepareWithAStripEach` para un solo nodo es correcto: en un nodo no hay caminos superpuestos.
- **TD-242** (tramo interior curvo o quebrado sin cubrir) sigue abierta. Su disparador, «el evaluador de caminos», ya existe: la principal debería darle historia.

## Cerrados

| Hallazgo | Cómo queda |
|---|---|
| M7 (medio) | Arreglado, `c819ffef`: toda unión fundida usa el contorno común, que incluye la calle entre nodos. Test antes (`577bed05`), por superficie y con los planos de la quinta ronda. |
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
