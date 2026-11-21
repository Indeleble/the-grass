---
titulo: Pilares de diseño de The Grass
sistema: vision
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/lore.md
  - docs/00-vision/borradores/
  - docs/30-investigacion/sintesis-borradores-2026-11-20.md
  - docs/10-sistemas/trazabilidad-borradores.md
---

# Pilares de The Grass

Propuesta del creative-director. Parte de los cinco pilares candidatos de `descripcion-del-juego.md` §2, del principio transversal "el estado del mundo se ve en el mundo", de los anti-pilares de §9 y de lore §12.1. La descripción es del usuario y manda; estos pilares la interpretan, no la sustituyen.

**Marcas.** `(D#)` decisión del usuario. `(Desc §n)` pasaje de la descripción. `(B: archivo)` borradores. `(Lore n)` el lore. `(P)` propuesta mía, para revisar con atención. `[PREGUNTA]` lo decide el usuario; todas se repiten en "Preguntas abiertas".

## Fantasía central

> "Ser el artífice de un sistema vivo. Decides dónde va el agua, qué se planta y cuánto se toma. Un valle seco vuelve a funcionar por lo que hiciste, y lo ves en el paisaje y en las generaciones que viven de él." (Desc §1, marcada (P) en la descripción)

Idea central del lore: el planeta no necesita volver a ser como era; necesita volver a funcionar como un sistema vivo (Lore 13). Sin objetivo impuesto, hitos ni victoria (D4): los pilares no son una meta que el juego comprueba, sino la forma en que se decide cada diseño.

## Cómo se usan

- Cada diseño nuevo se contrasta con los cinco pilares y el principio transversal. Un diseño que sirve a uno y rompe otro es un choque (no se aprueba por servir a uno).
- Cada pilar tiene una prueba: "si dudamos entre X e Y, este pilar elige __". Es una regla de desempate, no una descripción.
- Si dos pilares se contradicen, se aplica el orden de la sección "Cuando dos pilares chocan" y, si no decide, pregunta el usuario.

---

## Pilar 1. El ecosistema es la infraestructura

**Enunciado.** Lo que la colonia puede hacer depende de agua, suelo y vegetación simulados, y lo que hace los transforma.

**Qué significa.**
- Agua, suelo, vegetación y fauna tienen estado propio en el mapa, y el estado limita o permite producir, construir y crecer.
- Cada acción del jugador cambia ese estado en sitios concretos (no en un contador global).
- Según D14, la vegetación cambia el suelo, el agua y el microclima local (humedad, temperatura, evaporación, viento a ras de suelo); no cambia la lluvia regional. La lección del mapa es "reforestar cambia el valle", no "reforestar cambia el clima".
- Los parámetros de 0 a 100 por zona (D3) se derivan de plantas, agua y suelo reales; se pueden consultar, pero no son el juego.
- La ecología no es una puntuación de victoria (D4): se decide con ella, no se gana con ella.

**Prueba de diseño.** Entre un indicador global y un efecto local visible en el terreno, elegimos el efecto local (Desc §2). Corolario (P): entre un efecto instantáneo y uno que ocurre por un proceso con tiempo (sucesión por estratos, infiltración, compostaje), elegimos el proceso.

**Cumple.**
- Las especies húmedas solo prosperan en ribera, umbría o zona restaurada, y el jugador tiene que crear esas condiciones (D24).
- Una acequia hace verde el borde del campo con el paso de las estaciones, y el verde sigue el agua.
- Talar la ladera para carbón vegetal baja la humedad del suelo y aumenta la erosión justo debajo.

**No cumple.**
- Una barra de "salud del ecosistema" que sube al plantar N árboles en cualquier sitio.
- Un edificio "Depuradora de suelo" que sube la fertilidad de todo el mapa.
- Un bonus plano de biodiversidad por bosque funerario (+10): el efecto debe salir de los árboles que viven (P; ver C-9 de la revisión).
- Que reforestar suba la lluvia (D14).

**Origen.** Desc §2 pilar 1 y §4 (Terreno y agua, Suelo y ecología, Clima y estaciones); D3, D14, D24; Lore 1.3.7, 6.1 ("el ecosistema constituye la infraestructura fundamental"), 12.1.1, 12.1.2, 12.1.5, 12.1.6; B: `ecology.md`, `water.md`.

---

## Pilar 2. Condiciones, no órdenes

**Enunciado.** El jugador diseña redes, zonas y prioridades; los colonos y la naturaleza responden. No se ordena el resultado, se crean las condiciones.

**Qué significa.**
- Se ordenan causas (un canal, una zona, un vivero, una prioridad, un límite de stock), no efectos ("que haya bosque", "que este colono esté contento").
- Plantar o regar es poner una causa; que la planta prospere, se reproduzca o muera es de la simulación.
- Los colonos se asignan solos al puesto que mejor encaja y el jugador no mueve recursos a mano (Desc §3, §6). El jugador no microgestiona colonos individuales (§9).
- Las herramientas de trazado (caminos, canales, terrazas, zonas, plantas de edificio) son la forma principal de actuar y son parte fundamental del juego (Desc §4).
- (P) Una orden sobre un colono concreto es excepcional (emergencia sanitaria, por ejemplo) y nunca la vía normal de jugar.

**Prueba de diseño.** Entre dar una orden directa y crear las condiciones para que ocurra, elegimos las condiciones (Desc §2). Corolario (P): entre una opción por colono y una política por zona, edificio o prioridad, elegimos la política.

**Cumple.**
- Dibujar una zona y que su función emerja de lo que contiene (Desc §4, Zonas).
- Colonos que, con tiempo libre y buen ánimo, deciden decorar su entorno (D9 ampliado el 2026-11-21).
- Fijar un límite de stock y dejar que los transportistas resuelvan.

**No cumple.**
- Un botón "plantar bosque aquí" que genera el bosque.
- Marcar a un colono "en descanso" o reasignarlo a mano a su tarea preferida (`colonist-mood.md`, "Intervención directa": ver C-2 de la revisión).
- Una acción "regar el mapa".

**Origen.** Desc §2 pilar 2, §3 Día a día, §6 Necesidades y trabajo, §9; B: `logistics.md`, `ecology.md`, `colonist-mood.md`, `agriculture.md`; Lore 12.1.3 (sin soluciones mágicas).

---

## Pilar 3. Nada desaparece

**Enunciado.** Todo proceso deja subproductos con destino y toda intervención tiene consecuencias en otro sitio.

**Qué significa.**
- Cada proceso del catálogo declara entradas, salidas y subproductos; los subproductos tienen un uso (compost, combustible, forraje, enmienda) o una consecuencia visible.
- Los ciclos se cierran: los cultivos dependen de suelo y agua, el ganado de cultivos y pastos, y los subproductos de ambos restauran el suelo. El jugador puede romper el ciclo y degradarlo todo (Desc §4, Agricultura).
- Los recursos naturales se regeneran cuando corresponde (Lore 12.1.7); las intervenciones producen consecuencias (Lore 12.1.8). La explotación no está prohibida: se busca equilibrio (Lore 6.5, 9).
- Lo que el jugador decora, fabrica o gasta consume recursos reales y se deteriora (B: `colonist-mood.md`, "Deterioro de Decoraciones").
- Límite fijado por el usuario: no hay contaminación del agua (D12) y las letrinas no la producen (D13). La consecuencia del residuo mal gestionado llega por salud (higiene local), suelo y aire local, no por agua contaminada.

**Prueba de diseño.** Entre un proceso limpio y uno que deja un subproducto aprovechable, elegimos el subproducto (Desc §2). Corolario (P): entre una ganancia gratuita y una con coste en otro lugar (agua, suelo, leña, trabajo), elegimos la que tiene coste en otro lugar.

**Cumple.**
- El serrín del aserradero va al compost, y el compost, al campo (B: `zone-system.md`, "del serrín al compost").
- Quemar carbón para vapor da potencia y calor, y deja humo que daña la salud y presión sobre los bosques (Desc §3, Tensión).
- Un dique que retiene agua arriba y deja seco el campo de abajo.

**No cumple.**
- Un recurso que aparece de la nada en un almacén.
- Un proceso cuyo residuo se borra sin destino ni consecuencia.
- Una mejora de rendimiento sin coste ni efecto lateral.

**Origen.** Desc §2 pilar 3, §3 Tensión, §4 (Zonas y producción, Agricultura); D12, D13; B: `zone-system.md`, `agriculture.md`; Lore 12.1.7, 12.1.8, 6.5, 9.

---

## Pilar 4. Conocimiento recuperado, no regalado

**Enunciado.** La tecnología exige práctica, material, energía y, a veces, un investigador o un libro de las ruinas. Ninguna se desbloquea solo con puntos.

**Qué significa.**
- Los saltos de capacidad exigen práctica acumulada más un investigador; algunos, además, un libro hallado (Desc §4, §7).
- La tecnología necesita capacidad real para producirla y mantenerla: material y energía (Lore 7.1). Desbloquear no basta.
- Conocer no es saber fabricar: reconocen el metal y reutilizan chatarra en frío; fundir exige investigarlo (D21). La regla vale para toda la tecnología (Desc §7).
- Las ruinas dan material, libros y alguna herramienta o semilla, nunca tecnología que funcione (D20).
- Progreso no lineal por dominios (Desc §7, Lore 7.2). El techo de esta versión es la electricidad temprana más química básica, sin motores de combustión ni industria química pesada (D6, D27).
- Ninguna tecnología sustituye a la recuperación de los ecosistemas (Lore 1.3.9, 12.1.10; ver anti-pilares).

**Prueba de diseño.** Entre desbloquear con puntos y exigir práctica, material, investigador y libro, elegimos lo segundo (Desc §2). Corolario (P): entre una tecnología que llega al jugador y una que el valle tiene que poder sostener (material, energía, mano de obra), elegimos la segunda.

**Cumple.**
- Fundir cobre exige investigarlo, horno, carbón vegetal y a alguien que sepa.
- Un libro de una ruina permite investigar una tecnología, no la entrega construida.
- Una dinamo movida por un molino que el jugador tuvo que colocar sobre un caudal suficiente.

**No cumple.**
- Un botón "investigar" que gasta puntos de ciencia y desbloquea el edificio.
- Una ruina que contiene un generador funcionando.
- Un árbol lineal por edades (Edad de Piedra, Bronce, Hierro).

**Origen.** Desc §2 pilar 4, §4 (Progreso tecnológico, Ruinas), §7; D6, D20, D21, D27; B: `tech-tree.md`, `tech-catalog.md`; Lore 4.2, 7.1, 7.2, 8.2.

---

## Pilar 5. Una comunidad de generaciones

**Enunciado.** Los colonos son individuos que nacen, aprenden, heredan, envejecen y mueren, y la colonia lo nota.

**Qué significa.**
- Hasta unos cientos de colonos individuales, con nombre, edad, familia y trayectoria (D2).
- Núcleo de la primera versión: atributos con herencia parcial de los padres, habilidad base que crece con el trabajo, edad y ciclo de vida (D9).
- Ampliación del 2026-11-21: un ánimo básico entra en el núcleo, ampliable, y los colonos actúan por su cuenta según su ánimo y su tiempo libre (decorar su entorno y quizá otras actividades). Esto amplía D9 y está pendiente de recogerse en la descripción.
- La muerte se nota: por cada difunto se planta un árbol, y los bosques funerarios dan algo de ánimo y de ecología (D15, D28). Es un detalle de ambiente, no la identidad del juego (D15).
- La esperanza de vida es una estadística emergente de las condiciones de la colonia, no un número fijo (Desc §6).
- Una colonia que no cuida a sus jóvenes puede colapsar (Desc §3, Generacional). La única derrota es la extinción (D4).

**Prueba de diseño.** Entre un colono intercambiable y un individuo con trayectoria, elegimos el individuo (Desc §2). Corolario (P): entre una mecánica que trata a la población como un número y otra que deja huella en personas concretas, elegimos la segunda, siempre que el jugador pueda gestionarla sin microgestión (pilar 2).

**Cumple.**
- Una hija hereda la destreza de su madre, y si la colonia no la dejó trabajar de joven, no la desarrolla.
- Un colono contento decora su puerta con flores; uno angustiado arrastra los pies al trabajo (B: `colonist-mood.md`).
- El árbol de un difunto crece, o muere, según el valle donde se plantó.

**No cumple.**
- Una población como contador de "habitantes" que sube con el alimento.
- Colonos idénticos con tareas intercambiables.
- Un panel de "gestión de la familia de cada colono" que obliga a mirar uno por uno.

**Origen.** Desc §2 pilar 5, §3 Generacional, §6 (Escala, Núcleo, Ciclo de vida, Muerte y duelo); D2, D9, D15, D28 y decisión del usuario del 2026-11-21; B: `colonist-attributes.md`, `medicine.md`, `colonist-mood.md`, `ecology.md`.

---

## Principio transversal. El estado del mundo se ve en el mundo

**Enunciado.** El estado de la colonia y del ecosistema se lee en el mundo (colonos, plantas, agua, terreno), antes que en un panel.

**Qué significa.**
- El color y la cobertura del suelo, el verde de la ribera, el caudal, la fauna que vuelve, el ánimo de los colonos y las decoraciones cuentan lo que pasa (Lore 12.1.12, 5.3).
- El paisaje inicial debe permitir apreciar los cambios (Lore 5.3).
- Los paneles y las capas de información son una consulta, no el lugar donde se juega (Desc §9). Los parámetros por zona se pueden consultar; no son el juego.
- (P) Es una regla de presentación que protege a los pilares 1 y 5, no un sexto pilar: así se mantienen los cinco que el creative-director recomienda como máximo. Ver pregunta 1.

**Prueba de diseño (P).** Entre mostrar un estado en un panel o en una señal visible en el mundo, elegimos la señal en el mundo; el panel confirma lo que el mundo ya sugiere.

**Cumple.**
- Un campo mal regado amarillea antes de que salte un aviso.
- Una zona con ánimo bajo se ve en los colonos que la cruzan.

**No cumple.**
- Un estado crítico que solo existe en un número de un panel.

**Origen.** Desc §2 Transversal, §8 Procedural y legible, §9 (parámetros por zona); Lore 12.1.12; B: `colonist-mood.md` (Concepto central).

---

## Anti-pilares (lo que el juego no es)

Fuente: Desc §9 y Lore 12.1 y 12.4. Cada uno con el pilar al que protege.

| Anti-pilar | Protege | Fuente |
|---|---|---|
| Sin combate ni guerra como mecánica. Las amenazas son el riesgo ambiental, la enfermedad y los accidentes. La fauna no ataca. | Tono; pilar 1 | D5, D29; Lore 12.1.11, 11.1 |
| Sin solución tecnológica que sustituya al ecosistema. | Pilares 1 y 4 | Lore 1.3.9, 12.1.10 |
| Sin indicadores ecológicos globales que sustituyan a la simulación. | Pilar 1 | Lore 12.1.4; Desc §9 |
| Sin objetivo impuesto, hitos ni victoria (sandbox puro). | Pilares 1 y 5 | D4; Lore 14 |
| Sin soluciones mágicas que regeneren el ecosistema de golpe. | Pilares 1 y 3 | Lore 12.1.3, 12.4 |
| Sin microgestión de colonos individuales. | Pilares 2 y 5 | B: `colonist-mood.md`; Desc §9 |
| Sin árbol tecnológico lineal por edades. | Pilar 4 | Lore 7.2; Desc §9 |
| Sin física de fluidos real: un modelo simplificado y creíble. | Alcance | B: `water.md` H-01 |
| Sin que reforestar cambie la lluvia regional. | Pilar 1 | D14 |
| Sin contaminación del agua. | Alcance | D12, D13 |
| Sin recursos que aparezcan sin origen ni ciclos. (P) | Pilar 3 | Lore 12.1.7 |
| Sin explicación sobrenatural, misión secreta, IA directora, organización superviviente ni dispositivo que regenere el planeta. | Tono | Lore 12.4 |
| Sin armas de fuego como progresión habitual ni vehículos modernos funcionales. | Pilar 4 | Lore 12.4 |
| Sin estética steampunk decorativa: solarpunk, reparable y modular. | Tono | Lore 7.3, 11.4 |

Fuera de alcance por ahora (no son anti-pilares, son decisiones de alcance): mapa global, exploración, otros grupos humanos, comercio, biotecnología (D1, D6, D22, D25, Desc §9).

### Relación con lore 12.1

| Regla de lore 12.1 | Dónde está |
|---|---|
| 1 Regeneración como eje; 2 sistemas humanos interactúan con los naturales; 5 especies responden al ambiente; 6 el terreno tiene propiedades | Pilar 1 |
| 3 sin soluciones mágicas | Anti-pilar; pilares 1 y 2 |
| 4 sin indicadores globales | Anti-pilar; pilar 1 |
| 7 ciclos de regeneración; 8 consecuencias | Pilar 3 |
| 9 requisitos materiales y energéticos de la tecnología; 10 el progreso no sustituye los ecosistemas | Pilar 4; anti-pilar |
| 11 sin enemigos ni guerras | Anti-pilar |
| 12 el mundo se entiende por su evolución visual | Principio transversal |

---

## Cuando dos pilares chocan (P)

Por la prueba de proximidad: lo más cercano a la fantasía central se protege y lo más lejano se recorta primero. La fantasía central es "un sistema vivo que el jugador hace funcionar, que se ve en el paisaje y en las generaciones".

Orden propuesto de protección: 1 (ecosistema) > 3 (nada desaparece) > 2 (condiciones) > 5 (generaciones) > 4 (conocimiento). El pilar 4 sería el primero en recortarse (menos tecnologías, menos dominios) porque es el que más separa de la fantasía; el 5 se recorta en detalle (rasgos, educación, afinidades: ya aplazados por D9) pero no en la existencia de individuos. Ver pregunta 2.

---

## Preguntas abiertas

1. **[PREGUNTA]** Principio transversal. ¿Es una regla de presentación (Recomendada, propone el creative-director: cinco pilares) o un sexto pilar? Una regla absoluta ("ningún estado crítico existe solo en un panel") o un criterio de preferencia.
2. **[PREGUNTA]** Orden de protección cuando dos pilares chocan. Propuesta (P): 1 > 3 > 2 > 5 > 4, con el pilar 4 como primer recorte. ¿La aceptas o prefieres otro orden?
3. **[PREGUNTA]** Contaminación local no hídrica. D12 excluye solo la contaminación del agua. El borrador de ecología y el de medicina describen una "contaminación residual del colapso" que reduce la esperanza de vida hasta que se reforesta. ¿Existe contaminación del aire o polvo como condición local simulada (humo de carbón, polvo del erial) o se quita la contaminación residual? Afecta a los pilares 1 y 3.
4. **[PREGUNTA]** Residuos sin destino (pilar 3). Con D12 y D13, ¿basta con que todo proceso del catálogo tenga un destino definido, o se simulan cargas locales en suelo y aire para los residuos que nadie recoge (cenizas, desechos animales, basura)?
5. **[PREGUNTA]** Árbol que no prospera (pilares 1 y 5; D15, D24, D28). Un árbol plantado por un difunto en un lugar elegido puede morir si el agua y el microclima no lo permiten. ¿Qué pasa con el ritual? Opciones: el árbol muere y queda registrado (el valle manda); el jugador elige entre especies adecuadas al sitio; o se puede replantar.
6. **[PREGUNTA]** "Ninguna tecnología sustituye al ecosistema" frente a los fertilizantes simples y el bombeo con electricidad (D27). Criterio propuesto (P): una tecnología puede mejorar el rendimiento, pero no cierra el balance de agua o de suelo sin ecosistema, y siempre tiene un coste de energía, agua o material. ¿Es ese el criterio?
7. **[PREGUNTA]** Carbón (pilar 3, tensión industria contra ecosistema). La descripción habla de "combustible que sale de talar" (§3) y "carbón y vapor" (§7). ¿El único carbón es el vegetal? Si hay carbón mineral, ¿es un recurso del mapa y cómo conserva la tensión con la tala?
8. **[PREGUNTA]** Alcance de la autonomía de los colonos (pilar 5). Además de decorar, ¿qué otras actividades autónomas existen en la primera versión (ninguna, cuidar plantas, socializar, descansar en un lugar, otras)? Define el límite entre "sistema vivo" y simulador de vida de colonos.
9. **[PREGUNTA]** Descripción §6 (D9). El ánimo básico y la decoración autónoma entran en el núcleo (decisión del 2026-11-21), pero la descripción los lista como "documentado para después". ¿Añades una decisión nueva a la descripción para que los agentes la lean?
