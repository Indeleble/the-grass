# /design-system — guía por sección

## Visión general
Objetivo: un párrafo que entienda alguien que no ha leído nada más.
Antes de redactar, pregunta el enfoque: capa interna (de datos o simulación), efecto visible para el jugador, o ambos. Un sistema de simulación de The Grass (agua, suelo, economía) suele ser "ambos".
Preguntas: qué es en una frase; cómo interactúa el jugador (activo, pasivo o automático); qué perdería el juego sin él.
Las preguntas de implementación (ECS, hilos, formato) se anotan en "Pendiente de arquitectura (→ ADR)" y se sigue.

## Fantasía del jugador
Objetivo: qué debe sentir el jugador.
Antes de redactar, pregunta si el jugador lo usa directamente, nota solo sus efectos, o ambas cosas. No lo supongas.
Lente: creative-director (`lentes.md`). Propón 2-3 enfoques, cada uno anclado a un momento concreto de juego y a un pilar citado. Elige el usuario.
Referencias de juego del proyecto: Workers & Resources, Banished, SimCity, y las que nombre el usuario.

## Diseño detallado
Objetivo: una especificación que se pueda programar sin preguntar.
- **Reglas:** numeradas si son secuenciales, en viñetas si son propiedades.
- **Estados y transiciones:** tabla con todos los estados y todas las transiciones válidas.
- **Interacción con otros sistemas:** por cada dependencia, qué datos entran, qué datos salen y quién es dueño de la interfaz. Todo el cambio de estado se hace con **comandos** (los envía el jugador, otro sistema o un mod), nunca escribiendo estado ajeno directamente.
Preguntas: recorre un uso típico paso a paso; qué decisiones toma el jugador; qué **no** puede hacer.
Lente: las filas de `lentes.md` que tocan a este subsistema. Escribe un bloque por rol antes del borrador. Si dos roles chocan, o si la idea choca con un pilar o una dependencia, presenta ambas posturas con `AskUserQuestion`.
Simulación de The Grass: indica qué avanza por tick, qué por día de juego y qué por evento; y qué debe ser determinista con semilla. La duración del día de juego es una pregunta abierta del paquete (R-04): si este sistema depende de ella, `[PREGUNTA]`.

## Fórmulas
Cada fórmula con esta estructura exacta:
```
La fórmula <nombre> se define como:

`<nombre> = <expresión>`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| <nombre> | float/int | <mín–máx> | <m, s, kg, …> | data/ · calculado · constante universal | <qué representa> |

**Rango de salida:** <mín> a <máx> en juego normal; <comportamiento en los extremos>
**Ejemplo:** <cálculo con números reales>
```
- Origen `data/` es un parámetro ajustable; `constante universal` es una excepción justificada (física o matemática). No hay otras opciones.
- Lente: systems-designer. Prueba cada variable en su mínimo, su máximo y en 0, y señala divisiones por cero, negativos, resultados sin cota o variables que se vuelven inertes. Propón cómo acotarlo como opciones; no lo corrijas en silencio.
- Para costes o economía, además la lente del economy-designer.
- Los modelos físicos (agua, suelo, FAO-56) se citan con su fuente; si se simplifican, se dice qué se simplifica.
- Nunca se dan números sin el razonamiento detrás: el usuario tiene que poder juzgarlos.
- Si el subsistema no tiene ninguna regla numérica, se escribe "Sin fórmulas: este subsistema no define valores numéricos". Si Diseño detallado menciona una cantidad, entonces sí hay fórmulas.

## Casos límite
Formato: **Si <condición>:** <resultado exacto>. <por qué, si no es obvio>.
Nada de "se gestiona adecuadamente". Un caso sin resolución es una `[PREGUNTA]`.
Preguntas: qué pasa en cero, en el máximo y fuera de rango; dos reglas a la vez; eventos simultáneos (orden y desempate, que debe ser determinista); estrategias degeneradas.
Lente: systems-designer, sobre Diseño detallado y Fórmulas releídos del archivo.

## Dependencias
Parte del mapa de sistemas. Pregunta si falta alguna, qué interfaz de datos tiene cada una, y si es fuerte (no funciona sin ella) o débil (mejora con ella).
Debe ser bidireccional: si A depende de B, la especificación de B debe listar a A. Señala lo que solo esté en un lado.

## Parámetros (van a data/)
Salen de la tabla de variables de Fórmulas: cada variable con origen `data/` es un parámetro.
| Parámetro (con unidad en el nombre: `_m`, `_s`, `_kg`) | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
- Los parámetros que pertenecen a otra especificación se enlazan, no se duplican.
- Piensa también en el modder: ¿lo querría cambiar razonablemente? Si no, quizá no es un parámetro (regla de datos del paquete: no abstraer por abstraer).

## Requisitos visuales y sonoros
Son obligatorios si el jugador ve o lee el sistema para jugar: agua, terreno, construcción, ciudadanos, UI.
Lentes: art-director (efectos y respuesta visual a cada evento, estilo) y technical-artist (presupuesto de render). Mientras se use greybox y Kenney, describe qué debe leerse, no el arte final.
La presentación lee el estado de la simulación: di qué datos necesita la vista (profundidad y velocidad del agua, humedad, etc.).

## Requisitos de interfaz
Qué información ve el jugador (paneles, capas de información como suelo o agua, avisos) y qué acciones tiene. Si hay requisitos reales, indica: "📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias."

## Referencias cruzadas
Obligatoria si Dependencias nombra otra especificación: tabla `Especificación | Qué se usa (regla, valor o fórmula) | Sección`. Si no hay, "Ninguna".

## Pendiente de arquitectura (→ ADR)
Las preguntas de implementación que hayan salido, para el technical-director.

## Preguntas abiertas
Todas las `[PREGUNTA]` del documento, numeradas, con la sección donde aparecen y las opciones propuestas si las hay.
