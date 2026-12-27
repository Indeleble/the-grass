# Revisión previa: `sesion/r974-068b` (historias 068b y 068b-2)

Revisor: r979, solo lectura, 2026-12-27. Diff `main...sesion/r974-068b`, punta `b41879dc0`. Sin compilar ni pasar tests: los hallazgos 1 y 2 salen de leer el código y calcular a mano, y cada uno pide un test que lo confirme. Build, baterías y hash son los que declaran las fichas. Pasados sin modelo: `comprobar-historia.ps1` (2 historias, sin problemas) y `comprobar-deuda.ps1` (solo TD-171 es EXACTA, y trata del trazo libre). `comprobar-premisas.ps1` no se ha pasado.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 1 (el `overlap` entre curvas de radio completo, abajo)

## Repaso de los arreglos (r982, 2026-12-27)
Solo lectura, `b41879dc0..dc3492353` sin lo que trae el merge de `main` (`c142bc5ba..dc3492353`: 5 archivos, 2 de producción). Sin compilar: los verdes y el hash son los que declara la ficha.
1. **Cerrado.** `PlanRows.All` marca la fila cerrada y la empieza en el tramo 0; `Neighbour` da la vuelta y la juntura se mide como cualquier punto. Si el anillo empieza a mitad de un arco, `KinkRow` gira la fila para no separar las mitades. Test con el anillo del informe, entero, partido, desde cada tramo y al revés; y otro que comprueba que un arco sin sitio junto a la esquina de cierre se sigue rechazando.
2. **Cerrado.** Un punto solo comparte el lado si el arco de su parte se pierde en la rejilla (`SharesItsLegs`). En el plano del informe el arco se queda sin lado compartido y se rechaza. Test en los dos sentidos.
3. **Cerrado.** El caso a 500 mm falló para 5° y 120°. La ficha da los valores medidos (hasta 1,95 m), con disparador y archivo; hoy la herramienta no llega ahí.
4. **Cerrado.** Ficha y comentarios corregidos.

TDD correcto: `a20e05917` (test) antes que `c19e9e4ba` (arreglo), con fallos de aserción. El caso (5, 120) sale del test en el arreglo, y la ficha lo dice. Sin defectos nuevos en lo cambiado.

**Deuda solucionable pendiente (1).** La sesión encontró un defecto que **sí llega con la herramienta**: con una recta de 2 a 16 mm entre dos curvas de radio completo, el plano puede dar `overlap`. Caso (mm): `(80000,100000) → (100000,100000) → (101275,102208) → (101275,122208)`. Por lectura, no lo introduce la rama: esas curvas siguen saliendo de `Fillet.Round`, cuyo cálculo no cambia. La ficha solo dice «Necesita historia». Se puede arreglar, así que `sesiones.md` («Antes de integrar, todo lo solucionable», 1 y 3) pide hacerlo en la rama o que la rama espere. Archivos candidatos: `RoadPlanEvaluator.cs`, `CurveNodeContact.cs` y `RoadPlanJunctions.cs`; la causa está sin confirmar. Conviene mirar a la vez el `overlap` del hallazgo 3, por si es la misma.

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
3. **Menor. El límite de los clics a 20 cm no tiene destino** (ficha 068b, línea 80; `TightKinksTests.cs:103`).
   - No es un defecto de comportamiento: la especificación (`:244`) deja como estaban los demás motivos, `ToolPlan` separa los clics 2 m y el esquema de `limits.schema.json:11` no deja bajar `min_node_spacing_m` de 0,5 m.
   - Falta escribirlo: «El arreglo estaría en `RoadPlanJunctions`» no es un destino. Además, el test solo comprueba los demás motivos desde 2 m, así que entre 0,2 y 2 m no hay nada que respalde «unos 20 cm».
   - **Arreglo en la rama**: un caso a 500 mm (el mínimo del esquema) con esa separación en las reglas. Si pasa, el límite queda fuera de lo que admiten los datos y la ficha lo da por descartado con ese motivo. Si falla, la ficha da el valor real y la principal lo anota con disparador «bajar `min_node_spacing_m`» y archivo `RoadPlanJunctions.cs`.
4. **Menor. Textos.**
   - Ficha 068b, línea 87: dice que TD-528 y TD-529 siguen abiertas; en la rama ya constan cerradas.
   - Ficha 068b, línea 79: un arco suelto partido **fuera de la mitad**, o en tres, también se acepta (cada trozo cumple el reparto). No se puede distinguir de dos quiebros y no pido cambiarlo, pero la ficha debe decirlo.
   - `PlanRows.cs:40`: el comentario del anillo es falso (se corrige con el hallazgo 1).
   - Comentarios sin partir: `TightKinksTests.cs:160` (185 columnas) y `StrokeNodesTests.cs:326` (152).

El 1 y el 2 cambian lógica de `src/Simulation`: vía normal, no la corta. Caben en `TightKinks.cs` y `PlanRows.cs`, sin archivos nuevos.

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
