# Revisión previa: r691-079b (`main...sesion/r691-079b`, `de14d252`)

> **Fecha**: 2026-12-25 · **Sesión**: r803 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 4.ª, sobre los arreglos de la 3.ª y el diff entero

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Sale de leer el código, los tests y las fichas. No he ejecutado los tests: el verde es el que declara la ficha 079b-3 (12.079 rápidas, 32 lentas de `Geometry` y `Roads`, punto del día 1 sin cambios).

## Hallazgos de la 3.ª pasada, cerrados
1. **Dos cruces en recta sin sitio para los dos cortes** (medio). `JoinEnds` solo lo deja pasar si un extremo es una esquina, sin curva y sin otro camino pegado (`MayComeClose`, `CompoundJunction.cs`). Si no, `overlap` en las dos uniones. La sesión cerró además un caso que yo no había visto: la esquina con un camino pegado. Tests: `Merge_LineBetweenCrossingsShorterThanBothCuts_OverlapsInBoth` (6 casos, también en espejo y con los nodos al revés), `Merge_BendCloserThanBothCutsBesideAnotherRoad_OverlapsInBoth` y `NeverDisagree`, ahora con `Skew` de 35° a 145° y tramos desde 6 m.
2. **Cadena que vuelve a la misma unión** (medio, ficha 079b). La regla está escrita, con CA-H079b-13 a 16, y sus dos premisas de geometría tienen test.
3. **Fichas al día con `main`** (menor). Las 027, 029 y 079b recogen `JunctionOverlap`, la historia 030, la 068 y los archivos recontados.

## Deuda
- **TD-442: pagada en esta rama.** La principal la pasa a Cerrada en el registro al integrar.
- **TD-213 y TD-247: lo que queda no cabe y ya tiene historia.** Hecho aquí: `BranchAxis` y `SideBySideRoads` en su archivo, `Between` y `ShareBorder` partidos. La rama ya toca 5 archivos de producción. Falta:
  - 027: `FromRing` y `Prepare` con 5 parámetros, y `JunctionBuilder.cs` (438 líneas).
  - 028: `BranchAxis.cs` (421 líneas) y `CheckAngles` (TD-214).
  - 029: `CompoundJunction.cs` (435 líneas), `JunctionElevation.cs` (308) y el resto de TD-214.
  - Las tres son de geometria-compartida, están en `Lista`, van en ese orden y tocan 5 archivos como mucho. En el registro, las tres deudas pasan de «Espera» a `Lista` con su historia.
- **Apuntado, no cabe:** TD-215, TD-242 y TD-246 (esfuerzo M). TD-244 pide medir (historia 030). TD-533 la recoge la 079b (CA-H079b-4).

## Comprobado y conforme
- **CA-H079b-11:** el borde compartido no pasa de la recta inicial de ninguno de los dos caminos (`StraightLength`); si tendría que pasar, `overlap`. Lo cubren 288 casos, cada uno en los dos órdenes.
- **Determinismo:** nodos ordenados por identificador; el diccionario de `JoinFarEnds` solo se consulta; los dobles solo dan posiciones derivadas. `NeverDisagree` sortea antes de repartir en hilos, así que los hilos no cambian los casos.
- **Simetría:** `JoinEnds` mira el sitio desde los dos extremos, `MayComeClose` trata igual a los dos y el `overlap` marca las dos uniones, sin depender de cuál se recorre antes.
- **Alcance:** nadie usa todavía `Continuation` en `src/`. La ficha 079b-3 lista las tres clases de planos que cambian.
- **Filtros:** `comprobar-premisas` sin hallazgos en `Geometry`, `comprobar-historia` sin problemas (5 fichas), `validar-docs` sin errores. Test antes que el arreglo. Árbol limpio y fusión con `main` (`80223e9a`) sin conflictos.

## Para el usuario (no bloquea)
- `[PREGUNTA]` de la 079b-3: una esquina a 2,8 m de un cruce, sin curva, se construye aunque las plataformas se pisen 1,65 m. Es anterior a la rama y la protege un test de la 074. Opciones: aceptarlo, `overlap` o fundir la esquina con el cruce.
- La ficha 079b tiene cuatro reglas con la recomendada aplicada: identidad de la cadena, cadena que vuelve, sin fusión a través de una curva y seguir por dos nodos de curva seguidos.
