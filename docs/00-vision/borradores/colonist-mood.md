> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - Un ánimo básico entra en el núcleo (decisión del usuario del 2026-11-21), pensado para hacerse más complejo después.
> - La decoración autónoma es importante: los colonos, según su ánimo y su tiempo libre, actúan por su cuenta (decoran y quizá hacen otras cosas). Va a `colonos/animo`.
> - Se aplazan (D9): afinidades («Personalidad y Tareas») y eventos sociales.
> - **Añadido el 2026-11-21 (tarde).** Lo anterior lo precisan D30 y D31: los eventos sociales ya no se aplazan y van a `colonos/ocio`, junto con el ocio por oficio o interés y la socialización. La decoración, buscar un sitio agradable y cuidar plantas siguen en `colonos/animo`. Toda actividad autónoma deja huella o lee el mundo y nunca exige la atención del jugador.
> - «Intervención del Jugador», «Directa»: marcar a un colono «en descanso» o reasignarlo a su tarea preferida choca con «sin microgestión» (§9) y depende de afinidades aplazadas. No se adopta; el tiempo libre se gana mejorando la eficiencia (D31).

## Concepto Central

El estado de ánimo de los colonos no es solo un número en un panel — es **visible en el mundo**. Un colono feliz que decora la entrada de su casa con flores talladas, o uno deprimido que arrastra los pies de camino al trabajo, comunican el estado de la colonia sin que el jugador tenga que abrir ningún menú.

El objetivo no es simular psicología compleja sino que la ciudad **se vea viva** y que las decisiones del jugador tengan consecuencias humanas observables.

---

## Estados de Ánimo

Escala de 5 niveles, visible en el mundo e interrogable en el panel de colono:

| Estado | Icono | Descripción | Efecto |
|---|---|---|---|
| **Angustiado** | ☁ (nube oscura) | Necesidades críticas sin cubrir. Crisis activa. | Rendimiento muy bajo, puede abandonar tareas |
| **Triste** | 🌧 (lluvia) | Necesidades mal cubiertas o pérdida reciente. | Rendimiento reducido |
| **Neutro** | ☀ (sol pálido) | Necesidades básicas cubiertas. Sin más. | Rendimiento normal |
| **Contento** | 🌤 (sol parcial) | Necesidades bien cubiertas, entorno positivo. | Rendimiento mejorado, decora |
| **Feliz** | ✨ (destello) | Todo bien + vínculos sociales fuertes + entorno bonito. | Rendimiento óptimo, decora activamente, contagia a otros |

Los iconos son discretos y pequeños — visibles al estar cerca del colono o con zoom, no intrusivos desde lejos.

---

## Factores que Afectan al Ánimo

### Positivos
| Factor | Intensidad |
|---|---|
| Necesidades básicas cubiertas (agua, comida, descanso, calor) | Alta |
| Ritual del árbol completado tras muerte de familiar | Muy alta (temporal) |
| Entorno decorado (propio o del vecindario) | Baja-media (acumulativa) |
| Interacciones sociales recientes | Media |
| Hacer el trabajo que le corresponde a su personalidad | Media |
| Primavera / verano | Baja |
| Primera lluvia tras sequía | Alta (temporal) |
| Nueva especie plantada en el oasis (colonos con afinidad ecológica) | Media |
| Recursos abundantes en la colonia | Baja |

### Negativos
| Factor | Intensidad |
|---|---|
| Hambre o sed | Muy alta |
| Frío por mal aislamiento del edificio | Alta |
| Enfermedad | Alta |
| Muerte de familiar sin poder completar el ritual del árbol | Media-alta (temporal) |
| Aislamiento prolongado (sin interacciones) | Media |
| Superpoblación o hacinamiento | Media |
| Otoño / invierno (modificador leve) | Baja |
| Entorno sin decoración ni vegetación cerca | Baja (acumulativa) |

### Influencia estacional
El ciclo de estaciones actúa como un **modificador de fondo** sobre el ánimo general:
- **Primavera:** ligero bonus. La vegetación vuelve, hay esperanza.
- **Verano:** neutral o leve bonus si hay agua y comida.
- **Otoño:** neutral. Sensación de preparación y urgencia.
- **Invierno:** leve penalización contrarrestada por buena gestión (comida almacenada, edificios bien aislados, hogueras, celebraciones...).

---

## Personalidad y Tareas

Cada colono desarrolla una **afinidad** con las tareas que realiza frecuentemente. Esta afinidad actúa como un rasgo blando de personalidad:

- Un colono que lleva años cultivando es más feliz en el campo que en una forja.
- Un explorador forzado a quedarse en el pueblo pierde moral con el tiempo.
- Un constructor se siente realizado cuando ve terminarse un edificio que levantó.

### Efectos de la afinidad
- Realizar la tarea de afinidad → bonus de ánimo moderado diario.
- Ser asignado a una tarea contraria a la afinidad por un período largo → penalización de ánimo.
- El jugador puede ver la afinidad en el panel del colono y usarla para asignar tareas de forma óptima.

### Afinidades posibles (preliminar)
`Agricultor`, `Constructor`, `Explorador`, `Artesano`, `Cuidador`, `Investigador`, `Pastor`, `Recolector`

Las afinidades no son fijas — cambian con la experiencia acumulada. Un colono joven sin afinidad definida la desarrolla con el tiempo.

---

## Decoración Autónoma

### Condición de activación
Un colono decora su espacio de forma autónoma cuando se cumplen **ambas condiciones**:
1. Tiene **tiempo libre** (no tiene tarea urgente pendiente).
2. Su estado de ánimo es **Contento o superior** (nivel 4-5 de la escala).

Además necesita que haya **recursos decorativos disponibles** en la colonia (flores, madera, arcilla, piedra pequeña...).

### Proceso
1. El colono "decide" decorar durante su tiempo libre.
2. Va al almacén más cercano a recoger un recurso decorativo.
3. Camina hasta su zona de vivienda o un espacio libre cercano.
4. Coloca el elemento: planta una flor, talla una figura de madera, apila piedras.
5. El elemento queda permanente en el mundo hasta que se deteriore o sea eliminado.

### Tipos de elementos decorativos autónomos
Los elementos que coloca un colono son sencillos, coherentes con el nivel tecnológico y sus afinidades:

| Tecnología | Elementos posibles |
|---|---|
| Neolítico / inicial | Flores silvestres, pilas de piedras, palos decorativos, conchas |
| Agricultura | Macetas de barro, pequeñas plantas en recipientes |
| Artesanía básica | Figuras talladas en madera, cestas colgantes |
| Alfarería | Vasijas decorativas, baldosas pintadas con arcilla |
| Herrería | Pequeños elementos de hierro forjado |

### Coherencia con el colono
- Un colono con afinidad `Agricultor` tiende a plantar cosas.
- Un `Artesano` tiende a tallar o fabricar objetos.
- Un `Explorador` puede colocar souvenirs de sus viajes (objetos encontrados en ruinas).

### Efectos de la decoración en el entorno
- Los elementos decorativos autónomos **aumentan el ánimo** de los colonos que pasan cerca (efecto de vecindario).
- Acumulativamente, una zona muy decorada genera un bonus de ánimo sostenido para sus habitantes.
- Los bosques funerarios (ver GDD: ritual del árbol) son la forma más poderosa de decoración natural.

---

## Decoración por el Jugador

El jugador también puede colocar elementos decorativos de forma activa:
- Estatuas, fuentes, bancos, faroles, jardines formales.
- Estos elementos tienen más impacto en el ánimo que los autónomos.
- Requieren materiales y en algunos casos trabajo especializado (escultor, jardinero).
- Se desbloquean progresivamente con el árbol tecnológico.

La mezcla de decoración del jugador y decoración autónoma de los colonos crea un entorno orgánico y único en cada partida.

---

## Visibilidad para el Jugador

### Iconos en el mundo
- Pequeños iconos flotantes sobre las cabezas de los colonos.
- Visibles al hacer zoom medio-cercano.
- Se pueden desactivar desde las opciones si el jugador prefiere no verlos.

### Panel de colono (al hacer clic)
Al seleccionar un colono se muestra:
- Nombre, edad, familia.
- Estado de ánimo actual + barra de nivel.
- **Desglose de factores:** qué está sumando y qué está restando al ánimo en este momento.
- Afinidad/personalidad desarrollada.
- Necesidades actuales (hambre, sed, descanso, calor, sociabilidad).
- Decoraciones que ha colocado.

---

## Efecto del Ánimo en el Rendimiento

El efecto no es uniforme: opera con una **lógica mixta** según el lado de la escala.

### Lado negativo (Triste y Angustiado): lineal
- La caída de rendimiento es **proporcional** al nivel de malestar.
- Triste → penalización moderada y constante.
- Angustiado → penalización severa. El colono puede abandonar tareas en mitad de la jornada, volver a casa sin avisar o simplemente quedarse quieto.

### Lado positivo (Contento y Feliz): por umbral
- **Contento** activa el primer umbral: ligero bonus de rendimiento + decora cuando tiene tiempo libre.
- **Feliz** activa el segundo umbral: rendimiento óptimo + contagia positividad a colonos cercanos + decora activamente.
- No hay gradiente fino entre "un poco contento" y "muy contento" — el bonus salta al cruzar el umbral.

Esta asimetría hace que mantener a los colonos fuera del malestar sea urgente y constante, mientras que alcanzar la felicidad plena sea un objetivo secundario que da ventajas notables pero no críticas.

---

## Intervención del Jugador

El jugador puede mejorar el ánimo de forma **directa e indirecta**:

### Directa
- **Asignar días de descanso:** el jugador puede marcar un colono como "en descanso" durante uno o varios días. El colono descansa, socializa y se recupera. Tiene un coste de productividad a corto plazo.
- **Reasignar a tarea preferida:** si el colono tiene una afinidad clara, asignarle ese trabajo produce un bonus inmediato.

### Indirecta (mejora de condiciones)
- Mejorar el aislamiento de los edificios de vivienda (frío en invierno).
- Asegurar el suministro de comida y agua antes de que se convierta en crisis.
- Construir infraestructura social (hogueras, plazas) que permita que ocurran eventos de ánimo positivo.
- Plantar vegetación en zonas habitadas (efecto de entorno acumulativo).

El jugador **no puede hablar directamente** con un colono ni microgestionar su psicología — la intervención siempre es estructural o de asignación.

---

## Eventos Sociales

Los colonos pueden organizar **eventos colectivos espontáneos**, pero requieren infraestructura para que ocurran:

| Evento | Infraestructura necesaria | Efecto |
|---|---|---|
| **Fogata nocturna** | Hoguera o fogón comunal + espacio libre | Bonus de ánimo para todos los participantes (temporal) |
| **Fiesta de cosecha** | Almacén con excedente + plaza o espacio abierto | Bonus alto de ánimo + refuerza vínculos familiares |
| **Velatorio del árbol** | Zona boscosa + árbol plantado en memoria | Procesa el duelo; convierte penalización de muerte en bonus temporal |
| **Reunión al amanecer** | Cualquier espacio con vista al horizonte (sin requisito especial) | Raro; pequeño bonus de ánimo + puede dar nombre especial al lugar |

Sin la infraestructura necesaria, el evento simplemente no ocurre — los colonos no improvisan. Esto crea un incentivo para que el jugador construya espacios comunales más allá de los puramente funcionales.

---

## Deterioro de Decoraciones

Los elementos decorativos autónomos **no son permanentes por igual**:

| Material | Deterioro |
|---|---|
| **Orgánico** (flores, madera sin tratar, palos, hojas) | Se deteriora lentamente con el tiempo y el clima. Desaparece en 1–3 estaciones si nadie lo mantiene |
| **Arcilla / cerámica** | Deterioro muy lento. Puede sobrevivir varios años antes de desmoronarse |
| **Piedra / metal** | Permanente. Solo desaparece si el jugador lo elimina |

Este sistema crea un entorno "vivo" que necesita ser renovado: una zona muy decorada en primavera puede verse descuidada en invierno si los colonos no tienen tiempo libre para mantenerla. Las decoraciones de piedra y metal son raras pero forman el esqueleto duradero del espacio habitado.

---

## Colono Angustiado: Sin Abandono

Un colono en estado **Angustiado** no abandona la colonia. En cambio, se vuelve progresivamente **disfuncional**:

1. **Abandona tareas** a mitad: va a buscar comida aunque no sea su turno, se queda parado.
2. **Reduce la moral del entorno:** los colonos cercanos reciben un leve debuff de ánimo por contagio.
3. **Ignora asignaciones:** el sistema de tareas le sigue asignando trabajo pero su tasa de cumplimiento cae.
4. **En casos extremos:** se queda en casa, no sale, y solo consume recursos sin producir.

Si la situación no se resuelve, el colono puede enfermar (sistema de salud) y morir. La colonia no pierde al colono por abandono, pero una crisis de ánimo no gestionada tiene consecuencias en cadena.

---