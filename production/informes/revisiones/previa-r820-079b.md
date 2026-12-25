# Revisión previa de r820-079b (herramientas 079b, 079b-4)

> **Fecha**: 2026-12-26 (segunda ronda; la primera, 2026-12-25) · **Revisor**: r827-previa-r820 (solo lectura) · **Diff de esta ronda**: `f0f2b4ac`..`533accd7`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1

## Qué se ha comprobado en esta ronda
- Leído el diff completo de la ronda. **Sin `dotnet`** (dos sesiones compilando): de build, formato, pruebas y punto del día 1 valen las evidencias de las fichas (12.251 rápidas y 32 lentas en verde, `85950f9b58720786`).
- `comprobar-historia.ps1 -Rama sesion/r820-079b`: 4 historias, sin problemas. En el historial, cada test va antes que su arreglo.
- Los dos hallazgos nuevos salen de leer el código y de un cálculo de la geometría. No se han ejecutado: el test que los cierre tiene que verse fallar antes.

## Hallazgos abiertos

### M3 (medio): falta un trozo de plataforma entre dos cabos vecinos cortos (deuda solucionable)
`src/Simulation/Geometry/LooseEnds.cs:85-108` (`EndsOf`). Es el «Límite conocido» de la 079b-4. **No se acepta**: se puede arreglar en ese mismo archivo.
- **Causa**: cuando los dos cabos pasan de su longitud, solo se corta el primero, en el borde del segundo. El contorno baja por ese borde hasta el final del segundo cabo y deja fuera la punta del primero que sobresale por delante.
- **Tamaño**: con 1,5 m es pequeño (0,02 m² a 25° con cabos de 2 m). Con 4 m no lo es:

| Cabos de 4 m | 25° | 35° | 45° | 60° | 75° |
|---|---|---|---|---|---|
| 2 y 2 m | 0,57 m² | 0,66 m² | 0,69 m² | 0,62 m² | 0,40 m² |
| 3 y 3 m | 0,42 m² | 0,39 m² | 0,29 m² | 0,06 m² | – |

- **Cuándo se llega**: no he encontrado un camino desde el juego de hoy con dos cabos del mismo ancho, porque el segundo nodo se mueve al eje. Con la 079 sí: CA-1b permite los dos nodos junto a X, y basta borrar lo que sigue a cada uno.
- **Arreglo**: si las líneas de los dos finales se cortan dentro de ambos, ese punto es el vértice común: final izquierdo del primero, final derecho del segundo, y la esquina llega a las dos longitudes. En los demás casos, como ahora.
- **Test**: `TwoLooseEndsSideBySide_AreDrawn` solo mira que haya piezas. Tiene que comprobar también la cobertura de los dos cabos, como `AssertCovers`. Después se quita el «Límite conocido» de la ficha.

### M4 (medio): un cabo cubierto del todo en una unión de dos ramas deja la unión sin dibujar
`src/Simulation/Geometry/LooseEnds.cs:17` y `:39` (`while (ring.Length > 1)`).
- **Escenario**: en X quedan solo un camino de 4 m y un cabo de 1,5 m a 35°, con N a 2 m. El final del cabo queda entero dentro del camino ancho (su punto más lejano está a 1,76 m del eje; el borde, a 2 m). El cabo se oculta, el anillo se queda con una rama y `Prepare` devuelve `overlap` sin `Draft`: el defecto de S2 otra vez. Igual de 30° a 45°, y con varios cabos ocultos junto a un solo camino.
- **Cuándo se llega**: por la vía normal, con la 079 y la 079b-5: se cruza un camino de 4 m, y se borran lo que sigue a N y los otros tramos de X. Hoy la distancia mínima al eje lo tapa.
- **Contradice** la regla 2 de la 079b-4 («si queda dentro del todo, no añade borde») y CA-H079b4-1 («deja todas las uniones con plataforma»). Los tests no lo ven: `AnyLooseEnd_IsPartOfThePlatform` tiene siempre tres o cuatro ramas y `DeletingAnySection_*` usa un solo ancho por plano.
- **Arreglo**: si solo queda una rama, su tira empieza en el nodo y no hay plataforma, con los cabos ocultos en `Hidden`. Tests: el barrido de `AnyLooseEnd_*` con dos ramas (camino y cabo) y las cuatro parejas de anchos.

Los dos caben en la 079b-4: solo tocan `LooseEnds.cs` y, si hace falta, `JunctionBuilder.cs`, que ya están en ella.

## Cerrados en esta ronda

| Hallazgo | Cómo queda |
|---|---|
| S1 (serio) | Arreglado, `d6541e72`. El motivo de la unión vecina llega a los tramos del plano que acaban en los nodos que alcanza su rama (`NodesReachedBy`). Tests de los escenarios A y B, y guarda con sitio (CA-17). |
| S2 (serio) | Arreglado en la 079b-4 para uno o más cabos con al menos dos ramas a la vista; borrar sigue permitido, con su `[PREGUNTA]`. Mover nodos tiene test de guarda. Lo que falta es M3 y M4. |
| M1 (medio) | Destino escrito: 079b-5, `Lista`, un archivo, antes de la 079 o a la vez; la 079 depende de ella. |
| M2 (medio) | Arreglado, `fbede3b3`, con CA-5b. La guarda de vértices usa ahora un cruce de rectas y se fijó antes del arreglo. |
| m1 (menor) | Destino escrito: CA-H079-7d quita los cuatro `Skip` y nombra sus planos. |
| m2 (menor) | Descartado con motivo: no se reproduce en 112 planos rotados y al revés; queda como guarda en CA-10. |

## Criterios abiertos
CA-1, CA-1b y CA-3 (a 2 y 2,6 m) pueden quedar abiertos: los cierran CA-H079-7d y la 079b-5.

## Queda apuntado (no se puede resolver ahora)
- Capturas del cruce a 35° y del cabo tras borrar el arco: las mira el usuario; las fichas dicen qué mirar.
- `[PREGUNTA]` de la 079b-4 (borrar permitido y cabo dibujado) y de la 079b-5: las confirma el usuario.
- Tamaño de `RoadPlanJunctions.cs` y `RoadPlanEvaluator.cs` (TD-497): historia 090, que espera a esta y a la 079.
- TD-533: la principal la cierra al integrar (CA-4 en verde); cita `CurveNodeContact.cs`, que ya no existe.
