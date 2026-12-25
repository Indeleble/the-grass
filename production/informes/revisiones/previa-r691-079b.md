# Revisión previa: r691-079b (`main...sesion/r691-079b`, `16278334`)

> **Fecha**: 2026-12-25 · **Sesión**: r803 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 3.ª, sobre los arreglos de la 2.ª y el diff entero

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 1

De los tres hallazgos de la 2.ª pasada, dos están cerrados (fusión a través de una curva y planos que cambian) y el de TD-442, a medias (hallazgo 1). Los de abajo salen de leer el código y calcular a mano; no los he ejecutado.

## Hallazgos
1. **Medio. Dos cruces unidos por una recta sin sitio para los dos cortes siguen saliendo sin `overlap`, y TD-442 queda abierta ahí** (`CompoundJunction.cs:247-252`). El comentario dice que dos cruces ya se habrían fundido. No vale para una unión compuesta: `LevelCuts` alarga el corte de sus caminos pegados más allá de lo que mide `CoreRadius`.
   - Escenario, con los valores de `data/`: la escalera de `CompoundJunctionTests.Ladder` con 4 m de ancho, nodos a 5 m, `Skew` 45°, tramo de 17 m y vecino de 30 m. Los núcleos suman 16,2 m, así que la unión lejana no se funde. Los cortes miden 11,4 y 7,8 m: las plataformas se pisan 2,2 m. Como `JoinEnds` no empareja los extremos, `OnePassesTheFarJunction` tampoco ve que el vecino atraviesa la otra unión.
   - Alcance: en un plano, `RoadPlanEvaluator.Overlaps` rechaza hoy esos dos caminos porque se tocan sin nodo común. El jugador no lo ve, pero la geometría afirma algo falso y la ficha da TD-442 por pagada.
   - Arreglo: sin sitio, `JoinEnds` solo lo deja pasar si uno de los extremos es una esquina (anillo de 2 ramas), el caso de la 074 que ya está en `[PREGUNTA]`. Corregir el comentario.
   - Tests: ese escenario, con el vecino largo y con el corto, y ampliar `NeverDisagree`: hoy solo prueba `Skew` de 75° a 105° y tramos desde 14 m, y no llega a esta zona.
2. **Medio. La regla 1 de la 079b no dice qué pasa si la cadena vuelve a la misma unión** (ficha 079b, «Rama continuada», «Identidad» y «Sin fusión»). Tal como está escrita, la distancia al otro extremo es 0 o casi, y toca dar la cadena entera con un solo nombre en los dos lados.
   - Mismo nodo (un camino en anillo con las esquinas redondeadas que empieza y acaba en un cruce): dos ramas con el mismo `SegmentId`, y `AxesOf` lanza `ArgumentException` (`JunctionBuilder.cs:183`) al evaluar el plano.
   - Dos T ya fundidas y una vuelta de 100 m entre ellas: `HasInnerRoadThatGoesOn` da `overlap` a un plano que hoy es construible, en contra de CA-H079b-9.
   - Mismo choque con el caso del camino paralelo, si solo un extremo lleva la cadena entera y su nombre coincide con el del otro.
   - Arreglo, solo en la ficha: medir la distancia por la cadena, no en línea recta. Si los dos extremos están en la misma unión, cada rama lleva solo los tramos que pide su corte y el nombre de su primer tramo; si no caben los dos cortes, `overlap`, nunca una excepción. El nombre común, solo entre dos uniones distintas y si las dos llevan la cadena entera. Añadir un criterio por caso: anillo largo, anillo corto y vuelta larga entre dos T fundidas.
3. **Menor. Las fichas no cuentan con el `main` de ahora.** Tras `git merge main` (sin conflictos):
   - geometria-compartida 027: `JunctionOverlap` ya está en su archivo (`9e74310d`). Sobran CA-G027-1 y ese archivo de la lista, y cambia el origen.
   - geometria-compartida 029: TD-244 ya no es de la tanda B30, sino de la historia 030, que depende de la 028 y la 029.
   - 079b: la 068 ya está integrada, así que sobra la espera por r797. Recontar archivos y líneas: `RoadPlanPieces.cs` se ha partido en `StripRings.cs` y `StripParts.cs`.

## Deuda
- **Pendiente (1): TD-442**, por el hallazgo 1. Esfuerzo S y en un archivo que la rama ya toca.
- **TD-213 y TD-247 no caben aquí:** la rama ya toca 5 archivos y lo que falta pide 5 por historia. Tienen destino, con TD-214, en geometria-compartida 027, 028 y 029 (`Lista`, en orden).
- **Apuntado, no cabe**: TD-215, TD-242 y TD-246 (esfuerzo M); las tres siguen en «Espera» en el registro. TD-244 pide medir (historia 030).

## Comprobado y conforme
- **CA-H079b-11**: la cubren los 288 casos de la 079b-3 en los dos órdenes; el borde nunca pasa de la recta inicial.
- **Determinismo**: nodos y ramas ordenados por identificador, el diccionario solo se consulta, dobles solo en posiciones derivadas. `comprobar-premisas` sin hallazgos en `Geometry`.
- **Simetría**: `JoinEnds` comprueba el sitio desde los dos extremos y marca las dos uniones; `WayOnLine` reparte igual los giros de ambos lados; tests en los dos sentidos y en espejo.
- **Proceso**: `comprobar-historia` sin problemas (5 fichas), test antes que el arreglo. El verde es el que declara la ficha. La `[PREGUNTA]` de la esquina junto a un cruce es anterior a la rama y la decide el usuario.
