# Revisión previa: r691-079b (`main...sesion/r691-079b`, `b5a45966`)

> **Fecha**: 2026-12-25 · **Sesión**: r803 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 1.ª, 079b-3 y fichas 079b-3 y 079b

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 2

El eje continuado cumple CA-H079b3-1, 2, 3, 5 y 6 y no cambia ningún plano de hoy (nadie crea ramas continuadas). Los escenarios salen de leer el código; no los he ejecutado.

## Hallazgos
1. **Medio. Borde compartido por la prolongación de la recta** (`BranchAxis.cs:32`; `CompoundJunction.cs:26`, `:84-119`). En `CompoundJunction.Merge`, dos caminos paralelos que se tocan desde nodos distintos; A es recta de 2 m, arco que se aleja de B y recta; B es una recta más larga. `AreOnTop` da verdadero y `ShareBorder` traza el borde hasta `axis.Length` (cadena entera) sobre la prolongación: la tira de A cubre la cuña entre la curva y B. `IsPartition` no lo ve, porque no hay cruces. `RunsBeside` hereda el error en las cotas.
   - **CA-H079b-11 no es destino válido**: se prueba y se arregla hoy con `Merge`, sin la 079b.
   - Arreglo: `BranchAxis` da la longitud de su tramo recto inicial (primera recta y las siguientes alineadas con ella dentro de la tolerancia). `ShareBorder` devuelve `false` (`overlap`) si el borde pasa de ahí en cualquiera de los dos. No basta con que `IsStraight` sea falso si hay continuación: rechazaría caminos que solo giran lejos.
   - Tests: arco que se aleja, arco que se acerca, y curva más allá del borde compartido (igual que sin continuación). CA-11 queda como guarda en la 079b.
2. **Medio. CA-H079b3-4 no se cumple entre dos rectas** (`BranchAxis.cs:259`, `:295-315`). La excepción de `WayAt` solo cubre recta con arco. Entre dos rectas usa la media, y `EdgeAt` gira el borde a lo largo de toda la primera: un corte dentro de ella ya no es perpendicular y cambia la plataforma. Dos rectas con giro suave (hasta unos 3°) son nodo de curva (`IsGentleTurn`), así que la 079b lo usará: hasta unos 20 mm con 1,5 m de ancho y 52 mm con 4 m.
   - Arreglo que cierra la clase: dentro de una cuerda que es recta, `EdgeAt` usa la dirección de la recta; la media queda solo para el vértice. Quizá sobre entonces la excepción de `WayAt`.
   - Test: el de CA-4 como `Theory`, con recta y arco, y con dos rectas a 2-3°.
3. **Menor. Casos sin test** (`JunctionContinuedBranchTests.cs`): (a) primer tramo en arco con continuación (arco y recta, arco y arco en S); (b) sentido: la cadena recorrida desde sus dos extremos da los mismos vértices de borde. Por lectura es simétrico, pero ningún test lo protege.
4. **Medio (ficha 079b). Cadena sin límite ni identidad** (regla 1, línea 21). «Hasta el primer nodo que no lo sea» puede ser un camino curvo entero: `Merge` lo muestrea varias veces por nodo y `AreClear` compara todas las aristas entre sí, en cada fantasma. Además, `JoinFarEnds` empareja por `SegmentId`: si cada extremo nombra la cadena con su propio primer tramo, ninguna unión sabe dónde corta la otra.
   - Arreglo: la regla dice que solo se añaden tramos hasta que cabe el corte, y cómo se detecta que las dos uniones comparten cadena. Un criterio de coste (cadena larga, aristas acotadas) y ampliar CA-7 con bordes compartidos. El doc de `JunctionBranch.SegmentId` dice a qué tramo nombra en una rama continuada.
5. **Menor (ficha 079b). Aviso del imán sin destino** (línea 60, `MagnetAnnouncement.cs`): «necesita historia o deuda» no es un destino. Escribir la historia, dependiente de la 079b, y enlazarla.

## Deuda solucionable (TD-213 y TD-247)
Hecho y correcto: `BranchAxis` a su archivo y `Between` partido, sin cambio de comportamiento. De lo que quedó:
1. **Cabe en la rama**: mover `SideBySideRoads` a su archivo y partir `ShareBorder`. El hallazgo 1 ya toca `CompoundJunction.cs`; suman 5 archivos de producción. Commit `refactor` aparte. Hay que reclamar los dos (hoy libres).
2. **No cabe, necesita historia `Lista` ahora** (la tanda B29 del triaje no tiene ficha): `JunctionOverlap` a su archivo, los 5 parámetros de `FromRing` y `Prepare`, `CheckAngles` sin muestrear arcos (TD-214) y los archivos de más de 300 líneas (`BranchAxis.cs` nace con 382; `JunctionBuilder.cs` 438, `CompoundJunction.cs`, `JunctionElevation.cs`). Propuesta: geometria-compartida 027, partida si pasa de 5 archivos.

Apuntado, no solucionable aquí: TD-215 (esfuerzo M, tanda B30) y TD-244 (pide medir; el hallazgo 4 evita agravarla).

## Comprobado y conforme
- **Determinismo**: ramas ordenadas por `SegmentId` único, sin recorrer diccionarios; dobles solo en posiciones derivadas, con `DetMath` y `GeoRound`. `comprobar-premisas` sin hallazgos.
- **Simetría**: `ArcSampling` calcula desde el extremo menor; longitudes enteras por cuerda; `WayAt` y `Offset` dan lo mismo en los dos sentidos.
- **Proceso**: `comprobar-historia` sin problemas (2 fichas), test antes que código, exención retirada sin restos en `src` ni `tests`, `git merge-tree` con `main` limpio. El verde es el que declara la ficha.

## Para la principal al integrar
Épica: fila de la 079b-3 y título de la 079b. TD-533 y caminos 034 citan `CurveNodeContact.cs`, que ya no existirá: los absorbe la 079b. `RoadPlanJunctions.cs` lo reclama hoy r797, no r758 (línea 4 de la ficha 079b).
