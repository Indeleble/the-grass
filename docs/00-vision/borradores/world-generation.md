
> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - El mundo no es «prácticamente infinito»: es un mapa local único de 4 a 8 km, con tamaño y semilla elegidos al crear la partida (D1, D19). El mapa global es una ampliación futura.
> - Al empezar, el valle es casi un erial salvo el manantial y su entorno (D10).
> - Las ruinas dan material, libros y alguna herramienta o semilla, nunca tecnología que funcione (D20). El metal se reutiliza en frío; fundir exige investigarlo (D21).

## Concepto Central

El mundo es **procedural, prácticamente infinito y hostil**. La partida comienza cerca de una fuente de agua — la única fuente de agua activa en el erial árido. Lo que el jugador llama "oasis" no es una entidad predefinida: es la consecuencia visible de ese manantial, de que el agua fluye por el relieve, se acumula en depresiones y propaga humedad al suelo circundante. Donde hay humedad, puede crecer vegetación; donde hay vegetación, puede haber vida.

El resto del planeta se genera conforme las expediciones lo van descubriendo, revelando biomas, recursos, ruinas y nuevas fuentes de agua.

La topografía no es solo decoración: **el relieve determina el flujo del agua**, que a su vez determina dónde puede haber vida. Construir canales, terrazas y embalses es trabajar activamente con el terreno para expandir las zonas habitables.

---

## Estructura del Mundo


### Escala
- Escala 1:1 en el espacio (TBD: definir la unidad mínima de terreno con el diseño técnico).
- El tiempo es la única escala que se adapta a la jugabilidad.

---


### Punto de inicio garantizado

El generador garantiza condiciones mínimas de jugabilidad, no un "oasis" predefinido:

- **Terreno plano** alrededor del spawn — necesario para que los colonos puedan actuar desde el primer segundo.
- **Al menos un manantial activo** — el único elemento verdaderamente predefinido. Su posición respeta el relieve: está en una ladera desde la que el agua puede descender hacia una depresión.
- **Vegetación de arranque** — el generador coloca un mínimo de árboles y arbustos cerca del cauce del manantial para que la partida sea playable desde el segundo 0. Esta vegetación es un "asistente de inicio", no parte de ninguna entidad oasis. A largo plazo, toda vegetación debería emerger de la simulación, pero para la primera partida el generador semilla el área.
- **Sin pendientes extremas** en el radio inmediato de spawn.

Lo que *no* está predefinido: el recorrido del arroyo, el tamaño y posición de la charca, la extensión de la zona húmeda, los límites visuales de la zona fértil. Todo eso emerge de la simulación hídrica y ecológica. Cada nueva partida el terreno sera distinto a traves del generador luego no esta predefinido. El generador debe ser capaz de generar una orografia realista pero que siente las bases para que el manantial ocurra con sentido y discurra un riachuelo de agua hasta una pequeña depresion que forme una charca.

---

## Sistema de Biomas

Los biomas son **estados emergentes**: no se asignan en generación y se quedan fijos, sino que reflejan las condiciones actuales de cada celda según dos ejes continuos:

- **Altitud** — zonas bajas vs. medias vs. altas.
- **Humedad real** — derivada de la simulación hídrica y de la lluvia acumulada.


### Biomas del mundo

| Bioma | Condición | Condición potencial (con intervención) |
|---|---|---|
| **Erial árido** | Humedad < 15 — todo el mapa al inicio salvo el entorno del manantial | Se convierte en cualquier otro bioma con agua y trabajo |
| **Zona húmeda / fértil** | Humedad 15–65 cerca de fuentes de agua; cobertura vegetal incipiente | Puede crecer hasta bosque si aumenta el aporte hídrico |
| **Matorral árido** | Transición — humedad baja pero no cero | Puede progresar a matorral mediterráneo |
| **Estepa herbácea** | Algo de lluvia o humedad subterránea | Puede convertirse en pradera o sabana |
| **Bosque seco** | Humedad estable + cobertura vegetal alta | Puede evolucionar a bosque templado |
| **Ribera / humedal** | Adyacente a ríos, canales o embalses; humedad > 65 | Altísima biodiversidad potencial |
| **Altiplano rocoso** | Zonas de alta altitud, independiente de humedad | Limitado, pero puede tener flora adaptada |

> **Nota sobre la etiqueta "oasis":** En el lore y en la UI, "oasis" es el nombre coloquial que los colonos dan a la zona fértil del inicio — no un bioma técnico ni una entidad del mapa. Técnicamente es la zona con bioma "húmedo/fértil" que existe porque hay un manantial cerca. Puede crecer, puede desaparecer si el manantial se seca, y pueden aparecer otros "oasis" en cualquier parte del mapa si el jugador lleva agua allí.

La **pluviometría** es el puente entre el estado actual y el potencial: más cobertura vegetal → más lluvia → más biomas posibles.

---

## Simulación Hídrica (integrada en el terreno)

El agua sigue la gravedad por el heightmap. El sistema calcula:

1. **Fuentes:** manantiales subterráneos (predefinidos en generación), lluvia (variable por cobertura vegetal). Se pueden definir zonas del mapa en generacion cuya cada de infiltracion queda alta y si llueve lo suficiente creara charcos o incluso comenzara a fluir el agua hasta que se acabe.
2. **Flujo:** el agua desciende siguiendo los gradientes del heightmap hacia los puntos bajos.
3. **Acumulación:** en depresiones se forman charcas, lagos o lechos de ríos.
4. **Evaporación:** el agua se reduce si no hay sombra o vegetación (más lento con cobertura vegetal).
5. **Infiltración:** parte del agua se filtra al suelo, aumentando la humedad de la zona. Se infiltra hacia abajo, y lateralmente (con un maximo en gradiente)

> La simulacion hidrica debe buscar un punto intermedio entre rendimiento y realismo

Hay que explorar tecnicas para que sea visiblemente creible.

---

## Terraformación

El jugador puede modificar el terreno con trabajo de sus colonos. Toda terraformación es **lenta, costosa en mano de obra y permanente**.

### Nivelar / aplanar zonas
- **Uso:** preparar terreno plano para construir edificios o crear campos de cultivo.
- **Coste:** trabajo de colonos proporcional al volumen de tierra movido.
- **Resultado:** la altitud se iguala en el área seleccionada.
- **Efecto hídrico:** puede interrumpir flujos de agua existentes (para bien o para mal).

### Cavar canales y acequias
- **Uso:** redirigir el flujo de agua hacia zonas que de otro modo no recibirían.
- **Coste:** trabajo + herramientas de excavación.
- **Resultado:** se crea un canal en el heightmap que el agua sigue naturalmente.
- **Ramificaciones:** los canales pueden bifurcarse, tener compuertas (tecnología media).
- **Efecto ecológico:** las riberas de los canales se convierten en bioma de ribera, muy fértil.

### Construir terrazas en pendientes
- **Uso:** aprovechar pendientes para agricultura o construcción escalonada.
- **Coste:** trabajo + materiales de contención (madera, piedra).
- **Resultado:** escalones planos en el terreno inclinado, cada uno con su microclima.
- **Efecto hídrico:** las terrazas retienen agua, aumentando la humedad del suelo.
- **Identidad visual:** las ciudades en terreno montañoso con terrazas tienen un aspecto muy reconocible.

Debe haber herramientas seleccionables en la UI del jugador para: Allanar, excavar, subir terreno.
El jugador debe poder seleccionar la altitud de un punto en el mapa y modificar esa altitud que sera la altitud objetivo para las herramientas.
Tiene que haber una herramienta para crear las paredes verticales que se puedan utilizar para formar terrazas.
---

## Recursos en Superficie

No hay capa subterránea navegable. Los recursos del subsuelo se simulan visualmente en superficie:

### Canteras de piedra
- Aparecen como afloramientos rocosos en el terreno generado.
- Al explotar una cantera, el afloramiento se reduce visualmente (se excava).
- Generan piedra, grava y eventualmente metales según el tipo de roca.

### Depósitos de arcilla
- Son zonas del terreno de textura y color diferente, excavables.

### Depósitos metálicos
- Aparecen como venas de color en la superficie de afloramientos rocosos.
- Al inicio solo reciclaje de ruinas. Los depósitos minables se desbloquean con tecnología.
- Las "minas" son excavaciones superficiales que crecen visualmente como pozos abiertos.

### Ruinas del mundo antiguo
- Estructuras en distintos estados de colapso distribuidas por el mapa.
- Contienen: materiales reciclables (hierro, piedra trabajada, vidrio), documentación, objetos únicos.
- Algunas son pequeñas (una casa caída), otras son complejas (fábricas, infraestructuras).
- Explorarlas requiere tiempo y puede tener riesgos (estructuras inestables).

---

