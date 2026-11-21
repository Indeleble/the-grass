> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - La exploración se aplaza a fases más avanzadas del desarrollo (D22). Este documento se conserva para entonces.
> - El mapa global, los puestos avanzados y los viajes por él son una ampliación futura (D1). No hay otros grupos humanos en esta versión (D25).
> - Lo que sí entra ahora son las ruinas del mapa local: dan material, libros y alguna herramienta o semilla, nunca tecnología que funcione (D20).

### Mapa local jugable
El escenario principal de juego. Toda la simulación detallada ocurre aquí. El **reconocimiento local** y las **expediciones de corto alcance** operan exclusivamente dentro de este mapa.

### Mapa global hexagonal
Vista del mundo a escala macro. Cada hexágono representa una región con su bioma, recursos y puntos de interés. En el scope inicial los hexágonos son **abstractos** — las expediciones viajan entre ellos pero no generan un mapa jugable al llegar. Lo que ocurre en un hexágono se simula de forma simplificada.

Las **expediciones de largo alcance** salen del mapa local, viajan por el mapa global y regresan con recursos, documentación y especies. Los puestos avanzados establecidos en el mapa global son representaciones abstractas hasta que la técnica permita convertirlos en mapas jugables secundarios.

> Esta arquitectura es la que hace posible que el juego tenga un mundo de escala realista sin requerir simulación completa de todo el planeta.

---

## Concepto Central

El mundo empieza oscuro. El jugador solo ve el oasis de inicio — todo lo demás es niebla. La exploración es el acto de **empujar esa oscuridad hacia afuera** y descubrir qué hay en el planeta: recursos, ruinas, especies, otros manantiales, biomas perdidos.

Pero explorar tiene coste real. Los colonos que salen de expedición no producen en la colonia. Las herramientas que llevan se pueden perder. Pueden no volver. La exploración es siempre una inversión con riesgo, no una acción gratuita.

Dos escalas de exploración:
1. **Reconocimiento local** — colonos que exploran el entorno inmediato de la colonia sin preparación formal. Rango corto, sin riesgo mayor.
2. **Expediciones** — grupos organizados enviados a zonas lejanas. Requieren preparación, provisiones y planificación. Alto potencial de hallazgo, riesgo real.


## Expediciones

### Qué es una expedición

Una expedición es un grupo de colonos enviado a explorar zonas alejadas de la colonia con una misión concreta y los recursos necesarios para subsistir durante el viaje.


El jugador organiza una expedición desde un **panel de expediciones**:

1. **Seleccionar colonos** — mínimo 1, sin límite teórico. Lo habitual: 2–6.
2. **Asignar provisiones** — comida y agua para los días previstos de viaje. Sin provisiones suficientes, la expedición regresa antes o los colonos pasan hambre.
3. **Asignar herramientas** — las herramientas que llevan determinan qué pueden hacer al llegar (explorar ruinas, talar, cazar...). Las herramientas se pierden definitivamente si el colono muere.
4. **Definir la misión** — el jugador elige entre varios objetivos predefinidos o los combina:
   - Reconocimiento general (revelar mapa)
   - Buscar fuentes de agua
   - Buscar ruinas
   - Buscar especies vegetales o animales
   - Establecer un puesto avanzado en una localización concreta
5. **Trazar la ruta** — el jugador dibuja una ruta en el mapa (puntos de paso) o señala un destino y los exploradores eligen el camino.
6. **Confirmar y enviar** — la expedición parte de forma autónoma.

### Control durante la expedición

Una vez en marcha, la expedición se mueve autónomamente. El jugador puede:
- **Redirigirla** en cualquier momento (nuevo destino o nueva ruta).
- **Ordenar el regreso** inmediato.
- **Ampliar la misión** si encuentra algo interesante (ver notificaciones).

Los exploradores **no se pueden controlar individualmente** durante la expedición — se mueven como grupo. El jugador gestiona la misión, no el microcontrol.

### Notificaciones durante la expedición

Cuando la expedición descubre algo relevante, el jugador recibe una **notificación** con la información básica:
- "Han encontrado un manantial activo a 3 km al norte."
- "Han localizado una ruina de gran tamaño. Investigar requiere tiempo adicional."
- "Han encontrado una especie de árbol desconocida."
- "Uno de los exploradores ha resultado herido. Consideran el regreso."

El jugador decide si ordena investigar más, recoger el hallazgo y seguir, o regresar. Esto crea una cadena de decisiones táticas a distancia.

### Velocidad de movimiento

La velocidad de la expedición depende de:
- **Velocidad** y **Resistencia** de los colonos más lentos del grupo (la expedición va al ritmo del más lento).
- **Carga que llevan** — más provisiones y herramientas = más lentos.
- **Tipo de terreno** — llano es rápido; montañoso, desierto o sin camino es lento.
- **Tecnología de transporte** — a pie, con animal de carga, en balsa por río. Cada modo tiene velocidades distintas (ver `logistics.md`).

### Provisiones

Cada colono en expedición consume agua y comida diariamente. El jugador carga las provisiones al inicio.

| Duración prevista | Provisiones mínimas recomendadas |
|---|---|
| 1–3 días | Comida fresca o preparada |
| 4–7 días | Comida conservada (ahumada, seca) |
| 1–2 semanas | Cecina, bizcocho de viaje, agua en cantimplora |
| Expedición larga (>2 semanas) | Raciones de larga duración + capacidad de caza/recolección en ruta |

Si las provisiones se agotan antes de volver:
- Los colonos empiezan a pasar hambre → rendimiento y moral caen.
- Pueden intentar cazar o recolectar en ruta (si tienen las herramientas y el terreno lo permite).
- Si la situación es crítica, el grupo regresa aunque no haya completado la misión.

---

## Lo que se Puede Encontrar

### Recursos naturales

| Hallazgo | Importancia | Qué ocurre |
|---|---|---|
| **Manantial activo** | Muy alta | Fuente de agua potencial para un puesto avanzado o canal |
| **Depósito mineral** (hierro, piedra caliza, sal...) | Alta | Se marca en el mapa. Requiere infraestructura para explotar |
| **Depósito de arcilla** | Media | Fuente de material de construcción |
| **Yacimiento de sílex** | Media (early) | Fuente de herramientas primitivas de calidad |
| **Afloramiento rocoso de calidad** | Media | Piedra de construcción superior |

### Especies biológicas

| Hallazgo | Qué se trae | Para qué sirve |
|---|---|---|
| **Especie vegetal desconocida** | Semillas o esqueje | Reforestación, agricultura, medicina |
| **Animal domesticable** | Espécimen vivo (requiere cuidado en el viaje) | Ganadería |
| **Fauna silvestre** | Información (tipo, comportamiento, hábitat) | Caza, ecología |
| **Planta medicinal nueva** | Muestra seca o semillas | Medicina, tecnología herbolaria |

### Documentación

| Tipo | Efecto en el juego |
|---|---|
| **Libro técnico / manual** | Desbloquea tecnología o reduce el tiempo de investigación en un dominio |
| **Libro de ruinas** | Abre ramas tecnológicas inaccesibles sin él (ver `tech-tree.md`) |
| **Mapa fragmentado** | Revela parcialmente una zona del mapa sin explorar físicamente |
| **Diario personal** | Lore del mundo antiguo. Puede dar pistas sobre ruinas mayores cercanas |
| **Plano de construcción** | Desbloquea un diseño específico de edificio o estructura |

Los documentos se llevan a la **biblioteca** al regresar. Los libros técnicos son permanentes — no se consumen al usarlos.

### Ruinas

Las ruinas son el hallazgo más complejo. Ver sección dedicada a continuación.

### Objetos únicos

Objetos físicos recuperados de ruinas o de situaciones especiales:

| Objeto | Origen | Efecto |
|---|---|---|
| **Herramienta antigua** | Ruinas mayores | Potencialmente tier 5+. Única en la partida |
| **Componente mecánico** | Ruinas industriales | Permite construir máquinas que de otro modo requerirían años de desarrollo |
| **Recipiente sellado** | Cualquier ruina | Contenido variable: semillas preservadas, sustancias, documentación comprimida |
| **Artefacto sin función clara** | Ruinas mayores | Lore. Puede ser investigado en la biblioteca para revelar su propósito |

---

## Ruinas

### Ruinas Menores (procedurales)

Casas derrumbadas, pequeñas instalaciones, vehículos oxidados, depósitos rotos. Distribuidas por todo el mapa como ruido de fondo de la civilización caída.

**Exploración:** Rápida. 1–3 colonos, pocas horas. Sin riesgo estructural significativo.

**Contenido procedural:**
- Materiales reciclables: hierro oxidado, piedra trabajada, madera tratada (variable por calidad)
- Documentos fragmentados (partes de libros — pueden completarse con otras ruinas)
- Objetos cotidianos sin uso especial (lore, decoración)
- Ocasionalmente: una herramienta antigua de calidad menor

### Ruinas Mayores (predefinidas con variaciones)

Complejos industriales, hospitales, centros de investigación, infraestructuras hídrica, bibliotecas. Son hitos del mapa — encontrar una es un evento significativo.

**Exploración:** Lenta. Requiere un grupo, tiempo y herramientas específicas. Algunas tienen riesgos (estructuras inestables, zonas colapsadas).

**Tipos de ruinas mayores:**

| Tipo | Contenido típico | Tecnologías que desbloquea |
|---|---|---|
| **Biblioteca / archivo** | Muchos libros, documentación variada | Múltiples dominios tecnológicos |
| **Hospital** | Instrumental médico, libros médicos, sustancias | Medicina avanzada |
| **Complejo industrial** | Maquinaria parcialmente funcional, componentes metálicos, libros técnicos | Metalurgia, motores |
| **Presa / infraestructura hídrica** | Planos de ingeniería hídrica, materiales de construcción | Ingeniería hidráulica avanzada |
| **Laboratorio** | Equipamiento científico, libros de investigación | Tecnología avanzada (TBD) |
| **Almacén de semillas** | Semillas preservadas de especies extintas | Agricultura avanzada, especies raras |

**Variaciones por instancia:** Cada partida coloca las ruinas mayores en posiciones distintas y con deterioro diferente. Una biblioteca puede estar bien conservada o casi destruida — esto afecta cuántos libros se recuperan.

**Exploración progresiva:** Una ruina mayor no se explora de una vez. El jugador puede enviar expediciones sucesivas para ir extrayendo más contenido. Una primera visita revela lo superficial; visitas posteriores con más tiempo y herramientas extraen el contenido interior más valioso.

---

## Puestos Avanzados

Cuando una expedición descubre una zona con potencial (manantial, recursos abundantes, posición estratégica), el jugador puede ordenar establecer un **puesto avanzado**.

### Establecimiento

1. El jugador ordena a la expedición "establecer puesto avanzado en esta posición".
2. Algunos colonos se quedan (mínimo 2); el resto regresa con los hallazgos.
3. Los colonos que se quedan montan un campamento mínimo: refugio temporal, almacén básico, fuente de agua.
4. El puesto existe pero es mínimamente funcional hasta que lleguen más recursos y colonos.

### Crecimiento del Puesto Avanzado

El puesto avanzado crece recibiendo lo que la colonia principal le envía:
- **Colonos adicionales** → más capacidad de trabajo
- **Materiales** → pueden construir estructuras permanentes
- **Semillas, animales** → pueden iniciar producción local
- **Herramientas** → mejoran la eficiencia de todo

El crecimiento sigue la misma lógica que la colonia principal: el jugador delimita zonas, construye edificios y asigna trabajadores. La interfaz de gestión del puesto es idéntica.

### Autonomía vs. dependencia

Un puesto avanzado puede operar en dos modos:
- **Dependiente:** consume recursos de la colonia principal. Tiene sentido para puestos de extracción pura (mina, cantera) que no pueden ser autosuficientes.
- **Autónomo:** produce su propio alimento y agua. Requiere inversión inicial mayor pero no carga la logística de la colonia principal.

Con el tiempo, un puesto avanzado autónomo bien desarrollado se convierte en un **asentamiento secundario** — prácticamente una segunda colonia, con su propia dinámica de gestión.

---

## El Explorador como Colono

### Atributos relevantes

| Atributo | Efecto en exploración |
|---|---|
| **Velocidad** | Distancia recorrida por jornada |
| **Resistencia** | Cuántos días puede mantener el ritmo sin descanso forzado |
| **Conocimiento Natural** | Radio de revelado de mapa. Identifica especies, rastros de agua, señales del terreno |
| **Inteligencia** | Evalúa el valor de los hallazgos. Un explorador inteligente distingue un libro técnico relevante de uno de lore |
| **Salud** | Resistencia a enfermedades y condiciones duras del exterior |

### Rasgo adquirido: Veterano Explorador

Tras 5+ expediciones largas, el explorador puede desarrollar el rasgo **Veterano Explorador** (ver `colonist-attributes.md`):
- Penalización de expedición reducida (consume menos provisiones, soporta mejor el cansancio)
- Mejor en terreno duro (menor penalización por terreno difícil)
- Radio de revelado de mapa ampliado
- Puede detectar señales sutiles que otros ignoran (ruinas semiocultas, manantiales subterráneos)

### El explorador no es solo útil fuera

Un colono con afinidad exploradora que se quede en la colonia demasiado tiempo sufre penalización de ánimo. El jugador tiene incentivo para mantenerlos activos — pero enviarlos siempre significa riesgo.

---

## Riesgos de Expedición

### Accidentes

Eventos que ocurren aleatoriamente durante la expedición:

| Riesgo | Consecuencia | Mitigación |
|---|---|---|
| **Colono herido** (caída, fauna) | Movimiento ralentizado. Puede necesitar regresar | Colonos con alta Salud, llevar suministros médicos básicos |
| **Provisiones agotadas** | Hambre → moral y rendimiento caen | Calcular bien la duración o llevar exceso |
| **Colono enfermo** | Ralentiza al grupo o muere si no se trata | Alta Salud base, plantas medicinales |
| **Herramienta perdida o rota** | Sin herramienta para esa tarea en el resto del viaje | Llevar herramientas de repuesto |
| **Desorientación** | La expedición tarda más de lo previsto | Alta Inteligencia + tecnología de navegación |

### Muerte de un explorador

Si un colono muere en expedición:
- Sus herramientas se pierden definitivamente (D-47).
- El resto del grupo puede recuperar sus provisiones.
- El grupo puede regresar o continuar según la misión y el estado del resto.
- La muerte tiene el impacto de ánimo habitual sobre familiares en la colonia. Sin embargo, no se puede realizar el ritual del árbol si el cuerpo no regresa — doble penalización moral.

---

## Otros Grupos Humanos

Las expediciones pueden encontrar otros grupos de supervivientes dispersos por el planeta — pequeñas comunidades que también sobrevivieron al colapso, con su propio nivel de desarrollo y sus propios recursos.

### Actitud del grupo

Cada grupo encontrado tiene una actitud base generada proceduralmente:

| Actitud | Descripción | Resultado de proponer unión |
|---|---|---|
| **Amistoso** | Abierto al contacto. Probablemente en peores condiciones que la colonia | Se unen si se les propone |
| **Neutral** | Cautelosos. Ni buscan ni rechazan el contacto | 50% de probabilidad de aceptar |
| **Hostil** | No quieren contacto. Pueden reaccionar agresivamente a la aproximación | No se puede proponer la unión |

### Lo que pueden tener

Al encontrar un grupo, la expedición descubre qué recursos tienen. Pueden incluir:
- Colonos con atributos o rasgos poco comunes
- Libros o documentación que la colonia no tiene
- Semillas de especies no descubiertas aún
- Animales domesticados
- Herramientas antiguas o de calidad superior
- Conocimiento sobre el territorio cercano (revela parte del mapa global)

### Implementación inicial

La interacción con otros grupos es simple: la expedición contacta, evalúa la actitud y, si es posible, propone la unión. Los miembros que se unen regresan con la expedición a la colonia.

> A futuro se contempla un sistema de diplomacia más complejo: intercambios, alianzas, relaciones que evolucionan con el tiempo, minijuego de negociación.

---

## Eventos Aleatorios de Expedición

Durante el viaje pueden ocurrir eventos imprevistos. El jugador recibe una **notificación con descripción del evento y dos o tres opciones de respuesta**. El resultado depende de la elección tomada y tiene un componente aleatorio.

### Estructura del evento

```
[NOTIFICACIÓN]
"La expedición ha encontrado un paso de montaña bloqueado por un derrumbe.
 ¿Qué hacen?"
  → [A] Intentar despejar el paso (lento, gasta herramientas)
  → [B] Rodear por el valle (añade 2 días al viaje)
  → [C] Regresar a la colonia
```

El resultado de cada opción tiene probabilidades distintas de éxito y fracaso. A futuro, las probabilidades podrán mejorarse con atributos del explorador o tecnología de navegación.

### Tipos de eventos (catálogo inicial, no exhaustivo)

| Categoría | Ejemplos |
|---|---|
| **Terreno** | Paso bloqueado, río desbordado, zona pantanosa, pendiente inestable |
| **Clima** | Tormenta de arena, calor extremo, noche de frío inesperado |
| **Fauna** | Animal grande en el camino, nido de insectos, rastro de depredador |
| **Hallazgo inesperado** | Estructura semioculta, objeto extraño, rastro humano reciente |
| **Estado del grupo** | Colono con síntomas de enfermedad, disputa interna, provisiones dañadas |

> El catálogo completo de eventos se diseñará cuando se aborde el sistema de eventos del juego en general. La fauna peligrosa se incluirá en esa fase.

---

## Cartografía

El mapa revelado se guarda de forma permanente. Los colonos pueden hacer mapas en arcilla o corteza (tecnología EX-08) que:
- Visualizan el territorio conocido como objeto en el juego.
- Se pueden llevar en expedición para orientarse (bonus de navegación).
- Se pueden copiar y distribuir si hay varios grupos de exploración simultáneos.
- En la biblioteca, el conjunto de mapas forma un atlas de la colonia — objeto de lore y funcional.

## Notas de Implementación Futura

- **Diplomacia:** A futuro se contempla un minijuego procedural de diplomacia entre grupos. No está en el scope inicial.
- **Eventos aleatorios — resolución:** A futuro se contemplan minijuegos para resolver situaciones de expedición. En el scope inicial la resolución es aleatoria condicionada por la decisión del jugador.
- **Fauna peligrosa:** Se define dentro del sistema de eventos aleatorios de expedición. Pendiente de diseño detallado.


