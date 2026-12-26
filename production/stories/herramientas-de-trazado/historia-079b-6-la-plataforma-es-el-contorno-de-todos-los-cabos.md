# Historia 079b-6: La plataforma es el contorno de todos los cabos sueltos juntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
> **Rama**: sesion/r820-079b
> **Capa**: Base (geometría)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: hallazgos M5, m3, m4 y m5 de `production/informes/revisiones/previa-r820-079b.md` (tercera ronda, rama `sesion/r827-previa-r820`). La 079b-4 resolvía los cabos de dos en dos: con tres faltaba la punta del central, y quedaba una cuña de hasta 6 cm.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11. **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D4 y D8. No cambia: una plataforma por unión; el tramo cubierto no tiene tira.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Regla
Solo cambia algo cuando el corte de un cabo suelto no cabe en él. Entonces:
1. La plataforma es el contorno común de las bandas de los cabos que se quedan sin tira, el arranque de los caminos que siguen, las esquinas que caben entre ellos y la calle entre nodos de una unión fundida.
2. Cada tira empieza pasado todo lo que la plataforma ocupa en su camino.
3. Dos caminos de nodos distintos que solo dejan de ser paralelos por el redondeo de sus extremos se tratan como paralelos.

## Criterios de aceptación
Tests en `CurveNodeBesideACrossingTests` (`.LooseEndSweep.cs` y `.LooseEnds.cs`). Cada barrido toma las combinaciones que las reglas admiten con caminos largos y exige que con cabos se dibujen y cubran lo mismo, salvo 20 mm en los bordes de cada banda.
- [x] CA-H079b6-1 (M5): de uno a cinco cabos vecinos, de 20° a 90°, con las parejas de anchos de 1,5 y 4 m, de 2 a 4 m de largo, y con cero a tres caminos más. — `AnyNumberOfLooseEnds_ArePartOfThePlatform`
- [x] CA-H079b6-2: cabos y caminos alternados, cinco en total, con anchos distintos. — `LooseEndsAmongRoads_ArePartOfThePlatform`
- [x] CA-H079b6-3 (m5): unión fundida de dos nodos, con cualquier reparto de cabos entre sus cuatro caminos. — `LooseEndsOfAFusedJunction_ArePartOfThePlatform`
- [x] CA-H079b6-4 (m3): el margen `WedgeMm` (70 mm) desaparece; vale el de 20 mm para todos. — `AssertStubsAreCovered`
- [x] CA-H079b6-5 (m4): el barrido de dos cabos incluye 20° y 25° con 1,5 m. — `TwoLooseEndsSideBySide_ArePartOfThePlatform`

## Archivos (6)
En `src/Simulation/Geometry`: `PlatformOutline.cs` (nuevo), `LooseEnds.cs`, `JunctionBuilder.cs`, `SideBySideRoads.cs`, `BranchAxis.cs` y `CompoundJunction.cs`.

## Dependencias
Depende de la 079b-4, en esta misma rama.

## Qué cambia en el hash, la huella y el soak
Solo las piezas de uniones con un cabo corto y las de caminos casi paralelos que salen de nodos distintos (regla 3). El guardado no cambia.

## Evidencias
**Fallo inicial**: la primera sesión se cortó y no dejó anotado el fallo previo a implementar. Con la implementación a medias, tres causas vistas fallar por aserción:
- `LooseEndsAmongRoads`: `9 of 405 … not drawn`. La esquina y el corte, a 1 mm por redondeo.
- `LooseEndsOfAFusedJunction`: `137 of 2450 … 80° left out 200 mm along, 730 mm beside` y `not drawn`. Caminos casi paralelos, cortes nivelados más allá del cabo y arranque de un camino sobre la tira de otro.
- `AnyNumberOfLooseEnds`: `System.OutOfMemoryException` en `PlatformOutline.OuterWalk`. El recorrido no acababa si quedaban aristas superpuestas; es lo que agotó la memoria. Ahora se corta hasta que no queda ninguna, y cada corte deja trozos más cortos, así que termina.

El margen de 20 mm se aplicó también al arranque de la banda (antes se miraba el punto justo en la línea del nodo).
**Verde final**: `Roads` y `Geometry` con sus lentas: 1.970 pasan, 5 omitidos. Rápidas de `TheGrass.sln`: 12.256 pasan (9.768 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidos. Build sin warnings, formato limpio, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

**Captura:** pendiente; la sesión no tiene ventana. Qué mirar: tres cabos cortos vecinos en un cruce, con la punta del central dibujada.

## Revisión de código
Autorrevisión (2026-12-26); falta el repaso del revisor independiente. Todo se decide en enteros (`Predicates`, `Exact`) y el diccionario de `OuterWalk` solo se consulta, no se recorre. `JunctionOverlap.IsPartition` sigue comprobando el resultado.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
