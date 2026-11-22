---
titulo: Terraformación
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---

# Terraformación

## Resumen

Permite al jugador allanar, excavar, elevar y levantar muros (con un atajo para terrazas) mediante encargos que los colonos ejecutan por tramos. Cada tramo terminado cambia el relieve para siempre y el agua lo sigue. La tierra ni se crea ni se pierde: se excava, se acopia y se rellena con su sustrato y su suelo. La roca sale como piedra.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP (bloque fundacional, completa)` · Depende de: `mundo/generacion-del-mapa, agua/hidrologia, construccion/obras (modo de validación), produccion/recursos-y-materiales y logistica/transporte (provisional)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece`

## Origen en la descripción

- §4 Terraformación: allanar, excavar, elevar, terrazas y muros verticales, con trabajo de colonos; lenta, costosa y permanente.
- §4: las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego.
- Pilar 3 (nada desaparece): toda intervención tiene consecuencias.
- Mapa de sistemas: terraformación completa en el MVP y parte del bloque fundacional (usuario, 2026-11-21).

## Visión general

La terraformación permite al jugador cambiar el relieve del valle de forma permanente: allanar, excavar, elevar, hacer terrazas con muros de contención y abrir zanjas (§4; B: world-generation, "Terraformación"). El jugador no mueve tierra: dibuja el terreno que quiere, con una altura objetivo, y los colonos lo ejecutan con trabajo y herramientas a través de `construccion/obras`. Es lenta, costosa y permanente.

La tierra no aparece ni desaparece (pilar 3; elección del usuario, 2026-11-21). Lo excavado es tierra, o piedra si es roca, y hay que llevarla a algún sitio. Elevar o rellenar consume tierra traída de otra parte. La tierra lleva consigo su sustrato y su suelo: subir la capa fértil de la llanura a una terraza es posible, pero deja más pobre el sitio de donde sale (elección del usuario, 2026-11-21).

Cada cambio de altura entra en vigor en cuanto se termina una parte de la obra, y el agua lo sigue (`agua/hidrologia`, regla 13). Una zanja más baja que el terreno se convierte en cauce, una depresión en charca y un terraplén en dique. Por eso es una de las herramientas centrales del juego.

La tierra suelta no se sostiene en vertical: un talud sin muro se queda con la pendiente que aguanta su material. Las paredes verticales necesitan un muro de contención de madera o piedra, que es parte de la terraformación (elección del usuario, 2026-11-21).

Los canales más estrechos que la resolución del terreno no son terraformación sino `agua/obras-hidraulicas`, que los trata como objetos sobre el terreno. Es la propuesta del análisis R-04/R-06, a confirmar con el spike. En el MVP el agua no erosiona el terreno.

## Fantasía del jugador

El jugador dibuja el terreno que quiere y ve cómo los colonos lo hacen real, palada a palada. Lo satisfactorio llega cuando la última parte de una zanja se abre y el agua entra sola, siguiendo el camino que él trazó (pilar 1; pilar 2: no se ordena al agua, se cambia el relieve). La tierra que sale de excavar una charca levanta el dique de al lado: nada se tira, todo va a algún sitio (pilar 3).

A largo plazo, la terraformación es la firma de la colonia en el paisaje. Una ladera aterrazada, levantada escalón a escalón durante años, con sus muros de piedra y su verde en cada nivel, cuenta desde lejos cuánto trabajo hay detrás y que ese trabajo es permanente (B: world-generation, "Construir terrazas en pendientes").

Momento de referencia: el jugador baja la altura objetivo de una franja de la llanura, los colonos cavan y, al terminar el último tramo, el agua del meandro abandonado vuelve a correr hacia los campos.

## Diseño detallado
### Reglas

1. **Herramientas** (B: world-generation, "Terraformación"):
   - **Allanar:** iguala un área a la altura objetivo.
   - **Excavar:** baja hasta la altura objetivo. Una zanja es una excavación alargada.
   - **Elevar:** sube hasta la altura objetivo.
   - **Muro de contención:** una pared vertical en un borde. Un encargo de área puede llevar muro en su borde en vez de talud. Dibujado solo, es un escalón lineal: el mismo encargo incluye el muro y el corte o el relleno de sus dos lados (regla 9).
   - **Terrazas (atajo):** sobre una ladera, genera de una vez los encargos de allanar, elevar y muro para una serie de escalones con la altura que elija el jugador. Es solo una forma de dibujar más rápido (regla 10).
   - **Plano inclinado (atajo):** un encargo cuya altura objetivo varía entre dos bordes (`interfaz/herramientas-de-trazado`, F1). Su superficie de tierra cumple la regla 8 como cualquier otra.

   La altura objetivo se toma de un punto del mapa y se ajusta a mano (B: world-generation).
2. **Encargo.** Lo que el jugador dibuja es un encargo: un área con la altura objetivo de cada punto. Se ve como un plano sobre el terreno y no cambia nada hasta que se ejecuta. Lo ejecuta `construccion/obras` con colonos. En el modo de validación (ciclo 7 del mapa de sistemas) se aplica directamente, sin colonos.
3. **Por tramos.** El encargo se divide en tramos de `tamano_tramo_m`. Cada tramo terminado cambia la altura de una vez, y hidrología responde enseguida (`agua/hidrologia`, regla 13). El orden de los tramos lo decide obras.
4. **Balance de tierra (pilar 3; elección del usuario, 2026-11-21).**
   - Excavar produce tierra, en metros cúbicos.
   - Elevar y rellenar consumen tierra.
   - Dentro de un mismo encargo, la tierra de lo excavado se usa primero en lo que se eleva.
   - El excedente va al **acopio** más cercano: un montón visible en el suelo, que el jugador puede colocar donde quiera.
   - Si falta tierra, el tramo espera hasta que llegue de un acopio o de otra excavación.
   - Ni se crea ni se pierde tierra.
5. **Capa y fondo.** Cada punto tiene una capa superficial de `espesor_capa_m` y un fondo debajo, tal como los entrega generación (`mundo/generacion-del-mapa`, regla 5; por ejemplo, limo sobre la grava del antiguo lecho en la llanura). Al excavar más hondo que la capa, aflora el fondo. Lo que se rellena forma una capa nueva con el sustrato de la tierra traída.
6. **La tierra lleva su suelo (elección del usuario, 2026-11-21).** Al moverla viajan su sustrato y su suelo; las propiedades del suelo son de `mundo/suelo`, que las define. Lo rellenado toma el sustrato y el suelo de la tierra traída. Lo excavado queda con lo que hay debajo, que es más pobre.
7. **Roca (elección del usuario, 2026-11-21).**
   - Se excava con `factor_trabajo_roca` veces más trabajo. En el MVP no exige herramienta; el requisito de herramienta de cantero entra con `produccion/herramientas` (elección del usuario, 2026-11-21).
   - Lo que sale es piedra, un recurso, y no tierra.
   - La piedra no sirve de relleno: sirve para construir, por ejemplo muros.
8. **Taludes.** La tierra sin muro no puede tener más pendiente que `angulo_talud_max_grados` de su sustrato. El encargo añade solo el talud necesario en los bordes, y el plano lo muestra con su coste. La roca se sostiene en vertical.
   - **Huella** (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22; precisada en su tercera revisión): hacia el terreno libre, los taludes y muros que añade un encargo quedan fuera del área dibujada. Contra un camino con "respetar caminos" (regla 11) quedan dentro del área, del lado del encargo, y se descuentan de lo que queda nivelado. La huella del encargo es el área más los taludes y muros que quedan fuera, y las restricciones de la regla 11 y el solape se comprueban con la huella. La huella de un lote de terraza es la unión de las de sus encargos (regla 10).
   - Una superficie nueva de tierra (la del interior de un plano inclinado, por ejemplo) más empinada que `angulo_talud_max_grados` de su sustrato y sin muro no es construible. La ladera natural que el encargo no toca no cuenta.
9. **Muros de contención (elección del usuario, 2026-11-21).**
   - Permiten un desnivel vertical de hasta `altura_muro_max_m` según su material (madera o piedra).
   - Cuestan material por metro cuadrado (`material_muro_por_m2`).
   - Se construyen antes que el corte o el relleno de al lado.
   - En el MVP no se deterioran.
10. **Las terrazas no son una entidad (elección del usuario, 2026-11-21).** La herramienta de terrazas solo crea encargos normales de allanar, elevar y muro. Los crea como un **lote**: entre ellos no cuenta el solape, cada muro va antes que el corte y el relleno de al lado (regla 9), y se cancelan juntos (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22). Cuando terminan, el mundo no guarda que aquello fue una terraza: solo quedan alturas, sustrato, suelo y muros. Que un escalón retenga agua, tenga su propia humedad o su propio microclima sale de la simulación (hidrología, suelo, clima) por su forma plana y su borde, igual que en cualquier otro sitio llano (B: water, "Terrazas", reinterpretado).
11. **Restricciones.**
    - No se terraforma bajo un edificio: hay que demolerlo antes.
    - Sobre un camino sí se puede (elección del usuario, 2026-11-22; lo detalla `logistica/caminos`, regla 12):
      - la terraformación que encarga un camino nunca lo borra;
      - con la opción **"respetar caminos"**, el camino, también si está en obra, es un borde duro: el encargo no cambia el terreno bajo el camino ni al otro lado, y los taludes, muros y rampas quedan del lado del encargo;
      - sin ella, el encargo borra solo la parte del camino que pisa su huella (regla 8), y el camino se parte.
    - No se toca el terreno a menos de `margen_borde_rio_m` de los puntos de entrada y salida del río, para que el agua siga entrando y saliendo del mapa. Se comprueba con la huella (regla 8).
    - No hay límite de profundidad ni de altura respecto al terreno original: solo limitan el trabajo y la tierra disponible (elección del usuario, 2026-11-21).
12. **Permanencia.** Lo terminado no se deshace. Para volver atrás hay que hacer otro encargo, con su coste. Cancelar un encargo deja los tramos terminados y la tierra ya acopiada.
13. **Plantas en el área (elección del usuario, 2026-11-21).** Se retiran antes de cavar y dejan el producto que defina `ecologia/vegetacion`, leña o biomasa (pilar 3). El plano avisa de cuántas hay.
14. **Determinismo.** Los encargos son comandos (del jugador, de un mod o del modo de validación). Con el mismo estado y los mismos comandos, el resultado es el mismo.
15. **Fuera del MVP:** erosión por el agua (`agua/hidrologia`, regla 16) y deterioro de los muros.

### Estados y transiciones

**Encargo**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Plano | En curso | El jugador lo confirma |
| Plano | — (se borra) | El jugador lo descarta |
| En curso | Terminado | Todos sus tramos están terminados |
| En curso | Cancelado | El jugador lo cancela: lo hecho se queda |

**Tramo**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Pendiente | En ejecución | Obras le asigna colonos |
| En ejecución | Terminado | Se completa su trabajo: la altura cambia de una vez |
| En ejecución | Esperando tierra | Le falta tierra para elevar o rellenar |
| Esperando tierra | En ejecución | Llega la tierra |
| En ejecución | Inundado | Hidrología marca el sitio con agua visible: bajo el agua no se cava |
| Inundado | En ejecución | Baja el agua |

### Interacción con otros sistemas

| Sistema | Entra a terraformación | Sale de terraformación | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Altura y sustrato iniciales | — | Generación |
| construccion/obras | Avance de los tramos (trabajo y colonos) | Encargos y tramos | Terraformación: qué cambia. Obras: quién y cuándo |
| agua/hidrologia | Sitios con agua (pausan tramos) | Cambios de altura | Terraformación: el cambio. Hidrología: la respuesta |
| mundo/suelo | Propiedades del suelo que viajan con la tierra | Movimientos de tierra | Suelo |
| produccion/recursos-y-materiales | — | Tierra y piedra producidas; tierra, madera y piedra consumidas | Recursos (definición) |
| logistica/transporte | Tierra entregada | Pedidos de tierra entre acopios y tramos | Transporte |
| ecologia/vegetacion | Producto de las plantas retiradas | Plantas retiradas del área | Vegetación |
| logistica/caminos, construccion/edificios | Dónde hay edificios y caminos | Tramos que borran caminos | Ellos |
| interfaz/herramientas-de-trazado | Dibujo del jugador | Plano, coste y balance | Interfaz (base de trazado) |

## Fórmulas

Simplificación deliberada: no hay esponjamiento. 1 m³ excavado es 1 m³ de relleno, para que el balance de tierra sea exacto y legible. La celda (A_celda) la fija el ADR del spike R-01/R-04/R-06.

### F1. Volúmenes de un tramo

La fórmula se define como:

`V_corte = Σ max(0, h − h_objetivo) × A_celda` · `V_relleno = Σ max(0, h_objetivo − h) × A_celda`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h | float | — | m | calculado | Altura actual de cada celda del tramo |
| h_objetivo | float | — | m | calculado | Altura objetivo del encargo en esa celda, con el talud de F4 |
| A_celda | float | > 0 | m² | calculado | Superficie de una celda (→ ADR) |
| V_corte, V_relleno | float | ≥ 0 | m³ | calculado | Volumen a quitar y a poner |

El corte se separa en `V_corte_tierra` (lo que está en capa o fondo de tierra) y `V_corte_roca` (lo que está en roca).

**Rango de salida:** de 0 al volumen del tramo; nunca negativo.
**Ejemplo:** bajar 1 m una zanja de 2 × 50 m da V_corte = 100 m³.

### F2. Balance de tierra del encargo

La fórmula se define como:

`excedente = V_corte_tierra − V_relleno` · `piedra_producida = V_corte_roca`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| V_corte_tierra | float | ≥ 0 | m³ | calculado | Suma de F1 en tierra de todos los tramos |
| V_corte_roca | float | ≥ 0 | m³ | calculado | Suma de F1 en roca |
| V_relleno | float | ≥ 0 | m³ | calculado | Suma de F1 de relleno |

**Rango de salida:** excedente positivo va al acopio; negativo es tierra que hay que traer (regla 4). La piedra no rellena (regla 7).
**Ejemplo:** una charca de 300 m³ junto a un dique de 250 m³ deja 50 m³ al acopio.

### F3. Trabajo de un tramo

La fórmula se define como:

`trabajo = V_corte_tierra × horas_excavar_m3 + V_corte_roca × horas_excavar_m3 × factor_trabajo_roca + V_relleno × horas_rellenar_m3 + A_muro × horas_muro_m2`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| horas_excavar_m3 | float | 0,5–8 | h/m³ | data/ | Trabajo por metro cúbico excavado en tierra |
| factor_trabajo_roca | float | 2–20 | — | data/ | Cuántas veces cuesta más la roca |
| horas_rellenar_m3 | float | 0,2–4 | h/m³ | data/ | Trabajo por metro cúbico rellenado |
| horas_muro_m2 | float | 1–20 | h/m² | data/ | Trabajo por metro cuadrado de muro |
| A_muro | float | ≥ 0 | m² | calculado | Superficie de muro del tramo |

**Rango de salida:** ≥ 0 horas de trabajo de un colono. Lo que cambie el rendimiento de cada colono (habilidad, herramientas) es de `colonos/trabajo` y `construccion/obras`, no de aquí.
**Ejemplo:** con 2 h/m³, la zanja de 100 m³ en tierra cuesta 200 horas: unos 25 días-colono de 8 horas.

### F4. Talud sin muro

La fórmula se define como:

`ancho_talud = Δh / tan(angulo_talud_max_grados[sustrato])`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Δh | float | ≥ 0 | m | calculado | Desnivel en el borde del encargo |
| angulo_talud_max_grados[sustrato] | float | 10–90 | ° | data/ | Pendiente máxima que aguanta el sustrato; 90 en roca |

**Rango de salida:** de 0 (roca) a Δh / tan(10°) ≈ 5,7 × Δh. El mínimo de 10° evita la división por cero.
**Ejemplo:** 2 m de desnivel en limo a 25° dan 4,3 m de talud.

### F5. Muro

La fórmula se define como:

`Δh_borde ≤ altura_muro_max_m[material]` · `material = A_muro × material_muro_por_m2[material]`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| Δh_borde | float | ≥ 0 | m | calculado | Desnivel que sostiene el muro |
| altura_muro_max_m[material] | float | 0,5–5 | m | data/ | Altura máxima por material (madera, piedra) |
| material_muro_por_m2[material] | float | 0,05–1 | m³/m² | data/ | Material por metro cuadrado de muro |

**Rango de salida:** se cumple o no. Un desnivel mayor que el máximo se resuelve con talud encima o con varios escalones, y el plano lo muestra como un ajuste ("ajustada" en `interfaz/herramientas-de-trazado`, regla 3).
**Ejemplo:** 30 m de muro de piedra de 1,5 m dan 45 m²; con 0,5 m³/m², son 22,5 m³ de piedra.

## Casos límite

- **Si dos encargos se solapan** (sus huellas, regla 8): no se permite, salvo entre los encargos de un mismo lote de terraza (regla 10). El plano avisa, y hay que cancelar el que está en curso o esperar a que termine (elección del usuario, 2026-11-21).
- **Si un encargo no cambia nada** (altura objetivo igual a la actual): trabajo 0, y se da por terminado al confirmarlo. La herramienta no deja confirmarlo (`interfaz/herramientas-de-trazado`, regla 5); este caso queda para encargos de un mod o del modo de validación.
- **Si un tramo está bajo agua permanente** (por ejemplo, el cauce): no avanza nunca (tramo inundado). Para excavar en el cauce hay que desviar antes el agua. El plano avisa de los tramos que están bajo el agua.
- **Si un tramo deja una depresión sin salida:** se convierte en charca por las reglas de `agua/hidrologia`.
- **Si una excavación conecta con el río:** el agua entra al terminar el tramo que abre la conexión, y no antes.
- **Si el jugador no ha colocado ningún acopio:** se crea uno junto al encargo.
- **Qué es un acopio:** un montón almacenado, no terreno. No cambia el agua.
- **Si se mezcla tierra de distintos sustratos:** cada metro cúbico conserva su sustrato, y el acopio guarda una cantidad por sustrato. Una capa rellenada con mezcla toma el sustrato que más haya.
- **Si un muro tendría que ser más alto que su máximo:** el plano añade un talud encima y lo muestra con su coste (F5).
- **Si se cancela con tierra en camino:** la tierra termina en el acopio.
- **Si el encargo toca el margen de la entrada o la salida del río:** el plano no deja confirmarlo (regla 11).
- **Si hay colonos sobre un tramo cuando cambia su altura:** se recolocan encima del terreno nuevo. Cómo, lo decide quien los mueve.
- **Si un encargo se queda sin tierra y no hay de dónde traerla:** sus tramos de relleno siguen en "esperando tierra" hasta que la haya. El plano y el encargo lo muestran; nada se rellena con tierra inventada.

## Dependencias

**Terraformación depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Altura, capa y fondo iniciales | — |
| agua/hidrologia (borrador) | Fuerte | Cambios de altura → respuesta; sitios con agua → tramos inundados | — |
| construccion/obras | Fuerte | Ejecuta los tramos | Modo de validación: aplica directamente (ciclo 7 del mapa de sistemas) |
| produccion/recursos-y-materiales | Fuerte | Tierra, piedra y madera | Provisional: IDs `tierra`, `piedra` y `madera` en `data/` |
| logistica/transporte | Fuerte | Llevar la tierra | En validación, la tierra se mueve sin transporte |
| mundo/suelo | Débil | Propiedades que viajan con la tierra | Hasta que exista, solo viaja el sustrato |
| ecologia/vegetacion | Débil | Producto de las plantas retiradas | Provisional: leña por planta en `data/` |
| logistica/caminos, construccion/edificios | Débil | Restricciones de la regla 11 | — |

**Dependen de terraformación:** agua/hidrologia (responde a los cambios), agua/obras-hidraulicas, logistica/caminos, produccion/zonas, construccion/edificios, mundo/suelo, interfaz/herramientas-de-trazado (base) e interfaz/capas-de-informacion. Generación e hidrología ya la nombran; los demás tendrán que hacerlo cuando tengan especificación.

## Parámetros (van a data/)

Valores propuestos; se revisan tras el spike y con las especificaciones de obras y trabajo.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `tamano_tramo_m` | 4 | 2–16 | El agua cambia a saltos grandes | Muchas ediciones al render (R-06) | Regla 3 |
| `espesor_capa_m` | 1 | 0,3–3 | Raramente aflora el fondo | Cualquier zanja destruye la capa fértil | Regla 5, suelo |
| `horas_excavar_m3` | 2 | 0,5–8 | Terraformar es inviable | Deja de ser "lenta y costosa" | F3 |
| `horas_rellenar_m3` | 1 | 0,2–4 | Rellenar cuesta más que excavar | — | F3 |
| `factor_trabajo_roca` | 6 | 2–20 | La roca es intocable | Da igual excavar roca o tierra | F3, regla 7 |
| `horas_muro_m2` (madera / piedra) | 2 / 4 | 1–20 | Nadie hace terrazas | Muros gratis | F3 |
| `angulo_talud_max_grados` (grava / arena / limo / arcilla / roca) | 35 / 30 / 25 / 40 / 90 | 10–90 | Paredes de tierra irreales | Taludes enormes | F4 |
| `altura_muro_max_m` (madera / piedra) | 1,5 / 3 | 0,5–5 | Muros irreales | Terrazas imposibles en ladera | F5 |
| `material_muro_por_m2` (madera / piedra), en m³ | 0,1 / 0,5 | 0,05–1 | Muros carísimos | Muros casi gratis | F5 |
| `margen_borde_rio_m` | 50 | 20–200 | Mucho terreno intocable | Se puede bloquear la entrada del río | Regla 11 |

## Requisitos visuales y sonoros

- **Plano:** el terreno objetivo se ve superpuesto y translúcido sobre el actual. Corte, relleno y taludes añadidos se distinguen con rayados o flechas, no solo con color.
- **Obra en curso:**
  - los tramos terminados cambian de altura de una vez (el coste de render lo decide el spike R-06);
  - los colonos cavan;
  - los montones de acopio crecen y menguan según su volumen.
- **Sustrato a la vista:** en una zanja que pasa la capa se ve aparecer la grava del fondo, y la roca cortada se ve como roca.
- **Muros:** se distinguen por material, madera o piedra.
- **Lo que necesita la vista:** altura, capa y fondo de cada punto; el encargo, con sus alturas objetivo y el estado de cada tramo; los acopios, con el volumen por sustrato; y los muros.
- **Sonido:** palas en tierra y picos en roca durante la obra. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramientas:** allanar, excavar, elevar, muro, terrazas y plano inclinado (los atajos). Cada una con:
  - un cuentagotas para tomar la altura objetivo y un ajuste numérico (B: world-generation);
  - modo de área y modo lineal, para zanjas; terrazas solo de área y muro solo lineal (`interfaz/herramientas-de-trazado`, regla 18);
  - la opción "respetar caminos" (regla 11).
- **Antes de confirmar:**
  - corte, relleno y balance de tierra (si sobra o falta);
  - piedra producida;
  - trabajo estimado;
  - material de los muros;
  - plantas que se retirarán;
  - tramos que quedan bajo el agua;
  - avisos de solape, de margen del río y de muro demasiado alto.
- **Durante la obra:** progreso por tramos, estados visibles ("esperando tierra" e "inundado") y botón de cancelar.
- **Acopios:** se pueden colocar a mano.

📌 Interfaz: el ux-designer debe especificar estas herramientas en `docs/10-sistemas/interfaz/herramientas-de-trazado/` (la base: caminos y terreno) antes de las historias.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | Capa y fondo de cada punto (regla 5); altura inicial | Reglas 5 y 6 |
| agua/hidrologia | Respuesta a los cambios de altura (regla 13); sitios con agua | Regla 3; estados del tramo |
| construccion/obras (sin especificación) | Ejecución de los tramos | Reglas 2 y 3 |
| produccion/recursos-y-materiales (sin especificación) | Tierra, piedra y madera | Reglas 4, 7 y 9 |
| logistica/transporte (sin especificación) | Transporte de tierra | Regla 4 |
| mundo/suelo (sin especificación) | Propiedades del suelo que viajan con la tierra | Regla 6 |
| ecologia/vegetacion (sin especificación) | Producto de las plantas retiradas | Regla 13 |
| logistica/caminos | Caminos como borde duro o borrados en parte (su regla 12) | Regla 11 |

## Pendiente de arquitectura (→ ADR)

- **Del spike R-06:** coste de mandar al render cada tramo terminado (datos, malla y colisión).
- **Del spike R-01/R-04/R-06:** la celda (A_celda) y, con ella, el `tamano_tramo_m` razonable.
- **Frontera con `agua/obras-hidraulicas`:** canales más finos que la celda como objetos sobre el terreno (R-04, R-06).
- **Guardado del terreno editado:** semilla más ediciones, o cambios por zona. Lo comparte con `mundo/generacion-del-mapa`.
- **Invalidación** de lo que depende del terreno al cambiar un tramo: plantas, colisión y rutas.
- **Representación** de la capa y el fondo de cada punto.

## Preguntas abiertas

Ninguna.
