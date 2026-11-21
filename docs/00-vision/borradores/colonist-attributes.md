
> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - Núcleo de la primera versión (D9): atributos, habilidad base, edad y herencia.
> - Se aplazan (D9): techo genético, rasgos, especializaciones, afinidades y el sistema de educación, incluido el desarrollo de atributos en la infancia por el entorno (decisión del usuario del 2026-11-21).

## Concepto Central

Cada colono tiene un conjunto de **atributos** que definen sus capacidades físicas e intelectuales. Los atributos determinan qué trabajos hacen bien, qué trabajos hacen mal, y qué trabajos directamente no pueden hacer de forma eficiente. No son fijos — se desarrollan con la práctica y tienen una componente genética que se transmite entre generaciones.

---

## Atributos

### Atributos físicos

| Atributo | Qué mide | Trabajos relacionados |
|---|---|---|
| **Fuerza** | Capacidad de esfuerzo físico intenso | Tala, cantería, carga pesada, construcción |
| **Destreza** | Precisión y habilidad manual | Talla, carpintería fina, herramientas, medicina, alfarería |
| **Resistencia** | Aguante físico sostenido en el tiempo | Transporte, agricultura, patrullas largas, expediciones |
| **Velocidad** | Rapidez de movimiento y reacción | Transporte, expediciones, caza |
| **Salud** | Resistencia a enfermedades y velocidad de recuperación | Afecta cuánto tarda en recuperarse de heridas o enfermedades |

La **Salud** es un atributo independiente de la Resistencia. La Resistencia mide el aguante en el trabajo físico; la Salud mide la robustez inmunológica y la capacidad de recuperación. Un colono puede tener mucha Resistencia pero baja Salud (trabaja duro pero enferma con facilidad) o viceversa.

### Atributos mentales

| Atributo | Qué mide | Trabajos relacionados |
|---|---|---|
| **Inteligencia** | Capacidad de análisis, planificación y aprendizaje | Investigación, coordinación, medicina, cartografía |
| **Conocimiento natural** | Afinidad con ecosistemas, plantas y animales | Agricultura, ganadería, reforestación, herboristería |
| **Creatividad** | Capacidad de diseño e innovación | Artesanía avanzada, arquitectura, arte decorativo |

### Atributos sociales

| Atributo | Qué mide | Trabajos relacionados |
|---|---|---|
| **Carisma** | Influencia sobre otros colonos | Coordinación, comercio (fases avanzadas), moral del grupo |
| **Empatía** | Capacidad de cuidado y atención | Medicina, cuidado de enfermos, cuidado de animales |

---

## Escala y Valores

- Cada atributo va de **1 a 100**.
- Al nacer, los colonos reciben valores base derivados parcialmente de sus padres (herencia genética) y parcialmente aleatorios.
- Un colono generado al inicio de la partida (los 12 supervivientes) tiene valores distribuidos aleatoriamente, simulando la diversidad de habilidades de una pequeña comunidad.

### Rangos orientativos
| Valor | Descripción |
|---|---|
| 1–20 | Muy bajo. El colono es ineficiente en este atributo |
| 21–40 | Por debajo de la media |
| 41–60 | Normal / promedio |
| 61–80 | Notable. El colono destaca en esto |
| 81–100 | Excepcional. Raro. Hay muy pocos así en la colonia |

---

## Desarrollo de Atributos

Los atributos **crecen con la práctica** — el uso continuado de un atributo lo desarrolla lentamente.

### Reglas de desarrollo
- Usar un atributo en el trabajo lo incrementa de forma gradual.
- El crecimiento es más rápido en valores bajos y más lento cerca del máximo.
- Un colono que cambia de trabajo frecuentemente no desarrolla ningún atributo con profundidad.
- La **edad** afecta al desarrollo: los colonos jóvenes aprenden más rápido; los mayores aprenden más despacio pero son más estables.
- A partir de cierta edad los atributos físicos (Fuerza, Velocidad) empiezan a declinar ligeramente. Los mentales pueden seguir creciendo.

### Herencia
- Los hijos heredan una **media ponderada** de los atributos de sus padres con variación aleatoria.
- Esto crea dinámicas generacionales: una colonia que ha potenciado la agricultura durante generaciones tenderá a producir colonos con Conocimiento Natural más alto.

---

## Atributos y Puestos de Trabajo

Cada puesto de trabajo dentro de un edificio o subzona tiene un **atributo principal** y opcionalmente uno **secundario**:

```
Puesto [Leñador]
  Atributo principal: Fuerza      (determina velocidad de tala)
  Atributo secundario: Resistencia (determina cuánto tiempo puede trabajar sin pausa)

Puesto [Tallista de madera]
  Atributo principal: Destreza    (calidad y velocidad de la talla)
  Atributo secundario: Creatividad (variedad y complejidad de los objetos)

Puesto [Coordinador de zona]
  Atributo principal: Inteligencia (eficiencia general de la zona)
  Atributo secundario: Carisma     (moral de los trabajadores de la zona)
```

### Efecto en la eficiencia
La eficiencia del colono en un puesto se calcula combinando sus atributos con los requisitos del puesto:

```
Eficiencia = f(atributo_principal, atributo_secundario, nivel_herramienta, calidad_edificio)
```

> La fórmula exacta se define en la fase de specs técnicos.

---

## Afinidad y Satisfacción Laboral

Si el colono trabaja frecuentemente en puestos acordes a sus atributos más altos, desarrolla una **afinidad** con ese trabajo (ver `colonist-mood.md`). Esta afinidad:
- Le produce satisfacción y contribuye positivamente a su estado de ánimo.
- Hace que el sistema de asignación lo priorice aún más para ese tipo de puesto.

Si se le fuerza a trabajar en tareas contrarias a sus atributos durante mucho tiempo:
- Su eficiencia es baja.
- Su estado de ánimo se resiente.
- Puede desarrollar una **aversión** al trabajo asignado.

---

## Visibilidad para el Jugador

Los atributos son visibles en el **panel del colono** (al hacer clic en él):

```
┌─────────────────────────────────┐
│  JUAN MARTÍNEZ  ·  34 años      │
│  Rol actual: Leñador            │
├─────────────────────────────────┤
│  ATRIBUTOS FÍSICOS              │
│  Fuerza      ████████░░  78     │
│  Destreza    ████░░░░░░  42     │
│  Resistencia ██████░░░░  61     │
│  Velocidad   ████░░░░░░  40     │
├─────────────────────────────────┤
│  ATRIBUTOS MENTALES             │
│  Inteligencia  ███░░░░░░░  31   │
│  Conoc. natural████░░░░░░  45   │
│  Creatividad   ███░░░░░░░  28   │
├─────────────────────────────────┤
│  ATRIBUTOS SOCIALES             │
│  Carisma    ████░░░░░░  44      │
│  Empatía    ██░░░░░░░░  22      │
├─────────────────────────────────┤
│  Afinidad: Leñador ★★★          │
│  Familia: María (pareja), 2 hij │
└─────────────────────────────────┘
```

También son visibles de forma resumida en el panel de zona, para ayudar al jugador a decidir asignaciones.

---

## Techo Genético

Cada colono tiene un **máximo genético individual** para cada atributo — un límite que ninguna cantidad de práctica puede superar. Este techo:

- Es **invisible** al principio de la vida del colono. Se revela gradualmente cuando el desarrollo del atributo se ralentiza.
- Se hereda parcialmente de los padres (colonos con techos altos tienden a tener hijos con techos más altos).
- Crea diferenciación real entre colonos: algunos son genéticamente excepcionales en Destreza pero tienen un techo bajo en Fuerza. Esto añade valor a encontrar y cultivar el talento adecuado para cada rol.

---

## Rasgos

Los colonos tienen **rasgos** que modifican atributos, comportamientos o capacidades más allá de los números. Hay dos tipos:

### Rasgos innatos (al nacer)
Cada colono nace con **1–2 rasgos fijos** determinados por su genética y circunstancias del nacimiento:

| Rasgo | Efecto |
|---|---|
| **Manos firmes** | +15 Destreza efectiva en trabajos de precisión |
| **Cuerpo robusto** | +20 Fuerza efectiva; más lento aprendiendo |
| **Mente ágil** | Aprende todos los atributos mentales un 30% más rápido |
| **Constitución fuerte** | +20 Salud; resistencia excepcional a enfermedades |
| **Pies ligeros** | +15 Velocidad; buen explorador natural |
| **Manos verdes** | +15 Conocimiento Natural; plantas crecen mejor bajo su cuidado |
| **Voz cálida** | +15 Carisma; sube el ánimo de colonos cercanos pasivamente |

### Rasgos adquiridos (por experiencia)
Se desbloquean tras años de práctica intensa o eventos significativos:

| Rasgo | Condición | Efecto |
|---|---|---|
| **Maestro leñador** | 10+ años talando árboles | +20% eficiencia en tala; elige mejor qué cortar |
| **Veterano explorador** | 5+ expediciones largas | Penalización de expedición reducida; mejor en terreno duro |
| **Curtido por el desierto** | Sobrevivir una sequía grave | Necesita menos agua para mantenerse en buen estado |
| **Marcado por la pérdida** | Perder un familiar sin ritual | Bonus permanente de +10 Empatía; afinidad con cuidado de otros |
| **Constructor de bosques** | Plantar 100+ árboles | Los árboles que planta tienen mayor tasa de supervivencia |

> Esta lista es preliminar. Los rasgos se ampliarán conforme se diseñen otros sistemas.

---

## Vista de Colonos

El jugador puede ver y gestionar sus colonos desde dos vistas intercambiables:

### Vista de lista (funcional)
Tabla con todos los colonos como filas, ordenable por cualquier atributo y filtrable por rol, estado o rasgo.

```
[Nombre]     [Rol]      [FZA] [DES] [SAL] [INT] [Estado]
Juan M.      Leñador     78    42    65    31   ● Trabajando
Ana R.       Artesana    45    71    80    55   ● Trabajando
Luis P.      Transportista 62  38    55    44   🍽 Comiendo
[▲ ordenar por columna]  [filtrar: rol / atributo / estado]
```

### Vista de tarjetas (visual)
Cada colono como una tarjeta con su icono visual, nombre, rol y los 3 atributos más relevantes para su trabajo actual. Más intuitiva para identificar a los colonos rápidamente.

---

## Ciclo de Vida

Cada colono pasa por etapas de vida que afectan a sus atributos y a su rol en la colonia:

| Etapa | Edad | Atributos | Rol |
|---|---|---|---|
| **Infancia** | 0–13 | En formación | No trabaja. Consume recursos. Los cuidados recibidos afectan al potencial del adulto |
| **Adolescencia** | 14–16 | Crecimiento rápido | Trabaja en tareas ligeras con penalización de −30% eficiencia |
| **Adulto** | 17–45 | Pleno desarrollo. Atributos crecen con la práctica | Plena capacidad laboral |
| **Madurez** | 46–55 | Crecimiento ralentizado. Atributos físicos empiezan a declinar levemente | Plena capacidad; experiencia acumulada lo compensa |
| **Vejez** | 56+ | Atributos físicos en declive claro. Mentales pueden seguir creciendo | Capacidad reducida en trabajos físicos; valioso en roles de conocimiento |

La **muerte natural** es probabilística: no ocurre en un día fijo sino mediante una tirada de probabilidad que aumenta con la edad y que se modifica por el atributo Salud individual y la esperanza de vida de la colonia. Un colono puede morir a los 52 o vivir hasta los 70+ — la media empuja hacia la esperanza de vida de la colonia.

Ver `medicine.md` para el sistema completo de esperanza de vida y demografía.

---

## Sistema de Habilidades

> **Decisión tomada:** Sistema mixto — atributos como potencial innato, habilidades de oficio como práctica acumulada.

Los atributos y las habilidades son capas distintas que se necesitan mutuamente:
- **Atributos** — determinan *quién es* el colono: su velocidad de aprendizaje, el techo que puede alcanzar, y su robustez general.
- **Habilidades** — determinan *qué sabe hacer* el colono: se acumulan con la práctica y decaen con el desuso.

Un colono con Destreza 90 que nunca ha tocado la carpintería es peor carpintero que uno con Destreza 50 que lleva 15 años haciéndolo. Pero el de Destreza 90 aprenderá mucho más rápido y llegará más lejos.

---

### Estructura: Habilidad Base + Especialización

Cada categoría de trabajo tiene una **habilidad base** y varias **especializaciones** dentro de ella:

| Categoría | Especializaciones |
|---|---|
| **Trabajo de Madera** | Leñador · Carpintero · Ebanista · Tonelero |
| **Trabajo de Piedra** | Cantero · Albañil · Tallista |
| **Trabajo de Metales** | Fundidor · Herrero · Metalúrgico de precisión |
| **Artesanía** | Alfarero · Vidriero · Tejedor / Peletero |
| **Agricultura** | Horticultor · Cerealista · Arboricultor |
| **Ganadería** | Pastor · Apicultor · Criador |
| **Cocina** | Cocinero · Maestro fermentador |
| **Medicina** | Herborista · Médico · Cirujano |
| **Construcción** | Constructor · Ingeniero de obras · Hidráulico |
| **Exploración** | Caminante · Cartógrafo · Negociador |
| **Logística** | Transportista · Organizador de caravanas |
| **Investigación** | Investigador · Profesor |
| **Minería** | Minero · Especialista en yacimientos |

**Reglas de acceso:**
- La habilidad base crece con cualquier trabajo dentro de la categoría.
- La especialización solo crece cuando el colono está asignado a ese puesto específico.
- Para iniciar una especialización: **habilidad base ≥ 30**.
- Para alcanzar maestría en una especialización: **habilidad base ≥ 60**.
- Un joven entra siempre en la habilidad base de su primera zona. Accede a especializaciones con el tiempo.

---

### Fórmulas de Eficiencia

**Puesto sin especialización** (trabajo de base):
```
Eficiencia = habilidad_base(60%) + atributo_principal(25%) + atributo_secundario(15%)
```

**Puesto especializado**:
```
Eficiencia = especialización(50%) + habilidad_base(20%) + atributo_principal(20%) + atributo_secundario(10%)
```

Un maestro ebanista (esp. 85, base 70) con Destreza 60 supera claramente a un principiante (esp. 10, base 20) con Destreza 90. Pero el segundo aprenderá mucho más rápido.

---

### Curva de Aprendizaje por Edad

La velocidad de aprendizaje de cualquier habilidad decae con la edad de forma natural:

```
tasa_aprendizaje = max(0.05, (70 - edad) / 54) × (atributo_principal / 100) × factor_inteligencia

factor_inteligencia = 0.7 + (inteligencia / 100) × 0.6   →  rango [0.70 – 1.30]

Edad 14 → ×1.04 (pico de aprendizaje)
Edad 16 → ×1.00
Edad 25 → ×0.83
Edad 35 → ×0.65
Edad 45 → ×0.46
Edad 55 → ×0.28
```

Esta curva hace que la especialización de por vida sea el único camino al dominio máximo. No hay ninguna regla que lo prohíba — es simplemente imposible acumular suficiente XP empezando tarde:

```
Colono A: empieza carpintería a los 16, nunca cambia
  XP acumulada en 30 años de trabajo prime → especialización 90+

Colono B: cambia a carpintería a los 30
  XP acumulada en 15 años a tasa reducida → especialización ~45

Colono C: cambia a los 40
  XP acumulada → especialización ~18
```

No hay límite formal al número de especializaciones. El tiempo es el límite.

---

### Escala de Habilidades

Todas las habilidades (base y especialización) van de **0 a 100**, igual que los atributos. El techo efectivo de una especialización está limitado por el techo genético del atributo principal relevante — un colono con techo genético de Destreza en 60 nunca superará ~60 en Ebanistería, por mucho que practique.

---

### Decaimiento por Desuso

Las habilidades se oxidan si no se practican:

| Tipo | Decay | Suelo mínimo |
|---|---|---|
| **Habilidad base** | −1 punto / año de desuso | 5 (nunca se olvida del todo) |
| **Especialización** | −3 puntos / año de desuso | habilidad_base × 0.35 |

Un maestro ebanista (esp. 90) que lleva 5 años sin trabajar madera baja a ~75. Sigue siendo muy bueno, pero el declive es visible. Mantener activos a los especialistas senior es una decisión de gestión real.

---

## Sistema de Educación

La educación es el sistema que determina con qué atributos llega un colono a los 16 años. Una generación bien educada tiene ventajas compuestas que se sienten durante décadas.

### Desarrollo de atributos durante la infancia: simulación por entorno

Los atributos de los niños no crecen con un modificador plano — crecen según lo que el niño hace y dónde está. El motor evalúa el entorno del niño cada ciclo y aplica tasas de desarrollo correspondientes.

**Regla de balance inicial:**
> Sin colegio, los atributos a los 16 años serán aproximadamente **el 50% de lo que serían con colegio completo**. Este es el punto de partida para el equilibrado — se ajustará durante el desarrollo técnico.

Las fuentes de desarrollo son acumulativas: un niño puede estar en la calle Y cerca del huerto Y ver trabajar al herrero, y cada contexto contribuye en proporción.

| Fuente de desarrollo | Atributos que entrena | Tasa relativa |
|---|---|---|
| **Vida de calle / exterior** | Fuerza, Velocidad, Resistencia | ~50% de la tasa de sub-zona escolar equivalente |
| **Salud** (vida al aire libre) | Salud | ~40% |
| **Interacción social** (sin estructura) | Carisma, Empatía | ~20% |
| **Observación de trabajadores** (niño cerca de una zona activa) | Atributo relevante de esa zona | ~15% |
| **Sin estímulo específico** | Inteligencia, Creatividad, Conocimiento Natural | ~10% |

**Consecuencia práctica:** un niño que crece en una colonia sin escuela pero junto a la zona de carpintería desarrollará algo de Destreza por observación. Uno que pasa tiempo en el huerto ganará algo de Conocimiento Natural. El entorno de la colonia moldea pasivamente a sus hijos aunque no haya inversión formal en educación.

Una escuela bien equipada sigue siendo muy superior — cada sub-zona entrena el atributo correspondiente al **100% de la tasa**, con el multiplicador del profesor encima. Pero la ausencia total de educación formal no congela el desarrollo: simplemente lo limita y lo hace irregular según lo que haya alrededor.

**Sin colegio y colonia pequeña en el desierto** (solo los 12 supervivientes iniciales):
Los primeros niños nacidos prácticamente solo tienen exposición exterior. Llegan a los 16 con atributos físicos mediocres y atributos mentales muy bajos. Es el estado más duro del early game — y es el principal incentivo para construir una escuela lo antes posible.

---

### Zona de Educación

Una zona especial que los niños de 6 a 13 años frecuentan automáticamente si existe. El jugador construye las sub-zonas que considera prioritarias según las necesidades de la colonia:

| Sub-zona | Atributo principal | Atributo secundario | Nota |
|---|---|---|---|
| **Aula** | Inteligencia | — | Base de toda educación formal |
| **Biblioteca** | Inteligencia | Creatividad | Requiere libros como recurso |
| **Taller de artes y oficios** | Creatividad | Destreza | Trabajos manuales guiados |
| **Patio / campo de entrenamiento** | Fuerza, Velocidad | Resistencia | Actividad física estructurada |
| **Huerto escolar** | Conocimiento Natural | — | Jardinería y observación de la naturaleza |
| **Sala de cuidados** | Empatía | Salud | Cuidado de animales, plantas, compañeros |
| **Espacio comunitario** | Carisma | Empatía | Debates, juegos cooperativos, teatro |

**Importante:** una escuela con solo Aula produce adultos inteligentes pero con atributos físicos *inferiores incluso a los niños de calle* — pasan el día sentados. El jugador debe combinar sub-zonas para un desarrollo equilibrado.

---

### El Profesor

Cada sub-zona puede tener un profesor asignado. Sin profesor, la sub-zona funciona al **40% de eficiencia** (aprendizaje autónomo).

```
Efecto_docente = atributo_relevante_subzona(50%) + Empatía(30%) + Inteligencia(20%)
```

Asignar un maestro artesano como profesor del Taller de Artes produce mejores resultados que asignar a alguien con Destreza media. Pero es un **coste de oportunidad real**: ese artesano deja de producir. La colonia debe decidir si puede permitírselo.

Un colono con el rasgo **Profesor** (adquirido tras años de enseñanza) produce un bonus adicional de +20% en todas sus sub-zonas.

---

### Aprendiz (14–15 años)

A los 14 el jugador puede mantener al joven en la escuela o asignarlo como aprendiz en una zona de trabajo:

| Opción | Resultado |
|---|---|
| **2 años más de escuela** | Atributos más desarrollados al llegar a los 16. Ventaja de atributos toda la vida |
| **Aprendizaje en zona** | Empieza a acumular habilidad base con 2 años de ventaja, a la tasa de aprendizaje máxima (edad 14–15 = pico) |

Los 2 años de aprendizaje a los 14–15 son los más valiosos en XP de toda la vida. Pero sacrificar esos años de desarrollo de atributos también tiene coste. Hay colonias que mandan a todos sus jóvenes a trabajar pronto porque necesitan manos — y lo pagan en rendimiento adulto.

---