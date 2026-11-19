# /review-all-gdds — comprobaciones

## Fase 2: Consistencia entre especificaciones

### 2a. Dependencias bidireccionales
Si A dice que depende de B, B debe listar a A como dependiente, y al revés. Lo que solo esté en un lado es un aviso: una de las dos tiene la sección desactualizada.

### 2b. Reglas contradictorias
Busca la misma situación definida de dos formas distintas:
- **Suelos y techos:** A fija un mínimo y B permite saltárselo.
- **Recursos compartidos:** dos especificaciones definen cómo se acumula o se gasta el mismo recurso (agua, humedad, materiales, energía, mano de obra).
- **Estados:** el mismo evento (un edificio inundado, un ciudadano sin trabajo) descrito de forma distinta.
- **Tiempo:** A avanza por tick, B supone que lo mismo avanza por día o por evento; o dos sistemas suponen órdenes distintos dentro del mismo tick. Un orden ambiguo rompe el determinismo.
- **Escritura de estado:** dos sistemas escriben el mismo estado. Solo uno es dueño; los demás envían comandos.
```
🔴 Regla contradictoria
agua/canales: "El caudal de un canal nunca supera su capacidad de sección"
agricultura/riego: "El riego por inundación desborda el canal para anegar la parcela"
→ ¿Cuál manda?
```

### 2c. Referencias rotas
Empieza por la tabla de Referencias cruzadas de cada especificación: el destino existe y el elemento citado sigue ahí, con el mismo nombre y comportamiento. Si no hay tabla, o tiene texto de relleno, dilo y revisa además el texto.
- Referencia a una regla, fórmula o valor que **no existe**: **bloqueo**.
- Existe pero se diseñó de otra forma: **aviso**, o **bloqueo** si cambia una regla de la que depende la especificación que cita.
- El destino aún no tiene especificación pero está en el mapa de sistemas: **aviso**. Si tampoco está en el mapa: **bloqueo**.

### 2d. Dueño de cada parámetro
Un parámetro de `data/` lo define una sola especificación. Busca nombres iguales o equivalentes en las secciones de Parámetros. Dos dueños es un aviso: producirá un bug de doble aplicación o un conflicto de diseño. Señala también los parámetros que la especificación da como `data/` pero que ya existen en `data/` con otro valor o con otra unidad.

### 2e. Rangos de fórmulas compatibles
Si la salida de A es la entrada de B, el rango de salida de A debe caber en el rango de entrada que espera B. Ejemplos en The Grass: caudal → riego, humedad del suelo → rendimiento del cultivo, producción → consumo de los ciudadanos. Un desajuste es un aviso (puede ser intencionado; decide el usuario).

### 2f. Criterios de aceptación incompatibles
Criterios de distintos `pruebas.md` que no pueden cumplirse a la vez.

### 2g. Glosario
Un mismo concepto con nombres distintos en dos especificaciones, o un término del glosario usado con otro significado.

## Fase 3: Diseño en conjunto

### 3a. Bucles de progresión que compiten
Un juego necesita un bucle principal que el jugador sienta como "lo importante", con los demás alimentándolo. Señala sistemas que se declaran "el núcleo" o que dan la misma recompensa principal con la misma profundidad.

### 3b. Presupuesto de atención
Cuenta los sistemas que exigen decisiones activas a la vez en un momento típico de partida (activo = el jugador decide a menudo; pasivo = funciona solo y el jugador ve el resultado). Por encima de 4 activos a la vez, es un riesgo de sobrecarga: propón cuáles podrían ser pasivos o automatizables. Un city builder admite mucha profundidad, pero no toda a la vez.

### 3c. Estrategias dominantes
Monopolios de recursos, poder sin riesgo, opciones mejores en todo y caminos obviamente óptimos (un edificio o cultivo que siempre compensa).

### 3d. Economía en conjunto
Para cada recurso de todas las especificaciones (materiales, alimentos, agua, energía, dinero, mano de obra, fertilidad del suelo), lista sus fuentes y sumideros.
| Condición | Riesgo |
|---|---|
| Fuente infinita sin sumidero | acumulación sin fin; el final se vuelve trivial |
| Sumidero sin fuente | el sistema se queda sin recurso |
| Fuente mucho mayor que el sumidero | el recurso deja de importar |
| Sumidero mucho mayor que la fuente | escasez constante |
| Realimentación positiva sin freno | bola de nieve |
| Sin recuperación | caer atrás acelera la caída; estados sin salida |
También el agua y el suelo como recursos: ¿hay forma de agotarlos o degradarlos sin vuelta atrás? ¿Es intencionado?

### 3e. Curvas de crecimiento compatibles
Lo que escala con el tamaño de la ciudad o con el tiempo (población, demanda, costes, distancias, mantenimiento): qué escala, cómo y cuándo. Señala curvas que se separan sin control.

### 3f. Pilares
Cada sistema sirve al menos a un pilar. Señala los que no sirven a ninguno ("alcance que crece por diseño") y los que hacen lo que un antipilar prohíbe (bloqueo).

### 3g. Fantasía del jugador coherente
¿Las fantasías de los sistemas describen la misma identidad del jugador (planificador, alcalde, ingeniero del agua…) vista desde ángulos distintos, o identidades incompatibles?

### 3h. Descripción del juego
¿Hay algo de la descripción del usuario que ningún sistema cubre? ¿Algún sistema contradice la descripción?

## Fase 4: Escenarios entre sistemas
Elige los 3-5 momentos de juego más importantes en los que actúan varios sistemas a la vez, sobre todo cadenas de 3 o más. Ejemplos en The Grass:
- El jugador cierra una compuerta → cambia el caudal aguas abajo con retardo → baja la humedad del suelo → bajan los rendimientos → falta comida → los ciudadanos reaccionan.
- El jugador terraforma junto a un río → se invalida el terreno del chunk → se recalculan el flujo y el scatter → un edificio queda sin cimiento o inundado.
- Un mod de datos añade un cultivo → registro de contenido → economía y suelo lo usan.

Para cada escenario:
1. **Disparador.**
2. **Orden de activación:** qué sistemas actúan y en qué orden (y si ese orden está definido y es determinista).
3. **Flujo de datos:** ¿la salida de cada paso es una entrada válida para el siguiente?
4. **Experiencia:** qué ve y oye el jugador en cada paso.
5. **Fallos:** dos sistemas que escriben el mismo estado; realimentación sin tope; un sistema que supone un estado que otro ya cambió; mensajes contradictorios; picos que se suman; recompensas dobles; comportamiento sin definir (ninguna especificación cubre el estado combinado).

Gravedad: **BLOQUEO** (comportamiento sin definir, transición rota o mensajes contradictorios), **AVISO** (picos que se suman, realimentación sin tope o recompensas dobles) e **INFO** (ambigüedad menor de orden).
Cada hallazgo cita el escenario, los sistemas, el paso y el tipo de fallo.
