# Propuesta de cambios en modo admin — 2026-11-25

> **Nota de la sesión principal (antes de aplicar).** Esta propuesta la preparó la sesión admin-prop sobre `main` en `bc32ced`, antes de integrar caminos-reg (`187043b`). caminos-reg retiró `altura_pasarela_min_m` y `altura_pasarela_max_m` y puso en su lugar `altura_pilar_max_m` (8 m, altura máxima de cualquier pilar; altura elegida por extremo de 0 a 8 m), y formuló el caso simétrico de un camino nuevo bajo una pasarela. Al aplicar, hay que sustituir en A1, A27, A29, A31, B3, B9, CA-88 y C7 el rango `altura_pasarela_min_m`–`altura_pasarela_max_m` por `altura_pilar_max_m`, y contrastar cada cambio con el texto vigente de `logistica/caminos`. La sección «Coherencia revisada» describe caminos tal como estaba en `bc32ced`: buena parte de lo que dice que «tiene que cambiar» ya cambió en caminos-reg. Las preguntas P-H2 y P-H3 coinciden con las de caminos-reg; P-H1 queda resuelta por `altura_pilar_max_m` por extremo.
>
> **Respuestas del usuario (2026-11-25):** acepta todas las opciones recomendadas de las preguntas P-H2 a P-T7. Al aplicar, cada `[P-xx]` se resuelve con su opción (a) y no pasa a «Preguntas abiertas».
>
> **Correcciones tras la duodécima revisión de caminos (decisiones del usuario, 2026-11-26), que hay que aplicar al usar esta propuesta:**
> - **CA-45f (B1, herramientas):** los pilares siguen la regla 9 de caminos: siempre un pilar a cada lado del camino que pasa por debajo, y el vano sobre el camino no pasa de `separacion_pilares_m`. Reescribir el caso «con el eje en x = 4,5, pilares a 0, 3, 6 y 9 m y sin ajuste» en ese sentido.
> - **Acopio vacío (C2 y C13, terraformación; CA-94f):** sus celdas son transitables en cuanto se vacía, no «al retirarlo». Y un acopio corta el paso en cualquier sitio, no solo sobre un camino: «esas celdas del camino» pasa a «sus celdas».
> - **Terraformación, regla 3 (l. 152 del documento):** quitar la referencia a la hondonada de caminos, que ya no existe.

**Origen.** Decisiones del usuario del 2026-11-25 sobre las reglas que no son física: «la única limitación es la física». Siguen vigentes los principios ya cerrados: los avisos dicen el estado y no la predicción, las marcas son solo de la obra, el agua no es una entidad y se valida la física, no el agua del momento.

**Cómo leerla.**
- «Antiguo» es una cita literal y corta, la justa para encontrar el sitio. «Nuevo» es el texto completo que lo sustituye.
- Las marcas `[P-xx]` remiten a la lista de preguntas del final. El texto nuevo ya lleva redactada la opción recomendada. Si se aplica sin contestar, cada `[P-xx]` tiene que pasar a «Preguntas abiertas» de su documento (`.claude/rules/docs.md`).
- Cambios de códigos de motivo:
  - Se retiran: `extremo_fuera_de_orilla_seca`, `luz_maxima`, `longitud_vado`, `cauce_en_terraza` y `pilar_sobre_ocupado`.
  - Se renombran: `muro_en_huella` pasa a `muro_sin_apoyo` y `tablero_toca_terreno` pasa a `tablero_corta_terreno`.
  - Nuevos: `pilares_recolocados` (ajuste), `pasarela_sobre_ocupado`, `pendiente_tablero`, `acopio_corta_camino` (aviso) y `ancho_llano`, que pasa a ser un aviso.

---

## A. Herramientas de trazado — `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md`

### Tabla de la regla 3

**A1. Fila de tramo, pasarela y vado**
Antiguo: `| Tramo más empinado que el máximo de su tipo; solape de tramos sin nodo; unión imposible; pasarela fuera de luz o de altura; vado más largo que `longitud_vado_max_m`; vado sobre…`
Nuevo:
`| Tramo más empinado que el máximo de su tipo; solape de tramos sin nodo; unión imposible; pasarela con la altura de algún extremo fuera de rango (`altura_pasarela_min_m`–`altura_pasarela_max_m`) o con el tablero más inclinado que `pendiente_max_grados` de su tipo de camino (`pendiente_tablero`); vado sobre un lecho o una orilla más empinados que `pendiente_max_grados` de su tipo | No construible | Caminos, reglas 3–5 y 9, casos límite (sin largo máximo de pasarela ni de vado: decisión del usuario, 2026-11-25) |`

**A2. Fila de la holgura sobre caminos y del cruce fuera de un cauce**
Antiguo: `| Pasarela que deja menos de `altura_libre_min_m` sobre un camino, un vado, un edificio o un acopio; vado o pasarela fuera de un cauce o de una hondonada | No construible | Caminos, regla 9 |`
Nuevo:
`| Pasarela que deja menos de `altura_libre_min_m` sobre un camino o un vado; pasarela sobre un edificio o un acopio, a cualquier altura (`pasarela_sobre_ocupado`; por ahora, decisión del usuario, 2026-11-25) | No construible | Caminos, regla 9 |`

**A3. Fila de la obra bajo una pasarela**
Antiguo: `| Obra de terreno bajo una pasarela construida o en obra que deja menos de `altura_pasarela_min_m` bajo su tablero o rebaja el terreno bajo un extremo`
Nuevo (la fila entera):
`| Obra de terreno bajo una pasarela construida o en obra que deja el terreno cortando el tablero en algún punto [P-H3] o rebaja el terreno bajo alguno de sus pilares, también los de los extremos ("se perderá la pasarela y su madera"; la pasarela cae solo si el tablero corta el terreno o un pilar pierde su apoyo). Si la pasarela está confirmada sin empezar, no se pierde nada: pasa a Bloqueado al terminar la obra (tabla del plano confirmado) | Construible con aviso | Caminos, regla 9 ("Obras bajo el tablero") |`

**A4. Fila de los pilares**
Antiguo: `| Pilar de pasarela sobre un camino, un vado, un edificio o un acopio existentes | No construible | Caminos, regla 9 ("Bajo el tablero" y "Posición de los pilares") |`
Nuevo:
`| Pilares recolocados para que ninguno caiga sobre un camino o un vado que pasa bajo la pasarela; los contiguos pueden quedar más juntos que `separacion_pilares_m` (`pilares_recolocados`). Si el hueco que hay que salvar pasa de `separacion_pilares_m`, no es construible [P-H2] | Ajustada | Caminos, regla 9 ("Posición de los pilares"; decisión del usuario, 2026-11-25) |`

**A5. Fila de la huella sobre un acopio: se borra**
Antiguo: `| Huella de un encargo sobre un acopio | No construible | Terraformación, regla 5 |`
Nuevo: *(fila eliminada; lo que vacía la obra lo muestra el resumen, A15)*

**A6. Fila de los muros y las paredes de roca**
Antiguo: `| Huella de un encargo (regla 22b) bajo un edificio, o sobre un muro terminado o una pared de roca ajenos`
Nuevo (la fila entera):
`| Huella de un encargo (regla 22b) bajo un edificio; encargo que le quita el apoyo a un muro terminado o a una pared de roca ajenos: excava bajo su base o, en un muro, junto a su lado alto (`muro_sin_apoyo`). Rellenar contra ellos no es causa. No cuentan los de su propio encargo, lote o camino, ni, dentro de un nodo, los de un camino que comparte ese nodo | No construible | Terraformación, reglas 8, 9 y 11 |`

**A7. Fila del clic de colocar acopio, y fila nueva debajo**
Antiguo: `| Colocar un acopio sobre un edificio, un camino o la huella de un encargo sin terminar | Clic rechazado`
Nuevo (dos filas):
`| Colocar un acopio sobre un edificio, bajo el tablero de una pasarela [P-T6] o en la huella de un encargo sin terminar | Clic rechazado (no entra en el plano) | Terraformación, regla 5 (sin el agua del momento: principio del usuario, 2026-11-25) |`
`| Acopio colocado sobre un camino: esas celdas quedan intransitables mientras esté ("el acopio corta el camino", `acopio_corta_camino`) [P-H5] | Construible con aviso | Terraformación, regla 5; caminos, regla 8 (efecto seguro del plan, como la pasarela que se perderá) |`

**A8. Fila de la terraza: se parte en dos**
Antiguo: `| Terraza sin desnivel para un escalón; plataforma con ancho llano útil menor que `ancho_llano_min_m`; terraza cuya huella toca un cauce o rambla | No construible | Esta especificación, regla 21 |`
Nuevo:
`| Terraza sin desnivel para un escalón | No construible | Esta especificación, regla 21 |`
`| Plataforma con ancho llano útil menor que `ancho_llano_min_m` (`ancho_llano`) | Construible con aviso | Esta especificación, regla 21 (decisión del usuario, 2026-11-25) |`

**A9. Fila de la tierra que falta**
Antiguo: `| Tramo de encargo bajo el agua; tierra que falta | Construible con aviso (nota: no cuenta en la revalidación, regla 4) | Terraformación, casos límite |`
Nuevo:
`| Tramo de encargo bajo el agua; tierra que falta (sin contar lo que guardan los acopios con agua, que no se puede reservar) | Construible con aviso (nota: no cuenta en la revalidación, regla 4) | Terraformación, casos límite y regla 5 |`

**A10. Fila del aviso de conexión**
Antiguo: `"el agua entrará al terminar el último corte" (`conexion_agua`)`
Nuevo: `"el agua entrará con la apertura" (`conexion_agua`; la apertura llega al final de los cortes si es una conexión, y antes del muro si es el corte de roca que da piedra a un muro)`

**A11. Fila del material insuficiente**
Antiguo: `| Madera, piedra u otro material insuficiente (contando la piedra que dará un corte de roca del mismo encargo, lote o camino)`
Nuevo: `| Madera, piedra u otro material insuficiente (contando la piedra que dará un corte de roca del mismo encargo, lote o camino, y sin contar lo que guardan los acopios con agua: terraformación, regla 5)` *(el resto de la fila no cambia)*

**A12. Fila del tablero y de la orilla seca**
Antiguo: `| Pasarela cuyo tablero quedaría a menos de `altura_pasarela_min_m` del terreno en algún punto (una loma entre los extremos); extremo de pasarela fuera de orilla seca`
Nuevo (la fila entera):
`| Pasarela cuyo tablero corta el terreno en algún punto, por ejemplo una loma entre los extremos que sube por encima del tablero (`tablero_corta_terreno`). No hay holgura mínima entre el tablero y el terreno, ni condición sobre dónde caen los extremos | No construible | Caminos, regla 9 (decisiones del usuario, 2026-11-25: la única limitación es la física) |`

### Texto de las reglas 3, 4 y 5

**A13. Regla 3, párrafo «Se valida la física»: tres sustituciones**
- Antiguo: `lo no construible, lo ajustado y la orilla seca salen de la orografía`
  Nuevo: `lo no construible y lo ajustado salen de la orografía`
- Antiguo: `"el agua entrará al terminar el último corte")`
  Nuevo: `"el agua entrará con la apertura")`
- Antiguo: `(por ejemplo, una pasarela sin empezar a la que una obra ajena deja sin holgura o le rebaja el terreno bajo un extremo, que pasa a Bloqueado)`
  Nuevo: `(por ejemplo, una pasarela sin empezar cuyo tablero una obra ajena deja cortando el terreno o a la que deja un pilar sin apoyo, que pasa a Bloqueado)`

**A14. Regla 4, Revalidación**
Antiguo: `"el agua entrará al terminar el último corte", "tierra que falta", material insuficiente`
Nuevo: `"el agua entrará con la apertura", "tierra que falta", material insuficiente`

**A15. Regla 5, Resumen del plano**
- Antiguo: `- el coste: trabajo, y cada material con lo que necesita y lo que hay ("madera: necesita 2,0 m³, hay 0,5 m³");`
  Nuevo: `- el coste: trabajo, y cada material con lo que necesita y lo que hay, sin lo que guardan los acopios con agua, que no se puede reservar (`mundo/terraformacion`, regla 5) ("madera: necesita 2,0 m³, hay 0,5 m³");`
- Antiguo: `- las plantas que se retirarán;`
  Nuevo: `- las plantas que se retirarán y los acopios que la obra vaciará, con lo que guardan y adónde irá (`mundo/terraformacion`, regla 5);`

### Acciones y herramienta de caminos

**A16. Regla 2, tabla de acciones**
Antiguo: `| Alternar "respetar caminos" · Colocar acopio · Seleccionar encargo (Ctrl+clic) | Terreno (3) | — · — · Hay un encargo bajo el cursor |`
Nuevo (dos filas):
`| Alternar "respetar caminos" · Colocar acopio · Seleccionar encargo o muro (Ctrl+clic) | Terreno (3) | — · — · Hay un encargo o un muro terminado bajo el cursor |`
`| Demoler muro [P-H6] | Ficha del muro (sin herramienta, o con la de terreno tras Ctrl+clic) | El muro está terminado y su encargo no está sin terminar; si no, se ve desactivado con su motivo |`

**A17. Regla 13, Cruce de cauces: seis sustituciones**
1. Antiguo: `Cuando el trazo cruza el cauce del río, una rambla o un meandro que traza `mundo/generacion-del-mapa`, o una hondonada (`logistica/caminos`, regla 9), la herramienta marca el tramo de cruce: la parte del trazo que está dentro de ese cauce o de esa hondonada.`
   Nuevo: `Cuando el trazo cruza alguna forma del mapa estático del agua de `mundo/generacion-del-mapa` (el cauce, una rambla, un meandro o la depresión de la charca inicial) o una hondonada (`logistica/caminos`, regla 9), la herramienta marca el tramo de cruce: la parte del trazo que está dentro de esa forma o de esa hondonada. Marcarlo es solo una oferta del botón: un vado o una pasarela se pueden poner en cualquier tramo (último punto de esta regla).`
2. Antiguo: `- Un vado más largo que `longitud_vado_max_m`, o sobre un lecho o una orilla más empinados que `pendiente_max_grados` de su tipo, no es construible (`logistica/caminos`, regla 9).`
   Nuevo: `- Un vado sobre un lecho o una orilla más empinados que `pendiente_max_grados` de su tipo no es construible (`logistica/caminos`, regla 9). No tiene largo máximo (decisión del usuario, 2026-11-25).`
3. Antiguo: `- En una pasarela ajusta la altura arrastrando o escribiendo. La propuesta inicial sale de la F2.`
   Nuevo: `- En una pasarela se ajusta la altura arrastrando o escribiendo, para los dos extremos a la vez (tablero horizontal) o para cada extremo sobre su propio terreno (tablero inclinado) [P-H1]. La propuesta inicial sale de la F2 y es horizontal. La pendiente del tablero no puede pasar de `pendiente_max_grados` de su tipo de camino (`logistica/caminos`, regla 9; decisión del usuario, 2026-11-25), y el cruce la muestra como la de cualquier tramo.`
4. Antiguo: el punto entero que empieza por `- **Extremos de la pasarela** (revisión del 2026-11-23, completa; elección del usuario, 2026-11-23). Al elegir pasarela, cada extremo se coloca` y acaba en `la obra espera mientras haya agua (lo define `logistica/caminos`).`
   Nuevo:
   - **Extremos de la pasarela** (revisión del 2026-11-23, completa; sin orilla seca: decisión del usuario, 2026-11-25).
   - **Propuesta.** Al elegir pasarela en un cruce marcado, cada extremo se propone sobre el trazo, a `separacion_nodos_min_m` del borde de la forma que cruza. En una hondonada, o al cambiar a pasarela un tramo cualquiera, los extremos son los dos nodos del tramo. Es solo una propuesta: el jugador mueve los extremos como cualquier nodo (regla 15).
   - **Dónde puede ir un extremo.** Donde haya terreno que sostenga su pilar, también dentro de una forma del mapa estático del agua. No hay condición propia sobre dónde cae ni largo máximo. Solo limitan:
     - las reglas físicas de la pasarela: altura y pendiente del tablero, tablero que no corta el terreno, holgura sobre caminos y vados, y ningún edificio ni acopio debajo;
     - las de la red (`logistica/caminos`, regla 9).
   - **Luz.** Se mide de extremo a extremo, como la mide caminos, y se muestra como dato.
   - **Agua.** Ni el mapa estático del agua ni el agua del momento cuentan para validar los extremos. Con agua sobre un extremo, la pasarela se puede trazar y confirmar sin aviso, y la obra espera bajo agua mientras la haya (`logistica/caminos`, regla 6).
5. Antiguo: `En una pasarela, además, la altura del tablero sobre el más alto de los dos (que es como la mide `logistica/caminos`, regla 9) y sobre el agua de hoy,`
   Nuevo: `En una pasarela, además, la altura del tablero sobre el terreno de cada extremo (que es como la mide `logistica/caminos`, regla 9 [P-H1]), su pendiente, su luz y su altura sobre el agua de hoy,`
6. Antiguo: `- Un vado o una pasarela también se pueden poner con la subherramienta Pasarela (regla 10) o cambiando el tipo de un tramo seleccionado en Editar (regla 15), pero solo sobre un cauce o una hondonada (`logistica/caminos`, regla 9).`
   Nuevo: `- Un vado o una pasarela también se pueden poner con la subherramienta Pasarela (regla 10) o cambiando el tipo de un tramo seleccionado en Editar (regla 15), en cualquier sitio: no hace falta un cauce ni una hondonada (`logistica/caminos`, regla 9; decisión del usuario, 2026-11-25, que deja sin efecto la C-D4 del 2026-11-23). La detección del cruce (primer punto) solo decide dónde se ofrece el botón.`

**A18. Regla 15, Editar**
Antiguo: `- cambiar el tipo de un tramo seleccionado (camino, vado o pasarela), con las reglas de `logistica/caminos`, regla 9.`
Nuevo: `- cambiar el tipo de un tramo seleccionado (camino, vado o pasarela) en cualquier tramo, también fuera de un cauce o de una hondonada, con las reglas físicas de `logistica/caminos`, regla 9 (regla 13).`

**A19. Regla 16, Consultar un sitio**
Antiguo: `su causa (agua, cauce del río, sin tierra, entre caminos, talud que no aterriza o lo que pisaría)`
Nuevo: `su causa (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría, o el muro o la pared de roca a los que quitaría el apoyo)`

### Herramienta de terreno

**A20. Regla 21, Terraza: ancho llano útil**
Antiguo: `En el MVP la terraza solo se hace en laderas que la admiten: no es construible si su huella (abajo) toca un cauce o una rambla, ni la plataforma de un escalón cuyo ancho llano útil sea menor que `ancho_llano_min_m`, con su motivo.`
Nuevo: `La plataforma de un escalón cuyo ancho llano útil sea menor que `ancho_llano_min_m` lleva el aviso `ancho_llano` ("escalón estrecho"), con su ancho, y se puede confirmar (decisión del usuario, 2026-11-25: pasa de prohibición a aviso). La terraza se puede hacer en cualquier sitio, también si su huella toca un cauce o una rambla: es orografía (`mundo/terraformacion`, regla 11).`

**A21. Regla 22b, Huella**
Antiguo: `Los edificios, el solape, "respetar caminos", la pérdida de camino y los cauces se validan con la huella.`
Nuevo: `Los edificios, el apoyo de los muros y las paredes de roca, el solape, "respetar caminos" y la pérdida de camino se validan con la huella, y con ella se calculan los acopios que la obra vaciará.`

**A22. Regla 23, Muro suelto: punto nuevo al final**
Antiguo: `    - Si el desnivel supera `altura_muro_max_m` del material, el plano añade el talud encima y lo muestra (`mundo/terraformacion`, casos límite).`
Nuevo: el mismo punto, y añadir detrás este otro:
- **Demoler un muro** (decisión del usuario, 2026-11-25).
  - Desde la ficha de un muro terminado (con clic sin herramienta, o con Ctrl+clic en la herramienta de terreno), la acción "demoler muro" [P-H6] añade al plano de terreno el encargo de demolerlo (`mundo/terraformacion`, regla 9).
  - El encargo abarca el muro entero o los segmentos elegidos [P-T5].
  - El plano muestra su trabajo, el material que vuelve al acopio y el talud que sustituye al muro donde este contiene un desnivel [P-T3].
  - Se valida, se confirma y se cancela como cualquier encargo.

**A23. Regla 24, Acopios: punto nuevo**
Antiguo: `- La acción "colocar acopio" pone un acopio a mano; el plano muestra su coste de preparación (`horas_preparar_acopio`, `mundo/terraformacion`, regla 5).`
Nuevo: el mismo punto, y añadir detrás:
- **Acopio sobre un camino.** Se puede colocar un acopio sobre un camino. Esas celdas quedan intransitables mientras esté, y el plano lo avisa (`acopio_corta_camino`, regla 3).
- **Acopio pisado por una obra.** Un encargo cuya huella pisa un acopio lo vacía antes de cambiar esas celdas (`mundo/terraformacion`, regla 5). El plano marca el acopio, y el resumen dice lo que se llevará y adónde (regla 5).

**A24. Regla 25, Avisos y problemas del plano**
Antiguo: `(solape, bajo un edificio, tramos bajo el agua, conexión con agua visible hoy, muro demasiado alto, tierra que falta, terraza que toca un cauce)`
Nuevo: `(solape, bajo un edificio, muro o pared de roca sin apoyo, tramos bajo el agua, conexión con agua visible hoy, muro demasiado alto, tierra que falta, escalón estrecho, acopio que corta un camino)`

### Estados, interacción y fórmulas

**A25. Tabla «Plano confirmado», fila de Bloqueado**
Antiguo: `una pasarela sin empezar a la que una obra ajena deja menos de `altura_pasarela_min_m` bajo el tablero o rebaja el terreno bajo un extremo`
Nuevo: `una pasarela sin empezar cuyo tablero una obra ajena deja cortando el terreno o a la que deja un pilar sin apoyo`

**A26. Interacción con otros sistemas, fila de agua/hidrologia**
Antiguo: `cauces y ramblas del mapa estático (cruces y orilla seca)`
Nuevo: `formas del mapa estático del agua (solo para ofrecer el botón del cruce)`

**A27. F2, Altura propuesta de una pasarela: cuatro sustituciones**
1. Variable `cota_orilla_alta`
   - Antiguo: `La altura se mide sobre ella y el tablero es horizontal a `cota_orilla_alta + altura``
   - Nuevo: `La propuesta se mide sobre ella y es un tablero horizontal a `cota_orilla_alta + altura`; el jugador puede inclinarlo después (regla 13)`
2. Variable `cota_terreno_max`, descripción completa
   - Antiguo: `Cota más alta del terreno bajo el tablero, entre los extremos: el tablero queda al menos `altura_pasarela_min_m` por encima (`logistica/caminos`, regla 9; revisión de caminos, 2026-11-23, cuarta). Si así la propuesta pasaría de `altura_pasarela_max_m`, la pasarela no es construible (regla 3)`
   - Nuevo: `Cota más alta del terreno bajo el tablero, entre los extremos. La propuesta deja el tablero al menos `altura_pasarela_min_m` por encima, como margen de la propuesta y no como condición: no hay holgura mínima (decisión del usuario, 2026-11-25). Si con `altura_pasarela_max_m` el tablero horizontal sigue cortando el terreno, la pasarela no es construible (`tablero_corta_terreno`, regla 3)`
3. Párrafo del acceso
   - Antiguo: `El tablero queda siempre por encima de las dos orillas, así que`
   - Nuevo: `El tablero propuesto queda por encima de las dos orillas, así que`
4. Ejemplo
   - Antiguo: `Con una loma entre los extremos 3,5 m sobre la orilla alta, 4 m; con la loma 3,8 m por encima, 4 m y no construible (`tablero_toca_terreno`).`
   - Nuevo: `Con una loma entre los extremos 3,5 m sobre la orilla alta, 4 m; con la loma 3,8 m por encima, 4 m y construible (0,2 m sobre la loma: no llega al margen de la propuesta, pero no hay holgura mínima); con la loma 4,1 m por encima, 4 m y no construible (`tablero_corta_terreno`).`

### Casos límite, parámetros y requisitos

**A28. Casos límite**
Antiguo: `- **Si no hay madera, piedra o tierra suficiente:** el plano lo avisa, pero no bloquea.`
Nuevo: `- **Si no hay madera, piedra o tierra suficiente:** el plano lo avisa, pero no bloquea. Lo que guardan los acopios con agua no cuenta, porque no se puede reservar (`mundo/terraformacion`, regla 5).` *(el resto del punto no cambia)*

**A29. Parámetros**
- Fila de `ancho_llano_min_m`
  - Antiguo: `| `ancho_llano_min_m` | 2 | 1–10 | Pocas laderas admiten terraza | Plataformas inútiles | Regla 21 |`
  - Nuevo: `| `ancho_llano_min_m` | 2 | 1–10 | Aviso de escalón estrecho en casi todas las terrazas | Escalones inútiles sin aviso | Regla 21 (umbral del aviso) |`
- Párrafo de parámetros usados
  - Antiguo: `` `altura_pasarela_max_m`, `luz_pasarela_max_m`, `longitud_vado_max_m`, `histeresis_agua_m` ``
  - Nuevo: `` `altura_pasarela_max_m`, `pendiente_max_grados`, `histeresis_agua_m` ``

**A30. Requisitos visuales, punto «Cruces de cauce»**
Antiguo: `Los muros que añade un camino se ven con su forma y su material.`
Nuevo: `Los muros que añade un camino se ven con su forma y su material. Los pilares de una pasarela se dibujan exactamente donde van; si se recolocaron para no caer sobre un camino, el ajuste se ve como el de cualquier parte ajustada (regla 3).`
*(En los requisitos visuales no hay ninguna mención a la orilla seca que quitar.)*

**A31. Requisitos de interfaz**
- Campo numérico de altura
  - Antiguo: `La altura de una pasarela se escribe sobre el más alto de los terrenos de sus dos extremos (`logistica/caminos`, regla 9).`
  - Nuevo: `La altura de una pasarela se escribe para los dos extremos a la vez, sobre el más alto de sus terrenos (tablero horizontal), o para cada extremo sobre su propio terreno (tablero inclinado) (`logistica/caminos`, regla 9; [P-H1]).`
- Fichas
  - Antiguo: `- **Fichas** de tramo (regla 16), de camino seleccionado (regla 15) y de encargo (regla 26).`
  - Nuevo: `- **Fichas** de tramo (regla 16), de camino seleccionado (regla 15), de encargo (regla 26) y de muro terminado, con "demoler muro" (regla 23).`

**A32. Referencias cruzadas**
- Fila de caminos
  - Antiguo: `` `altura_pasarela_max_m`, `luz_pasarela_max_m`, `longitud_vado_max_m`, `histeresis_agua_m`, `separacion_nodos_min_m` ``
  - Nuevo: `` `altura_pasarela_max_m`, `altura_libre_min_m`, `separacion_pilares_m`, `pendiente_max_grados`, `histeresis_agua_m`, `separacion_nodos_min_m` ``
- Fila de agua/hidrologia
  - Antiguo: `| Reglas 3, 13 y 21; F2; casos límite |`
  - Nuevo: `| Reglas 3 y 13; F2; casos límite |`

**A33. Preguntas abiertas: entrada nueva al final**
Nuevo:
`11. ~~Reglas que no son física~~. Cerrada el 2026-11-25 (decisiones del usuario: «la única limitación es la física»). Sin orilla seca; vado y pasarela en cualquier sitio; sin largo máximo de pasarela ni de vado; sin holgura mínima del tablero (no corta el terreno) y tablero inclinado hasta la pendiente de su camino; pasarela sobre un camino con `altura_libre_min_m` y pilares recolocados, nunca sobre edificios ni acopios por ahora; terraza junto a cauces; ancho llano como aviso; muros que solo bloquean lo que les quita el apoyo y encargo de demoler; acopios vaciados por la obra y sobre caminos (reglas 3, 13, 15, 21–25; F2).`

---

## B. Herramientas de trazado — `pruebas.md`

**B1. CA-45f** (fila entera)
Nuevo:
`| CA-45f | GIVEN una pasarela de 9 m con el tablero a 3,00 m sobre el terreno (`separacion_pilares_m` = 3: pilares a 0, 3, 6 y 9 m) y un camino de 1 m de ancho que pasa por debajo, perpendicular WHEN el eje del camino está en x = 3 THEN es construible y "ajustada" con `pilares_recolocados`: ningún pilar cae en las celdas del camino, hay uno a cada lado y ninguna separación pasa de 3 m; con el eje en x = 4,5, pilares a 0, 3, 6 y 9 m y sin ajuste; con el tablero a 1,99 m sobre el camino (`altura_libre_min_m` = 2), no construible; a 2,00 m, construible; lo mismo con un vado en lugar del camino; GIVEN un edificio o un acopio bajo el tablero, a cualquier altura (parametrizado) THEN no construible con `pasarela_sobre_ocupado` | Regla 3 (pilares, holgura); caminos, regla 9 | automático (consulta) |`

**B2. CA-46**
Antiguo: `y 0,3 m de agua hoy (extremos en orilla seca), sin terreno`
Nuevo: `y 0,3 m de agua hoy, sin terreno`

**B3. CA-47b**
Antiguo: `WHEN se escribe 0,49, 0,50, 4,00 y 4,01 m THEN la primera y la última`
Nuevo: `WHEN se escribe 0,49, 0,50, 4,00 y 4,01 m para los dos extremos, y después solo para uno THEN en los dos casos la primera y la última`

**B4. CA-47c**
Antiguo: `la segunda no se marca como cruce y un vado o una pasarela sobre ella no son construibles`
Nuevo: `la segunda no se marca como cruce (no se ofrece el botón), pero un vado o una pasarela puestos sobre ella con la subherramienta Pasarela o cambiando el tipo en Editar son construibles`

**B5. CA-48** (fila entera)
Nuevo:
`| CA-48 | GIVEN `separacion_nodos_min_m` = 2 WHEN un cruce perpendicular deja 11,00 m de trazo dentro del cauce y se elige pasarela THEN sus extremos se proponen a 2,00 m de cada borde y la luz mostrada es 15,00 m: construible; con 11,01 m, 31 m y 60 m dentro del cauce, construible y sin `luz_maxima` (no hay largo máximo); si se cambia a vado, construible, sin aviso | Regla 13 (extremos; sin largo máximo) | automático |`

**B6. CA-48b** (fila entera)
Nuevo:
`| CA-48b | GIVEN un cruce perpendicular WHEN se elige pasarela con un extremo fuera de las formas del mapa estático, y otra con ese extremo movido dentro de otra forma (el cauce, una rambla o la depresión de la charca), cada una con el extremo seco, con 0,04, con 0,10 y con 0,80 m de agua hoy (`profundidad_visible_min_m` = 0,05) THEN en los ocho casos es construible, sin aviso por el agua, con la misma clase y el mismo código de motivo, y se puede confirmar; ninguno da `extremo_fuera_de_orilla_seca` | Regla 13 (sin orilla seca), regla 3 (se valida la física) | automático |`

**B7. CA-48e** (fila entera)
Nuevo:
`| CA-48e | GIVEN un vado sobre un lecho con pendiente ≤ `pendiente_max_grados` WHEN deja 15,00 m, 15,01 m y 60 m dentro del cauce THEN los tres son construibles, sin aviso y sin `longitud_vado` | Regla 13 (sin largo máximo) | automático |`

**B8. CA-48f**
Antiguo: `GIVEN una hondonada marcada como cruce con pasarela, con sus dos nodos en orilla seca WHEN se dibuja THEN los extremos de la pasarela son esos dos nodos y la luz se mide entre ellos`
Nuevo: `GIVEN una hondonada marcada como cruce con pasarela WHEN se dibuja THEN los extremos de la pasarela son los dos nodos del tramo y la luz se mide entre ellos; con un nodo dentro de una rambla del mapa estático, el mismo resultado`

**B9. CA-48g** (fila entera)
Nuevo:
`| CA-48g | GIVEN una pasarela de 12 m con las dos orillas a 100,00, una loma entre los extremos y `altura_pasarela_max_m` = 4 WHEN la loma está a 103,50 THEN F2 propone 4,00 m (tablero a 104,00) y es construible; con la loma a 103,80, propone 4,00 m y es construible (0,20 m sobre la loma, sin holgura mínima); con la loma a 104,10, no construible con `tablero_corta_terreno`; con el agua de hoy a 100,30 sobre los dos extremos, los mismos resultados | F2, regla 3 (se valida la física) | automático |`

**B10. CA-48h** (fila entera)
Nuevo:
`| CA-48h | GIVEN una pasarela confirmada sin empezar con el tablero a 101,00 sobre terreno a 100,00 WHEN termina una obra ajena que rellena bajo el tablero hasta 100,60 THEN no cambia; WHEN termina una que rellena hasta 101,01 [P-H3] THEN pasa a Bloqueado, con su marca y su motivo, y se emite 1 aviso; WHEN termina otra obra ajena que no la libera THEN sigue Bloqueado sin aviso nuevo; WHEN una obra deja ese terreno a 100,40 THEN vuelve a Confirmado sin empezar; GIVEN la misma pasarela WHEN una obra ajena rebaja el terreno bajo un pilar intermedio, o bajo un extremo THEN pasa a Bloqueado | Estados del plano confirmado; regla 3; caminos, regla 9 | automático (doble de obras) |`

**B11. CA-53f** (fila entera)
Nuevo:
`| CA-53f | GIVEN una pasarela construida con el tablero a 101,00 sobre terreno a 100,00 WHEN se dibuja un rellenar bajo ella hasta 101,01, o un corte que rebaja el terreno bajo un pilar intermedio (un caso por test) THEN la parte es construible con el aviso `pasarela_se_perdera`, con la madera de la pasarela; un relleno hasta 100,99, sin ese aviso | Regla 3; caminos, regla 9 | automático |`

**B12. CA-64f**
Antiguo: `THEN el plano es no construible por el cauce; con la rambla a 1 m de la huella, construible`
Nuevo: `THEN es construible, sin motivo ni aviso por el cauce`

**B13. CA-67c**
Antiguo: `THEN es no construible con el motivo `cauce_en_terraza``
Nuevo: `THEN es construible y no aparece `cauce_en_terraza``

**B14. CA-67d**
Antiguo: `THEN las plataformas son no construibles con el motivo `ancho_llano` (`ancho_llano_min_m` = 2)`
Nuevo: `THEN las plataformas llevan el aviso `ancho_llano` con su ancho (`ancho_llano_min_m` = 2), el contador de avisos cuenta una parte por escalón y se puede confirmar; con plataformas de 2,00 m o más, sin aviso`

**B15. CA-48c**
Antiguo: `WHEN se dibuja una edición del otro cuya huella comparte celdas del nodo con ese muro y con el encargo del primero THEN no hay `solape` ni `muro_en_huella` en esas celdas`
Nuevo: `WHEN se dibuja una edición del otro cuya huella comparte celdas del nodo con el encargo del primero y corta bajo la base de ese muro THEN no hay `solape` ni `muro_sin_apoyo` en esas celdas`

**B16. CA-78d** (fila entera)
Nuevo:
`| CA-78d | GIVEN un encargo de excavar cuyo corte entra en el cauce del río, otro que se abre a una hondonada seca hoy, un relleno ajeno contra la cara de un muro terminado, un corte ajeno bajo la base de ese muro, un acopio colocado sobre un camino y otro sobre una celda con 0,3 m de agua hoy WHEN se dibujan o se colocan THEN el primero es construible (el río es orografía); el segundo, construible sin aviso por el agua (ni `conexion_agua` ni otro); el relleno contra el muro, construible; el corte bajo su base, no construible (`muro_sin_apoyo`); el acopio sobre el camino entra en el plano con `acopio_corta_camino`; y el acopio sobre el agua entra en el plano | Reglas 3 y 24 (se valida la física) | automático |`

**B17. CA-78f**
Antiguo: `("el agua entrará al terminar el último corte")`
Nuevo: `("el agua entrará con la apertura")`

**B18. Criterios nuevos** (en el bloque de la herramienta de caminos los dos primeros y en el de terreno los demás)
- `| CA-88 | GIVEN una pasarela de 20 m entre terrenos a 100,00 y 102,00, camino de tierra con `pendiente_max_grados` = 15 WHEN los extremos se escriben a 0,5 m sobre su propio terreno (100,50 y 102,50) THEN construible y el cruce muestra 5,71°; con el alto a 105,85, construible; a 105,87 (más de 15°), no construible con `pendiente_tablero` | Regla 13 (tablero inclinado), regla 3 | automático |`
- `| CA-89 | GIVEN terreno llano sin forma del mapa estático ni hondonada WHEN se coloca una pasarela de 12 m con la subherramienta Pasarela y se cambia a vado un tramo de 10 m en Editar THEN los dos son construibles; Trazar no marca ningún cruce allí | Reglas 13 y 15 | automático |`
- `| CA-90 | GIVEN un acopio con 40 m³ de limo dentro del área de un nivelar WHEN se dibuja THEN es construible, el plano marca el acopio y el resumen dice que se vaciarán 40 m³ y a qué acopio irán; GIVEN un acopio que se coloca sobre un edificio o bajo el tablero de una pasarela THEN se rechaza con su motivo sin entrar en el plano | Reglas 3, 5 y 24 | automático |`
- `| CA-91 | GIVEN un relleno de 30 m³ con todo el limo en un acopio con agua, y un muro de madera de 2 m³ con toda la madera en un acopio con agua WHEN se dibujan THEN el resumen dice "hay 0" y el plano lleva "tierra que falta" y `material_insuficiente`; con el acopio sin agua, ningún aviso | Reglas 3 y 5 | automático |`
- `| CA-92 | GIVEN un muro de piedra terminado de un encargo terminado WHEN se abre su ficha y se pulsa "demoler muro" THEN el plano de terreno tiene el encargo de demolerlo, con su trabajo, la piedra que vuelve al acopio y el talud que lo sustituye; con un muro de un encargo sin terminar, la acción se ve desactivada con su motivo | Reglas 2 y 23 | automático |`

---

## C. Terraformación — `docs/10-sistemas/mundo/terraformacion/especificacion.md`

### Reglas 3, 5 y 7

**C1. Regla 3, orden mínimo, punto 1**
Antiguo: `     1. Las plantas de un tramo se retiran antes de que cambie (regla 13).`
Nuevo: `     1. Las plantas de un tramo se retiran antes de que cambie (regla 13), y los acopios que pisa su huella se vacían antes con su tramo de vaciado (regla 5).`

**C2. Regla 5, colocación del acopio**
Antiguo: `   - El jugador lo coloca donde quiera, salvo sobre un edificio o un camino, o dentro de la huella de un encargo sin terminar. Un acopio dentro de la huella de un encargo nuevo hace esa parte no construible, como un edificio.`
Nuevo (dos puntos):

- **Dónde se coloca.** El jugador lo coloca donde quiera, salvo sobre un edificio, bajo el tablero de una pasarela [P-T6] o dentro de la huella de un encargo sin terminar.
  - **Sobre un camino** sí se puede (decisión del usuario, 2026-11-25).
  - Esas celdas del camino quedan intransitables mientras esté el acopio, como cualquier obstáculo (`logistica/caminos`, regla 8), y vuelven a ser transitables al retirarlo.
  - El camino no se borra ni se parte. El plano lo avisa como efecto seguro del plan (`interfaz/herramientas-de-trazado`, regla 3).
- **Acopio pisado por una obra** (decisión del usuario, 2026-11-25; sustituye «hace esa parte no construible, como un edificio»).
  - **Validez.** Un encargo nuevo cuya huella pisa un acopio es construible: la obra lo vacía antes de cambiar esas celdas, como retira las plantas (regla 13).
  - **Tramo de vaciado.** El vaciado es un tramo del encargo y va antes que los tramos cuya huella toca el acopio (regla 3, punto 1).
  - **Adónde va lo que guarda.** Todo lo que guarda, también lo reservado y lo comprometido, se lleva con transporte a los demás acopios por cercanía, y conserva sus reservas. Se salta los acopios con agua y los que estén en la huella de un encargo sin terminar. Lo que no cabe va a uno automático (reglas 4 y 5).
  - **Coste.** El del transporte [P-T4].
  - **Con agua.** Mientras el acopio está con agua no sale nada de él. El tramo de vaciado está Bajo agua, con el criterio de lámina de la regla 14 sobre las celdas del acopio, y los tramos que dependen de él esperan.
  - **Al terminar.** Ya vacío, el acopio se retira, también si lo colocó el jugador, y su sitio queda para la obra.
  - Un acopio en la huella de un encargo sin terminar no recibe nada nuevo.
  - Se mantiene que dos encargos no se solapen (casos límite).

**C3. Regla 7, pared de roca: dos sustituciones**
- Antiguo: `Terminada, bloquea como un muro terminado (regla 9).`
  Nuevo: `Terminada, se trata como un muro terminado: solo impide el encargo que le quita el apoyo (regla 9).`
- Antiguo: `   - Una pared de roca no bloquea a un encargo que, en las celdas que comparte con ella, solo corta roca (la de su lado alto o la de debajo): ese encargo la rebaja o la retira`
  Nuevo: `   - Cortar la roca de una pared no le quita el apoyo: un encargo que, en las celdas que comparte con ella, corta roca (la de su lado alto o la de debajo) la rebaja o la retira`
  *(el resto del punto no cambia)*

### Regla 8: D3 y D4 como técnicos

**C4. Regla 8, Forma del talud**
- **D4.** Antiguo: `sea cual sea la tierra que llegue. Así la huella no cambia después de confirmar.`
  Nuevo: `sea cual sea la tierra que llegue. Así la huella no cambia después de confirmar. Es una simplificación técnica, no una limitación de juego: la tierra que llegará no se conoce al validar, y el menor ángulo da siempre un talud que se sostiene (decisión del usuario, 2026-11-25: se mantiene como técnico, D4).`
- **D3.** Antiguo: `(revisión del 2026-11-23, segunda: sin ese tope, una ladera casi tan empinada como el talud daría huellas de kilómetros).`
  Nuevo: `(revisión del 2026-11-23, segunda: sin ese tope, una ladera casi tan empinada como el talud daría huellas de kilómetros). `ancho_talud_max_m` es un tope técnico, no una regla física: acota el cálculo y el tamaño de la huella (decisión del usuario, 2026-11-25: se mantiene como técnico, D3).`
- **Parámetros**, fila de `ancho_talud_max_m`: la columna «Interactúa con» pasa de `F4, regla 8` a `F4, regla 8 (tope técnico, D3)`.

### Regla 9: muros terminados y demoler

**C5. Regla 9, «Terminados», sustituido por dos puntos**
Antiguo: el punto entero que empieza por `   - **Terminados** (elección del usuario, 2026-11-23). Un muro terminado, y una pared de roca, bloquean como un edificio:` y acaba en `En el MVP no se demuelen.`

Nuevo, primer punto:
- **Terminados: el apoyo** (decisión del usuario, 2026-11-25; sustituye el bloqueo por contacto del 2026-11-23). Un muro terminado y una pared de roca solo impiden el encargo que les quita el apoyo; los demás pueden tocarlos.
  - **Qué le quita el apoyo a un muro.** Que el encargo corte, en una celda del muro o en una vecina (también en diagonal):
    - por debajo de la cota de la base del segmento del muro en esa zona, por cualquiera de sus lados (lo descalza); o
    - en una celda vecina del lado alto, con lo que le quita la tierra que lo sostiene en pie [P-T1].
  - **Qué le quita el apoyo a una pared de roca.** Solo cortar tierra por debajo de su base, por ejemplo cuando la roca es un estrato a media altura (F4). Cortar su roca la rebaja o la retira (regla 7).
  - **Rellenar contra ellos** se puede, por cualquiera de sus lados. El relleno se apoya en la cara y no lleva talud contra ella. Si sube el lado alto por encima de la coronación, lo que pasa lleva talud desde la coronación, como en F5.
  - **Validez.** Un encargo que les quita el apoyo no es construible (regla 11), con el motivo `muro_sin_apoyo`.
  - **Excepciones** (no cuentan): los tramos de su propio encargo o lote, que se construyen contra ellos; los encargos del mismo camino; dentro de un nodo, los de un camino que comparte ese nodo (`logistica/caminos`, regla 6).

Nuevo, segundo punto:
- **Demoler** (decisión del usuario, 2026-11-25). El jugador puede encargar la demolición de un muro terminado cuyo encargo no está sin terminar, entero o por segmentos [P-T5].
  - **Qué es.** Un encargo de terraformación. Su huella son las celdas del muro y las del talud que lo sustituye.
  - **Trabajo.** `horas_demoler_muro_m2` del material por metro cuadrado de cara (F3) [P-T2].
  - **Material.** Va al acopio, como el del muro sin lados (regla 12).
  - **Si el muro contiene un desnivel** [P-T3]:
    - el encargo incluye el talud que lo sustituye: corta el lado alto con F4 hasta cumplir la regla 8, y su tierra va al acopio;
    - ese corte va antes de retirar el muro;
    - si el talud no aterriza, o pisaría o quitaría el apoyo a algo de la regla 11, la demolición no es construible.
  - **Al terminar** su último tramo, el muro deja de existir.
  - **No es deshacer.** Es otro encargo, con su coste (regla 12).

### Reglas 11, 12 y 14

**C6. Regla 11, Restricciones, primer punto**
Antiguo: `    - No se terraforma bajo un edificio: si la huella toca uno, hay que demolerlo antes. Lo mismo con un muro terminado o una pared de roca, que en el MVP no se demuelen (regla 9), salvo un encargo que solo corta roca en las celdas de la pared (regla 7).`
Nuevo: `    - No se terraforma bajo un edificio: si la huella toca uno, hay que demolerlo antes (se mantiene; decisión del usuario, 2026-11-25). Un muro terminado o una pared de roca no impiden trabajar contra ellos: solo el encargo que les quita el apoyo no es construible (regla 9). Un muro se puede demoler con su encargo (regla 9), y una pared de roca se rebaja cortando su roca (regla 7).`

**C7. Regla 11, pasarela**
Antiguo: `    - Bajo una pasarela construida o en obra, la obra puede cambiar el terreno mientras deje en toda ella la holgura de `logistica/caminos` y no rebaje el terreno bajo sus extremos (su regla 9); si no, la pasarela cuenta como pisada`
Nuevo: `    - Bajo una pasarela construida o en obra, la obra puede cambiar el terreno mientras el terreno no corte el tablero [P-H3] y no se rebaje el terreno bajo ninguno de sus pilares, también los de los extremos (`logistica/caminos`, regla 9: la pasarela cae solo si el tablero corta el terreno o un pilar pierde su apoyo; decisión del usuario, 2026-11-25); si no, la pasarela cuenta como pisada`
*(el resto del punto no cambia)*

**C8. Regla 12, Escalón abierto, última causa**
Antiguo: `        - cuando el talud pisaría un edificio, un camino, un muro, una pared de roca, un acopio, o la huella de otro encargo que no sea de su lote ni de su grupo de camino (regla 11).`
Nuevo: `        - cuando el talud pisaría un edificio, un camino o la huella de otro encargo que no sea de su lote ni de su grupo de camino, o le quitaría el apoyo a un muro o a una pared de roca (reglas 9 y 11). Un acopio no es causa: el cierre lo vacía como cualquier obra (regla 5). Si el acopio está con agua, el borde queda como escalón abierto con causa agua [P-T7].`

**C9. Regla 14, bajo agua**
Antiguo: `    - Bajo agua no se excava. Rellenar, elevar y levantar muros sí se puede: así se levanta un dique dentro del agua.`
Nuevo: `    - Bajo agua no se excava, ni se vacía un acopio con agua: su tramo de vaciado está Bajo agua mientras el acopio lo esté (regla 5). Rellenar, elevar y levantar muros sí se puede: así se levanta un dique dentro del agua.`

### Estados

**C10. Estados: cuatro sustituciones**
1. Encargo, fila de Bloqueado
   - Antiguo: `Una pasarela sin empezar que pierde su holgura bloquea su tramo de camino`
   - Nuevo: `Una pasarela sin empezar cuyo tablero queda cortando el terreno o con un pilar sin apoyo bloquea su tramo de camino`
2. Título de la tabla de tramos
   - Antiguo: `**Tramo** (también los de cierre y los de muro)`
   - Nuevo: `**Tramo** (también los de cierre, los de muro y los de vaciado)`
3. Tabla de tramos, fila de Bajo agua
   - Antiguo: `| Pendiente o En ejecución | Bajo agua | Es de corte y queda bajo agua (regla 14) |`
   - Nuevo: `| Pendiente o En ejecución | Bajo agua | Es de corte y queda bajo agua (regla 14), o es de vaciado y su acopio está con agua (regla 5) |`
4. Párrafo «Muro»
   - Antiguo: `que solo se retira si se queda sin lados al cancelar su encargo (regla 12).`
   - Nuevo: `que solo se retira si se queda sin lados al cancelar su encargo (regla 12) o si lo demuele un encargo de demoler (regla 9).`

### Interacción, F3 y parámetros

**C11. Interacción con otros sistemas, fila de logistica/caminos y construccion/edificios**
Antiguo: `| Dónde hay edificios y caminos | Tramos que borran caminos;`
Nuevo: `| Dónde hay edificios y caminos | Tramos que borran caminos; acopios colocados sobre un camino, que dejan esas celdas intransitables (regla 5);`

**C12. F3 y parámetros** (solo con la opción recomendada de P-T2)
- Fórmula
  - Antiguo: `+ A_muro × horas_muro_m2[material] + n_plantas × horas_retirar_planta``
  - Nuevo: `+ A_muro × horas_muro_m2[material] + A_demolido × horas_demoler_muro_m2[material] + n_plantas × horas_retirar_planta``
- Filas nuevas en las variables de F3:
  - `| horas_demoler_muro_m2[material] | float | 0,5–20 | h/m² | data/ | Trabajo de demoler un metro cuadrado de cara de muro, según el material (regla 9) |`
  - `| A_demolido | float | ≥ 0 | m² | calculado | Superficie de cara de muro que demuele el tramo |`
- Fila nueva en Parámetros:
  - `| `horas_demoler_muro_m2` (madera / piedra) | 1 / 2 | 0,5–20 | Nadie demuele un muro | Demoler sale gratis | F3, regla 9 |`

### Casos límite

**C13. Casos límite: tres sustituciones**
1. Muro o pared de roca
   - Antiguo: `- **Si la huella de un encargo toca un muro terminado o una pared de roca ajenos:** no es construible (regla 9).`
   - Nuevo: `- **Si un encargo toca un muro terminado o una pared de roca ajenos:** es construible si no les quita el apoyo, y rellenar contra ellos se puede. Si excava bajo su base o, en un muro, junto a su lado alto, no es construible (regla 9). Para quitar un muro hay que demolerlo con su encargo (regla 9).`
2. Acopios
   - Antiguo: `- **Si el jugador no ha colocado ningún acopio:** se crea uno automático (regla 5).`
   - Nuevo: el mismo punto, y añadir detrás dos:
     - **Si la huella de un encargo pisa un acopio:** es construible. La obra lo vacía antes con su tramo de vaciado y lo retira; con el acopio con agua, el vaciado espera Bajo agua (regla 5).
     - **Si el jugador coloca un acopio sobre un camino:** se acepta. Esas celdas del camino quedan intransitables mientras esté, sin partirlo (regla 5).
3. Cierre que no se puede hacer
   - Antiguo: `(bajo agua, sin tierra, entre dos caminos, con un talud que no aterriza o sobre algo que no se puede pisar, también un acopio):`
   - Nuevo: `(bajo agua, sin tierra, entre dos caminos, con un talud que no aterriza, sobre algo que no se puede pisar o quitando el apoyo a un muro o una pared de roca; un acopio, solo si está con agua [P-T7]):`

### Requisitos de interfaz, referencias y preguntas

**C14. Requisitos de interfaz: tres sustituciones y un punto nuevo**
1. Antes de confirmar
   - Antiguo: `plantas que se retirarán y el acopio al que irá el excedente.`
   - Nuevo: `plantas que se retirarán, los acopios que la obra vaciará con lo que guardan, y el acopio al que irá el excedente.`
2. Escalón abierto
   - Antiguo: `dice su causa (agua, sin tierra, entre caminos, talud que no aterriza o lo que pisaría)`
   - Nuevo: `dice su causa (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría, o el muro o la pared de roca a los que quitaría el apoyo)`
3. Acopios
   - Antiguo: `- **Acopios:** se pueden colocar a mano (regla 5).`
   - Nuevo: `- **Acopios:** se pueden colocar a mano, también sobre un camino, y su ficha dice que lo corta (regla 5).` *(el resto del punto no cambia)*
4. Punto nuevo, detrás de Acopios
   - `- **Muros:** su ficha muestra el material, las cotas y el estado, y ofrece "demoler muro" si está terminado y su encargo no está sin terminar (regla 9; `interfaz/herramientas-de-trazado`, regla 23).`

**C15. Referencias cruzadas, fila de logistica/caminos**
Antiguo: `pasarela y su holgura (regla 9)`
Nuevo: `pasarela: tablero que no corta el terreno y pilares con apoyo (regla 9); celdas intransitables bajo un acopio (regla 8)`

**C16. Preguntas abiertas: entrada nueva**
Nuevo:
`9. ~~Reglas que no son física~~. Cerrada el 2026-11-25 (decisiones del usuario: «la única limitación es la física»). Muros y paredes de roca solo bloquean lo que les quita el apoyo, y hay encargo de demoler (reglas 7, 9, 11 y 12); una obra vacía el acopio que pisa, un acopio puede ir sobre un camino y se mantiene que dos encargos no se solapen (regla 5); la pasarela cae solo si el tablero corta el terreno o un pilar pierde su apoyo (regla 11); D3 y D4 se mantienen como técnicos (regla 8); se mantiene "no se terraforma bajo un edificio". D2 (excavar bajo agua somera) queda sin decisión.`

---

## D. Terraformación — `pruebas.md`

**D1. CA-48** (fila entera)
Nuevo:
`| CA-48 | GIVEN un muro terminado de 2 m (base 100, coronación 102, lado alto al este) WHEN se valida un encargo ajeno que (a) rellena contra su cara por el lado bajo hasta 101; (b) rellena el lado alto hasta 102,5 compartiendo celdas con el muro; (c) corta en una celda del muro por debajo de 100; (d) corta en una celda vecina del lado bajo por debajo de 100; (e) corta en una celda vecina del lado alto (un test por caso) THEN (a) y (b) son construibles (en (b), lo que pasa de la coronación lleva talud); (c), (d) y (e) no, con `muro_sin_apoyo`; y en (c)–(e), los tramos de su propio encargo, de su lote o de un encargo del mismo camino sí son construibles | Reglas 9 y 11 | automático (consulta) |`

**D2. CA-86b** (fila entera)
Nuevo:
`| CA-86b | GIVEN la pared de roca de CA-86a WHEN se valida un encargo ajeno que rellena en alguna de sus celdas THEN es construible; GIVEN una pared de roca de 1 m sobre un estrato de limo WHEN un encargo ajeno corta el limo bajo su base THEN no es construible, con `muro_sin_apoyo` | Reglas 7 y 9 | automático (consulta) |`

**D3. CA-41**
Antiguo: `(f) un muro o una pared de roca; (g) un acopio con contenido;`
Nuevo: `(f) un cierre que le quitaría el apoyo a un muro o a una pared de roca; (g) un acopio con agua [P-T7];`
Y al final de la fila, antes de «Un borde en el cauce…», añadir: `con un acopio con contenido y sin agua en lugar de (g), el cierre se encarga y vacía antes el acopio.`

**D4. CA-72**
Antiguo: `y un encargo ajeno vecino que no comparte ninguna de esas celdas es construible`
Nuevo: `y un encargo ajeno vecino que no comparte ninguna de esas celdas y no le quita el apoyo (rellena, o corta fuera de sus celdas vecinas) es construible`

**D5. CA-78**
Antiguo: `THEN dentro del nodo no solapan y sus muros no se bloquean; fuera, sí`
Nuevo: `THEN dentro del nodo no solapan y ninguno quita el apoyo a los muros del otro; fuera, solapan, y un corte que quita el apoyo a un muro del otro no es construible`

**D6. Pasarela: CA-65g, CA-87a y CA-87b**
- **CA-65g**
  - Antiguo: `el terreno a 102 m y `altura_pasarela_min_m` 2 WHEN un encargo ajeno termina un relleno bajo ella hasta 103,01 m, o hasta 103,00 m (un test por caso) THEN con 103,01`
  - Nuevo: `el terreno a 102 m WHEN un encargo ajeno termina un relleno bajo ella hasta 105,01 m [P-H3], o hasta 104,99 m (un test por caso) THEN con 105,01`
  - En la misma fila, `con 103,00, el tramo no cambia` pasa a `con 104,99, el tramo no cambia (no hay holgura mínima)`.
- **CA-87a**
  - Antiguo: `(`altura_pasarela_min_m` 2) WHEN se valida un relleno bajo ella hasta 103,00 m`
  - Nuevo: `WHEN se valida un relleno bajo ella hasta 104,99 m`
- **CA-87b**
  - Antiguo: `hasta 103,01 m, o un corte que rebaja el terreno bajo uno de sus extremos`
  - Nuevo: `hasta 105,01 m, o un corte que rebaja el terreno bajo uno de sus pilares, intermedio o de un extremo`

**D7. Criterios nuevos**
- `| CA-94a | GIVEN un muro de piedra terminado de 10 m y 1,5 m de alto (`material_muro_por_m2` 0,5) con el lado bajo rellenado hasta la coronación WHEN termina su encargo de demoler THEN el muro deja de existir, el acopio recibe 7,5 m³ de piedra, no hay talud y CA-05b cuadra | Regla 9 (demoler) | automático (doble de obras) |`
- `| CA-94b | GIVEN un muro de 1,5 m que contiene limo (25°) en llano WHEN se valida su demolición THEN incluye un talud que corta el lado alto con 3,22 m (± una celda) de ancho, su tierra va al acopio y ese corte va antes de retirar el muro; con un edificio en la franja del talud, no es construible [P-T3] | Regla 9 (demoler), F4 | automático (consulta) |`
- `| CA-94c | GIVEN un muro cuyo encargo no ha terminado WHEN se pide demolerlo THEN se rechaza con su motivo | Regla 9 (demoler) | automático (consulta) |`
- `| CA-94d | GIVEN un acopio con 40 m³ de limo, 10 de ellos reservados para un relleno ajeno, dentro de la huella de un nivelar, y otro acopio con sitio a 50 m WHEN se valida y se ejecuta THEN es construible; el tramo de vaciado va antes que los tramos que tocan el acopio; los 40 m³ llegan al otro acopio con transporte y los 10 siguen reservados para el mismo relleno; el acopio vaciado se retira, también si era del jugador; y CA-05a cuadra en cada paso | Reglas 3 y 5 (acopio pisado) | automático (doble de obras) |`
- `| CA-94e | GIVEN el caso de CA-94d con 70 mm de agua sobre el acopio pisado WHEN se ejecuta THEN el tramo de vaciado está Bajo agua con su marca, no sale nada y los tramos que tocan el acopio no empiezan; cuando el agua baja de `profundidad_visible_min_m`, se vacía | Reglas 5 y 14 | automático (doble de obras) |`
- `| CA-94f | GIVEN un camino construido y un acopio que el jugador coloca sobre 2 de sus celdas WHEN se aplica THEN se acepta, esas 2 celdas son intransitables (consulta de caminos) y el camino no está Partido; al retirar el acopio vacío, vuelven a ser transitables | Regla 5 (sobre un camino) | automático (doble de obras) |`
- `| CA-94g | GIVEN un acopio dentro de la huella de un encargo sin terminar, y un excedente cuyo acopio más cercano es ese WHEN termina el tramo THEN el excedente va al siguiente por cercanía | Regla 5 | automático (doble de obras) |`
- **CA-35**, con P-T2 (a): añadir a la lista de datos inválidos `un `horas_demoler_muro_m2` negativo`.

---

## Coherencia revisada

- **Dentro de cada documento.** Se han revisado todas las apariciones de: orilla seca, luz, `longitud_vado`, `altura_pasarela_min_m`, pilar, cauce en terraza, `ancho_llano`, «último corte», acopio en la huella, y muros que bloquean. Lo que no aparece arriba no cambia; por ejemplo, la propuesta de F2 sigue mirando el terreno y no el agua.
- **Con `logistica/caminos` (en `main`).** Ya quitó la orilla seca, y los extremos de este texto coinciden con su regla 9, «Extremos». Siguen allí cinco cosas que contradicen este paquete y que su sesión tiene que cambiar:
  - «Fuera de un cauce… no se puede poner un vado ni una pasarela»;
  - `luz_pasarela_max_m`, `longitud_vado_max_m` y la garantía de cruce;
  - la holgura `altura_pasarela_min_m` en toda la longitud;
  - pasarela sobre edificios o acopios con altura libre, cuando ahora no puede pasar sobre ellos a ninguna altura;
  - pilares que no pueden caer sobre un camino, cuando ahora la herramienta los recoloca.
- **Con `mundo/generacion-del-mapa`.** Sobran la garantía de cruce y V11 (memoria: «el límite es la separación de los pilares»). La fila de interacción «celdas de cauce donde se admite un vado o una pasarela» también queda sin efecto.

## Preguntas

- **[P-H1] Cómo se mide la altura de un tablero inclinado.**
  - (a) *(recomendada)* Cada extremo sobre su propio terreno, con el rango `altura_pasarela_min_m`–`altura_pasarela_max_m` en cada uno.
  - (b) Se conserva una sola altura sobre la orilla más alta y la inclinación se da como un segundo valor.
- **[P-H2] Un camino bajo la pasarela más ancho que `separacion_pilares_m`.**
  - (a) *(recomendada)* No es construible: la separación de los pilares es el límite físico.
  - (b) Se permite un vano mayor justo sobre el camino.
- **[P-H3] Un relleno ajeno que llega al tablero.**
  - (a) *(recomendada)* La pasarela se pierde, con el aviso de efecto seguro, como hasta ahora.
  - (b) Esa parte del relleno no es construible.
  - Hay que alinearlo con el texto final de caminos.
- **[P-H5] Aviso al poner un acopio sobre un camino.**
  - (a) *(recomendada)* Aviso `acopio_corta_camino`, como efecto seguro del plan.
  - (b) Sin aviso: se ve en el mundo.
- **[P-H6] Dónde está «demoler muro».**
  - (a) *(recomendada)* En la ficha del muro, con Ctrl+clic en la herramienta de terreno o clic sin herramienta.
  - (b) Una subherramienta propia de la herramienta de terreno.
- **[P-T1] Qué es «excavar del lado alto».**
  - (a) *(recomendada)* Cualquier corte en una celda vecina del lado alto.
  - (b) Solo los cortes por debajo de la base, por cualquier lado, lo que permite dejar el muro exento.
- **[P-T2] Trabajo de demoler.**
  - (a) *(recomendada)* Parámetro nuevo `horas_demoler_muro_m2` por material.
  - (b) El mismo `horas_muro_m2`.
  - (c) Sin trabajo: solo el transporte del material.
- **[P-T3] Demoler un muro que contiene un desnivel.**
  - (a) *(recomendada)* El encargo incluye el talud que corta el lado alto (F4). Si no aterriza o pisaría algo, la demolición no es construible.
  - (b) El talud rellena el lado bajo.
  - (c) Queda un escalón abierto.
- **[P-T4] Coste de vaciar un acopio pisado.**
  - (a) *(recomendada)* Solo el transporte, como «vaciar acopio».
  - (b) Además, un trabajo por m³ con un parámetro nuevo.
- **[P-T5] Qué se demuele.**
  - (a) *(recomendada)* El muro entero o los segmentos contiguos que se elijan.
  - (b) Solo el muro entero.
- **[P-T6] Acopio bajo el tablero de una pasarela.**
  - (a) *(recomendada)* Se rechaza, simétrico a «la pasarela no pasa sobre acopios por ahora».
  - (b) Se permite.
- **[P-T7] Cierre de una cancelación que pisaría un acopio.**
  - (a) *(recomendada)* Lo vacía como cualquier obra. Si el acopio está con agua, el borde queda como escalón abierto con causa agua.
  - (b) El acopio sigue siendo causa de escalón abierto.

---

```
## Informe de sesión: admin-prop
Rama: sesion/admin-prop · Commits: 0 · Árbol limpio: sí
Hecho: Propuesta de texto, lista para aplicar en modo admin, de los cambios del 2026-11-25 («la única limitación es la física») en herramientas-de-trazado y terraformación (especificación y pruebas): 33 cambios en herramientas, 18 en su pruebas.md, 16 en terraformación y 7 en su pruebas.md, más 12 preguntas con opción recomendada. Solo lectura; no se ha escrito nada.
Para la principal:
- Índices o agregados: ninguno (los dos documentos siguen aprobados). Al aplicar, actualizar `fecha`, añadir la entrada en el revisiones.md de cada sistema y pasar a «Preguntas abiertas» las [P-xx] que no se contesten. Si existe el registro TR o data/, quitar `luz_pasarela_max_m` y `longitud_vado_max_m`; si se acepta P-T2 (a), añadir `horas_demoler_muro_m2`.
- Propagaciones: logistica/caminos, regla 9 (vado y pasarela en cualquier sitio; sin luz ni largo de vado; sin garantía de cruce; tablero que no corta el terreno e inclinado hasta `pendiente_max_grados`; cae solo si pierde un apoyo; sobre caminos con `altura_libre_min_m` y pilares recolocados; nunca sobre edificios ni acopios), F5 (cota inferior de A_pilares) y regla 8 (acopio sobre camino = celdas intransitables). generacion-del-mapa: retirar la garantía de cruce y V11, y la fila «celdas de cauce donde se admite un vado o una pasarela».
- Memoria: nada nuevo, salvo las respuestas a P-H1…P-T7 cuando lleguen.
- Pendiente: respuestas a las 12 preguntas; D1 (rango de altura de la pasarela desde el material), D2 y D6 siguen sin decisión.
```
