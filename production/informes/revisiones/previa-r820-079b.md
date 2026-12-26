# Revisión previa de r820-079b (herramientas 079b, 079b-4, 079b-6)

> **Fecha**: 2026-12-26 (séptima ronda; primera, 2026-12-25) · **Revisor**: r827-previa-r820 (solo lectura) · **Revisado hasta**: `244ce6bd` (esta ronda, `dc358d89`..`244ce6bd`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

**El código está bien: M8 y m8, cerrados.** Los dos hallazgos que quedan son menores y se arreglan solo en la ficha.

## Qué se ha comprobado en esta ronda
- **Sin `dotnet`** (dos sesiones compilando): de build, formato, pruebas y punto del día 1 valen las evidencias de la ficha (12.280 rápidas, 55 lentas de `Geometry` y `Roads`, `85950f9b58720786`).
- `comprobar-historia.ps1`: 5 historias, sin problemas. `comprobar-premisas.ps1`: sin hallazgos. Árbol de la rama limpio; test antes que implementación.
- **Archivos**: 6 de producción en la 079b-6, los que dice la ficha. En el límite, no lo pasa.
- **Modelo en Python** de `LooseEnds` y `PlatformOutline` tal como están en `2599c0f8` (decisiones en enteros; caminos rectos). No sustituye a los tests: busca donde ellos no miran.

## ¿Termina siempre `PlatformOutline`? Sí, y con memoria acotada
- El archivo **no ha cambiado** desde la quinta ronda y su garantía no depende de la entrada.
- **Corte**: una sola vez por arista, sin rondas. Con E aristas, como mucho E² + 2E puntos de corte.
- **Recorrido**: como mucho 2 pasos por trozo; si un cambio futuro lo rompe, lanza `InvalidOperationException` en vez de agotar la memoria.
- **Con las entradas nuevas** (cada pareja de nodos añade hasta dos esquinas más): 11.086 planos al azar, ninguno sin cerrar. Máximo, 234 trozos y el 35 % del tope de pasos.
- El bucle de `LooseEnds.Prepare` también termina: cada vuelta absorbe al menos un cabo o sale.

## Uniones sin cabos: correcto
- **Planos al azar fuera del barrido de los tests** (11.086): tres nodos, dos ramales por nodo, cabos con caminos anchos, calle doblada hasta 60° con anchos distintos, anchos de 1,5 a 4 m de 5 en 5 cm y distancias al milímetro. Con caminos que no se tocan, ninguno deja suelo sin cubrir, saca plataforma de más, entra en una tira ni queda sin dibujar.
- **Caminos que se tocan más allá de la unión** (2.488 de esos planos): la plataforma entra en una tira o el corte no cabe, y el código responde `overlap`, que es lo que debe pasar. El rechazo lo hace `JunctionOverlap.IsPartition`, que no ha cambiado y no está en el modelo.
- **Giro grado a grado** (10.285 planos, distancias cada 5 cm y cualquier ángulo entero): ningún salto de más de 0,15 m².
- **Casi paralelos desde nodos distintos**: hasta 3 mm van como paralelos; pasado ese límite, cada uno conserva su esquina con la calle, así que la forma ya no depende de la del otro.
- Los tres planos de M8 salen sin lengüeta.

## Hallazgos abiertos

### m9 (menor, deuda solucionable): dos criterios de la ficha dicen más de lo que prueba su test
`historia-079b-6-la-plataforma-es-el-contorno-de-todos-los-cabos.md`, «Criterios de aceptación».
- **CA-H079b6-7** dice «±1 mm»; `CompoundJunctionTests.cs` admite ahora ±2 mm.
- **CA-H079b6-9** dice que el salto se mira «en cada plano»; `FusedJunctionCoverTests.Opens` lo salta cuando los dos caminos van al mismo lado y se cierran.
- **Arreglo**: escribir ±2 mm y la excepción, con su motivo. El código no cambia.

### m10 (menor, deuda solucionable): el tamaño de `LooseEnds.cs` queda sin destino
- Pasa de 257 a 357 líneas en esta ronda. La ficha lo reconoce y no lo parte porque sería el séptimo archivo, pero no dice quién lo recoge; `JunctionBuilder.cs` sí lo tiene (TD-213 y TD-247).
- **Arreglo**: nombrar en la ficha la historia que lo parte. Encaja en geometria-compartida 027 o 029: las esquinas (`CornersOf`, `PastTheRoadBetween`, `CornersWith`, `RoadBetween`, `Stretched`, `WithLessRounding`) son un bloque aparte.

## Cerrados

| Hallazgo | Cómo queda |
|---|---|
| M8 (medio) | Arreglado, `2599c0f8`: cada camino tiene su esquina con la calle y desaparece la proyección que dejaba la lengüeta. Test antes (`6423abce`), con los tres planos y el barrido hasta la distancia de fusión. |
| m8 (menor) | Arreglado, `2599c0f8`: los comentarios de `Covered` y `CoveredBy` ya son ciertos. |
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
- Capturas del cruce a 35°, del cabo tras borrar el arco y de tres cabos vecinos y de dos caminos paralelos a 3 m (sus esquinas pasan de rectas a redondeadas): las mira el usuario; las fichas dicen qué mirar.
- `[PREGUNTA]` de la 079b-4 (borrar permitido y cabo dibujado) y de la 079b-5: las confirma el usuario.
- Tamaño de `RoadPlanJunctions.cs` y `RoadPlanEvaluator.cs` (TD-497): historia 090, que espera a esta y a la 079.
- Coste del contorno: lo mide la 076 (presupuesto del fantasma), que espera a la 079.
- **TD-242** (tramo interior curvo o quebrado sin cubrir): su disparador, «el evaluador de caminos», ya existe; la principal debería darle historia.
- TD-533: la principal la cierra al integrar (CA-4 en verde); cita `CurveNodeContact.cs`, que ya no existe.
