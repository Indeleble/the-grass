# Revisión previa de `sesion/r924-141` (herramientas 141)

Fecha: 2026-12-27 · Sesión: r925-previa-r924 · Alcance: `git diff main...sesion/r924-141` (`a7d9aa49a`..`c85411230`, 7 commits)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 0

Un medio y cinco menores, todos con arreglo en la rama; no hay deuda solucionable aparte de ellos. El resto del cableado está bien por lectura.

## Filtro sin modelo
- `comprobar-premisas.ps1` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio.
- `comprobar-historia.ps1 -Rama`: **falla**, «el historial no muestra un commit test(...) antes del primer feat/fix» (ver «Orden de los commits»).
- No he compilado, pasado tests ni abierto el juego (lo pide el encargo). El verde es el que anota la ficha; los escenarios salen de leer el código y las capturas.

## Hallazgos

### M1 · medio · el panel tapa el motivo
- `RoadEditNode._Ready` crea un `CanvasLayer` con la capa por defecto, la misma que la del panel (`ValleyView._Ready`), que va después en el árbol y se dibuja encima.
- Escenario: ventana de 1280, cursor en (700, 300), Supr sobre un nodo de dos ramas. El motivo mide unos 530 px, va de 720 a 1250, y el panel ocupa desde 1000: se pierde casi la mitad. CA-H141-2 pide que se vea junto al cursor. Ninguna captura lo enseña: en todas el texto cae fuera del panel.
- Arreglo: capa del motivo por encima de la del panel, y una captura con el cursor junto al panel. Es por lectura: confirmarlo en el juego.

### m1 · menor · el borde del texto se corta en el filo de la ventana
- `RoadEditNode.FollowCursor`: `GetMinimumSize` no cuenta el contorno (`cursor_outline_px`). Se ve en la 07: la «r» de «trazar» acaba en el filo y su borde queda fuera. La ficha dice que no se sale de la ventana.
- Arreglo: dejar margen para el contorno en los cuatro lados.

### m2 · menor · «En cola» se ve a través del terreno
- `RoadEditMarksDrawing.cs`, `NewLabel`: `NoDepthTest = true` también para la capa de la cola. La especificación deja las marcas de obra con oclusión («Sin sombreado», nombra «en cola») y `QueuedPlanMarks` lo hace así a propósito.
- Escenario: sin herramienta, un borrado en cola detrás de una ladera: su texto flota sobre ella y el rayado no se ve.
- Arreglo: el texto de la cola, con prueba de profundidad, como el de `QueuedPlanMarks`.

### m3 · menor · un solo «En cola» para todas las órdenes
- `Layer.ShowText` pone el texto sobre la primera forma. Dos borrados en cola en puntas opuestas del valle: el segundo solo lleva rayas. La regla 8 pide la marca en cada plano en cola, y los requisitos visuales, con texto. Con «pendiente» pasa lo mismo si lo marcado está repartido.
- La cola no se alcanza hasta la 142, pero se arregla aquí: un texto por forma, en el mismo archivo. Está en «Decisiones propias»; si se quiere mantener, lo decide el usuario.

### m4 · menor · cuánto dura el motivo es una regla, está en `Game` y no tiene test
- `RoadEditNode.cs`, `Circumstances` y `CircumstancesOf`: deciden cuándo se retira el motivo. El comentario de la clase dice «No rules here», y las decisiones van en `Presentation` (ADR-0011).
- Escenario estrecho: sin nada seleccionado, Supr actúa sobre el **tramo** bajo el cursor, pero el motivo se compara con lo **resaltado**, que es el camino entero. Supr sobre un tramo en desmontaje y se mueve el cursor a otro tramo del mismo camino: sigue diciendo que no se puede borrar.
- Arreglo: pasar la regla a `Presentation`, con su test antes. Sería el séptimo archivo: historia de arreglo en esta misma rama, o consulta a la principal.

### m5 · menor · la captura 08 es de un dibujo que ya no existe
- En la unión se ve una raya vertical entre los dos tramos del camino resaltado (x ≈ 603). En la 01, ya con `4490aebec`, no está: ese commit quitó el borde entre tramos contiguos (`PieceSetBuilder`). La ficha avisa de la fecha de las 06 a 12, no de que el dibujo cambió.
- Arreglo: repetir la 08 y decirlo en la ficha.

## Lo que pedía el encargo

**Seis archivos frente a cuatro.** Justificado. `RoadEditMarksDrawing.cs` separa dibujo y entrada; `RoadShapePieces.cs` lo exige la prueba de arquitectura (`Game` no nombra geometría de la simulación). Seis es el tope de `CLAUDE.md`, no lo pasa, y la ficha explica los dos.

**Orden de los commits.** El primer `feat` (`a7d9aa49a`) no era solo presentación: llevaba el cálculo de las piezas (bandas, disco, borde) y la regla de m4. El resto es dibujo y cableado, exento. Las piezas se corrigieron bien: `41a343393` trae el test con firmas y fallo por aserción, y `4490aebec` la implementación. Queda m4. El historial no se reescribe: `comprobar-historia.ps1` seguirá fallando y, para integrar, `-SinEvidencias` lo decide la principal.

**Capturas** (abiertas las 12):

| Captura | ¿Muestra lo que dice? |
|---|---|
| 01, 02, 03, 04 | Sí. En 01 y 02 el contorno del ramal entra en el camino recto y las líneas se cruzan en la unión: que lo mire el usuario |
| 05 | Sí. La atenuación se nota poco frente a la 07; lo distingue el texto «pendiente» |
| 06 | Sí |
| 07 | Sí, con el borde del texto cortado (m1) |
| 08 | El motivo, sí; el resaltado está anticuado (m5) |
| 09, 10 | Sí. La 10, con el parche temporal que declara la ficha |
| 11 | A medias: el texto en inglés, sí; que sea el camino entero no se aprecia, está muy lejos y es un solo trazo |
| 12 | El texto, sí; el rayado casi no se distingue a esa distancia |

De las 06 a 12 solo hay que repetir la 08: en las demás no hay bordes entre tramos contiguos que cambien con `4490aebec`. Faltan el motivo de no borrable (la ficha lo dice) y el caso de M1.

## Comprobado sin hallazgo (por lectura)
- Intro: los dos nodos pasan por `DialogInputGuard` y el que lo usa lo marca como atendido; con el diálogo abierto se acepta una vez. En Editar publica la petición y nadie la escucha (CA-H141-5).
- Supr respeta el campo de texto y el diálogo. Con marcas, Trazar no enseña imán ni fantasma, y el clic en el último punto sigue confirmando (CA-H140-6).
- Las mallas solo se rehacen al cambiar su lista; las suscripciones al teclado y al idioma se sueltan en `_ExitTree`. `HeightAt` recorta fuera del mapa: el disco de un nodo del borde no falla.

## Para la principal (fuera de la rama)
- Los patrones van en metros del mapa y de lejos se vuelven un tinte liso (se intuye en la 12). La especificación («Patrones a escala de pantalla») pide un mínimo en píxeles y, de lejos, contorno grueso e icono. Afecta también a `PlanMaterials` y a la 041b, y no cabe aquí. No he encontrado historia que lo recoja: conviene una en la épica.
- Las capturas siguen pendientes de que las revise el usuario (CA-H141-6).
