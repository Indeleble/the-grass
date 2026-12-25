# Revisión previa: r691-079b (`main...sesion/r691-079b`, `cf0f1fb0`)

> **Fecha**: 2026-12-25 · **Sesión**: r803 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 2.ª, sobre los arreglos de la 1.ª (`b5a45966`) y el diff entero

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 1

Los cinco hallazgos de la 1.ª pasada están cerrados. Los tres de abajo son nuevos; salen de leer el código, no los he ejecutado.

## Hallazgos
1. **Medio. La identidad de la cadena funde dos cruces a través de nodos de curva** (`CompoundJunction.cs:162-167`; ficha 079b, líneas 22, 25, 42 y 65). La regla 1 da el mismo `SegmentId` a la cadena en las dos uniones cuando están cerca. `AreClose` funde dos uniones cercanas que comparten `SegmentId`, sin mirar si hay continuación.
   - Escenario: dos cruces de 1,5 m a 7 m, unidos por recta, arco y recta. La distancia de fusión es de 8 m (10 m con 4 m de ancho): `Merge` da una sola unión. La ficha deja esa fusión fuera de alcance, y CA-H079b-7 pide `overlap`. Si los dos cortes suman más que la cadena, los radios suman más que la distancia: se funden siempre y CA-7 no se puede cumplir.
   - Quitar la fusión no basta: `JoinFarEnd` (`BranchAxis.cs:95-101`) ignora en silencio una cadena sin sitio para los dos cortes, y saldrían dos uniones válidas que se pisan.
   - Arreglo, en esta rama: `AreClose` no funde por una rama con `Continuation`, y `Merge` da `overlap` a las dos uniones si la cadena que las une no deja camino entre los cortes. Marcarlo `[PREGUNTA: aplicada la recomendada]` en la 079b, porque ADR-0016 D4 funde por distancia. Decir también qué pasa si las dos uniones ya se funden por otro camino (`InnerSegments`).
   - Tests: cadena corta (`overlap`), cadena que cabe a menos de 8 m (dos uniones, misma tira) y la misma distancia en recta (se funden, como hoy).
2. **Menor. El camino que sigue a su vecino pierde su curva** (`SideBySideRoads.cs:106-111`, `:140-147`; `BranchAxis.cs:222-231`). A y B van pegados; B mide 20 m y acaba en otra unión; A sigue recto hasta 30 m y gira hacia el lado de B. `IsStraight` solo mira hasta el final de B y A no «continúa» (`Continues` falso): su borde salta en línea recta hasta el final de la cadena y la tira cubre la cuña de la curva. Es TD-442 (hoy, un corte en diagonal en rectas), agravada por la continuación, y contradice CA-H079b-11.
   - Arreglo que cierra la clase y paga TD-442: `ShareBorder` devuelve `false` (`overlap`) si uno de los dos pasa de largo la unión donde acaba el otro (`NextFollows`, `OwnFollows`). Sobran entonces `Follow` y `Border.Follows`.
   - Tests: `Merge_AbsorbedRoadToAnotherJunction_*` con 30.000 y la batería lenta de 600 casos esperan hoy la diagonal: pasan a esperar `overlap`. Añadir el caso con curva, a los dos lados. Es un cambio de comportamiento: commit `fix`, con su test antes.
3. **Menor. La ficha 079b-3 dice que no cambia ningún plano** (línea 49), y su punto 6 (línea 78) sí cambia algunos. Hoy la rama de un camino con quiebros acaba en el primer punto de su trazo (`AxisBranch.Of`), así que `JoinFarEnds` emparejaba también ramas del juego actual. Un plano con una unión compuesta de caminos pegados, uno de ellos con quiebros hasta otra unión, puede pasar de `overlap` a construible. El cambio es correcto; falta escribirlo en la ficha.

## Deuda
- **TD-213 y TD-247**: hecho lo que cabía. El resto, con TD-214, tiene historias `Lista` de 5 archivos en orden (geometria-compartida 027, 028 y 029), que cubren todo lo que nombran las tres deudas.
- **Pendiente (1): TD-442.** Esfuerzo S, en archivos que la rama ya toca, y su historia (caminos 005) está hecha sin cerrarla. Se paga con el hallazgo 2.
- **Apuntado, no cabe aquí**: TD-215, TD-242 y TD-246 (esfuerzo M), TD-244 (pide medir). Su tanda B30 no tiene ficha: la escribe la principal.

## Comprobado y conforme
- **Hallazgos 1 a 5 de la 1.ª**: el borde compartido no pasa de la recta inicial y la tira sigue la curva tras él; dentro de una recta los bordes van paralelos; hay tests de primer tramo en arco y de los dos sentidos; la 079b limita la cadena; el aviso del imán se descarta con motivo válido.
- **CA-H079b-11**: la geometría se prueba en la 079b-3 (288 casos en los dos órdenes) y queda como guarda en la 079b. Solo falla en el caso del hallazgo 2.
- **Determinismo**: nada recorre diccionarios, ramas y nodos ordenados por identificador, dobles solo en posiciones derivadas. `comprobar-premisas` sin hallazgos.
- **Simetría**: `WayOnLine` reparte igual los giros de los dos extremos, y las longitudes son las mismas en los dos sentidos.
- **Límites aceptados**: un corte a menos de unos 0,1 m de un quiebro suave no es del todo perpendicular (lo dice la ficha); un giro de menos de 0,09° tras una recta de 2 m cuenta como recta, con un desvío del borde de hasta el 0,15 % del largo, sin huecos.
- **Proceso**: `comprobar-historia` sin problemas (5 fichas), test antes que cada arreglo, fusión con `main` limpia. El verde es el que declara la ficha.

## Para la principal al integrar
Épicas: filas de la 079b-3 y de geometria-compartida 027 a 029, y título nuevo de la 079b. TD-533 y caminos 034 los absorbe la 079b.
