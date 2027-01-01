# Revisión previa de `sesion/r924-141` (herramientas 141)

Fecha: 2026-12-27 · Sesión: r925-previa-r924 · Alcance: `git diff main...sesion/r924-141` (`a7d9aa49a`..`c85411230`, 7 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `9950dee12` cierra m6 (el motivo usa `Cursor`, nulo sobre la interfaz). Compila; sin probar en el juego. Aprobada.

Primera pasada: un medio y cinco menores, los seis arreglados. El repaso (abajo) deja abierto uno menor nuevo, m6, que trae el arreglo de M1.

## Repaso de los arreglos (2026-12-27, sesión r929-repaso-r924)

Alcance: `afce430c1`..`3b0873aca` (5 commits, con la historia 141b). Por lectura y capturas: no he compilado ni abierto el juego. `comprobar-deuda.ps1`: nada. `comprobar-historia.ps1`: sigue fallando por el primer `feat` de la 141, como estaba previsto; la 141b sí lleva el test antes.

| Hallazgo | Estado |
|---|---|
| M1 | Cerrado: capa 2 y fondo negro; la 13 lo enseña entero sobre el panel. Trae m6 |
| m1 | Cerrado: el margen del fondo deja sitio al contorno (07) |
| m2 | Cerrado por lectura: `GroundHidesText` en la cola, como `QueuedPlanMarks`. Sin probar tras una ladera (la ficha lo dice) |
| m3 | Cerrado: un texto por tramo (10 y 14) |
| m4 | Cerrado: `RoadEditReason`, en `Presentation`, compara el tramo sobre el que actúa Supr; tests de los tres criterios |
| m5 | Cerrado: 08 repetida, sin la raya de la unión |

### m6 · menor · ABIERTO · el motivo tapa los botones del panel
- `RoadEditNode.FollowCursor` lo enseña mientras hay puntero, también sobre la interfaz. Ahora va por encima y con fondo opaco, así que tapa lo que tiene debajo.
- Escenario (ventana de 1280, medidas de la 07): en Trazar con marcas, un clic dice «Confirma o descarta los borrados…». Se va al panel: con el cursor en «Confirmar» (1044, 345), el texto ocupa de y = 365 a 400 y tapa la fila de «Descartar», el botón que pide pulsar. Los clics pasan, pero no se ve.
- Arreglo: no enseñarlo con el cursor sobre la interfaz (la propiedad `Cursor` ya da `null` ahí), como hace la etiqueta de la zanja (`TerrainToolNode.FollowCursor`). Vuelve al salir, si sigue vigente. La 13 sigue valiendo: su cursor está fuera del panel. Cabe en la vía corta.

### Capturas nuevas
Abiertas la 02 y las 07 a 14: todas muestran lo que dice la ficha. En la 02, el recuadro de la mitad izquierda es el resaltado del tramo bajo el cursor, no un fallo.

Para el móvil, estas cinco:

| Captura | Qué mirar |
|---|---|
| 02 | ¿Se ve que está elegido el camino entero? ¿Se entiende el motivo? ¿Estorba el recuadro del tramo bajo el cursor? |
| 09 | ¿Se distingue el nodo elegido (disco morado)? ¿Se entiende el motivo? |
| 07 | ¿El rayado rojo dice «esto se va a borrar»? ¿Gusta el texto con fondo negro? |
| 14 | Con Terreno: ¿se ve tenue y basta «pendiente» en cada tramo? ¿Molesta el cruce de contornos en la unión? |
| 10 | Sin herramienta, en inglés: ¿se distingue «en cola» (rayas sin contorno y «Queued») de lo marcado en la 07? |

Las demás repiten lo mismo: 08 (motivo con trazos), 11 y 12 (inglés), 13 (motivo sobre el panel).

### Para la principal
- La tabla de la épica no tiene fila para la 141b y deja la 141 en `Lista`.

## Filtro sin modelo
- `comprobar-premisas.ps1` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio.
- `comprobar-historia.ps1 -Rama`: **falla**, «el historial no muestra un commit test(...) antes del primer feat/fix» (ver «Orden de los commits»).
- No he compilado, pasado tests ni abierto el juego (lo pide el encargo). El verde es el que anota la ficha; los escenarios salen de leer el código y las capturas.

## Hallazgos de la primera pasada (cerrados; detalle en `5f7d62e27`)
- **M1 · medio**: el panel, en la misma capa, tapaba el final del motivo.
- **m1 · menor**: el contorno del texto se cortaba en el filo de la ventana.
- **m2 · menor**: el texto «En cola» se veía a través del terreno.
- **m3 · menor**: un solo «En cola» o «pendiente» para todos los tramos.
- **m4 · menor**: cuánto dura el motivo se decidía en `Game`, sin test, y miraba el camino entero en vez del tramo.
- **m5 · menor**: la captura 08 era de un dibujo anterior.

## Lo que pedía el encargo

**Seis archivos frente a cuatro.** Justificado. `RoadEditMarksDrawing.cs` separa dibujo y entrada; `RoadShapePieces.cs` lo exige la prueba de arquitectura (`Game` no nombra geometría de la simulación). Seis es el tope de `CLAUDE.md`, no lo pasa, y la ficha explica los dos.

**Orden de los commits.** El primer `feat` (`a7d9aa49a`) no era solo presentación: llevaba el cálculo de las piezas (bandas, disco, borde) y la regla de m4. El resto es dibujo y cableado, exento. Las piezas se corrigieron bien: `41a343393` trae el test con firmas y fallo por aserción, y `4490aebec` la implementación. m4 se cerró con la 141b. El historial no se reescribe: `comprobar-historia.ps1` seguirá fallando y, para integrar, `-SinEvidencias` lo decide la principal.

**Capturas.** Las 01, 03, 04, 05 y 06, que no se han repetido, muestran lo que dicen. En la 05 la atenuación se nota poco: lo distingue el texto «pendiente».

## Comprobado sin hallazgo (por lectura)
- Intro: los dos nodos pasan por `DialogInputGuard` y el que lo usa lo marca como atendido; con el diálogo abierto se acepta una vez. En Editar publica la petición y nadie la escucha (CA-H141-5).
- Supr respeta el campo de texto y el diálogo. Con marcas, Trazar no enseña imán ni fantasma, y el clic en el último punto sigue confirmando (CA-H140-6).
- Las mallas solo se rehacen al cambiar su lista; las suscripciones al teclado y al idioma se sueltan en `_ExitTree`. `HeightAt` recorta fuera del mapa: el disco de un nodo del borde no falla.

## Para la principal (fuera de la rama)
- Los patrones van en metros del mapa y de lejos se vuelven un tinte liso (se intuye en la 12). La especificación («Patrones a escala de pantalla») pide un mínimo en píxeles y, de lejos, contorno grueso e icono. Afecta también a `PlanMaterials` y a la 041b, y no cabe aquí. Lo recoge la historia 149.
- Las capturas siguen pendientes de que las revise el usuario (CA-H141-6).
