---
titulo: Auditoría de diseño, fase 4. Juegos de referencia
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/README.md
  - docs/30-investigacion/auditoria-de-diseno/encargo.md
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
---

# Juegos de referencia

Sesión B («por fuera») de la auditoría. Fase 4 del encargo: los diez referentes obligatorios, cinco más que he juzgado relevantes y la matriz comparativa. Del proyecto solo se ha leído `docs/00-vision/descripcion-del-juego.md` y `docs/00-vision/pilares.md`: la columna de The Grass dice lo que **promete la visión**, no lo que hay construido (eso es de la sesión A).

## Método y límites

- **Cómo se ha leído.** Búsqueda web el 2026-12-22. Casi todo sale de los **resúmenes y extractos que devuelve el buscador** de cada página (análisis de prensa, wikis, guías, foros), no de una lectura completa de cada página. Solo una página se ha leído entera: las reseñas de Steam de Terra Nil. Las cifras y las citas se deberían comprobar en el original antes de usarlas fuera de esta auditoría.
- **Lo que no se pudo leer.** Reddit bloquea el acceso automático («unable to fetch from www.reddit.com»). No se ha insistido. Las opiniones de jugadores vienen de las reseñas de Steam (una página leída), de hilos de Steam y del foro de Ludeon vistos en extractos, y de agregadores de reseñas (Vaporlens), que se marcan como tales.
- **Opiniones.** Se distingue: **opinión suelta** (un jugador o un crítico), **queja repetida** (aparece en varias fuentes independientes) y **consenso** (la mayoría de la crítica y de los jugadores vistos coinciden). Con este muestreo, «consenso» se usa poco y con cautela.
- **Sin puntuaciones inventadas.** Solo se citan notas que aparecían en la fuente. No hay notas propias.
- **Etiquetas** del encargo: [FACT] comprobado en una fuente, [PROJECT] de la visión del proyecto, [ANALYSIS] interpretación mía, [HYPOTHESIS], [PROPOSAL], [UNKNOWN] no encontrado.
- **Citas.** Cada afirmación lleva una clave `[Jn]` que remite a la tabla de fuentes del final (URL, título, autor y fecha si aparecían en el resultado; fecha de consulta 2026-12-22 para todas).

## Qué compara esta fase

[PROJECT] Lo que The Grass promete y sirve de vara de medir (descripcion-del-juego.md §1-9; pilares.md):
- El ecosistema es la infraestructura: agua, suelo y vegetación simulados por sitio limitan lo que la colonia puede hacer, y lo que hace los transforma (pilar 1).
- Condiciones, no órdenes; al principio asignación manual y después organización que lo automatiza (pilar 2, D41).
- Nada desaparece: subproductos con destino y consecuencias en otro sitio (pilar 3).
- Conocimiento recuperado: práctica, material, investigador y a veces un libro; techo en la electricidad temprana (pilar 4, D6, D27).
- Comunidad de generaciones: individuos que heredan, aprenden un oficio y mueren (pilar 5, D40).
- Sandbox sin hitos ni victoria; solo se pierde por extinción (D4). Sin combate (D5). Sin indicadores ecológicos globales (anti-pilar). El estado se ve en el mundo y no se avisa de predicciones (principio transversal).
- Mapa local procedural de 4-8 km, semiárido mediterráneo, un río casi seco que se puede recuperar (D1, D10, D37).

---

## Fichas de los diez referentes obligatorios

Cada ficha sigue los diez puntos del encargo, agrupados. Donde no encontré fuente, lo digo.

### 1. RimWorld (Ludeon Studios)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Simulador de colonia que se presenta como «generador de historias»: un «narrador» elige eventos de una base de datos categorizada según unas pocas estadísticas de la partida, buscando una curva de tensión que sube y baja «sin matar con brutalidad a quien va mal» (palabras de Sylvester citadas en [J1], [J2]). Inspirado en el «AI Director» de Left 4 Dead [J1]. |
| Qué hace bien | [FACT] Tres narradores para tres públicos: Cassandra (tensión clásica), Phoebe (relajado, para quien quiere construir) y Randy (aleatorio) [J1]. [ANALYSIS] Separar el ritmo de la dificultad y dejarlo elegir es una idea trasladable. |
| Sistemas | [FACT] Eventos que duran e interactúan: lluvia tóxica que dura días, fuegos que se extienden despacio, asaltos que sitian días [J1]. |
| Bucles y progresión | [UNKNOWN] No encontré una fuente que describa su progresión con detalle. |
| Rejugabilidad | [FACT] Los narradores y su elección son el eje de la variedad según su autor [J1]. |
| Críticas | **Queja repetida** (foros de Ludeon, hilos de Steam, reseñas de usuario, 2017-2020): el final de partida se reduce a asaltos enormes y a la «killbox» como estrategia dominante; la base «se estanca» a media partida; el juego trata de construir hacia una colonia grande, no de sostenerla [J4]. **Queja repetida**: rendimiento en partidas largas [J4]. **Opinión de crítico**: PC Gamer (74) lo llama buen juego de gestión pero generador de historias débil [J3]. **Opinión suelta** en Steam: «los narradores no reaccionan a nada», el dado lo manipulan variables simples [J5]. |
| Aprender | [ANALYSIS] Que el ritmo de las amenazas sea un parámetro elegible por el jugador, y que una crisis se componga de varios sistemas que duran (fuego + lluvia + salud), no de un evento aislado. |
| No copiar | [ANALYSIS] El narrador que inyecta amenazas externas para crear drama: The Grass no tiene combate (D5) y no avisa de predicciones. Tampoco la escalada de amenazas por riqueza que acaba en una estrategia dominante [J4]. |
| Oportunidad | [ANALYSIS] RimWorld se critica por no premiar **sostener**; The Grass puede hacer del sostenimiento el juego (balance de agua y suelo, pilar 1). |

### 2. Dwarf Fortress (Bay 12 Games; edición de Steam con Kitfox, diciembre de 2022)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Simulación profunda de un mundo generado con su historia: el generador «juega consigo mismo» un número de años elegido y deja leyendas legibles en el modo Legends [J6], [J10]. |
| Qué hace bien | [FACT] Historia emergente: Adams habla de enanos que «pueden cometer errores más grandes» y de cómo eso alimenta las historias [J6]. Ya hacia 2010 tenía generador de mundos, autómata celular 3D de fluidos y lenguas generadas [J7]. |
| Sistemas | [FACT] Fluidos por autómata celular [J7]; generación de mitos y de historia [J6]. |
| Bucles y progresión | [UNKNOWN] Sin fuente detallada en esta búsqueda. |
| Rejugabilidad | [ANALYSIS] Cada mundo tiene historia propia que el jugador puede leer: la variedad no es solo numérica. |
| Críticas | **Consenso** de la crítica de 2022: la curva de aprendizaje sigue siendo empinada pese al ratón y al tutorial [J8], [J9]. **Queja repetida**: gestión de almacenes y zonas con demasiados clics y requisitos de construcción poco claros [J8]. |
| Aprender | [ANALYSIS] Que el mundo llegue con pasado legible. En The Grass, el valle ya tiene rasgos del antiguo río (terrazas, meandros, sedimentos, D37): el paisaje como historia sin texto. |
| No copiar | [ANALYSIS] Profundidad que solo se descubre leyendo menús. Choca con «el estado del mundo se ve en el mundo». |
| Oportunidad | [ANALYSIS] Dwarf Fortress cuenta su historia con texto (Legends); The Grass puede contarla con paisaje: lo que hizo cada generación queda en terrazas, bosques funerarios y cauces. |

### 3. Oxygen Not Included (Klei)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Colonia subterránea donde gases, líquidos y temperatura se simulan y el calor «tiene que ir a algún sitio» [J11], [J14]. |
| Qué hace bien | [FACT] La simulación de gases convierte la distribución de la base en un rompecabezas cambiante [J11]. El objetivo sostenido es cerrar ciclos de recursos («resource cycling», base autosuficiente) [J13]. |
| Sistemas | [FACT] Cultivos con rango de temperatura propio, algunos con riego obligatorio (y dos que piden agua contaminada); cría de animales que se reproducen y producen materiales y que sufren el hacinamiento [J13]. |
| Bucles y progresión | [ANALYSIS] Sobrevivir, después cerrar ciclos; [UNKNOWN] sin fuente detallada de su árbol. |
| Rejugabilidad | [UNKNOWN] Sin fuente. |
| Críticas | **Queja repetida**: complejidad abrumadora y curva de aprendizaje empinada, interfaz difícil incluso con ayudas [J12], [J14]. **Opinión de crítico** en contra: esa complejidad es la que da opciones y la que hace satisfactorio resolver [J14]. Rendimiento en colonias grandes, según un agregador [J14]. |
| Aprender | [ANALYSIS] Es el mejor ejemplo de «nada desaparece» (pilar 3): el calor y los gases se conservan, y los errores tempranos de temperatura se pagan tarde. Muestra que un balance físico conservado genera decisiones. |
| No copiar | [ANALYSIS] Exigir cálculo para jugar. El encargo pide simulación verosímil, no ingeniería. |
| Oportunidad | [ANALYSIS] ONI cierra ciclos dentro de máquinas; The Grass puede cerrarlos con seres vivos (suelo, plantas, ganado, compost), que son más lentos y más legibles en el paisaje. |

### 4. Against the Storm (Eremite Games, Hooded Horse)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Constructor de ciudades con estructura roguelite: partidas cortas («expediciones») y progreso que se lleva a la siguiente [J15], [J16]. |
| Qué hace bien | [FACT] PC Gamer (91) y Destructoid lo valoran muy alto; la crítica destaca la mezcla de géneros [J15], [J16]. |
| Sistemas | [FACT] Un reloj de «impaciencia de la reina» que sube con el tiempo y con ciertas acciones (llamar a comerciantes, perder aldeanos, quistes de contaminación), y que se compensa ganando reputación; a 14 puntos se pierde [J17]. La impaciencia rebaja la «hostilidad» del bosque [J17]. [FACT] «El bosque te odia» y la amenaza cambia [J16]. |
| Bucles y progresión | [FACT] Recursos, mejoras y experiencia se llevan de una expedición a la siguiente [J15]. |
| Rejugabilidad | [ANALYSIS] Alta por diseño: cada expedición mezcla razas, mejoras y mapa. |
| Críticas | **Opinión de crítico**: hay que aceptar repetir los mismos pasos muchas veces [J16]; curva de aprendizaje empinada (TechRadar) [J18]. |
| Aprender | [ANALYSIS] Hacer que **abrir terreno nuevo tenga coste** (claros del bosque que suben la amenaza) es una forma limpia de que expandirse sea una decisión, no un trámite. |
| No copiar | [ANALYSIS] El reloj externo que obliga a cerrar la partida y la derrota por tiempo. Choca con el sandbox sin victoria (D4). |
| Oportunidad | [ANALYSIS] Against the Storm rejuega con partidas cortas; The Grass apuesta por una partida larga de generaciones: su rejugabilidad tendrá que salir del mapa y de las condiciones, no de la repetición. |

### 5. Banished (Shining Rock Software)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Supervivencia de un pueblo pequeño con estaciones; referente declarado del proyecto (descripción §8). |
| Qué hace bien | [FACT] El arranque: tenso y difícil [J19], [J22]. |
| Sistemas | [FACT] Leñadores que plantan y talan en una zona, con límite de producción [J21]; la piedra y el hierro de las minas no se renuevan [J21]. [UNKNOWN] No encontré cómo modela la pesca o la caza. |
| Bucles y progresión | [FACT] El ritmo tardío se asienta en «verano para cultivar, invierno para construir y extraer» [J22]. |
| Rejugabilidad | [UNKNOWN] Sin fuente específica; las reseñas apuntan a que los mods la sostienen [J20]. |
| Críticas | **Consenso** de la crítica vista: el juego pierde fuerza cuando desaparece la urgencia de sobrevivir; final plano y repetitivo [J19], [J20], [J22]. **Queja repetida**: microgestión creciente al final [J20]. |
| Aprender | [ANALYSIS] Demuestra que la escasez estacional engancha al principio. Demuestra también que, si la única tensión es sobrevivir, al resolverla no queda juego. |
| No copiar | [ANALYSIS] Una presión que se apaga: en Banished, ganar estabilidad es perder interés. |
| Oportunidad | [ANALYSIS] Es la advertencia más directa para The Grass, que también es sandbox sin objetivo. Su respuesta prevista es que la tensión no se agote: industria contra restauración «sin solución definitiva» (descripción §3, Tensión) y el tiempo libre como progreso (D31). Si eso funciona, cubre el hueco de Banished; si no, el riesgo es el mismo. |

### 6. Anno 1800 (Ubisoft Mainz)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Cadenas de producción y escalones de población cuyas necesidades se encarecen [J23], [J25]. |
| Qué hace bien | [FACT] Cuanto más sofisticada es la población, más difícil obtener lo que pide: esa es la curva de dificultad [J25]. PC Gamer (84) no lo sintió lastrado por la microgestión [J23]. |
| Sistemas | [ANALYSIS] Población por escalones, cadenas largas, comercio entre islas. |
| Bucles y progresión | [FACT] La progresión es subir de escalón de población, que pide bienes nuevos [J25]. |
| Rejugabilidad | [UNKNOWN] Sin fuente. |
| Críticas | **Queja repetida**: microgestión cansada a la larga e interfaz pesada [J24]. **Opinión de crítico**: la mitad de la población puede estar en paro sin consecuencia; la felicidad está desacoplada de la productividad [J24], [J25]. |
| Aprender | [ANALYSIS] Que la progresión **cambie lo que se necesita**, no solo cuánto. |
| No copiar | [ANALYSIS] La población como contador sin trayectoria; es justo lo que el pilar 5 rechaza («una población como contador de habitantes que sube con el alimento»). |
| Oportunidad | [ANALYSIS] En Anno el entorno no responde a la explotación. En The Grass, cada cadena puede tener coste ecológico local visible (pilar 3), que Anno no ofrece. |

### 7. Frostpunk (11 bit studios)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Supervivencia en el frío alrededor de un generador de calor, con un libro de leyes que plantea dilemas morales [J26], [J27]. |
| Qué hace bien | [FACT] **Consenso** de la crítica: los dilemas son lo mejor del juego y rara vez tienen una opción claramente buena [J26], [J28]. |
| Sistemas | [FACT] El generador consume carbón y calienta los edificios cercanos; gestionar el calor es un trabajo continuo [J27]. |
| Bucles y progresión | [FACT] Escenarios con argumento; árbol tecnológico que se llena casi entero al final del escenario [J27]. |
| Rejugabilidad | **Queja repetida**: es la crítica más constante; sin modo sin fin ni sandbox en el lanzamiento [J26], [J28]. |
| Críticas | **Opinión de crítico**: las leyes pierden peso al final; los ciudadanos son «poco más que un indicador» [J27], [J28]. |
| Aprender | [ANALYSIS] Una sola fuente de presión física (el calor) bien legible estructura todo el juego. El agua puede ser eso en The Grass. |
| No copiar | [ANALYSIS] Que la tensión dependa de una historia escrita con final, y la población como indicador. |
| Oportunidad | [ANALYSIS] Frostpunk pone el dilema en un libro de leyes; The Grass puede ponerlo en el territorio (cuánto talar para carbón, a quién quitarle el agua del río, descripción §3). Es un dilema que se ve en el mundo, coherente con el principio transversal. |

### 8. Cities: Skylines (Colossal Order, Paradox)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Constructor urbano que funciona mejor como caja de arena que como simulación de gestión [J31]. |
| Qué hace bien | [FACT] Construir es divertido incluso con ciudades mal planificadas [J30]. |
| Sistemas | [FACT] Tráfico dominante [J29]. En la segunda entrega, los acuíferos se contaminan si se construye industria encima; los árboles reducen el ruido solo en gran número (los jugadores no coinciden en el efecto) [J32]. |
| Bucles y progresión | [ANALYSIS] Desbloqueo por población. |
| Rejugabilidad | [UNKNOWN] Sin fuente. |
| Críticas | **Queja repetida** de la crítica: el tráfico se convierte en todo el juego [J29]; la simulación es poco profunda, «deslizadores e impuestos» [J30]. |
| Aprender | [ANALYSIS] La herramienta de trazado es el placer central. The Grass lo declara igual («herramientas de trazado… parte fundamental», pilar 2). |
| No copiar | [ANALYSIS] Que un único subsistema (tráfico) absorba toda la atención, y la naturaleza como decorado con efectos planos. |
| Oportunidad | [ANALYSIS] En C:S el terreno es un soporte; en The Grass el terreno es el recurso que se trabaja y se transforma. |

### 9. Manor Lords (Slavic Magic, Hooded Horse; acceso anticipado desde 2024)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Construcción orgánica: parcelas y caminos libres, campos que se dibujan [J33], [J34]. |
| Qué hace bien | [FACT] Cada terreno tiene fertilidad por cultivo; la fertilidad baja al cultivar; el barbecho la recupera para todos los cultivos y el ganado pastando en barbecho la recupera más rápido [J34]. Las regiones tienen recursos desiguales y eso empuja al comercio [J34]. |
| Sistemas | [FACT] Fertilidad por cultivo y por sitio, superpuesta en la vista de construcción [J34]. |
| Bucles y progresión | [UNKNOWN] Sin fuente detallada. |
| Rejugabilidad | [FACT] El terreno condiciona qué produce cada asentamiento, y eso hace distinta cada partida según una reseña [J33]. |
| Críticas | **Opinión de crítico**: divertido unas 30 horas; al llegar a cierto tamaño queda poco que hacer; el combate y la diplomacia, flojos [J33]. **Opiniones sueltas** (reseñas de usuario 2024-2025): desequilibrio de comida y falta de contenido [J33]. |
| Aprender | [ANALYSIS] Fertilidad por sitio y por cultivo, visible al dibujar el campo, y recuperable con barbecho y ganado: es casi el bucle de agricultura que describe The Grass (descripción §4, Agricultura). |
| No copiar | [ANALYSIS] Llenar el final con conquista. The Grass no tiene combate (D5) y tendrá que llenar el final con otra cosa. |
| Oportunidad | [ANALYSIS] En Manor Lords la fertilidad se agota y se recupera, pero el resto del ecosistema no cambia. The Grass puede encadenarla con agua, erosión y vegetación. |

### 10. Surviving Mars y su expansión Green Planet (Haemimont, Paradox)

| Punto | Contenido |
|---|---|
| Propuesta | [FACT] Colonia en Marte; la expansión añade terraformación con cuatro parámetros planetarios (atmósfera, temperatura, agua y vegetación), siete proyectos especiales y siembra de líquenes, hierba, arbustos y árboles [J35]. |
| Qué hace bien | [FACT] La terraformación da metas al final de partida [J38] y se integra en todas las fases [J37]. |
| Sistemas | [FACT] Progreso medido en un panel planetario; los grandes proyectos pueden desencadenar desastres [J35]. |
| Bucles y progresión | [ANALYSIS] Subir cuatro barras globales hasta lo habitable. |
| Rejugabilidad | [UNKNOWN] Sin fuente. |
| Críticas | **Opinión de crítico**: la expansión es buena pero deja ver los defectos del juego base [J36]. Puntuaciones de usuario bajas con muy pocas valoraciones (no representativas) [J36]. |
| Aprender | [ANALYSIS] Que restaurar puede ser el objetivo del final de partida y no solo un añadido. |
| No copiar | [ANALYSIS] Es el contraejemplo exacto del anti-pilar «sin indicadores ecológicos globales»: cuatro barras planetarias. The Grass lo prohíbe por diseño. |
| Oportunidad | [ANALYSIS] Restaurar por sitio y verlo en el paisaje, no en un panel. Es la diferencia más clara frente al único referente grande con terraformación. |

---

## Otros referentes relevantes

Elegidos porque tocan directamente el pilar ecológico, el agua o la fertilidad, o porque son referentes declarados del proyecto.

### 11. Terra Nil (Free Lives, Devolver Digital, 2023)

- [FACT] «Constructor de ciudades al revés»: se restaura un terreno muerto y al final se recicla todo lo construido [J39]. La crítica lo valora bien y lo describe como un rompecabezas más que como un juego de estrategia; se termina en unas 6-8 horas según TechRaptor (cifra que no recoge la reseña de Destructoid; Steam da 2-5 horas, abajo) [J39].
- **Queja repetida** en las reseñas de Steam (leídas, marzo-abril de 2023): poco contenido para su precio (4 mapas, 2-5 horas); la promoción como estrategia o constructor «vende de más»; la fase final de hábitats y fotos de animales se hace tediosa [J39].
- [FACT] Una reseña cita como defecto que el reciclaje es demasiado simple [J39].
- [ANALYSIS] Prueba que la restauración engancha, que es bonita de ver y que vende. Prueba también que **restaurar sin presión de supervivencia** se agota pronto: es el hueco que The Grass quiere ocupar, restaurar porque se necesita para vivir (descripción §1).

### 12. Timberborn (Mechanistry)

- [FACT] Colonia de castores; la simulación de agua es lo más alabado; las sequías obligan a almacenar con presas y compuertas; después llega la «marea mala», agua tóxica que mata plantas y enferma a los castores [J40].
- **Opinión de crítico**: final poco gratificante; mundo poco desarrollado; gestión ligera [J40].
- [ANALYSIS] Es el referente más cercano en agua: valle, presas, sequía estacional. The Grass rechaza el agua contaminada (D12), así que la segunda amenaza de Timberborn no es trasladable. Su crítica al final de partida repite la de Banished.

### 13. Farthest Frontier (Crate Entertainment)

- [FACT] Rotación de cultivos como uno de sus sistemas más complejos: cada cultivo tiene rendimiento, tolerancia a heladas y calor, a la pedregosidad, supresión de malas hierbas, efecto sobre la fertilidad y dependencia de la calidad del suelo; el trébol la restaura; la rotación previene enfermedades [J41].
- [ANALYSIS] Muestra cuántos atributos por cultivo aguanta un constructor de ciudades sin volverse ilegible. Es una medida útil para la especificación de agricultura.

### 14. Workers & Resources: Soviet Republic (3Division) (referente declarado del proyecto)

- [FACT] Cada recurso se extrae, se transporta y se procesa; logística profunda [J42]. La contaminación cerca de las viviendas enferma antes a los vecinos y les acorta la vida [J42].
- **Queja repetida**: curva de aprendizaje, falta de guía e interfaz cargada [J42]. **Opinión de crítico**: trazar caminos es «un engorro que no se resuelve» [J42].
- [ANALYSIS] Es la advertencia para las herramientas de trazado, que en The Grass son centrales: si son torpes, castigan todo el juego.

### 15. Eco (Strange Loop Games)

- [FACT] Mundo compartido donde la explotación puede deforestar, contaminar y extinguir especies, con leyes votadas por los jugadores [J43]. Son descripciones de promoción; no encontré reseñas que evalúen el sistema [UNKNOWN].
- [ANALYSIS] Es el único referente visto donde la extinción de especies es una consecuencia simulada. Su escala multijugador no es comparable.

---

## Lo que dicen los jugadores, en conjunto

| Patrón | Juegos | Tipo | Fuentes |
|---|---|---|---|
| El final de partida pierde interés cuando la supervivencia está resuelta | Banished, RimWorld, Manor Lords, Timberborn | Queja repetida (varias fuentes y juegos) | [J4], [J19], [J20], [J22], [J33], [J40] |
| Curva de aprendizaje empinada en simulaciones profundas | Dwarf Fortress, ONI, Workers & Resources, Against the Storm | Queja repetida; en Dwarf Fortress, consenso de la crítica | [J8], [J9], [J12], [J14], [J18], [J42] |
| Microgestión que crece con el tamaño | Banished, Anno 1800 | Queja repetida | [J20], [J24] |
| Una estrategia dominante vacía las decisiones (killbox) | RimWorld | Queja repetida en foros | [J4] |
| Restaurar engancha, pero corto | Terra Nil | Queja repetida en Steam (página leída) | [J39] |
| Un sistema absorbe todo (tráfico) | Cities: Skylines | Queja repetida de la crítica | [J29] |
| La población como indicador resta peso a las decisiones | Frostpunk, Anno 1800 | Opinión de crítico, en dos juegos | [J24], [J28] |

[ANALYSIS] El patrón más útil para The Grass es el primero, porque el proyecto también es sandbox sin objetivo (D4). Los juegos que se critican por su final son justo los que no tienen una presión que se mantenga cuando la colonia está a salvo.

---

## Matriz comparativa

Columna de The Grass: solo lo que dice la visión ([PROJECT]). Para no hacer una tabla de quince columnas, los referentes se agrupan por lo que aportan en cada fila.

| Dimensión | The Grass (visión) | Referente A | Referente B | Oportunidad [ANALYSIS] |
|---|---|---|---|---|
| Simulación ecológica | Agua, suelo y vegetación por sitio limitan y se transforman; sucesión en años; sin indicadores globales (pilar 1, desc §4, §9) | Surviving Mars: cuatro barras planetarias [J35] | Manor Lords: fertilidad por cultivo y sitio, barbecho y pastoreo [J34]; Terra Nil: restauración como rompecabezas [J39] | Ninguno visto encadena agua, suelo, vegetación y fauna por sitio con la supervivencia. Es el hueco central. |
| Economía | Cadenas con subproductos con destino; tecnología que no cierra el balance de agua o suelo sin ecosistema (pilar 3, D34) | Anno 1800: cadenas y escalones de necesidades [J25] | ONI: ciclos de recursos cerrados y conservados [J13] | Cadenas cuyo coste se paga en el territorio, y ciclos cerrados con seres vivos. |
| Población | Individuos que heredan atributos, aprenden un oficio en tres niveles y mueren; tiempo libre como progreso (pilar 5, D31, D40) | RimWorld: individuos con historias [J1] | Frostpunk y Anno: población como indicador, criticado [J24], [J28] | El oficio y las técnicas que se pierden si muere el maestro (D40): no lo he visto en ningún referente. |
| Construcción | Planta libre dibujada; caminos, canales, terrazas y terraformación lenta y permanente (D8, desc §4) | Manor Lords: trazado orgánico [J33] | Workers & Resources: trazado torpe, criticado [J42]; C:S: trazar como placer [J30] | Que el trazado se adapte al terreno y lo transforme (terrazas, acequias). Las herramientas deciden la experiencia. |
| Tecnología | No lineal, por dominios; práctica, investigador y a veces libro; techo en electricidad temprana (pilar 4, D6) | Frostpunk: árbol que se completa al final del escenario, criticado [J27] | Anno: progreso por escalón de población [J25] | Tecnología que necesita que el valle la sostenga (material, energía, mano de obra). |
| Automatización | Asignación manual al principio; organizadores que la automatizan; sin microgestión que crezca (D41) | Banished y Anno: microgestión creciente, criticada [J20], [J24] | Against the Storm: [UNKNOWN] en esta búsqueda | Hacer de la organización algo que se construye, como promete D41. |
| Rejugabilidad | Semilla y tamaño de mapa; lo demás fijo por ahora (D11, D19) | Against the Storm: expediciones cortas con progreso [J15] | RimWorld: narradores elegibles [J1]; Manor Lords: regiones desiguales [J34] | El mapa decide la estrategia (dónde hay agua, qué suelo). Hoy la visión ofrece poca variación de partida a partida: lo marco como [ANALYSIS], la evalúa la sesión C. |
| Narrativa emergente | Generaciones, árbol del difunto, paisaje que cuenta lo que se hizo (desc §6, principio transversal) | Dwarf Fortress: historia del mundo legible en Legends [J6] | RimWorld: narrador de eventos [J1] | Contar con el paisaje y con las vidas, no con texto ni con eventos inyectados. |

---

## Aprendizajes para The Grass

[ANALYSIS] Interpretación mía a partir de las fichas. No son propuestas aprobadas; las convierte en propuestas la sesión C.

1. **Lo que más se critica es el final.** Banished, RimWorld, Manor Lords y Timberborn pierden interés cuando la colonia está a salvo. The Grass tiene el mismo riesgo y su respuesta (industria contra restauración, tiempo libre, generaciones) está en la visión, sin probar.
2. **Restaurar engancha, pero solo no basta.** Terra Nil gusta y se agota en horas. La diferencia que promete The Grass es restaurar porque se necesita para vivir.
3. **Ningún referente visto encadena agua, suelo, vegetación y fauna por sitio con la supervivencia.** Hay precedentes parciales: Timberborn ata el agua a la supervivencia (las sequías obligan a guardar agua con presas y la marea mala mata plantas y enferma a los castores) y Manor Lords ata la fertilidad del sitio a la comida; Surviving Mars usa barras globales y Cities: Skylines efectos planos. El hueco es la cadena completa, no cada pieza.
4. **Una presión física legible estructura el juego**: el calor en Frostpunk y ONI, el agua en Timberborn. En The Grass, el candidato es el balance del agua en verano (desc §3).
5. **La profundidad cuesta jugadores** si no se lee en pantalla (Dwarf Fortress, ONI, Workers & Resources). El principio «el estado se ve en el mundo» es la defensa, si se cumple.
6. **Las herramientas de trazado deciden la experiencia** (C:S a favor, Workers & Resources en contra).
7. **Expandirse debería costar algo** (Against the Storm). En The Grass ese coste puede ser ecológico y local.
8. **Una estrategia dominante vacía las decisiones** (killbox en RimWorld). Conviene buscarlas pronto en agua y suelo.
9. **Población como indicador = decisiones que no pesan** (Frostpunk, Anno). El oficio y la herencia (D40) son la respuesta del proyecto.
10. **Variedad entre partidas.** Los referentes rejugables cambian las condiciones que deciden la estrategia (regiones, narradores, expediciones). La visión hoy solo configura semilla y tamaño.

## Preguntas abiertas

Ninguna nueva para el usuario desde esta fase. Lo que queda sin saber está marcado [UNKNOWN] en las fichas (progresión de varios juegos, pesca en Banished, reseñas de Eco).

## Fuentes

Consulta de todas: 2026-12-22. «n. v.» = no visto en el resultado. Salvo que se diga, el contenido se ha visto en el resumen o extracto del buscador, no en la página completa.

| Clave | Título | Autor u organización | Fecha | URL |
|---|---|---|---|---|
| J1 | RimWorld | Wikipedia | n. v. | https://en.wikipedia.org/wiki/RimWorld |
| J2 | How RimWorld fleshes out the Dwarf Fortress formula | Game Developer | n. v. | https://gamedeveloper.com/design/how-i-rimworld-i-fleshes-out-the-i-dwarf-fortress-i-formula |
| J3 | RimWorld review | PC Gamer | n. v. | https://www.pcgamer.com/rimworld-review/ |
| J4 | Too formulaic, no true diversity; The problem with Rimworld (hilos de foro); hilos de Steam | Usuarios del foro de Ludeon y de Steam | 2017-2020 (según el resultado) | https://ludeon.com/forums/index.php?msg=364351 · https://ludeon.com/forums/index.php?msg=162743 · https://steamcommunity.com/app/294100/discussions/0/1458455461475687280 |
| J5 | Hilo de Steam sobre los narradores | Usuario de Steam | n. v. | https://steamcommunity.com/app/294100/discussions/0/1751276927094621108 |
| J6 | Dwarf Fortress' creator on how he's 42% towards simulating existence | PC Gamer | 2016-2017 (según el resultado) | https://pcgamer.com/dwarf-fortress-creator-on-how-hes-42-towards-simulating-existence |
| J7 | Q&A: Dissecting the development of Dwarf Fortress with creator Tarn Adams | Gamasutra | hacia 2010 (según el resultado) | https://gamasutra.com/design/q-a-dissecting-the-development-of-i-dwarf-fortress-i-with-creator-tarn-adams |
| J8 | Dwarf Fortress review | PC Gamer | 2022 | https://pcgamer.com/dwarf-fortress-review |
| J9 | Reseña de Dwarf Fortress | Reason | n. v. | https://reason.com/?p=8214636 |
| J10 | Tarn Adams | Wikipedia | n. v. | https://en.wikipedia.org/wiki/Tarn_Adams |
| J11 | Oxygen Not Included Preview | Bit-Tech | n. v. | https://bit-tech.net/previews/gaming/pc/oxygen-not-included-preview/1/ |
| J12 | Oxygen Not Included review | Vice | n. v. | https://vice.com/en/article/7xgenb/oxygen-not-included-klei-darkly-comic-fight-for-survival-review |
| J13 | Resource Cycling; Ranching; Guide/Agriculture | Oxygen Not Included Wiki (wiki.gg) | n. v. | https://oxygennotincluded.wiki.gg/wiki/Resource_Cycling · https://oxygennotincluded.wiki.gg/wiki/Ranching · https://oxygennotincluded.wiki.gg/wiki/Guide/Agriculture |
| J14 | Oxygen Not Included Review Summary (agregador); The genius design of Oxygen Not Included | Vaporlens; Gideon's Gaming | n. v. | https://vaporlens.app/app/457140/oxygen_not_included · https://gideonsgaming.com/the-genius-design-of-oxygen-not-included-a-review/ |
| J15 | Against the Storm review | PC Gamer | n. v. | https://www.pcgamer.com/against-the-storm-review/ |
| J16 | Review: Against the Storm | Destructoid | n. v. | https://www.destructoid.com/reviews/review-against-the-storm/ |
| J17 | Queen's Impatience | Against the Storm Wiki (Hooded Horse) | n. v. | https://wiki.hoodedhorse.com/Against_the_Storm/Queen's_Impatience |
| J18 | Against the Storm review | TechRadar | n. v. | https://www.techradar.com/gaming/consoles-pc/against-the-storm-review |
| J19 | Banished review | PC Gamer | n. v. | https://www.pcgamer.com/banished-review |
| J20 | Banished Review: Starts With a Bang, Ends With a Whimper; ficha de Banished | The Game Fanatics; GameBrain | n. v. | https://thegamefanatics.com/banished-review-starts-bang-ends-whimper/ · https://gamebrain.co/game/banished |
| J21 | Forester lodge; Banished: Production of resources | Banished Wiki (Fandom); GamePressure | n. v. | https://banished.fandom.com/wiki/Forester_lodge · https://www.gamepressure.com/banished/production-of-resources/z2608d |
| J22 | Reseña de Banished | NewGameNetwork | n. v. | https://www.newgamenetwork.com/?p=80545 |
| J23 | Anno 1800 review | PC Gamer | n. v. | https://pcgamer.com/anno-1800-review |
| J24 | Anno 1800 review | PCWorld | n. v. | https://www.pcworld.com/article/3387965/anno-1800-review.html |
| J25 | Anno 1800 review: Revolutionize and synergize | Shacknews | n. v. | https://www.shacknews.com/article/111267/anno-1800-review-revolutionize-and-synergize |
| J26 | Frostpunk review: Damned if you do | GameSpot | n. v. | https://gamespot.com/reviews/frostpunk-review-damned-if-you-do-damned-if-you-do/1900-6416899/ |
| J27 | Frostpunk review | PC Gamer | n. v. | https://www.pcgamer.com/frostpunk-review/ |
| J28 | Review: Frostpunk | Slant Magazine | n. v. | https://www.slantmagazine.com/games/review/frostpunk |
| J29 | Cities: Skylines review | TechSpot | n. v. | https://www.techspot.com/review/976-cities-skylines/ |
| J30 | Cities: Skylines review | PC Gamer | n. v. | https://www.pcgamer.com/cities-skylines-review/ |
| J31 | Cities: Skylines After Dark review | Expert Reviews | n. v. | https://www.expertreviews.co.uk/technology/gaming/cities-skylines-after-dark-review |
| J32 | Cities Skylines 2 pollution guide | GamesRadar | n. v. | https://www.gamesradar.com/cities-skylines-2-pollution-guide |
| J33 | Manor Lords review | Twinfinite | 2024 (acceso anticipado) | https://twinfinite.net/reviews/manor-lords-review/ |
| J34 | Manor Lords farming explained: Fertility, rotation & crops; ficha de Steam | Charlie Intel; Steam | n. v. | https://charlieintel.com/games/manor-lords-farming-explained-fertility-rotation-crops-321818 · https://store.steampowered.com/app/1363080/ |
| J35 | Surviving Mars: Green Planet (tienda); Green Planet Dev Diary 1: Terraforming | Paradox Interactive | n. v. | https://www.paradoxplaza.com/surviving-mars-green-planet/SUSM01ESK0000040.html · https://forum.paradoxplaza.com/forum/threads/green-planet-dev-diary-1-terraforming.1166690/ |
| J36 | Surviving Mars: Green Planet DLC review | Windows Central | 2019 (según el resultado) | https://windowscentral.com/surviving-mars-green-planet-dlc-review |
| J37 | Surviving Mars: Green Planet Review | COGconnected | n. v. | https://cogconnected.com/review/surviving-mars-green-planet-review/ |
| J38 | Surviving Mars: Green Planet Review – Fifty Shades of Green | Wccftech | n. v. | https://wccftech.com/review/surviving-mars-green-planet-fifty-shades-of-green/ |
| J39 | Review: Terra Nil; Terra Nil Review; reseñas de usuarios en Steam (**página leída**) | Destructoid; Softpedia; usuarios de Steam; TechRaptor (cifra de 6-8 h, URL n. v.) | 2023 | https://www.destructoid.com/review-terra-nil-free-lives-devolver-pc/ · https://www.softpedia.com/reviews/games/pc/terra-nil-review-537145.shtml · https://steamcommunity.com/app/1593030/reviews/?browsefilter=toprated |
| J40 | Timberborn: a cute beaver colony sim with an unrewarding late game; Timberborn 1.0 review | ctrl.blog; Neowin | n. v. | https://www.ctrl.blog/entry/review-timberborn-colonysim/ · https://www.neowin.net/reviews/timberborn-10-review-surviving-the-apocalypse-with-beaver-engineering/ |
| J41 | Farthest Frontier crop rotation guide | PC Gamer | n. v. | https://pcgamer.com/farthest-frontier-crop-rotation-guide |
| J42 | I rule over my own Soviet nation in Workers & Resources; reseña de Destructoid; ficha de TV Tropes | Galaxus/Digitec; Destructoid; TV Tropes | n. v. | https://www.digitec.ch/en/page/i-rule-over-my-own-soviet-nation-in-workers-resources-soviet-republic-33630 · https://destructoid.com/?p=541669 · https://www.tvtropes.org/pmwiki/pmwiki.php/VideoGame/WorkersAndResourcesSovietRepublic |
| J43 | Eco is an open-world survival game that will let you destroy the planet | PC Gamer | n. v. | https://pcgamer.com/eco-is-an-open-world-survival-game-that-will-let-you-destroy-the-planet |

**Sin acceso:** Reddit (bloqueado al acceso automático; no se insistió). No se han leído páginas completas salvo las reseñas de Steam de Terra Nil.
