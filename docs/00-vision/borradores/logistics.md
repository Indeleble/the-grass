
> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - La escala 3 (mapa global, caravanas entre regiones, ferrocarril entre regiones) es una ampliación futura (D1). Dentro del mapa local sí hay caravanas y ferrocarril de vapor.
> - El comercio queda fuera de alcance por ahora (descripción §9).

## Concepto Central

La logística es el **sistema circulatorio de la colonia**. Una colonia que produce bien pero transporta mal es como un cuerpo con arterias obstruidas: los recursos se acumulan donde se producen y faltan donde se necesitan.

En el early game, mover cosas es sencillo pero lento — un colono carga lo que puede y anda. En el mid-late game, la logística se convierte en un sistema que hay que diseñar activamente: qué rutas hay, qué animales o vehículos circulan, qué prioridades tienen y cómo conectar los puestos avanzados del mapa global.

El jugador no mueve recursos manualmente. Diseña la red y configura las prioridades; los colonos y animales la ejecutan.

---

## Tres Escalas de Logística

| Escala | Qué conecta | Medios típicos |
|---|---|---|
| **Intra-zona** | Subzonas dentro de una misma zona | Trabajadores que se mueven dentro de la zona |
| **Inter-zona (colonia)** | Zonas distintas dentro del mapa local | Transportistas, animales de carga, carros, caminos |
| **Inter-región (mapa global)** | Colonia principal ↔ puestos avanzados en hexágonos del mapa global | Caravanas de larga distancia |

Cada escala tiene su propio conjunto de herramientas y su propia complejidad de gestión.

---

## Escala 1: Intra-zona

Los trabajadores dentro de una zona se mueven solos entre subzonas para hacer su trabajo. Esto no requiere transportistas — es el comportamiento autónomo normal de los colonos.

El único cuello de botella intra-zona es la distancia física dentro de la zona: si una zona es muy grande y las subzonas están muy alejadas entre sí, los trabajadores pierden tiempo andando. El jugador optimiza esto con el diseño físico de la zona.

---

## Escala 2: Inter-zona (dentro del mapa local)

### Los Transportistas

Los transportistas son colonos con el **rol de transporte** asignado. Su trabajo es mover recursos entre el almacenamiento local de las zonas productoras y el almacenamiento global de la colonia, y viceversa.

**Atributos clave:**
- **Resistencia** — cuánto peso pueden cargar y durante cuánto tiempo
- **Velocidad** — qué tan rápido se mueven entre puntos

**Cómo funcionan:**
1. La zona productora acumula recursos en su almacenamiento local.
2. El transportista detecta que hay recursos disponibles y que algún almacén global o zona consumidora los necesita.
3. Recoge la carga máxima que puede llevar (limitada por Resistencia y peso del material).
4. Se desplaza al destino y deposita.
5. Repite.

Sin transportistas suficientes, los recursos se quedan en los almacenes locales de cada zona y no llegan al resto de la colonia — uno de los cuellos de botella más comunes.

**Cuántos transportistas necesita la colonia:**
No hay un número fijo — depende del volumen de producción, las distancias entre zonas y la velocidad de los colonos. El panel global de zonas muestra indicadores de "cola de transporte" (recursos esperando ser movidos) que el jugador usa para detectar si faltan transportistas.

**Prioridades de transporte:**
El jugador puede configurar prioridades desde el panel de transporte:
- Qué materiales tienen prioridad de movimiento (primero alimentos, luego materiales de construcción...).
- Qué zonas tienen prioridad de abastecimiento.
- Umbrales mínimos de stock en cada almacén antes de que el transportista se active.

---

### Modos de Transporte (progresión)

#### Modo 1: Transporte manual

El colono carga el material directamente sobre su cuerpo.

| Característica | Valor |
|---|---|
| Capacidad | Limitada por Resistencia y peso del material |
| Velocidad | La del colono caminando |
| Infraestructura necesaria | Ninguna |
| Disponible desde | Inicio del juego |

El transporte manual es el único disponible en el early game. Funciona, pero crea cuellos de botella evidentes: un tronco por viaje, muchos viajes, colonos agotados.

#### Modo 2: Animal de carga

Un animal de carga (burro, mulo, buey) guiado por un colono multiplica la capacidad de transporte.

| Animal | Capacidad de carga | Velocidad | Requisito |
|---|---|---|---|
| **Burro / Mulo** | ×3–4 respecto al colono | Similar al colono | Domesticación básica + arreos |
| **Buey** | ×5–6 (carga pesada) | Más lento que el colono | Domesticación + yugo |
| **Caballo** | ×3 (pero mucho más rápido) | 2–3× la velocidad del colono | Domesticación avanzada + silla/arreos |

Los animales de carga necesitan:
- **Alimentación diaria** (forraje o pasto).
- **Descanso** entre jornadas largas.
- **Equipamiento** (arreos, alforjas, yugo) fabricado en el taller de cuero (ver `tools.md` — equipamiento animal).

Sin equipamiento adecuado, el animal puede cargar pero a menor capacidad.

#### Modo 3: Carro y carreta

Un carro tirado por uno o dos animales puede transportar volúmenes mucho mayores que las alforjas.

| Vehículo | Tracción | Capacidad | Velocidad | Requisito |
|---|---|---|---|---|
| **Carro de mano** | 1 colono | ×2 vs. manual | Lento (colono) | Carpintería básica |
| **Carreta de un animal** | 1 burro/caballo | ×8–10 vs. manual | Moderada | Carpintería + ruedas + arreos |
| **Carro de bueyes** | 2 bueyes | ×15–20 vs. manual | Lento, pero gran carga | Carpintería avanzada + yugo doble |

Los carros y carretas **requieren caminos practicables**. En terreno sin trabajar (erial, pendiente, barro), los vehículos de ruedas van muy lentos o quedan atascados.

#### Modo 4: Caravana organizada

Una caravana es un convoy de varios animales de carga o vehículos que viajan juntos bajo la supervisión de uno o más colonos.

- Escala el transporte sin requerir un colono por animal — un arriero puede gestionar varios animales a la vez.
- Eficiente para rutas fijas y repetidas (de la mina al almacén central, por ejemplo).
- El jugador configura la ruta, los puntos de recogida y entrega, y la frecuencia.
- Las caravanas salen automáticamente cuando hay carga suficiente o según un horario configurado.

#### Modo 5: Ferrocarril (tecnología avanzada)

El ferrocarril permite mover volúmenes industriales con mínima intervención humana.

- Requiere construir **vías** entre dos puntos (costoso en materiales y trabajo).
- Un tren puede mover decenas de veces más carga que una caravana, a mayor velocidad.
- Necesita una **locomotora de vapor** (motor de carbón) y vagones.
- Los trenes solo circulan entre estaciones — el jugador decide la red de estaciones y la frecuencia de los trenes.
- Alto coste ecológico (carbón) pero transforma la economía logística de la colonia avanzada.

---

## Infraestructura de Transporte

### Caminos

Los caminos reducen el tiempo de desplazamiento y permiten el uso eficiente de vehículos.

#### Tipos de camino

| Tipo | Formación | Bonus de velocidad | Vehículos | Mantenimiento |
|---|---|---|---|---|
| **Sendero** | Automático por uso frecuente | +10% | Solo peatones y animales sueltos | Ninguno |
| **Camino de tierra** | Construido (trabajo de colonos, sin materiales) | +25% | Carros y carretas (barro en lluvia) | Bajo |
| **Camino compactado** | Construido + grava o tierra apisonada | +40% | Todos los vehículos | Medio |
| **Camino pavimentado** | Construido + piedra o ladrillo | +60% | Todos. Sin penalización por lluvia | Alto |

Los senderos se forman solos (ver `world-generation.md`) — el jugador no tiene que construirlos, emergen del uso. Los demás tipos requieren trabajo activo.

#### Construcción de caminos

MUY IMPORTANTE

Es importante diseñar una herramienta de creacion de caminos avanzada, es una parte fundamental del juego.

El jugador traza la ruta con una herramienta de dibujo que funciona en **dos modos alternables**:
- **Modo libre:** el jugador dibuja la ruta a mano alzada. Produce caminos orgánicos que siguen el terreno de forma natural, como lo harían caminos reales.
- **Modo curva:** 

Los colonos construyen el camino progresivamente desde el origen al destino. El avance es visible en el mapa conforme se construye.

Los caminos en pendiente requieren más trabajo y en algunos casos terraplenado previo para que los vehículos puedan usarlos.

Características principales
1. Dibujo intuitivo: creación de caminos mediante puntos de control (clics), permitiendo tramos rectos, curvos y trazados libres.

2. Geometría inteligente: generación automática de curvas suaves, transiciones entre segmentos y conexiones limpias en intersecciones (T, X y cruces).

3. Adaptación al terreno: ajuste a la topografía, respetando pendientes máximas, desniveles y elevaciones. Debe gestionar cortes, rellenos y pequeños taludes cuando sea necesario.

4. Ancho configurable: diferentes anchuras y perfiles según el tipo de camino, desde senderos peatonales hasta carreteras principales.

5. Intersecciones automáticas: unión geométrica y visual de caminos, evitando solapamientos, huecos, discontinuidades y geometrías extrañas.

6. Realismo visual: variación natural de bordes, irregularidades superficiales, materiales, texturas y desgaste. Los caminos no deberían parecer bandas geométricas artificiales.

7. Integración ambiental: interacción con vegetación, rocas, agua y suelo. La vegetación debe desaparecer o adaptarse en la superficie ocupada, y los bordes deben integrarse progresivamente con el entorno.

8. Edición posterior: posibilidad de mover, añadir y eliminar puntos de control, modificar anchuras, dividir caminos y eliminar segmentos sin reconstruir todo el trazado.

9. Jerarquía y tipologías: distintos tipos de caminos con propiedades físicas y visuales propias (senderos de tierra, caminos compactados, grava, piedra, carreteras, etc.).

10. Rendimiento: generación eficiente de geometría, actualización localizada y gestión de grandes redes de caminos sin penalizar la simulación.

La primera implementacion seria un sendero que visualmente se adapte al terreno por el que transcurre.



## Escala 3: Inter-región (Mapa Global)

La logística entre el mapa local y los hexágonos del mapa global funciona de forma **semi-abstracta**: el jugador envía una caravana de suministros y esta "viaja" por el mapa global hasta su destino. No se simula el movimiento en detalle.

### Caravanas de larga distancia

- El jugador organiza una caravana desde el panel de logística: elige animales, carga y destino (puesto avanzado en el mapa global).
- La caravana parte y llega al destino tras un tiempo proporcional a la distancia y el modo de transporte.
- Durante el viaje pueden ocurrir **eventos** (análogos a los de las expediciones — ver `exploration.md`).
- Al llegar, descarga en el puesto avanzado y regresa con lo que haya producido allí.

### Rutas fijas

El jugador puede establecer **rutas comerciales fijas** entre la colonia y un puesto avanzado. Una ruta fija:
- Sale automáticamente con una frecuencia configurada (cada X días).
- Recoge y entrega materiales predefinidos.
- Se puede suspender o modificar en cualquier momento.

### Infraestructura en el mapa global (avanzado)

En fases avanzadas, el jugador puede construir infraestructura que mejora la logística inter-regional:
- **Caminos entre hexágonos:** reducen el tiempo de viaje de las caravanas.
- **Posadas en el mapa global:** permiten caravanas más largas sin pérdida de eficiencia.
- **Ferrocarril inter-regional:** si se construye vía entre el mapa local y un hexágono adyacente, el tren puede hacer el trayecto en una fracción del tiempo.

---

## Notas de Implementación Futura

- **Comercio con otros grupos:** Mecánica contemplada para fases avanzadas. No está en el scope inicial.


