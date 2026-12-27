# Revisión previa: sesion/r1024-geo025 (historia geometria-compartida 025, curvas imposibles y límites negativos)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1025-previa-r1024 (solo lectura, Opus) · **Diff**: `main...sesion/r1024-geo025` hasta `b3b73d246`

Veredicto: APROBADA
Hallazgos abiertos: 0

**Repaso corto de la principal** (2026-12-27, `ce714a4b0` y `9c8c9397a`): test del borde exacto (6 250 / 6 249 mm) y texto de `MaxReachMm`; CurveModes 64/64 según la sesión.
Deuda solucionable pendiente: 0

El código hace lo que pide la historia y no se ha visto ningún resultado erróneo con límites reales. Quedan dos menores, de un test y un comentario: caben en la vía corta.

## Hallazgos
1. **[MENOR] Ningún test fija el borde exacto del alcance.** `CurveModesTests.cs:264-280`.
   - La ficha decide que «el alcance exacto vale», pero los casos (15 811 y 15 812 mm) rodean una distancia irracional (15 811,39 mm). Cambiar `>` por `>=` en `CurveModes.cs:149` no haría fallar ninguno.
   - Arreglo: un caso con distancia entera. Desde (0,0) hacia +X hasta (−2 100, 7 200) la partición cae en (3 750, 5 000), a 6 250 mm justos (calculado aparte con la misma aritmética entera; radio de 3 906 mm, no se abre). Con 6 250 da 2 partes; con 6 249, ninguna.
2. **[MENOR] El alcance se mide antes de abrir el arco al radio mínimo, y el contrato no lo dice.** `CurveModes.cs:8-11` y `:137`.
   - El comentario y CA-H025-1 hablan de la distancia al punto por el que se parte la curva, pero `Chain` puede abrir los arcos después y alejar ese punto. Ejemplo: final (−100, −100) mm, radio mínimo 3 000 y alcance 1 000: la partición pedida está a 185 mm y se acepta; la devuelta queda a unos 5,5 m (calculado a mano, sin confirmar ejecutando).
   - Con el tamaño del mapa como alcance no se da: solo se abren arcos de menos de 50 m de radio (máximo de `types.schema.json:23`). Por eso basta decir en `<param name="MaxReachMm">` que se mide sobre la curva pedida, antes de abrirla.

## Lo que se pidió mirar
- **Sin alcance declarado no cambia nada**: `IsBeyondReach` sale antes de calcular y `TwoArcs` recibe el mismo punto medio que antes. La única llamada de `src/` que construye `CurveLimits` (`RoadPlan.cs:83`) no lo declara.
- **Desbordamientos del alcance**: ninguno. Con `int.MaxValue`, `reach` queda bajo 2^41 y su cuadrado bajo 2^82, en `UInt128`. El punto medio ya ha pasado `IsOnGrid`, así que cabe en `long` (menos de 2^43) y su cuadrado también cabe.
- **Tolerancia y radio grandes**: `Coincide`, `IsAlmostOnLine`, `AreAlmostEqual` e `IsTighterThan` caben en 128 o 256 bits hasta `int.MaxValue`.
- **Negativos**: se rechazan en el constructor y en `with`, en los tres campos. `default(CurveLimits)` vale cero, que es válido. Ya no llega ningún negativo a las conversiones a `UInt128` desde `CurveLimits`.
- **Alcance cero**: rechaza toda curva de más de media vuelta. Coherente con la definición.
- **`ThreePoints` no usa el alcance**: correcto. Parte por el incentro, dentro del triángulo de los tres puntos.

## Observación (no cuenta como hallazgo)
- Con radio mínimo exactamente `int.MaxValue`, `minRadiusMm + GridMarginMm` da la vuelta (`ArcFromTangent.cs:155`). Es anterior a la rama, en un archivo que no toca, y no se alcanza: el esquema limita el radio a 50 m. Además, `OnGrid` vuelve a comprobar el resultado con el radio sin sumar, así que no saldría un arco demasiado cerrado.

## Filtro y proceso
- `comprobar-premisas.ps1` (Geometry), `comprobar-historia.ps1 -Rama` y `git diff --check`: sin hallazgos.
- Test antes que implementación (`c0e971692`, `8e8b7f094`), con fallo inicial por aserción. Un archivo de producción, árbol limpio.
- Sin compilar ni pasar tests, por encargo: las cifras de pruebas son las de la ficha.
- Criterios: CA-H025-1, 2 y 3 tienen test que falla sin el cambio, salvo el 2, que fija lo de antes.

## Deuda y destino
- `comprobar-deuda.ps1 -Rama`: EXACTAS, TD-160 y TD-164, que esta historia paga; la principal las cierra al integrar. TD-161 está por carpeta: la ficha explica por qué no se sostiene y la principal decide si la cierra. TD-162 y TD-163 no saltan, porque no se toca `ArcFromTangent.cs`.
- Que alguien declare el alcance ya tiene destino: CA-H048-5 de herramientas 048 lo pide. La autorrevisión propone añadirlo a la 051; no hace falta.
- Que una curva aceptada pueda salirse del mapa (hasta 1,41 veces el alcance, cifra comprobada) depende de los límites del mapa. Ni la 051 ni la 048 lo piden: conviene que la principal añada el criterio a la 048.
