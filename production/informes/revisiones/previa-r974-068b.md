# Revisión previa: `sesion/r974-068b` (historias 068b y 068b-2)

Revisor: r979, solo lectura, 2026-12-27. Diff `main...sesion/r974-068b`, punta `b41879dc0`. Sin compilar ni pasar tests: los hallazgos 1 y 2 salen de leer el código y calcular a mano, y cada uno pide un test que lo confirme. Build, baterías y hash son los que declaran las fichas. Pasados sin modelo: `comprobar-historia.ps1` (2 historias, sin problemas) y `comprobar-deuda.ps1` (solo TD-171 es EXACTA, y trata del trazo libre). `comprobar-premisas.ps1` no se ha pasado.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 1 (el `overlap` con clics a menos de 2 m: misma causa que el hallazgo D1, abajo)

## Repaso de la 068d (r985, 2026-12-27)
Solo lectura, `ec7a4230b..23b035333` (2 archivos de producción). Sin compilar: los verdes y el hash son los que declara la ficha. D1 y D3 salen de rehacer en Python el redondeo de los arcos y el ángulo en el nodo; D2, de leer el código. Los tres piden un test que lo confirme antes del arreglo.

**El caso de la ficha está bien arreglado.** La causa es la descrita y el criterio es el que ya usaba `RoadPlanLimits`. Pero solo cubre el nodo entre una recta y un arco.

- **D1. Medio. El mismo `overlap` falso sigue saliendo entre dos arcos, y la herramienta sí llega** (`src/Simulation/Roads/RoadPlanJunctions.cs:115`).
  - **Causa**: con un quiebro suave junto a uno cerrado, los dos arcos se tocan en un punto y `StrokeNodes` pone ahí el nodo. El arco suave mide unos 40-50 mm y tiene 1 mm de flecha: el redondeo lo gira más que un giro suave (2,96°). `HeadingsAt` descarta el par por ser dos arcos, el nodo pasa a unión y su esquina no cabe en un arco tan corto.
  - **Escenario** (mm, camino de tierra): `(83262,110948) → (100000,100000) → (101737,99006) → (94424,117621)`. Giros de 3,4° y 141°, con 2.001 mm entre los clics del medio. Los arcos se tocan en `(100018,99990)` con 5,1° de giro; la esquina pide unos 120 mm y el arco mide 42.
  - **Alcance calculado**: giros de 3,2° a 15° junto a otros de 60° a 145°, con cualquier rumbo. Entre 2 y 2,5 m, 56 de 53.687 trazos; el caso más largo, entre 3 y 4 m. `KinksInARowWithLongEnds_AreNeverRejectedForTheRadius` no lo ve porque solo mira `min_radius`, y `NoLegIsTooShort` solo prueba un rumbo.
  - **Arreglo**: admitir también dos arcos con `AreTangent`. El desvío calculado no pasa de 1 mm y la tolerancia es de 3. Test antes: este plano, al derecho y al revés, y un barrido con semilla desde 2 m que exija cero motivos; además, una esquina de verdad entre dos arcos que siga siendo unión.
- **D2. Menor. Una recta de hasta 3 mm deja pasar una esquina cerrada** (mismo método; `StraightStroke.AreTangent`).
  - **Causa**: la tolerancia es de 3 mm de desvío, así que una recta de 3 mm o menos es «tangente» con cualquier giro de menos de 90°.
  - **Escenario** (orden escrita a mano, dos tramos con el nodo en un extremo de la recta): arco de 3 m de radio, recta de 3 mm girada 45° y otro arco girado 45° más. Es una esquina de 90° sin radio. Antes la paraba el `overlap` de la unión; ahora no veo ningún motivo que la pare. En un solo tramo ya pasaba antes de la 068d.
  - **Arreglo**: si la recta es tan corta que su rumbo no dice nada, comparar entre sí las tangentes de los dos arcos. Test antes, partido y en un solo tramo.
- **D3. Menor. Lo mismo entre dos rectas, con un clic alineado a milímetros del final de un arco** (`RoadPlanJunctions.cs:115`). No lo introduce la rama.
  - **Escenario** (mm): `(91452,81919) → (100000,100000) → (103025,96627) → (116378,81738)`. El arco acaba a 12,7 mm del tercer punto, que es un nodo. Esa recta gira 3,1° con la siguiente; `Classify` la da por alineada, pero `HeadingsAt` no.
  - Pide un clic alineado al milímetro: a mano es muy raro.
  - **Arreglo**: entre dos rectas, aceptar lo que `Classify` llama `Aligned`.

**La deuda de los clics a menos de 2 m sí es solucionable ahora.** No falta ningún sistema, decisión ni rama. Que la herramienta no llegue no es motivo según `sesiones.md`, y además D1 muestra que el fallo no se queda por debajo de 2 m. La exclusión de los dos arcos explica al menos una parte. Tras arreglar D1 hay que repetir el barrido de 0,5 a 2,5 m con rumbos al azar; si queda algo, será otra causa y se escribe cuál. Las fichas 068b y 068d («Límites conocidos») dicen que no llega con la herramienta: hay que corregirlas.

**Lo que se pedía mirar**
- **Un solape real se sigue rechazando.** El cambio solo decide si un nodo de dos ramas del mismo ancho es de curva. `Overlaps` y `PlanOverlaps` no cambian, y dos piezas de la misma fila siguen pasando por `CurveNodeRows.Overlap`. Los dos tests de CA-H068d-4 cubren otro camino pegado y el trazo que vuelve.
- **Determinismo: correcto.** La decisión y la elección del lado largo van en enteros; no hay azar, reloj ni recorridos de diccionarios nuevos. Hash declarado sin cambios.
- **TDD: correcto.** `0cfdda17f` (test) antes que `aa97f817f`, con fallos de aserción.

D1 y D2 cambian lógica de `src/Simulation`: vía normal, no la corta. Caben en los archivos que la 068d ya toca, más `StraightStroke.cs` si se cambia ahí la tolerancia.

Lo que sigue son las revisiones anteriores. La deuda que contó r982 (recta de 2 a 16 mm entre dos arcos) queda cerrada con la 068d.

## Repaso de los arreglos (r982, 2026-12-27)
Solo lectura, `b41879dc0..dc3492353` sin lo que trae el merge de `main` (`c142bc5ba..dc3492353`: 5 archivos, 2 de producción). Sin compilar: los verdes y el hash son los que declara la ficha.
1. **Cerrado.** `PlanRows.All` marca la fila cerrada y la empieza en el tramo 0; `Neighbour` da la vuelta y la juntura se mide como cualquier punto. Si el anillo empieza a mitad de un arco, `KinkRow` gira la fila para no separar las mitades. Test con el anillo del informe, entero, partido, desde cada tramo y al revés; y otro que comprueba que un arco sin sitio junto a la esquina de cierre se sigue rechazando.
2. **Cerrado.** Un punto solo comparte el lado si el arco de su parte se pierde en la rejilla (`SharesItsLegs`). En el plano del informe el arco se queda sin lado compartido y se rechaza. Test en los dos sentidos.
3. **Cerrado.** El caso a 500 mm falló para 5° y 120°. La ficha da los valores medidos (hasta 1,95 m), con disparador y archivo; hoy la herramienta no llega ahí.
4. **Cerrado.** Ficha y comentarios corregidos.

TDD correcto: `a20e05917` (test) antes que `c19e9e4ba` (arreglo), con fallos de aserción. El caso (5, 120) sale del test en el arreglo, y la ficha lo dice. Sin defectos nuevos en lo cambiado.

Lo que sigue es la revisión original de r979.

## Hallazgos
1. **Serio. Un anillo con los dos primeros quiebros juntos sale No construible** (`src/Simulation/Roads/PlanRows.cs:40-57`, `TightKinks.cs:224-239`).
   - **Causa**: al empezar por el tramo 0, `Walk` hacia atrás da la vuelta entera al anillo. La fila queda 1, 2, …, n-1, 0: empieza donde **acaba** el tramo 0, no donde dice el comentario de la línea 40. Ese punto es el arranque del primer arco. `KinkRow` lo toma por el extremo del camino y cree que el quiebro solo tiene de lado su propio alcance.
   - **Escenario** (mm, camino de tierra, dibujado con la herramienta y cerrado con el imán): `(100000,100000) → (120000,100000) → (120000,104000) → (100000,120000) → (100000,100000)`. El primer quiebro alcanza 2.702 y se le piden 3.000: `min_radius`. Sin cerrar el anillo, el mismo trazo se construye.
   - Cerrar un anillo es un gesto previsto (especificación, «Si el último punto de un trazo engancha con su primer nodo»; `MagnetJoin.CloseRing`). Incumple CA-H068b-2. Ningún test de la rama usa un anillo.
   - **Arreglo**: en una fila cerrada, el vecino del primer quiebro es el último, y al revés. Test antes: el anillo de arriba, partido, con sus tramos empezando por cualquiera de ellos y al revés.
2. **Medio. Un arco suelto bajo el mínimo se acepta si cerca hay una esquina entre dos tramos** (`TightKinks.cs:230-246`).
   - **Causa**: la esquina en un nodo cuenta como «el otro quiebro», aunque no tenga arco ni le falte sitio. A ella nadie le pide radio, porque es una esquina de unión, y al arco se le perdona.
   - **Escenario** (orden escrita a mano): tramo A `(80000,100000) → (97500,100000)`, arco de 2,5 m de radio (flecha 732) a `(100000,102500)`, recta a `(100000,105000)`; tramo B `(100000,105000) → (120000,105000)`. Hacen falta 6 m y hay 5; al arco le tocan 2,5 y los usa: exento.
   - Incumple CA-H068b-5 y CU-05 (`pruebas.md:326`). La herramienta no lo dibuja: solo llega en la orden de un mod.
   - **Arreglo**: un punto sin arco solo cuenta como vecino con el que se comparte si él mismo queda exento (`HasNoArc` con su parte). Si no, el lado no es compartido y pide el sitio del radio mínimo. Test antes con este plano.
3. **Menor. El límite de los clics a 20 cm no tiene destino** (detalle en `02b13f4e0`; r985 lo vuelve a mirar arriba).
4. **Menor. Textos** de la ficha 068b y comentarios (detalle en `02b13f4e0`).

## Lo que se pedía mirar
- **Determinismo: correcto.** `StraightStroke` y `Biarc` siguen en enteros. `TightKinks` usa `double` solo para comparar, con las cuatro operaciones, `Math.Abs` y `DetMath.Sqrt` (ADR-0004 D6); nada de eso se guarda. Los diccionarios y conjuntos se consultan, no se recorren. `Tight` es interno y `Clamped` lo borra y recalcula en cada evaluación: ni un mod ni un guardado lo pueden traer puesto. El hash declarado no cambia. La única dependencia del orden de los tramos que he visto es la del hallazgo 1.
- **Un quiebro solo sigue rechazándose**: con un lado corto, o sin sitio en un lado no compartido, no hay reparto y no hay exención. **Un arco suelto**, también, entero o partido por la mitad, salvo el hallazgo 2.
- **Decisión de los 10 mm: correcta.** Es un valor técnico de la rejilla, con su comentario. Con clics a 2 m, el reparto más desigual del test (4° y 140°) deja unos 25 mm: el jugador no llega a ese caso.
- **Decisión del clic alineado: coherente**, y el evaluador hace lo mismo que la herramienta. Ese clic es un nodo que el jugador puso y los arcos no se lo pueden comer. Pero se nota al jugar: pregunta para el usuario, abajo.
- **Archivos de producción: 6** en la 068b (`Biarc`, `StraightStroke`, `PlanRows`, `RoadPlan`, `RoadPlanLimits`, `TightKinks`), dentro del tope de `CLAUDE.md` y uno más de lo previsto, explicado en la ficha. La 068b-2 lleva 3 y está bien separada.
- **Tamaño**: `StraightStroke.cs` (369 líneas) y `Biarc.cs` (342) pasan de las 300 orientativas. Acepto el motivo de la ficha: partirlos subiría de 6 archivos. No cuenta como deuda.
- **068b-2: correcta.** Mide cada arco entero, antes de partirlo; el motivo del evaluador se sigue diciendo.
- **Editar**: mover un nodo de una curva cerrada se sigue rechazando, como pide la especificación (Preguntas abiertas, 25). Borrar no pasa por esta regla.
- **TDD**: tests antes que implementación en las tres tandas y fallos iniciales de aserción.

## Pregunta para el usuario
Si en el tramo corto entre dos giros pones además un clic en línea recta, el juego ya no cierra las curvas y dice que el camino no se puede construir; sin ese clic, sí se construye. ¿Lo dejamos así (recomendado: ese clic es un punto que has fijado tú) o prefieres que el juego lo ignore y haga las curvas igual?

## Para la principal
- Tabla de la épica: falta la fila de la 068b-2 y pasar la 068b a `Implementada` al integrar.
- Integrar las dos juntas: con la 068b sola, la etiqueta miente.
