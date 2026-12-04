---
titulo: Clima
sistema: mundo/clima
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md
---

# Clima

## Resumen
El clima del valle en dos escalas. El **clima regional** es fijo en `data/` y no depende de nada que haga el jugador (D14). Cada año es normal, seco o húmedo; cada estación tiene sus tormentas, su ET0 y su viento dominante; cada día, su temperatura con anomalías en rachas y su viento. Clima sortea todo eso con la semilla y se lo da a hidrología, que ya no lo sortea ella. El **microclima local** es una foto diaria por sitio de temperatura, humedad del aire y viento. La cambian el relieve, la vegetación y el agua, y es la única parte del clima que el jugador cambia. Nada se anuncia: el clima solo publica el presente, no tiene avisos y no tiene eventos con nombre. Las heladas y los días de calor salen del sorteo y del relieve.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `partida/tiempo; mundo/generacion-del-mapa y mundo/terraformacion (relieve); agua/hidrologia y ecologia/vegetacion (débil, microclima)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §4 Clima y estaciones (D14): "El clima es regional y entra como parámetro. La vegetación solo cambia el microclima local: humedad, temperatura, evaporación y viento a ras de suelo. Reforestar no cambia la lluvia. Las estaciones y el viento tienen que simularse (D7)."
- §3 Estacional: el verano es la estación crítica; crecidas, sequías y desbordes forman parte del año (D12).
- §5 Escala ecológica (D1, D14): la lección del mapa es "reforestar cambia el valle", no el clima.
- D10: mediterráneo semiárido. D24: las especies de clima húmedo solo prosperan donde el agua y el microclima lo permiten.
- D7 y §7 Energía: los molinos de viento exigen simular el viento.
- D32: el humo y el polvo son condiciones locales; el mapa de sistemas los asigna a clima, dentro del microclima.
- §9 Anti-pilares: no hay ninguna lluvia que cambie al reforestar, ni congelación del agua.
- Lore 6.2, Clima: temperatura, precipitaciones, estacionalidad, humedad, eventos extremos y variaciones locales por vegetación y relieve.
- Borradores: `agriculture.md` §Ciclo agrícola estacional; `ecology.md` §5 Temperatura local y §Dicotomía carbón y vapor; `water.md` §Lluvia, §Ciclo del agua y §Balances estacionales. D14 anula lo que en ellos hacía que la vegetación trajera lluvia.

## Visión general
Clima da las condiciones atmosféricas del valle en dos escalas.

- **Clima regional** (D14). Llega de fuera del valle y no cambia con nada de lo que haga el jugador.
  - Es un único clima mediterráneo semiárido, fijo en `data/` (D10; elección del usuario, 2026-11-26), y los mods lo pueden cambiar.
  - Tiene un ciclo de estaciones y varía de un año a otro: tipo de año (normal, seco o húmedo), lluvia en tormentas, demanda de evaporación (ET0), temperatura y viento.
  - Clima sortea con la semilla el tipo de cada año y los días y el reparto de las tormentas, y publica el resultado. Hidrología, suelo, vegetación y cultivos lo aplican (elección del usuario, 2026-11-26).
- **Microclima local** (D14, D24). Es cómo el propio valle cambia esas condiciones a ras de suelo, sitio a sitio.
  - La vegetación, el agua y el relieve modifican la temperatura, la humedad del aire, la evaporación y el viento cerca del suelo.
  - Es la parte del clima que el jugador sí cambia, siempre de forma indirecta. No puede traer lluvia, pero puede hacer que una ladera sea más fresca y húmeda, o que una umbría deje vivir a un roble.

El jugador no maneja el clima: lo padece y lo aprovecha. Planta, retiene agua, elige dónde cultivar y dónde poner un molino. No hay previsión del tiempo: un año seco, una tormenta o una helada se descubren cuando llegan (criterio del usuario, 2026-11-25). El clima solo se lee en el mundo y en el estado actual.

Sin clima, el año no tiene ritmo. El verano no aprieta, las tormentas no llenan las ramblas, ninguna helada mata un cultivo y reforestar solo cambia el agua.

**Fuera del MVP.** El humo y el polvo locales (D32) son de clima, como parte del microclima, pero se especifican junto a `colonos/salud`, que es Vertical slice (elección del usuario, 2026-11-26).

## Fantasía del jugador
El jugador no maneja el clima: lo nota en el mundo. El clima regional es lo único del valle que no puede cambiar, y el microclima es su respuesta.

El año tiene carácter. La primavera llega templada y con tormentas que llenan las ramblas. El verano aprieta: la tierra desnuda arde, el aire tiembla sobre el erial y el viento levanta el polvo de los caminos. El otoño trae las tormentas grandes, y el invierno, las heladas en el llano. Algunos años son secos, y nadie lo anuncia: el jugador se da cuenta cuando la primavera no llena las ramblas (§3 Estacional; criterio del usuario, 2026-11-25).

La recompensa llega con los años y es local. El jugador no puede traer lluvia (D14), pero puede hacer que un rincón del valle sea más fresco y más húmedo: una ladera arbolada junto a una charca, una umbría donde por fin crece un roble (D24) (pilar 1: el ecosistema es la infraestructura).

**Momento de referencia.** Una noche de primavera cae una helada tardía. A la mañana siguiente, los frutales del llano desnudo están quemados y los de la ladera arbolada, junto al agua, siguen en flor. El jugador no recibió ningún aviso de la helada: entiende qué pasó mirando el valle (principio transversal: el estado del mundo se ve en el mundo). Qué le hace la helada a un cultivo es de `agricultura/cultivos`; clima solo da la temperatura local que la provoca.

## Diseño detallado
### Reglas

**Clima regional**
1. **Un solo clima regional, fijo en `data/`** (D14, D10; elección del usuario, 2026-11-26). Lo forman valores por estación y los sorteos de las reglas 3 a 8. No depende de nada que haya en el valle ni de nada que haga el jugador. Los mods pueden cambiarlo antes de empezar la partida.
   - Sus valores son los de un llano abierto a la **cota de referencia**, sin acumulación de aire frío: así la hondonada (F6, F7) no cuenta dos veces el frío de la noche.
   - La cota de referencia es la cota del punto de inicio al terminar la generación. Se guarda con la partida y no cambia aunque se terraforme el rellano: una obra local no cambia el clima de todo el valle (decisión del usuario, 2026-11-26, revisión).
   - El viento regional es el de 10 m sobre ese llano abierto.
2. **Lluvia uniforme y siempre líquida.** La lluvia cae igual sobre todo el mapa: es regional, no depende del relieve. Nunca es nieve ni hielo, aunque la temperatura baje de 0 °C. Es una simplificación, coherente con que no hay congelación del agua (§9).
3. **Tipo de año** (antes en la regla 2 de hidrología; pasa a clima por elección del usuario, 2026-11-26). Al empezar cada año, clima sortea si es normal, seco o húmedo, con `prob_anio_seco` y `prob_anio_humedo`.
   - El año 1 siempre es normal.
   - Nunca hay más de `max_anios_secos_seguidos` años secos seguidos. Si el sorteo da uno de más, ese año es normal, y su sorteo se consume igualmente.
   - El tipo del año n depende solo de la semilla y de n.
   - El tipo de año cambia el caudal del río (hidrología, F1) y la lluvia de todas las estaciones de ese año, con `factor_lluvia_anio_seco` o `factor_lluvia_anio_humedo` (elección del usuario, 2026-11-26). No cambia la ET0, la temperatura ni el viento.
4. **Tormentas** (antes en la regla 4 de hidrología). Al empezar cada estación, clima sortea en qué días caen sus `tormentas_por_estacion` tormentas, en días distintos, y qué parte de la lluvia lleva cada una.
   - La lluvia de la estación es `lluvia_mm_estacion` × el factor de lluvia del tipo de año.
   - Cada tormenta se aparta como mucho `variacion_tormenta` del reparto igual, y la suma de la estación es siempre exacta.
   - Cada tormenta cae en un día de juego y lleva su **duración** en horas (decisión del usuario, 2026-11-29; ADR-0001 D6): la lluvia se reparte en esa duración (hietograma) y nunca entra en un solo paso. La duración es un parámetro de `data/` (`duracion_tormenta_h`, rango por ahora 1–3 h) y la fija el sorteo de la tormenta, uniforme en **minutos enteros** entre el mínimo y el máximo, ambos incluidos (un minuto es un paso de mundo; ADR-0023 D7). El **paso de inicio** se sortea también, uniforme entre los pasos que dejan la tormenta entera dentro de su día (en el día 1, parcial, desde su primer paso). La **forma** (hietograma) es una lista de pesos enteros en `data/` (`hietograma_pesos`) estirada sobre la duración; en el MVP es uniforme. Clima entrega a hidrología la lluvia de cada paso cuando se la pide: lámina total, fracción acumulada antes y después del paso y marca de primer paso, en enteros, con suma exacta (ADR-0023 D7). Es variable: cambiará según avance la partida y el clima regional [PREGUNTA: la regla de esa evolución es de diseño futuro; no se inventa]. Es un evento: ni su número ni su lámina ni su duración se multiplican por `factor_calendario` (`partida/tiempo`, regla 4). La suma de la estación sigue siendo exacta.
   - Los días sin tormenta no llueve.
   - Una estación tiene tormentas si y solo si su `lluvia_mm_estacion` es mayor que 0; la validación rechaza los datos que no lo cumplen (decisión del usuario, 2026-11-26, revisión). Como el factor del año nunca baja de 0,2, ninguna estación con tormentas se queda sin lluvia.
   - Los días y el reparto de la estación e del año n dependen solo de la semilla, de n y de e.
5. **ET0 regional:** `et0_mm_dia` de la estación. Es una tasa lenta, por día natural (`partida/tiempo`, regla 4), y no cambia con el tipo de año ni con la temperatura del día (elección del usuario, 2026-11-26). La parte de evaporación del microclima, la sombra de la vegetación, la calcula hidrología (sus F3 y F4); clima no la duplica.
6. **Temperatura regional del día.** Cada día de juego tiene una mínima y una máxima (F3).
   - Salen de la media de la estación, interpolada entre estaciones para que no haya saltos, más una **anomalía** del día. La misma anomalía se suma a la mínima y a la máxima.
   - La anomalía se sortea cada día y conserva parte de la del día anterior (F4), así que los días fríos y los calurosos llegan en rachas.
   - Son valores de ese día de juego: no se multiplican por `factor_calendario` ni se suman entre días.
   - **Clase de proceso** (`partida/tiempo`, regla 4; decisión del usuario, 2026-11-26, revisión). El tiempo del día (temperatura, viento y humedad) es una **muestra por día de juego**: ni tasa lenta ni evento. Es la cuarta clase de proceso de la regla 4 de `partida/tiempo`, que ya la recoge (decisión del usuario tras la segunda revisión, 2026-11-26; propagada en modo admin). Cada día de juego tiene la suya, y la persistencia de F4 es de un día de juego al siguiente. Se acepta que, con otro `dias_por_estacion`, cambien cuántos días naturales dura una racha y cuántos días de Helada o Calor tiene una estación. Quien cuente días de Helada o Calor los cuenta en días de juego (`agricultura/cultivos` lo tendrá en cuenta).
7. **Viento regional del día.** Cada día de juego tiene una velocidad, sorteada de la distribución de su estación (F5), y una dirección: la dominante de la estación más una desviación sorteada, en [0, 360). La dirección dominante se interpola entre los centros de las estaciones como la temperatura (F3), para que no salte al cambiar de estación (decisión del usuario, 2026-11-26, tras la segunda revisión). Los días de calma y los de viento fuerte salen del propio sorteo.
8. **Humedad ambiental regional del día:** la de la estación, interpolada entre los centros de las estaciones como la temperatura (F3; decisión del usuario, 2026-11-26, tras la segunda revisión). Un día de tormenta es la `humedad_tormenta_pct`, interpolada igual, que nunca es menor que la humedad de un día sin tormenta (decisión del usuario, 2026-11-26, revisión).
9. **Extremos sin eventos** (elección del usuario, 2026-11-26). No hay olas de calor, heladas ni vendavales con nombre. Los extremos salen de las colas del sorteo diario (reglas 6 y 7) y de la persistencia de la anomalía (regla 6), y la sequía sale del año seco (regla 3). Ninguno es un objeto del juego ni tiene aviso propio.

**Microclima local**
10. **Una foto por celda de microclima y por día** (elección del usuario, 2026-11-26; ADR-0023, aprobado el 2026-12-03). La **celda de microclima** mide 8 m en el MVP (`lado_microclima_celdas` = 4 celdas del terreno); el usuario quiere valorar más adelante bajarla a 4 m o incluso a 2 m. En todo este documento, la foto «por sitio» es el valor de la celda de microclima del sitio: un sitio lee la suya, sin interpolar (la presentación puede interpolar para dibujar; la simulación, no). Las fórmulas F6 a F9 se aplican exactas sobre las entradas de la celda. Cada día, clima calcula en cada celda:
    - la temperatura local, mínima y máxima (F7);
    - la humedad ambiental local (F8);
    - el viento local (F9).

    Usa el clima regional del día, el relieve, y la vegetación y la humedad del suelo tal como quedaron al cerrar el día anterior. El **agua visible** es la del último paso diario diferido de hidrología, la del cierre del día anterior a ese: un día más vieja que la cobertura y H (ADR-0023 D2, aceptado por el usuario el 2026-12-03). La foto no cambia durante el día. La foto es estado: se guarda y entra en el hash (ADR-0023 D6).
11. **Factores de la temperatura local** (elección del usuario, 2026-11-26). Todos son físicos y se suman a la regional (F7):
    - **Altitud:** el gradiente térmico, aplicado a la diferencia de cota con la de referencia. La cota de un sitio con muro es la del terreno sin muros, como la usa terraformación (decisión del usuario, 2026-11-26, tras la tercera revisión), no la coronación del muro.
    - **Solana y umbría:** la pendiente y la orientación suben o bajan la máxima. Se miden sobre el relieve suavizado en un radio `radio_ladera_m`, no en la celda, para que un muro o un talud no cuenten como una solana plena y aterrazar una umbría no borre su efecto (F6; decisión del usuario, 2026-11-26, tras la segunda revisión). A partir de `pendiente_solana_ref_grados` la ladera cuenta entera. Que una ladera natural llegue a la solana plena no se afirma aquí: se mide sobre el relieve suavizado y se comprueba en el spike R-04 (decisión del usuario, 2026-11-26, tras la tercera revisión). El efecto es de cada estación (`a_sol_c`), interpolado entre estaciones como la temperatura (F3): mayor en invierno, con el sol bajo (decisión del usuario, 2026-11-26, revisión y segunda revisión).
    - **Hondonadas frías:** en los fondos, las cubetas y los llanos bajos entre laderas, el aire frío de la noche baja la mínima. Cuenta a dos escalas: la hondonada local y el fondo de valle, y manda la mayor (F6; decisión del usuario, 2026-11-26, revisión). El fondo de valle solo cuenta en un sitio que no está por encima de su media local, así que una loma no acumula el aire frío del valle (decisión del usuario, 2026-11-26, tras la segunda revisión). El efecto se debilita con el viento del día, porque un día ventoso mezcla el aire. Un día de tormenta no se forma la inversión, porque el cielo cubierto no deja enfriarse el suelo.
    - **Vegetación y agua:** la cobertura vegetal y el agua cercana amortiguan: bajan la máxima y suben la mínima.
    - **Suelo desnudo y seco:** sube la máxima de día y baja la mínima de noche, por el frío radiativo (decisión del usuario, 2026-11-26, revisión). Solo cuenta el suelo que no está cubierto por vegetación ni por agua visible: `desnudo = max(0, 1 − cob − agua) × (1 − H/100)` (decisión del usuario, 2026-11-26, tras la tercera revisión; así una charca con la humedad del suelo baja no calienta como un erial). Un día de tormenta no hay frío radiativo, por la misma razón que no hay inversión (decisión del usuario, 2026-11-26, tras la segunda revisión).
    - **Nubes de tormenta:** un día de tormenta, el cielo cubierto baja la máxima (decisión del usuario, 2026-11-26, revisión).

    Los factores de vegetación, agua y suelo son el canal por el que el jugador cambia el microclima (pilar 1). La cobertura y el agua cuentan como medias en un radio `radio_microclima_m` alrededor del sitio, así que un bosque refresca también su entorno. La cobertura incluye los cultivos según su fase: un campo verde cuenta y uno segado o en barbecho no (decisión del usuario, 2026-11-26, revisión; lo publica `ecologia/vegetacion` con `agricultura/cultivos`).
    - **Agua visible** es un sitio en estado Con agua o Inundado de `agua/hidrologia` según su último paso diario diferido, el que haya terminado antes de la foto (decisión del usuario, 2026-11-26, tras la segunda revisión; antigüedad, ADR-0023 D2).
    - Un sitio con agua visible tiene cobertura 0 para el microclima: clima la pone a 0 al leerla, publique lo que publique vegetación (decisión del usuario, 2026-11-26, tras la segunda revisión). Así, en cada sitio y en la media del radio, cobertura + agua ≤ 1.

    **Variación física de ± `variacion_microclima_max_c`** (10 °C; decisión del usuario, 2026-11-26, tras la segunda revisión). La suma de estos factores, sin la altitud, nunca aparta la máxima ni la mínima local más de 10 °C de la regional, ni hacia arriba ni hacia abajo. La altitud no cuenta dentro de ese margen: es física aparte, el gradiente térmico. La validación de los datos lo garantiza con las sumas de F7.
12. **Humedad ambiental local:** la regional más lo que aportan el agua cercana y la cobertura vegetal, con un tope de 100 (F8).
13. **Viento local** (F9; decisión del usuario, 2026-11-26, revisión). Hay dos lecturas, y ninguna pasa de `viento_max_ms`:
    - **a ras de suelo:** el regional por la exposición del relieve (más en crestas y lomas, menos en fondos) y por el abrigo de la vegetación del radio. Es el que leen la vegetación, los cultivos, el polvo y la presentación;
    - **a la altura de un rotor:** el regional por la exposición del relieve, sin el abrigo de la vegetación, que queda por debajo. Es el que leerá `energia/mecanica` para los molinos. **No se calcula ni se guarda en la foto hasta que exista `energia/mecanica`** (Alpha; ADR-0023 D5, decisión del usuario, 2026-12-03).
14. **Helada y calor: dos condiciones independientes** (decisión del usuario, 2026-11-26, revisión). Se llaman «condiciones», no «marcas»: en los pilares, las marcas son solo de la obra y de la herramienta (decisión del usuario, 2026-11-26, tras la segunda revisión). Con la foto del día, un sitio tiene la condición **Helada** si su mínima local queda por debajo de `umbral_helada_c`, y la condición **Calor** si su máxima local alcanza `umbral_calor_c` (Estados). Un sitio puede tener las dos el mismo día, como un desierto con helada de madrugada y calor a mediodía; con los valores propuestos no ocurre.
    - Sirven para leer el mundo: la escarcha y la reverberación de la Fantasía.
    - Cada lector decide sus propios umbrales con las temperaturas: un cultivo concreto tiene su propia temperatura de daño, y eso es de `agricultura/cultivos`.

**Tiempo, fases y determinismo**
15. **Todo cambia en la fase 5** (`partida/tiempo`, regla 12). En el paso que cierra un día, clima hace en la fase 5, a la vez que la fecha y en este orden:
    1. Pasa a la estación y al año nuevos, si cambian.
    2. Sortea el tipo de año, si empieza un año, y las tormentas, si empieza una estación.
    3. Sortea el tiempo regional del día nuevo: anomalía, temperatura, viento y humedad.
    4. Calcula la foto del microclima con la vegetación y la humedad del suelo ya cerradas en la fase 3 y el agua visible del último paso diario diferido de hidrología (regla 10).

    Las fases 1 a 4 de ese paso ven todavía el clima del día que se cierra, y la fase 6 (avisos) ve ya el nuevo. Dentro del día, el clima no cambia. Clima no tiene procesos por paso ni pasos diarios internos.
16. **Antes de la partida.** Durante el asentamiento, clima solo da las condiciones de primavera que pide hidrología: la ET0 de primavera, sin tormentas (su regla 16). Al terminar el asentamiento, clima calcula el año 1 (normal), las tormentas de su primavera, el tiempo del día 1 y su microclima. El día 1 es parcial (`partida/tiempo`, regla 3), pero tiene el tiempo de un día entero.
17. **Nada se anuncia** (criterio del usuario, 2026-11-25). Clima publica solo el presente: el clima del día, la estación y el año en curso, y la foto del microclima.
    - Lo sorteado por adelantado (el tipo de año y los días de tormenta que quedan en la estación) es interno. No se muestra, no lo lee ningún otro sistema y ninguna capa, consulta ni aviso lo muestra ni lo deduce. Sus efectos en el presente (el caudal del río, la lámina de la tormenta del día) sí se ven, porque son el mundo.
    - El tipo de año tampoco se muestra al jugador. Solo sus efectos están en el mundo (Fantasía).
    - Hidrología lee el tipo de año en curso para calcular el caudal del río, y la tormenta solo el día en que cae.
18. **Determinismo.** Clima usa tiradas por clave (ADR-0005, A-3) con propósitos propios con nombre `<sistema>.<propósito>`, uno para el tipo de año, las tormentas, su duración, su inicio (`clima.tormenta_inicio`, propio para no desplazar los demás sorteos; ADR-0023 D7), la temperatura y el viento. Cada tirada depende solo de la semilla, el propósito y su clave (año; año, estación e índice; día), sin estado entre tiradas. Así, cambiar un parámetro de uno no desplaza los sorteos de los demás. Con la misma semilla y los mismos `data/`, el clima regional de la partida entera es el mismo y no depende de nada que haga el jugador. El microclima, en cambio, sí depende del valle (→ ADR-0005: tiradas por clave).
19. **Lo que el jugador no puede hacer:**
    - cambiar la lluvia, la ET0, el tipo de año, ni la temperatura o el viento regionales (D14);
    - saber qué tiempo hará.

    Solo cambia el microclima, de forma indirecta, con la vegetación, el agua y el relieve (terraformación).
20. **Fuera del MVP:**
    - el humo y el polvo locales (D32), que se especifican con `colonos/salud`;
    - el calor residual de la industria (B: ecology, «Calor residual», +5 a 15 °C), un factor más de la temperatura local que llegará con `energia/vapor-y-carbon` (Alpha).

    Las dos cosas son de clima y se añadirán a esta especificación.

### Estados y transiciones
| Qué | Estados | Cuándo cambia |
|---|---|---|
| Año | Normal, Seco, Húmedo | Se sortea en la fase 5 del paso que abre el año (regla 3) y no cambia hasta el año siguiente. El año 1 es Normal |
| Día | Con tormenta, Sin tormenta | Fijado al sortear la estación (regla 4). Se publica solo el día en curso (regla 17) |
| Sitio, condición Helada (foto del día) | Sí, No | Con cada foto diaria (regla 14): Sí si T_min_local < `umbral_helada_c` |
| Sitio, condición Calor (foto del día) | Sí, No | Con cada foto diaria (regla 14): Sí si T_max_local ≥ `umbral_calor_c`. Es independiente de Helada: un sitio puede tener las dos |

Un sitio sin ninguna de las dos condiciones está **sin helada ni calor** (antes «templado»; decisión del usuario, 2026-11-26, tras la segunda revisión). No hay transiciones dentro de un día ni más estados.

### Interacción con otros sistemas
Nadie le envía comandos a clima: su estado solo cambia en la fase 5, con los sorteos y el valle. Los lectores reciben únicamente el presente (regla 17).

| Sistema | Entra a clima | Sale de clima | Dueño |
|---|---|---|---|
| partida/tiempo | Fecha, estación, año, cambios de estación y año, fase 5 | — | Tiempo (calendario y fases); clima (su cambio en la fase 5) |
| agua/hidrologia | Humedad del suelo por sitio, cerrada en la fase 3, y estado Con agua o Inundado (agua visible) del último paso diario diferido (para F7 y F8; ADR-0023 D2) | Tipo de año en curso; la lluvia de cada paso de la tormenta del día cuando la pide (lámina total, fracción acumulada antes y después, primer paso; ADR-0023 D7); ET0 de la estación | Clima (los sorteos y los valores); hidrología (cómo los aplica) |
| mundo/generacion-del-mapa, mundo/terraformacion | Cota por sitio, de la que clima deriva la pendiente, la orientación y la forma del relieve (F6); punto de inicio (cota de referencia) | — | Ellos (el terreno); clima (lo que deriva de él) |
| ecologia/vegetacion (borrador) | Cobertura vegetal por sitio, con los cultivos según su fase (regla 11); la misma que usan hidrología y suelo | Temperaturas mínima y máxima locales a ras de suelo, las de la celda de microclima del sitio (el microclima, que vegetación lee para su viabilidad y su vigor; no lee la humedad ambiental ni el viento) | Vegetación (cobertura, viabilidad); clima (el microclima) |
| mundo/suelo (borrador) | — | Temperatura local a ras de suelo, solo en el futuro: en el MVP suelo no la usa (la mineralización depende de la humedad y de la cobertura; suelo, pregunta 8, opción a; decisión del usuario, 2026-11-27) | Clima (el dato); suelo (si lo lee, más adelante) |
| agricultura/cultivos, ecologia/estado-ecologico | — | Temperatura, humedad ambiental y viento a ras de suelo locales (de la celda de microclima del sitio); condiciones Helada y Calor | Clima (el dato); ellos (sus umbrales y efectos; cultivos, también la cobertura de sus campos según su fase) |
| colonos/necesidades | — | Temperatura local de la celda de microclima del sitio (el frío, para el calor mínimo) | Clima (el dato); necesidades (el umbral y el consumo de leña) |
| energia/mecanica (Alpha) | — | Viento local a la altura de un rotor, sin abrigo de la vegetación, con su dirección (regla 13); se añade a la foto cuando exista (ADR-0023 D5) | Clima (el dato); energía (el molino) |
| colonos/salud (Vertical slice) | — | Más adelante, humo y polvo locales (regla 20) | Clima |
| interfaz/capas-de-informacion, interfaz/avisos | — | El clima del día y la foto del microclima. Nunca el tipo de año ni las tormentas futuras (regla 17) | Clima (el dato) |
| Presentación (cielo, lluvia, escarcha, polvo, sonido) | — | El tiempo del día, la tormenta del día, Helada y Calor por sitio, el viento | Clima (el dato) |
| partida/guardado | — | El estado del clima: cota de referencia, tipo de año, tormentas de la estación (con su paso de inicio y su duración), anomalía del día y la foto del microclima (ADR-0023 D6; el azar por clave no tiene estado que guardar) | Guardado |

## Fórmulas

Valores propuestos para un mediterráneo semiárido de interior, con referencias del interior de Murcia y Almería. Clima solo cambia de día en día (regla 15): ninguna fórmula de clima es una tasa que se escale con `factor_calendario`. La ET0 (regla 5) es una tasa lenta, pero la aplica hidrología.

### F1. Tipo de año

La fórmula tipo(n) se define como:

`tipo(n) = normal` si n = 1. Si no, con u_n ∈ [0, 1) de la tirada de tipo de año (clave: año): `seco` si u_n < p_s; `húmedo` si p_s ≤ u_n < p_s + p_h; `normal` en el resto. Si da `seco` y los `max_anios_secos_seguidos` años anteriores fueron todos secos, el año es `normal`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| u_n | float | 0–1 | — | calculado | Sorteo del año n; depende solo de la semilla y de n |
| p_s = `prob_anio_seco` | float | 0–1 (rango válido) | — | data/ | Probabilidad de año seco. El rango seguro de Parámetros (0–0,5) es una guía de balance, no lo que rechaza la validación |
| p_h = `prob_anio_humedo` | float | 0–1 (rango válido) | — | data/ | Probabilidad de año húmedo (rango seguro 0–0,4); validación: p_s + p_h ≤ 1 |
| `max_anios_secos_seguidos` | int | 1–4 | años | data/ | Tope de la racha seca |

**Rango de salida:** normal, seco o húmedo. Con p_s = 0 nunca hay sequía, y con p_s + p_h = 0 todos los años son normales; los dos casos son válidos.
**Ejemplo:** u = 0,12 con p_s = 0,2 da seco; si los dos años anteriores fueron secos (tope 2), da normal.

### F2. Lluvia de la estación y tormentas

Las fórmulas se definen como:

`L = lluvia_mm_estacion[e] × f_lluvia(tipo)` · `lámina_i = (L / N) × (1 + d_i)`, con `d_i = v × (u_i − ū) / 2`, u_i ∈ [−1, 1] y ū la media de las u_i. Los N días se sortean sin repetición entre los `dias_por_estacion`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `lluvia_mm_estacion[e]` | float | 0–500 | mm | data/ | Lluvia de un año normal en la estación |
| f_lluvia | float | 0,2–2 | — | calculado | 1 en año normal, `factor_lluvia_anio_seco` en año seco y `factor_lluvia_anio_humedo` en año húmedo |
| N = `tormentas_por_estacion[e]` | int | 0–30 | — | data/ | Validación (de clima, su dueño; hidrología la comprueba también): N ≤ ⌊`dias_por_estacion` / 2⌋; y N = 0 si y solo si `lluvia_mm_estacion[e]` = 0 |
| v = `variacion_tormenta` | float | 0–0,9 | — | data/ | Desviación máxima de cada tormenta respecto al reparto igual |
| u_i | float | −1–1 | — | calculado | Sorteos por clave de tormentas |
| d_i | float | −v a v | — | calculado | Suman 0, así que Σ lámina_i = L exacta |

**Rango de salida:** cada tormenta lleva entre (1 − v) × L/N y (1 + v) × L/N, y la estación suma L. Con N = 0 la fórmula no se evalúa: no hay tormentas, y la validación garantiza que entonces L = 0. Con N = 1, d = 0. La suma exacta con cantidades discretas, con la última tormenta llevándose el resto, va al ADR.

**Validación de la tormenta mínima** (decisión del usuario, 2026-11-26, tras la segunda revisión). En cada estación con N > 0 se exige `lluvia_mm_estacion[e]` × `factor_lluvia_anio_seco` × (1 − v) / N ≥ 1 unidad discreta de lámina (la del ADR). Así, ni en el peor año ninguna tormenta queda sin agua. Con los valores propuestos, el peor caso es el verano: 18 × 0,6 × 0,4 / 2 = 2,16 mm. El factor (1 − v) es una cota conservadora: la menor tormenta posible es algo mayor, (1 − v × (1 − 1/N)) × L/N.
**Ejemplo:** verano seco, 18 × 0,6 = 10,8 mm en 2 tormentas con v = 0,6 y u = (0,8; −0,4): ū = 0,2, d = (0,18; −0,18), láminas 6,37 y 4,43 mm.

### F3. Temperatura regional del día

Las fórmulas se definen como:

`T_min_reg(día) = T̄_min(x) + A(día)` · `T_max_reg(día) = T̄_max(x) + A(día)`

T̄ se interpola linealmente, y de forma cíclica, entre los centros de las estaciones. Con D = `dias_por_estacion`, el día j de la estación s (s = 0 en primavera) está en la posición x = s·D + j − 0,5, y el centro de la estación s está en c_s = s·D + D/2.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `t_min_media_c[e]` | float | −30 a 35 | °C | data/ | Mínima media del día en el centro de la estación, a la cota de referencia (regla 1). Es el valor del centro, no la media de la estación entera: con la interpolación lineal, la media de un verano sale algo por debajo de su centro |
| `t_max_media_c[e]` | float | −20 a 45 | °C | data/ | Lo mismo para la máxima. Validación: t_max > t_min en cada estación (ver F7) |
| D | int | 10–90 | días de juego | `partida/tiempo` | `dias_por_estacion` |
| A | float | ±`anomalia_max_c` | °C | calculado | F4 |

**Rango de salida:** sin saltos entre estaciones.

La misma interpolación entre centros de estación se usa para `a_sol_c` (F7), `humedad_ambiental_pct` y `humedad_tormenta_pct` (F8) y `direccion_dominante_grados` (F5) (decisión del usuario, 2026-11-26, tras la segunda revisión). La dirección se interpola sobre el círculo, por el arco más corto. Si dos estaciones seguidas tienen direcciones exactamente opuestas (180°, como 270 y 90 en la propuesta), gira en sentido horario, el de los grados crecientes (de norte a este), para que sea determinista (decisión del usuario, 2026-11-26; cierra la pregunta 6). Entre la dirección d_a de un centro y la d_b del siguiente: Δ = d_b − d_a llevado a (−180, 180] (el 180 exacto queda en +180), y dir_dominante = (d_a + f·Δ) mod 360, en [0, 360), con f la misma fracción entre centros que en T̄.

**Ejemplo** (D = 15, día 1 de primavera): está a 8/15 entre el centro del invierno y el de la primavera, así que T̄_min = 3 + (9 − 3) × 0,533 = 6,2 °C. Con A = −4, la mínima regional es 2,2 °C.

### F4. Anomalía del día

La fórmula A se define como:

`A(1) = clamp(σ × z_1, −A_max, A_max)` · `A(d) = clamp(ρ × A(d−1) + σ × √(1 − ρ²) × z_d, −A_max, A_max)`, con z_d de una normal estándar de la tirada por clave de temperatura. El día 1 es el primer día de la partida; después, d cuenta los días de juego de la partida sin reiniciarse con la estación ni con el año.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| ρ = `persistencia_anomalia` | float | 0–0,95 | — | data/ | Cuánto se conserva de un día de juego al siguiente. Con 1 la anomalía se congela, por eso el tope es 0,95 |
| σ = `desviacion_anomalia_c` | float | 0–6 | °C | data/ | Desviación típica estacionaria. Con 0 no hay anomalía y todos los días son la media |
| A_max = `anomalia_max_c` | float | 0–15 | °C | data/ | Tope de la anomalía. Validación: A_max ≥ 2σ, para que el tope recorte solo las colas y la anomalía no pase los días pegada a él |
| z_d | float | — | — | calculado | Normal estándar de la tirada por clave de temperatura |

**Rango de salida:** de −A_max a A_max. Con ρ = 0,6, una racha se reduce a la mitad en unos 1,4 días de juego. La normal debe ser reproducible en cualquier equipo (→ ADR).
**Ejemplo:** A(d−1) = −3, z = −0,5, σ = 2,5: A = −1,8 − 1,0 = −2,8 °C.

### F5. Viento regional del día

Las fórmulas se definen como:

`v_reg = min(v_max, λ[e] × (−ln u)^(1/k))` · `dir = (dir_dominante(día) + δ × (2u' − 1)) mod 360`, en [0, 360), con dir_dominante(día) interpolada entre los centros de las estaciones (F3)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| λ = `escala_viento_ms[e]` | float | 0–15 | m/s | data/ | Escala de Weibull de la estación |
| k = `forma_viento` | float | 1–4 | — | data/ | Forma de Weibull: con 2 es Rayleigh, típico del viento |
| v_max = `viento_max_ms` | float | 5–40 | m/s | data/ | Tope |
| u | float | (0, 1) | — | calculado | Sorteo por clave de la velocidad (nunca 0 ni 1; ADR-0004 D8) |
| u' | float | [0, 1) | — | calculado | Sorteo por clave de la dirección (u' < 1) |
| `direccion_dominante_grados[e]` | float | [0, 360) | ° | data/ | Dirección de la que viene el viento en la estación |
| δ = `dispersion_direccion_grados` | float | 0–180 | ° | data/ | Dispersión de la dirección |

**Rango de salida:** velocidad de 0 a v_max, a 10 m sobre un llano abierto (regla 1); la media antes del recorte es λ × Γ(1 + 1/k) (0,886 λ con k = 2). Con λ = 0 hay calma total. Dirección en [0, 360).
**Ejemplo:** λ = 4,5 y u = 0,1: v = 4,5 × √2,303 = 6,8 m/s.

### F6. Posición en el relieve

Las fórmulas se definen como:

`tpi_loc = z − z̄(radio_relieve_m)` · `tpi_valle = z − z̄(radio_valle_m)`

**Sobre la rejilla de microclima** (ADR-0023 D2 a D4). z es la cota media del terreno sin muros de la celda de microclima. Cada z̄(r) es la media en disco de las celdas cuyo centro dista como mucho r del centro de la celda, con el reflejo impar en el borde sobre las cotas medias de celda. Un radio de 256 m o más (con los valores propuestos, solo `radio_valle_m`) se calcula sobre la cota media por trozo de 32 m, interpolada, con una **tolerancia de 0,5 m** en z̄(`radio_valle_m`) frente al disco exacto sobre celdas de 2 m (a confirmar midiendo; ADR-0023 D3). El relieve suavizado en `radio_ladera_m` es la media en disco, y su pendiente y orientación salen por diferencias centradas entre celdas de microclima vecinas. La foto siguiente a una terraformación ya la refleja.

`hond = max(clamp(−tpi_loc / profundidad_hondonada_m, 0, 1), valle)`, con `valle = clamp(−tpi_valle / profundidad_valle_m, 0, 1)` si tpi_loc ≤ 0, y `valle = 0` si tpi_loc > 0

`expo = clamp(1 + tpi_loc / desnivel_exposicion_m, expo_min, expo_max)`

`sol = min(1, sin(pendiente_s) / sin(pendiente_solana_ref_grados)) × cos(orientación_s − orientacion_solana_grados)`, con pendiente_s y orientación_s las del relieve suavizado en `radio_ladera_m`; si pendiente_s = 0, la orientación no está definida y sol = 0

La hondonada mira dos escalas (decisión del usuario, 2026-11-26, revisión): la local, para las cubetas y los fondos pequeños, y la del valle, para que un llano bajo y ancho entre laderas también acumule el aire frío aunque sea plano. Manda la mayor. El término del valle solo cuenta si el sitio no está por encima de su media local (tpi_loc ≤ 0): una loma por debajo de la media del valle no es un fondo (decisión del usuario, 2026-11-26, tras la segunda revisión).

La solana se mide sobre el relieve suavizado (decisión del usuario, 2026-11-26, tras la segunda revisión): la pendiente y la orientación son las del relieve suavizado en un radio `radio_ladera_m` alrededor del sitio, con el mismo reflejo impar en el borde que z̄ (el núcleo de suavizado, → ADR; en un plano inclinado uniforme da su misma pendiente y orientación). Así un muro o un talud de una celda no son una solana plena, y aterrazar una umbría deja su orientación de ladera. La solana se normaliza con una pendiente de referencia: a partir de ella la ladera suavizada cuenta entera; las más suaves, una parte (una de 15° da 0,757). La restricción V22 (`pendiente_solana_ref_grados` ≤ `pendiente_natural_max_grados`, de `mundo/generacion-del-mapa`) compara con la pendiente sin suavizar, así que no garantiza que una ladera natural llegue a la solana plena medida sobre el relieve suavizado. No se afirma en esta especificación y se mide en el spike R-04 (decisión del usuario, 2026-11-26, tras la tercera revisión).

**Cota media en el borde** (decisión del usuario, 2026-11-26, revisión). Para z̄, los sitios de la ventana que quedan fuera del mapa toman una cota reflejada en el borde que continúa su pendiente (reflejo impar): `z_fuera = 2 × z_borde − z_reflejado`, con z_borde la cota del punto del borde más cercano y z_reflejado la del sitio simétrico dentro del mapa. Así el borde no crea hondonadas ni lomas falsas. Con la ventana cortada, un fondo cualquiera junto a la salida del río saldría como hondonada; con un espejo simple, una ladera que baja hacia el borde se doblaría en V y también.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| z, z̄(r) | float | — | m | calculado | Cota media de la celda de microclima y cota media en el radio r, con reflejo impar fuera del mapa (generación y terraformación) |
| pendiente_s, orientación_s | float | 0–90 / [0, 360) | ° | calculado | Del relieve suavizado en `radio_ladera_m` alrededor del sitio |
| `radio_ladera_m` | float | 5–200 | m | data/ | Radio del relieve suavizado para la solana y la umbría |
| `radio_relieve_m` | float | 50–1000 | m | data/ | Escala de la hondonada local y de la loma |
| `radio_valle_m` | float | 300–3000 | m | data/ | Escala del fondo de valle. Validación: > `radio_relieve_m` |
| `profundidad_hondonada_m` | float | 1–100 | m | data/ | Profundidad a la que una hondonada local cuenta entera. La validación exige > 0 |
| `profundidad_valle_m` | float | 1–200 | m | data/ | Profundidad bajo la media del valle a la que un fondo de valle cuenta entero. La validación exige > 0 |
| `pendiente_solana_ref_grados` | float | 5–60 | ° | data/ | Pendiente a partir de la cual una solana o una umbría cuenta entera. Validación: ≤ `pendiente_natural_max_grados` (`mundo/generacion-del-mapa`), para que la referencia no pida más pendiente que la natural; que alguna ladera suavizada llegue a ella no se afirma y se mide en el spike R-04 |
| `desnivel_exposicion_m` | float | 1–100 | m | data/ | Desnivel que dobla o anula la exposición. La validación exige > 0 |
| expo_min = `exposicion_min`, expo_max = `exposicion_max` | float | 0–1 / 1–3 | — | data/ | Topes del factor de exposición |
| `orientacion_solana_grados` | float | [0, 360) | ° | data/ | 180 en el hemisferio norte (laderas hacia el sur) |

**Rango de salida:** hond en [0, 1], expo en [expo_min, expo_max], sol en [−1, 1]: +1 es una solana de `pendiente_solana_ref_grados` o más, −1 una umbría igual y 0 el llano o una ladera al este o al oeste. El relieve solo cambia con la terraformación, y la foto siguiente a la obra ya lo refleja (casos límite; → ADR: cómo se recalcula).
**Ejemplos** (`profundidad_hondonada_m` 20, `profundidad_valle_m` 40, `desnivel_exposicion_m` 30, `pendiente_solana_ref_grados` 20):
- Un fondo 15 m por debajo de la media local y 10 m por debajo de la del valle: hond = max(0,75; 0,25) = 0,75, y expo = clamp(1 − 15/30) = 0,5.
- El centro de un llano ancho, a la media local (tpi_loc = 0) pero 30 m por debajo de la media del valle: hond = max(0; 0,75) = 0,75, y expo = 1.
- Una ladera de 15° al sur: sol = sin 15° / sin 20° = 0,757; una de 30° al sur, 1; una de 30° al norte, −1.

### F7. Temperatura local

Las fórmulas se definen como:

`T_max_loc = T_max_reg + Δ_alt + a_sol(día) × sol − a_veg × cob − a_agua × agua + a_desnudo × desnudo − a_nube × tormenta`

`T_min_loc = T_min_reg + Δ_alt − a_hond × hond × (1 − min(1, v_reg / v_mezcla)) × (1 − tormenta) + b_veg × cob + b_agua × agua − b_desnudo × desnudo × (1 − tormenta)`

con `Δ_alt = −gradiente_termico_c_km × (z − z_ref) / 1000` y `desnudo = max(0, 1 − cob − agua) × (1 − H/100)`; z es la cota media del terreno sin muros de la celda de microclima (regla 11)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `gradiente_termico_c_km` | float | 4–10 | °C/km | data/ | Gradiente térmico del aire; el estándar es 6,5 |
| z_ref | float | — | m | calculado | Cota del punto de inicio al terminar la generación; fija y guardada (regla 1) |
| cob | float | 0–1 | — | calculado | Cobertura media de vegetación, con los cultivos según su fase, en el disco de `radio_microclima_m` sobre la rejilla de microclima; fuera del mapa no cuenta (regla 11; ADR-0023 D3) |
| agua | float | 0–1 | — | calculado | Fracción de sitios con agua visible (estado Con agua o Inundado de hidrología en su último paso diario diferido) en el disco de `radio_microclima_m` sobre la rejilla de microclima. Como clima pone a 0 la cobertura de un sitio con agua visible, cob + agua ≤ 1 |
| H | float | 0–100 | % | calculado | Media de la humedad del suelo de los sitios de la celda de microclima (hidrología, foto del cierre; ADR-0023 D2) |
| desnudo | float | 0–1 | — | calculado | Cuánto de suelo desnudo y seco hay, descontando la cobertura y el agua visible del radio: 1 en un erial seco sin vegetación ni agua, 0 con cobertura y agua que suman 1 o con el suelo saturado |
| tormenta | int | 0 o 1 | — | calculado | 1 si el día es de tormenta (regla 4) |
| a_sol = `a_sol_c` | float | 0–6 | °C | data/ | Efecto de la solana y la umbría sobre la máxima, por estación (mayor en invierno) e interpolado entre los centros de las estaciones (F3) |
| a_nube = `a_nube_c` | float | 0–6 | °C | data/ | Cuánto baja la máxima el cielo cubierto de un día de tormenta |
| b_desnudo = `b_desnudo_c` | float | 0–4 | °C | data/ | Cuánto baja la mínima el frío radiativo del suelo desnudo y seco; un día de tormenta, nada (cielo cubierto) |
| a_veg = `a_veg_c`, b_veg = `b_veg_c` | float | 0–6 / 0–4 | °C | data/ | Cuánto baja la máxima y sube la mínima la vegetación |
| a_agua = `a_agua_c`, b_agua = `b_agua_c` | float | 0–4 / 0–4 | °C | data/ | Lo mismo para el agua |
| a_desnudo = `a_desnudo_c` | float | 0–6 | °C | data/ | Calor de más del suelo desnudo y seco |
| a_hond = `a_hondonada_c` | float | 0–8 | °C | data/ | Frío de más en las hondonadas en noche de calma |
| v_mezcla = `v_mezcla_ms` | float | 1–15 | m/s | data/ | Viento a partir del cual no se forma la inversión. La validación exige > 0 |

**Rango de salida.** La mínima local nunca debe pasar de la máxima local. La validación de datos lo garantiza exigiendo que la menor amplitud de las estaciones, mín(t_max − t_min), sea mayor que máx(`a_sol_c`) + máx(`a_veg_c` + `b_veg_c`, `a_agua_c` + `b_agua_c`) + `a_nube_c`. Es el peor caso: una umbría plena, con bosque denso o rodeada de agua (como cob + agua ≤ 1, la vegetación y el agua no suman sus efectos enteros a la vez), un día de tormenta. Con los valores propuestos, 12 > 4 + máx(4,5; 3,5) + 3 = 11,5. La interpolación de F3 da en cada día una amplitud al menos igual a la menor de las estaciones. La anomalía y la altitud no cuentan porque se suman igual a las dos. Las hondonadas y el suelo desnudo solo separan más la mínima de la máxima, y un día de tormenta la hondonada no actúa.

**Variación física de ± `variacion_microclima_max_c`** (regla 11; decisión del usuario, 2026-11-26, tras la segunda revisión). Sin contar la altitud (Δ_alt), que es física aparte, T_max_loc y T_min_loc no se apartan de la regional más de `variacion_microclima_max_c` (10 °C) en ningún sentido. La validación lo garantiza con los peores casos de cada suma:
- máxima hacia arriba (solana plena, erial seco): máx(`a_sol_c`) + `a_desnudo_c` ≤ 10. Propuesta: 4 + 3 = 7;
- máxima hacia abajo (umbría plena, bosque denso o agua, tormenta): máx(`a_sol_c`) + máx(`a_veg_c`, `a_agua_c`) + `a_nube_c` ≤ 10. Propuesta: 4 + 3 + 3 = 10, justo en el límite;
- mínima hacia abajo (hondonada plena en calma, erial seco, sin tormenta): `a_hondonada_c` + `b_desnudo_c` ≤ 10. Propuesta: 4 + 1,5 = 5,5;
- mínima hacia arriba (vegetación o agua): máx(`b_veg_c`, `b_agua_c`) ≤ 10, que ya cumplen sus rangos.

Como cob + agua ≤ 1, la vegetación y el agua no suman sus efectos enteros a la vez. Sin esta validación, los rangos de los parámetros permitirían +12 y −18 °C en la máxima.

**Ejemplo** (el momento de referencia). Noche de primavera temprana sin tormenta, con T_min_reg = 2,2 °C (día 1 de primavera con A = −4, F3) y viento de 1,5 m/s, a la cota de referencia:
- El llano desnudo y seco (hond = 0,75, cob = 0, agua = 0, H = 20): 2,2 − 4 × 0,75 × 0,7 − 1,5 × 1 × 0,8 = 2,2 − 2,1 − 1,2 = −1,1 °C: Helada.
- La ladera arbolada junto a la charca (cob = 0,6, agua = 0,2, hond = 0, H = 60; desnudo = max(0; 1 − 0,6 − 0,2) × 0,4 = 0,08): 2,2 + 0,9 + 0,3 − 1,5 × 0,08 = 3,28 °C: sin helada ni calor.

**Ejemplo de la máxima.** Centro del verano (día 8 con D = 15, `a_sol_c` = 2), T_max_reg = 30 °C, a la cota de referencia y sin tormenta:
- Solana de 15° (sol = 0,757, `a_sol_c` de verano 2), erial con H = 20: 30 + 1,51 + 3 × 0,8 = 33,91 °C.
- Umbría (sol = −0,757) con cob = 0,6, agua = 0,2 y H = 60 (desnudo = 0,08): 30 − 1,51 − 1,8 − 0,4 + 3 × 0,08 = 26,53 °C.

### F8. Humedad ambiental local

La fórmula HR_loc se define como (con las entradas de la celda de microclima, F7):

`HR_loc = min(100, HR_reg + c_agua × agua + c_veg × cob)`, con HR_reg la `humedad_ambiental_pct` del día, o la `humedad_tormenta_pct` del día el día de tormenta, interpoladas entre los centros de las estaciones como en F3 (regla 8).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `humedad_ambiental_pct[e]` | float | 0–100 | % | data/ | Humedad del aire regional de la estación |
| `humedad_tormenta_pct[e]` | float | 0–100 | % | data/ | Humedad del aire un día de tormenta en la estación. Validación: ≥ `humedad_ambiental_pct[e]` |
| c_agua = `c_agua_pct`, c_veg = `c_veg_pct` | float | 0–50 | % | data/ | Lo que suman el agua y la vegetación cercanas |
| agua, cob | float | 0–1 | — | calculado | F7 |

**Rango de salida:** de 0 a 100.
**Ejemplos:** centro del verano (día 8 con D = 15) con 45 % regional, agua 0,2 y cob 0,6: 45 + 4 + 9 = 58 %. Día de tormenta de verano (75 %) en el mismo sitio: 75 + 4 + 9 = 88 %. Día de tormenta de primavera (85 %) en la orilla, con agua = 1: 85 + 20 = 105, que se queda en 100.

### F9. Viento local

La fórmula v_loc se define como (con las entradas de la celda de microclima, F7; `v_rotor` no se calcula hasta que exista `energia/mecanica`, regla 13):

`v_loc = min(v_max, v_reg × expo × (1 − abrigo_veg × cob))` (a ras de suelo) · `v_rotor = min(v_max, v_reg × expo)` (a la altura de un rotor, regla 13)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| v_reg | float | 0–v_max | m/s | calculado | F5, a 10 m sobre un llano abierto |
| v_max = `viento_max_ms` | float | 5–40 | m/s | data/ | F5 |
| expo | float | expo_min–expo_max | — | calculado | F6 |
| `abrigo_veg` | float | 0–0,9 | — | data/ | Cuánto frena la vegetación el viento. Con 1 lo anularía, por eso el tope es 0,9 |
| cob | float | 0–1 | — | calculado | F7 |

**Rango de salida:** de 0 a v_max (`viento_max_ms`) las dos (decisión del usuario, 2026-11-26, revisión). La dirección es la regional; el relieve no la desvía en el MVP.
**Ejemplo:** 6,8 m/s en una loma (expo 1,4) sin vegetación da 9,52 m/s en las dos lecturas; en un fondo con bosque (expo 0,5, cob 0,8) da 6,8 × 0,5 × 0,52 = 1,77 m/s a ras de suelo y 3,4 m/s a la altura de un rotor. Con v_reg = 20 en una cresta (expo 1,5), las dos se recortan a 25.

## Casos límite
- **Si el sorteo da un año seco más de los permitidos:** el año es normal y su sorteo se consume igualmente, para que los años siguientes no cambien (F1).
- **Si una estación tiene tormentas y lluvia 0, o lluvia y ninguna tormenta:** la validación rechaza los datos y nombra el parámetro (regla 4; F2). Con datos válidos, una estación con tormentas siempre tiene lluvia, porque el factor del año no baja de 0,2: no hay tormentas sin agua.
- **Si la anomalía llega a su tope:** se recorta a ±`anomalia_max_c`, también el primer día de la partida, y la del día siguiente parte del valor recortado (F4).
- **Si en el mismo paso cambian el año, la estación y el día:** se aplica el orden de la regla 15: año y estación nuevos, sorteo del tipo de año y de las tormentas, tiempo del día y microclima. Los consumidores de las fases 1 a 4 ven todavía el clima del día que se cierra.
- **El primer día de la partida es parcial:** tiene el tiempo regional de un día entero, y si le toca tormenta, la tormenta cae entera, repartida en su duración y empezando no antes de su primer paso (`partida/tiempo`, regla 3; regla 16).
- **Duración de la tormenta (2026-11-29):** nunca es 0 ni cae en un solo paso; con duración fuera de 1–3 h en `data/`, la validación rechaza los datos y nombra `duracion_tormenta_h`. Ninguna tormenta empieza tan tarde que no quepa en el día: su paso de inicio se sortea entre los que la dejan entera dentro de él (regla 4; ADR-0023 D7). La franja horaria preferida sigue siendo diseño futuro [PREGUNTA: franja horaria de inicio].
- **Si el jugador planta, tala, terraforma o el agua cambia a mitad del día:** el microclima no cambia hasta la foto del día siguiente (regla 10). Plantar nunca cambia la lluvia (D14).
- **Si el radio del microclima o del relieve sale del mapa** (decisión del usuario, 2026-11-26, revisión): la cobertura y el agua se promedian solo con los sitios del mapa; fuera del mapa no hay valle que contar. La cota media z̄ se calcula con el relieve del borde reflejado de forma que continúe su pendiente (reflejo impar), para que el borde no cree hondonadas ni lomas falsas (F6).
- **Si un sitio es un muro, una pared de roca o tiene lámina de agua:** se le calcula el microclima igual, con la cota del terreno sin muros y su entorno. Que su cobertura sea 0 en un muro o en roca lo garantiza vegetación (contrato de vegetación; clima solo pone a 0 la de un sitio con agua visible, regla 11), y con lámina su H es la de hidrología. Que alguien lo use es cosa de ese sistema.
- **Si la mínima local queda justo en `umbral_helada_c`:** no tiene la condición Helada, porque la comparación es estrictamente menor. Si la máxima es justo `umbral_calor_c`, tiene la condición Calor (≥). Si se cumplen las dos, el sitio tiene las dos condiciones (regla 14).
- **Si el viento del día es 0:** la hondonada tiene su efecto entero, el viento local es 0 en todo el mapa y los molinos leen 0.
- **Si el viento local pasaría de `viento_max_ms`** (una cresta expuesta un día de viento fuerte): se recorta a `viento_max_ms`, a ras de suelo y a la altura de un rotor (F9).
- **Si el día es de tormenta:** el cielo cubierto baja la máxima en `a_nube_c`, y ni la hondonada ni el suelo desnudo enfrían la noche, haga el viento que haga (F7). Es un día cubierto para el ciclo de luz: sin luz directa ni sombras, con la misma luz total y sin relámpagos (Requisitos visuales).
- **Si una loma queda por debajo de la media del valle** (tpi_loc > 0, tpi_valle < 0): el término del valle no cuenta, y su hondonada es 0 (F6).
- **Si un sitio es un muro o un talud, o se aterraza una umbría:** la solana se mide sobre el relieve suavizado en `radio_ladera_m`, así que un muro no es una solana plena y la terraza conserva la orientación de la ladera (F6).
- **Si cambia la estación:** `a_sol_c`, la humedad regional y la dirección dominante se interpolan como la temperatura (F3), sin saltos.
- **Si el relieve suavizado es llano** (pendiente_s = 0): la orientación no está definida y sol = 0 (F6).
- **Si la consulta se abre antes del amanecer o de las horas centrales:** muestra «—» en la mínima y la Helada antes de `hora_muestra_minima`, y en la máxima y el Calor antes de `hora_muestra_maxima` (Requisitos de interfaz). Justo a esa hora ya se muestran. La foto ya existe; solo no se enseña lo que aún no ha pasado.
- **Si vegetación publica cobertura en un sitio con agua visible:** clima la lee como 0 (regla 11).
- **Si los `data/` rompen la amplitud mínima de F7, la variación física de ± `variacion_microclima_max_c`, la tormenta mínima de F2, o una magnitud que divide vale 0** (`profundidad_hondonada_m`, `profundidad_valle_m`, `desnivel_exposicion_m` o `v_mezcla_ms`): la validación los rechaza al arrancar, con un mensaje que nombra el parámetro, y no los recorta.
- **Si el jugador llena el llano de bosque y charcas para librarse de las heladas:** puede hacerlo, y es el bucle que se busca (pilar 1). Su límite es físico: como cob + agua ≤ 1, la vegetación y el agua suben la mínima como mucho máx(`b_veg_c`, `b_agua_c`) (1,5 °C), y además quitan el frío del suelo desnudo (`b_desnudo_c`, 1,5 °C), así que un día muy frío hiela igual. Las charcas pierden agua por evaporación (hidrología).
- **Si la terraformación crea una hondonada nueva:** es más fría por la noche desde la foto siguiente, sin regla especial. El juego valida la física, no avisa.
- **Si se terraforma el rellano de inicio:** la cota de referencia no cambia (regla 1). Solo cambia el microclima de los sitios cuyo relieve cambia.
- **Si un sistema o la interfaz piden el tiempo de un día futuro o el tipo de año:** no hay dato que dar (regla 17). El tipo de año solo lo lee hidrología, para el año en curso.
- **Si el juego está en pausa o cambia de velocidad:** el clima solo cambia en la fase 5 del paso que cierra un día, así que la velocidad no cambia el resultado (`partida/tiempo`, regla 10).
- **Si se guarda y se carga:** el clima regional sigue igual que sin guardar: la cota de referencia, el tipo de año, las tormentas de la estación, y la anomalía van en el guardado; las tiradas por clave no tienen estado que guardar. La foto del microclima se guarda con la partida y entra en el hash (ADR-0023 D6): no se recalcula al cargar.
- **Si un mod cambia el clima o `dias_por_estacion`:** se aplica antes de empezar la partida. La interpolación de F3 y el límite de tormentas por estación (⌊D/2⌋) se ajustan a la nueva D, y el guardado registra el mod. Con otra D cambian cuántos días naturales dura una racha y cuántos días de Helada o Calor hay por estación (regla 6, clase de proceso); las tormentas por estación no cambian. Por eso, con los valores propuestos (7 tormentas en otoño), D tiene que ser al menos 14; con menos, el mod tiene que bajar también las tormentas (`partida/tiempo`, Fórmulas: «Mínimo de 10 días»). Durante la partida no se cambia (`partida/tiempo`, regla 13).
- **Si llueve con temperatura bajo cero:** la lluvia es líquida igual (regla 2; §9).
- **Si cambia la estación, la ET0 salta** (decisión del usuario, 2026-11-26, tras la tercera revisión): `et0_mm_dia` no se interpola, porque es el contrato aprobado de hidrología (su F3 y su F4 la leen por estación). Es una excepción declarada a «sin saltos» de la temperatura, la humedad, `a_sol_c` y la dirección. No se propone nada a hidrología.
- **Si vegetación publica cobertura mayor que 0 en un muro o en roca:** es contrato de vegetación, no de clima (decisión del usuario, 2026-11-26, tras la tercera revisión). Clima no la fuerza a 0, y CA-44 solo exige que no haya NaN.

## Dependencias

**Clima depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| partida/tiempo (aprobado) | Fuerte | Fecha, estación, año y sus cambios; fase 5 (regla 12); `dias_por_estacion` (F3) | — |
| mundo/generacion-del-mapa (aprobado), mundo/terraformacion (aprobado) | Fuerte (microclima) | Cota por sitio (clima deriva la pendiente y la orientación suavizadas, F6); punto de inicio al terminar la generación (cota de referencia, regla 1); `pendiente_natural_max_grados`, para validar `pendiente_solana_ref_grados` ≤ `pendiente_natural_max_grados` (F6, F7) | — |
| agua/hidrologia (aprobado) | Débil (microclima) | Agua visible por sitio (estados Con agua o Inundado del último paso diario diferido) y humedad del suelo cerrada en la fase 3 (F7, F8). El clima regional no depende de hidrología | — |
| ecologia/vegetacion (borrador) | Débil (microclima) | Cobertura vegetal por sitio, con los cultivos según su fase; clima la pone a 0 en los sitios con agua visible al leerla (regla 11; F7 a F9). Vegetación lee a cambio el microclima | Hasta su implementación, contrato provisional: la cobertura de las plantas iniciales, la misma que usa hidrología (ciclo 3 del mapa: vegetación publica la cobertura y clima solo la lee) |

No hay ningún ciclo en el tiempo. El clima regional no depende de nada del valle. El microclima del día lee lo que hidrología y vegetación cerraron en la fase 3, y ellos leen la foto en los pasos siguientes.

**Dependen de clima:**

| Sistema | Tipo | Qué lee | ¿Lo declara? |
|---|---|---|---|
| agua/hidrologia | Fuerte | Tipo de año, la lluvia de cada paso de la tormenta del día según el hietograma (regla 4), ET0 de la estación | Sí (propagación del 2026-11-26). Sus parámetros se recalibran con el factor de lluvia del año en el spike R-04 |
| partida/tiempo | — | Nada: solo le da el calendario. Su tabla nombra a clima | Sí. Su regla 4 recoge la cuarta clase de proceso, «muestra por día de juego» (propagada en modo admin, decisión del usuario del 2026-11-26) |
| ecologia/vegetacion (borrador) | Fuerte | Temperaturas mínima y máxima locales a ras de suelo (no lee la humedad ambiental ni el viento; primera revisión de vegetación, 2026-11-27). Publica además la cobertura (regla 11) | Especificada (borrador) |
| agricultura/cultivos, ecologia/estado-ecologico | Fuerte | Temperatura, humedad ambiental y viento a ras de suelo locales; condiciones Helada y Calor, contadas en días de juego (regla 6). Cultivos publica además la cobertura, según su fase (regla 11) | Aún no existen |
| mundo/suelo (borrador) | Débil (futuro) | Temperatura local a ras de suelo, solo en el futuro; en el MVP suelo no lee nada de clima (decisión del usuario, 2026-11-27) | Especificado (borrador) |
| colonos/necesidades | Fuerte | Temperatura local: el frío, para el calor mínimo (mapa de sistemas, decisión del usuario del 2026-11-26) | El mapa sí; su especificación aún no existe |
| energia/mecanica (Alpha), energia/vapor-y-carbon (Alpha) | Fuerte / débil | Viento local a la altura de un rotor (regla 13); el calor residual será un factor de clima (regla 20) | El mapa sí |
| colonos/salud (Vertical slice) | Fuerte | Humo y polvo locales (regla 20) | El mapa sí |
| logistica/caminos (aprobado) | Débil | Tormentas, a través de la lámina que aplica hidrología (barro) | Nombra a `mundo/clima` en un caso límite |
| interfaz/ciclo-de-luz | Débil | Si el día está cubierto (los días de tormenta) | Sí (borrador; su regla 14, desde las decisiones del 2026-11-26) |
| interfaz/herramientas-de-trazado | Débil | Foto del microclima del día por sitio y condiciones Helada y Calor, para la sección de clima de «consultar un sitio»; `hora_muestra_minima` y `hora_muestra_maxima` | Sí (propagado en modo admin, 2026-11-26: su regla 16, sección de clima) |
| interfaz/capas-de-informacion, interfaz/avisos y la presentación | Débil | Clima del día y foto del microclima | No; lo recogen los Requisitos visuales y sonoros y los Requisitos de interfaz |

## Parámetros (van a data/)

La validación al arrancar comprueba el rango de cada parámetro, que cada tabla por estación tenga sus cuatro valores, y estas restricciones:
- `prob_anio_seco` y `prob_anio_humedo` en su rango válido, 0–1 (F1), y `prob_anio_seco` + `prob_anio_humedo` ≤ 1. Para estos dos, el rango seguro de la tabla es una guía de balance: un valor fuera de él y dentro del válido se acepta (decisión del usuario, 2026-11-26, tras la segunda revisión);
- en cada estación con tormentas, `lluvia_mm_estacion[e]` × `factor_lluvia_anio_seco` × (1 − `variacion_tormenta`) / `tormentas_por_estacion[e]` ≥ 1 unidad discreta de lámina (F2);
- las cuatro sumas de la variación física de F7, cada una ≤ `variacion_microclima_max_c`. `variacion_microclima_max_c` tiene rango de 4 a 20, y las restricciones se dejan como protección, sin casos frontera en CA-38 (decisión del usuario, 2026-11-26, tras la tercera revisión). Con el tope en su máximo de 20, ninguna suma puede incumplirlo con los rangos de los demás parámetros (el peor caso, la máxima hacia abajo, suma como mucho 18);
- `pendiente_solana_ref_grados` ≤ `pendiente_natural_max_grados` de `mundo/generacion-del-mapa` (F6). Es la restricción **V22** de generación: la valida clima, su dueño, con el valor de generación (generación, sus Validaciones y Parámetros);
- `hora_muestra_minima` < `hora_muestra_maxima` (Requisitos de interfaz);
- `factor_lluvia_anio_seco` < 1 < `factor_lluvia_anio_humedo`;
- `tormentas_por_estacion[e]` = 0 si y solo si `lluvia_mm_estacion[e]` = 0;
- `tormentas_por_estacion[e]` ≤ ⌊`dias_por_estacion` / 2⌋ (de hidrología);
- `t_max_media_c[e]` > `t_min_media_c[e]` en cada estación, y mín(t_max − t_min) > máx(`a_sol_c`) + máx(`a_veg_c` + `b_veg_c`, `a_agua_c` + `b_agua_c`) + `a_nube_c` (F7);
- `anomalia_max_c` ≥ 2 × `desviacion_anomalia_c` (F4);
- `humedad_tormenta_pct[e]` ≥ `humedad_ambiental_pct[e]` en cada estación (F8);
- `profundidad_hondonada_m`, `profundidad_valle_m`, `desnivel_exposicion_m` y `v_mezcla_ms` > 0;
- `radio_valle_m` > `radio_relieve_m`;
- `exposicion_min` ≤ 1 ≤ `exposicion_max`;
- `umbral_helada_c` < `umbral_calor_c`;
- `lado_microclima_celdas` es divisor de 16;
- `hietograma_pesos` es una lista no vacía de enteros positivos, y ningún paso de ninguna tormenta válida lleva más de la mitad de la lámina (ADR-0023 D7); la duración mínima de `duracion_tormenta_h` es de 1 h o más.

Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro. El rango que se valida es el rango seguro de la tabla, salvo en `prob_anio_seco` y `prob_anio_humedo`, que se validan con su rango válido (arriba).

**Clima regional: año y lluvia.** Pasaron de hidrología a clima con los mismos valores (elección del usuario, 2026-11-26; propagación del 2026-11-26).

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `prob_anio_seco` | 0,2 | 0–0,5 (válido: 0–1) | Valle inhabitable | Sin tensión de verano | F1; hidrología F1 |
| `prob_anio_humedo` | 0,15 | 0–0,4 (válido: 0–1) | Inundaciones frecuentes | Sin crecidas extraordinarias | F1; hidrología regla 3 |
| `max_anios_secos_seguidos` | 2 | 1–4 | Rachas imposibles de aguantar | Nunca dos veranos secos seguidos | F1 |
| `factor_lluvia_anio_seco` (nuevo) | 0,6 | 0,2–0,9 | El año seco no se nota en la lluvia | Estaciones casi sin lluvia | F2 |
| `factor_lluvia_anio_humedo` (nuevo) | 1,4 | 1,1–2 | Tormentas enormes; deja de ser semiárido | Sin años de alivio | F2 |
| `lluvia_mm_estacion` (primavera / verano / otoño / invierno) | 80 / 18 / 120 / 80 | 0–500 | Deja de ser semiárido | Nada que infiltrar | F2 |
| `tormentas_por_estacion` (p / v / o / i) | 6 / 2 / 7 / 6 | 0–30 | Lluvia fina que no escurre | Tormentas enormes | F2 |
| `hietograma_pesos` (nuevo) | [1] (uniforme en el MVP) | lista de enteros positivos | — | — | Regla 4; F2 |
| `variacion_tormenta` | 0,6 | 0–0,9 | Tormentas muy desiguales | Todas iguales | F2 |
| `duracion_tormenta_h` (mín. / máx.; nuevo, 2026-11-29; sorteo en minutos enteros) | 1 / 3 | 1–3 por ahora (evolución futura: [PREGUNTA]) | Aguacero que casi no se reparte | La tormenta se parece a lluvia de todo el día | Regla 4 |
| `et0_mm_dia` (p / v / o / i; tasa lenta, por día natural) | 4 / 7 / 3 / 1 | 0–10 | Charcas imposibles | El verano no aprieta | Regla 5; hidrología F3 y F4 |

**Clima regional: temperatura, viento y humedad** (nuevos)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `t_min_media_c` (p / v / o / i; en el centro de la estación) | 9 / 19 / 12 / 3 | −30–35 | No hay heladas nunca | Heladas todo el año | F3; heladas |
| `t_max_media_c` (p / v / o / i; en el centro de la estación) | 22 / 33 / 24 / 15 | −20–45 | Calor todo el verano | El verano no aprieta | F3; Calor |
| `persistencia_anomalia` (por día de juego) | 0,6 | 0–0,95 | Rachas eternas | Ruido diario sin rachas | F4 |
| `desviacion_anomalia_c` | 2,5 | 0–6 | Tiempo errático | Todos los días iguales | F4 |
| `anomalia_max_c` (≥ 2 × `desviacion_anomalia_c`) | 8 | 0–15 | Extremos irreales | Sin extremos | F4 |
| `escala_viento_ms` (p / v / o / i; a 10 m sobre un llano abierto) | 4,5 / 4 / 3,5 / 4,5 | 0–15 | Vendavales a diario | Molinos inútiles | F5 |
| `forma_viento` | 2 | 1–4 | Viento casi constante | Muchas calmas y rachas | F5 |
| `viento_max_ms` (regional y local) | 25 | 5–40 | — | Tope que se nota | F5, F9 |
| `direccion_dominante_grados` (p / v / o / i; de dónde viene) | 270 / 90 / 90 / 270 | [0, 360) | — | — | F5; presentación; molinos |
| `dispersion_direccion_grados` | 60 | 0–180 | Dirección al azar | Siempre la misma | F5 |
| `humedad_ambiental_pct` (p / v / o / i) | 60 / 45 / 65 / 70 | 0–100 | Clima húmedo (contra D10) | Aire de desierto | F8 |
| `humedad_tormenta_pct` (p / v / o / i; ≥ la de la estación) | 85 / 75 / 85 / 90 | 0–100 | Todo el mapa a 100 y el microclima desaparece ese día | La tormenta no se nota en el aire | F8 |

**Microclima local** (nuevos)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `lado_microclima_celdas` (nuevo; técnico; no cambia en una partida empezada) | 4 (8 m; el usuario quiere valorar 4 o 2 m más adelante) | divisor de 16 | Microclima con saltos grandes | La foto no cabe en el cierre del día | Regla 10; ADR-0023 D1 |
| `radio_microclima_m` | 30 | 5–200 | Un bosquecillo refresca medio valle | Cada árbol solo se afecta a sí mismo | F7–F9; coste (→ ADR) |
| `radio_relieve_m` | 200 | 50–1000 | Solo cuentan los grandes valles | Cada bache es una hondonada | F6 |
| `radio_valle_m` (> `radio_relieve_m`) | 1.000 | 300–3000 | El fondo de valle se confunde con el mapa entero | Los llanos anchos no acumulan frío | F6; coste (→ ADR) |
| `profundidad_hondonada_m` | 20 | 1–100 | Las hondonadas no enfrían | Cualquier bajada es helada | F6, F7 |
| `profundidad_valle_m` | 40 | 1–200 | El fondo de valle no enfría | Todo el fondo de valle es una helada | F6, F7 |
| `radio_ladera_m` (nuevo) | 30 (provisional; se calibra en el spike R-04) | 5–200 | Las laderas pequeñas no tienen solana ni umbría | Un muro o un talud cuentan como solana plena | F6; coste (→ ADR) |
| `pendiente_solana_ref_grados` (≤ `pendiente_natural_max_grados`) | 20 (la `pendiente_natural_max_grados` de generación) | 5–60 | Solo las paredes tienen solana y umbría (D24) | Cualquier bache es una solana | F6 |
| `desnivel_exposicion_m` | 30 | 1–100 | El relieve no cambia el viento | Exposición extrema | F6, F9 |
| `exposicion_min` / `exposicion_max` | 0,5 / 1,5 | 0–1 / 1–3 | — | — | F6, F9 |
| `orientacion_solana_grados` | 180 | [0, 360) | — | — | F6 (hemisferio) |
| `gradiente_termico_c_km` | 6,5 | 4–10 | Las alturas se hielan | La altura no cuenta | F7 |
| `a_sol_c` (p / v / o / i; mayor con el sol bajo) | 3 / 2 / 3 / 4 | 0–6 | Las umbrías no tienen verano | La orientación no cuenta (D24) | F7 |
| `a_nube_c` | 3 | 0–6 | Los días de tormenta son de invierno | La tormenta no refresca | F7 |
| `b_desnudo_c` | 1,5 | 0–4 | El erial hiela cada noche | El erial no se distingue de noche | F7 |
| `a_veg_c` / `b_veg_c` | 3 / 1,5 | 0–6 / 0–4 | La vegetación es un aire acondicionado mágico | Plantar no cambia el microclima (rompe el pilar 1) | F7 |
| `a_agua_c` / `b_agua_c` | 2 / 1,5 | 0–4 / 0–4 | Ídem con el agua | El agua no templa | F7 |
| `a_desnudo_c` | 3 | 0–6 | El erial es un horno | El erial no se distingue | F7 |
| `a_hondonada_c` | 4 | 0–8 | Heladas en cualquier fondo | Sin heladas de llano | F7 |
| `v_mezcla_ms` | 5 | 1–15 | Siempre hay inversión | Casi nunca hay inversión | F7 |
| `c_agua_pct` / `c_veg_pct` | 20 / 15 | 0–50 | Aire saturado junto a cualquier charco | El agua no humedece el aire | F8 |
| `abrigo_veg` | 0,6 | 0–0,9 | El bosque anula el viento | El bosque no abriga | F9 |
| `umbral_helada_c` | 0 | −5–3 | Heladas que no lo son | Heladas que no se ven | Regla 14 |
| `umbral_calor_c` | 35 | 25–45 | El calor no se ve | Calor cada día de verano | Regla 14 |
| `variacion_microclima_max_c` (nuevo) | 10 (decisión del usuario, 2026-11-26) | 4–20 (decisión del usuario, 2026-11-26, tras la tercera revisión; un mod puede cambiarlo dentro del rango) | El microclima deja de ser creíble | Los factores no caben con sus valores propuestos | Regla 11; F7 (validación) |

**Presentación e interfaz** (nuevos; no cambian la simulación)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `viento_polvo_ms` | Lo fija el art-director con captura | 0–`viento_max_ms` | Nunca se levanta polvo | Polvo con cualquier brisa | Requisitos visuales (viento) |
| `desnudo_polvo` | Lo fija el art-director con captura | 0–1 | Nunca se levanta polvo | Polvo en suelo que casi no está desnudo | Requisitos visuales (viento); F7 (`desnudo`) |
| `hora_muestra_minima` (hh:mm, hora del reloj de la partida) | 06:00 (provisional: el amanecer; decisión del usuario, 2026-11-26) | 00:00–12:00 | La helada de hoy se ve tarde | Se enseña la helada antes de que pase | Requisitos de interfaz (consulta); `interfaz/herramientas-de-trazado`, regla 16 |
| `hora_muestra_maxima` (hh:mm, hora del reloj de la partida) | 14:00 (provisional: las horas centrales; decisión del usuario, 2026-11-26) | 10:00–16:00 | El calor de hoy se ve tarde | Se enseña el calor antes de que pase | Requisitos de interfaz (consulta); `interfaz/herramientas-de-trazado`, regla 16 |

Las dos horas son fijas del reloj de la partida, independientes de la luz (`interfaz/ciclo-de-luz`) y de las franjas. La validación exige `hora_muestra_minima` < `hora_muestra_maxima`, para que la mínima nunca se enseñe después que la máxima.

`dias_por_estacion` se define en `partida/tiempo` y aquí no se duplica.

## Requisitos visuales y sonoros
Mientras se use greybox y Kenney, lo que importa es qué tiene que leerse, no el arte final. Las señales las fija el art-director, y el godot-shaders-specialist hace las de material.

- **El cielo y la luz leen el clima del día, nunca el de mañana** (regla 17; elección del usuario, 2026-11-26).
  - Un día de tormenta, el cielo se cubre desde las 00:00 y llueve visiblemente durante el día. El día anterior no da ninguna pista.
  - Un día sin tormenta tiene el cielo de su estación.
  - **Día cubierto** (decisión del usuario, 2026-11-26, tras la segunda revisión; la misma que la 1(a) de `interfaz/ciclo-de-luz`). Un día de tormenta es un día cubierto: se ven las nubes y la lluvia, y el ciclo de luz quita la luz directa y las sombras sin bajar la luz total, respetando su mínimo de noche, su filtro y su límite de destellos, también con la luz fija (su regla 14). Clima solo le dice si el día está cubierto; la luz es de `interfaz/ciclo-de-luz`.
  - **Sin relámpagos visuales:** la tormenta se oye (trueno), pero no destella (decisión del usuario, 2026-11-26, tras la segunda revisión).
- **Lluvia:** cae sobre todo el mapa a la vez, porque es regional (regla 2), y siempre es líquida, aunque haga frío.
- **Helada:** los sitios con la condición Helada se ven con escarcha en las primeras horas del día, y se funde hacia el mediodía. Un sitio con las dos condiciones muestra la escarcha por la mañana y la reverberación a mediodía.
  - **Franjas del mundo frente a la consulta** (decisión del usuario, 2026-11-26, tras la tercera revisión). El art-director fija con captura las franjas de la escarcha y de la reverberación, sin empezar nunca la escarcha antes de `hora_muestra_minima` ni la reverberación antes de `hora_muestra_maxima`: el mundo no enseña lo que la consulta aún oculta («el mundo sorprende», pero no por delante de la ficha).
  - La señal no depende solo del color ni del brillo: se lee por la **textura y el blanqueado del suelo y las plantas con luz ambiente**, porque a las 07:00 o en un día cubierto no hay luz directa (decisión del usuario, 2026-11-26, tras la tercera revisión). El brillo puede añadirse, pero no se cuenta con él.
  - El agua visible nunca muestra hielo, aunque su sitio tenga la condición Helada (§9: no hay congelación del agua).
  - Así se lee el momento de referencia: el llano blanco y la ladera arbolada verde.
- **Calor:** en los sitios con la condición Calor, reverberación del aire en las horas centrales, sobre todo encima del suelo desnudo.
- **Viento:** se lee en la vegetación, que se mueve con el viento local, y en el polvo que se levanta del suelo desnudo y seco cuando el viento local a ras de suelo alcanza `viento_polvo_ms` y el sitio tiene `desnudo` ≥ `desnudo_polvo` (F7), dos umbrales de presentación en `data/` que fija el art-director con captura (decisión del usuario, 2026-11-26, tras la segunda y la tercera revisión; así «desnudo y seco» tiene un umbral y no contradice a F7). Ese polvo es solo presentación: el polvo como condición de salud (D32) llegará más adelante (regla 20). La dirección se lee igual en todo el mapa.
- **Reducir movimiento** (decisión del usuario, 2026-11-26, tras la segunda revisión): una opción de `partida/opciones-y-mods` que atenúa el movimiento de la lluvia, la reverberación, el polvo y el de la vegetación con el viento (tercera revisión). Cada señal tiene una versión fija con la opción activada, que fija el art-director con captura; las señales se siguen leyendo.
- **Lluvia y nubes frente a las marcas** (decisión del usuario, 2026-11-26, tras la tercera revisión; la misma que la 9(a) de `interfaz/ciclo-de-luz`): la lluvia y las nubes de clima no tapan ninguna marca (de obra, de herramienta o de aviso). Las marcas críticas se dibujan encima de las demás, y la parte tapada de una marca crítica se dibuja con trazo distinto.
- **Temperatura y humedad del aire** no tienen señal propia más allá de la helada y el calor. Sus efectos se ven en la vegetación y los cultivos, que son de sus sistemas.
- **Lo que necesita la vista:**
  - del día: si hay tormenta, la temperatura regional, y la velocidad y dirección del viento;
  - por sitio: las condiciones Helada y Calor y el viento local a ras de suelo;
  - la hora la da tiempo.
- **Presupuesto de render** (lluvia en todo el mapa, escarcha, reverberación): → ADR, con el technical-artist.
- **Sonido:**
  - la lluvia y algún trueno el día de tormenta (sin relámpagos visuales);
  - el viento, con un volumen que sigue al viento local cerca de la cámara (el sonido de lejos de `interfaz/camara-y-controles`);
  - el silencio de la calma.

  Lo especifica el sound-designer.

## Requisitos de interfaz
- **Sin indicador permanente del tiempo** (elección del usuario, 2026-11-26). El clima se lee en el mundo (principio transversal).
- **Consulta de un sitio:** la sección de clima de «consultar un sitio» (`interfaz/herramientas-de-trazado`, regla 16, que ya la recoge) con la temperatura mínima y máxima local de hoy, la humedad del aire local, el viento local y su dirección, y las condiciones Helada y Calor (o «sin helada ni calor» si no tiene ninguna, y solo desde `hora_muestra_maxima`; ver abajo). Solo hoy: nunca el día de mañana, ni el tipo de año, ni las tormentas que quedan (regla 17).
  - **Qué viento enseña:** el viento local **a ras de suelo** (regla 13), que es el que lee la presentación y el que se ve en la vegetación y el polvo. El viento a la altura de un rotor solo lo lee `energia/mecanica` (Alpha). La consulta del MVP solo enseña el viento a ras de suelo; si, cuando haya molinos, debe enseñar también el de la altura de un rotor lo decide `energia/mecanica` (Alpha) (decisión del usuario, 2026-11-26; cierra la pregunta 7 aplazándola).
  - **Lo que aún no ha pasado no se enseña** (decisión del usuario, 2026-11-26, tras la segunda revisión; «el mundo sorprende»). La mínima y la condición Helada se muestran desde `hora_muestra_minima` (06:00 provisional, el amanecer), y la máxima y la condición Calor, desde `hora_muestra_maxima` (14:00 provisional, las horas centrales): dos parámetros de clima en `data/`, horas fijas del reloj de la partida (decisión del usuario, 2026-11-26). Antes de esas horas, la consulta muestra «—» en su lugar, con el texto «se sabrá a las 06:00» (o a las 14:00 en la máxima y el Calor; las horas salen de los parámetros) (decisión del usuario, 2026-11-26, tras la tercera revisión). La humedad y el viento se muestran todo el día. La foto existe desde las 00:00 (regla 10); solo cambia lo que la consulta enseña.
  - **Ficha entre `hora_muestra_minima` y `hora_muestra_maxima`** (decisión del usuario, 2026-11-26, tras la tercera revisión): dos líneas, «Helada: no» (o «Helada: sí») y «Calor: —». «Sin helada ni calor» solo aparece desde `hora_muestra_maxima`, cuando las dos condiciones ya se conocen. Antes de `hora_muestra_minima`, las dos líneas llevan «—».
  - **«Mínima de hoy» en el panel del colono** (Cambio admin 2026-11-30, `interfaz/capas-de-informacion/panel-del-colono.md`, regla 7): la temperatura mínima local que el panel muestra es el **valor del día ya publicado** (la foto de las 00:00, el que pesa hoy en el frío), rotulado «Mínima de hoy», y no una previsión de la noche. Sigue las mismas horas que la consulta: el panel no la muestra antes de `hora_muestra_minima` (muestra «—»). Clima no publica nada nuevo para el panel.
  - **Viento:** se escribe «del NO, 3 m/s» (de dónde viene y su velocidad), con flecha y texto, nunca solo con la flecha (decisión del usuario, 2026-11-26, tras la tercera revisión). El texto de las ocho direcciones sale de claves de traducción.
- **Sin capa de microclima en el MVP** (decisión del usuario, 2026-11-26, tras la segunda revisión): basta la consulta. Si más adelante hay capa, lo decide `interfaz/capas-de-informacion`, y seguiría las mismas horas de la consulta.
- **Sin avisos propios** (elección del usuario, 2026-11-26). Clima no avisa de heladas, calor, tormentas ni años secos. Las consecuencias (un cultivo helado, colonos con calor) las avisan sus sistemas si son críticas, siempre del estado actual.

Opciones del jugador (Cambio admin 2026-11-30): la pausa automática, el volumen y «reducir movimiento» son opciones de `partida/opciones-y-mods` (reglas 7, 12 y 13); clima solo las enlaza y no define ninguna. «Reducir movimiento» vuelve fija la versión de cada señal de movimiento (lluvia, reverberación, polvo, viento en la vegetación) descrita en los requisitos visuales.

📌 Interfaz: el ux-designer debe especificar la sección de clima de la consulta y la opción «reducir movimiento» en `docs/10-sistemas/interfaz/` y `partida/opciones-y-mods` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| partida/tiempo (aprobado) | Calendario y estaciones (regla 2); inicio y primer día parcial (regla 3); clases de procesos (regla 4); la fase 5 como único momento de cambio de clima y las fases del paso (regla 12); lo que no se cambia en partida (regla 13); `dias_por_estacion` | Reglas 4 a 6, 15 y 16; F3; casos límite |
| agua/hidrologia (aprobado) | Contrato de lluvia, tormentas, ET0 y tipo de año (reglas 2 y 4, F1, Parámetros), que pasa a clima; sombra de la vegetación en la evaporación (F3, F4); asentamiento (regla 16); agua visible y humedad del suelo por sitio | Reglas 3 a 5 y 16; F1, F2, F7 y F8; Parámetros |
| mundo/generacion-del-mapa (aprobado) | Cota, pendiente y orientación del terreno; punto de inicio | Regla 1; F6, F7 |
| mundo/terraformacion (aprobado) | Cambios de relieve que recalculan F6 | Regla 19; F6; casos límite |
| logistica/caminos (aprobado) | Barro por la lámina de las tormentas (a través de hidrología) | Dependencias |
| ecologia/vegetacion (borrador) | Cobertura vegetal por sitio (la misma que usan hidrología y suelo); vegetación lee el microclima | F7 a F9 |
| mundo/suelo (borrador) | Temperatura local, solo en el futuro (en el MVP no la usa) | F7 |
| interfaz/ciclo-de-luz (borrador) | Día cubierto en los días de tormenta (su regla 14): sin luz directa ni sombras, misma luz total, también con la luz fija; sin relámpagos | Requisitos visuales |
| interfaz/herramientas-de-trazado (aprobado) | «Consultar un sitio» (regla 16), donde va la sección de clima | Requisitos de interfaz |
| interfaz/capas-de-informacion, interfaz/avisos (sin especificación o en revisión) | Sin capa de microclima en el MVP (lo decide capas); clima no tiene avisos | Requisitos de interfaz |
| partida/opciones-y-mods (sin especificación) | Opción «reducir movimiento» | Requisitos visuales |

## Pendiente de arquitectura (→ ADR)
- **Azar determinista:**
  - propósitos de azar por clave de clima (tipo de año, tormentas, temperatura y viento; decidido en ADR-0005, aprobado), de forma que el tipo del año n dependa solo de la semilla y de n, y las tormentas solo de la semilla, el año y la estación (reglas 3, 4 y 18);
  - normal y Weibull reproducibles entre equipos (log, raíz, trigonometría) (F4, F5).
- **Cantidades discretas:** la suma exacta de las tormentas de una estación (F2).
- **Microclima (resuelto: ADR-0023, aprobado el 2026-12-03):** celda de 8 m (`lado_microclima_celdas`; a revisar hacia 4 o 2 m), medias en disco y nivel de trozos para el valle con tolerancia de 0,5 m, recálculo tras terraformar, foto en `double` en la fase 5 y guardada con la partida (con el hash), y lluvia entregada por paso. Falta medir el coste de la foto y la tolerancia del valle en la primera historia del microclima (ADR-0023, criterios 3, 5 y 6).
- **Tolerancia y tipo numérico** (decisión del usuario, 2026-11-26, tras la tercera revisión): se mantiene la tolerancia por defecto de ± 1e-6 de los criterios sobre las entradas de la celda, y las fórmulas de clima usan `double` (ADR-0004, ADR-0023).
- **Guardado:** cota de referencia, tipo de año, tormentas de la estación (con inicio y duración), anomalía y foto (resuelto: ADR-0023 D6); el azar por clave no se guarda.
- **Publicación a la vista y render:** lluvia en todo el mapa, escarcha, reverberación, viento en la vegetación y el polvo, y la opción «reducir movimiento». Presupuesto con el technical-artist.
- **Riesgos para el spike R-04** (decisiones del usuario, 2026-11-26, tras la segunda revisión):
  - **Referencia de F7:** el clima regional es el de un suelo desnudo saturado a la cota de referencia. Con datos de estaciones reales, el erial y el aire frío podrían contar dos veces, y el punto de inicio ya sale como hondonada. Se mantiene F7 y se comprueba la calibración en el spike.
  - **Solana plena sobre el relieve suavizado** (tercera revisión): medir cuántas laderas naturales llegan a la solana plena con `radio_ladera_m` y V22, ya que V22 compara con la pendiente sin suavizar (F6).
  - **Tormentas poco torrenciales:** con los valores propuestos, la mayor tormenta ronda 38 mm, el limo nunca escurre y el 35 % de los días son de tormenta. Hidrología cita esos números, así que no se cambian aquí; se mide en el spike.

## Preguntas abiertas
Una pregunta de diseño futuro abierta (2026-11-29): **[PREGUNTA] evolución de la duración de la tormenta** con el avance de la partida y el clima regional (hoy 1–3 h, regla 4); y, con ella, la franja horaria de inicio de la tormenta (mientras no exista, el inicio se sortea entre los pasos que dejan la tormenta dentro de su día; ADR-0023 D7). La 6 y la 7 se cerraron el 2026-11-26 (al final de esta sección). Las cinco suposiciones provisionales del borrador las resolvió el usuario en la primera revisión (2026-11-26):
1. **Cota de referencia:** la del punto de inicio al terminar la generación, fija y guardada; los valores de `data/` son los de un llano abierto a esa cota (regla 1; F7).
2. **Humedad de un día de tormenta:** por estación, 85 / 75 / 85 / 90 %, y nunca menor que la de la estación (regla 8; F8).
3. **Helada y Calor:** dos condiciones independientes (antes «marcas»); un sitio puede tener las dos (regla 14; Estados).
4. **Lluvia y tormentas:** la validación exige tormentas si y solo si hay lluvia (regla 4; F2).
5. **Medias fuera del mapa:** cobertura y agua solo con los sitios del mapa; la cota media, con el relieve reflejado en el borde. El reflejo es impar, que continúa la pendiente: un espejo simple doblaría en V una ladera que baja hacia el borde y crearía la hondonada falsa que se quería evitar (F6; casos límite).

En la misma revisión decidió además: solana normalizada y por estación, hondonada a dos escalas, el tiempo del día como muestra por día de juego, el efecto de las nubes y del suelo desnudo, el tope del viento local, el viento de los molinos sin abrigo y los cultivos en la cobertura según su fase.

Segunda revisión (2026-11-26, sesión clima-rev2): el usuario eligió la opción recomendada en las catorce decisiones (aplicadas en la sesión aplicar-rev2; registro en `revisiones.md`): CA-38 con rango válido y rango seguro separados; validación de la tormenta mínima (CA-50); día cubierto (la misma decisión que en `interfaz/ciclo-de-luz`); la muestra por día de juego como cuarta clase de proceso en `partida/tiempo`; variación física de ± 10 °C sin contar la altitud; sin frío radiativo del suelo desnudo los días de tormenta; F7 se mantiene y se calibra en el spike R-04; solana sobre el relieve suavizado; `a_sol_c`, humedad y dirección interpoladas; el valle solo con tpi_loc ≤ 0; tormentas poco torrenciales como riesgo del spike; la consulta no enseña la mínima antes del amanecer ni la máxima antes de las horas centrales; sin capa de microclima en el MVP, sin relámpagos, «condición» en vez de «marca», «sin helada ni calor», umbral de polvo en `data/`; y los otros contratos (cobertura a 0 al leer, agua visible, rejilla gruesa).

Abierta tras aplicar las decisiones:
6. ~~Interpolación de la dirección dominante entre direcciones opuestas~~. **Resuelta (usuario, 2026-11-26):** por el arco más corto y, con direcciones exactamente opuestas, en sentido horario (grados crecientes), determinista (F3). Con la propuesta, de primavera a verano pasa por el norte y de otoño a invierno, por el sur. CA-54.

Tras traer `main` (modo admin, 2026-11-26): las horas de la consulta son `hora_muestra_minima` (06:00) y `hora_muestra_maxima` (14:00), provisionales (decisión del usuario; Parámetros, Requisitos de interfaz). Se confirma la validación `hora_muestra_minima` < `hora_muestra_maxima` (usuario, 2026-11-26; CA-69).
7. ~~Viento de la consulta cuando haya molinos~~. **Aplazada a `energia/mecanica` (Alpha) (usuario, 2026-11-26):** la consulta del MVP solo enseña el viento a ras de suelo (Requisitos de interfaz).

Tercera revisión (2026-11-26, sesión clima-rev3): el usuario eligió la opción recomendada en las doce decisiones (aplicadas en la sesión aplicar-rev3; registro en `revisiones.md`): `desnudo` descuenta el agua visible (F7); franjas de escarcha y reverberación nunca antes de las horas de la consulta; umbral `desnudo_polvo`; solana plena sin afirmar y medida en R-04; escarcha por textura y blanqueado con luz ambiente; ficha con «Helada: no» y «Calor: —» entre las dos horas; cota de un muro sin muros; tolerancia de 1e-6 con `double`; salto de la ET0 como caso límite; cobertura de muros y roca como contrato de vegetación; versiones fijas de «reducir movimiento», «se sabrá a las 06:00» y viento «del NO, 3 m/s»; y rango de 4 a 20 del tope de variación. No quedan preguntas abiertas.

Pendiente, sin bloquear: citar con enlace las fuentes de los valores del interior de Murcia y Almería (Fórmulas, introducción).
