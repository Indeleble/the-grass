---
titulo: Registro de requisitos técnicos (TR)
sistema: arquitectura
estado: borrador
fecha: 2026-11-25
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
---

# Registro de requisitos técnicos (TR)

Requisitos técnicos sacados de la descripción del juego y de las especificaciones. Cada fila enlaza a la sección de la que sale. **Los IDs son permanentes**: un requisito que deja de existir pasa a `obsoleto` o a `sustituido por TR-…`, y nunca se borra ni se renumera.

Cobertura: la calcula `/architecture-review` buscando cada TR-ID en la sección `## Requisitos que cubre` de los ADRs. Este registro no tiene columna de ADRs.

**Estado de la lista:** borrador. Las especificaciones de los sistemas núcleo no están aprobadas, así que cada fila puede cambiar. Lo leído: la descripción del juego, la sección «Pendiente de arquitectura» de hidrología, partida/tiempo, generación, terraformación, caminos y herramientas de trazado. La cámara está aprobada y no aporta requisitos nuevos. Pendiente de leer: el resto de especificaciones (aún en borrador o sin escribir).

| TR-ID | Requisito | Origen (enlace a la sección) | Dominio | Estado |
|---|---|---|---|---|
| TR-tiempo-001 | Paso fijo de simulación (`paso_mundo_s`, divisor de 86.400 y de 1.800); mismo resultado a cualquier velocidad | [partida/tiempo, Pendiente de arquitectura](../10-sistemas/partida/tiempo/especificacion.md#pendiente-de-arquitectura-→-adr) | Tiempo | activo |
| TR-tiempo-002 | Tiempo con aritmética exacta (enteros o racionales), sin coma flotante acumulada; el desbordamiento de 64 bits lo fija el ADR | [partida/tiempo, Pendiente](../10-sistemas/partida/tiempo/especificacion.md#pendiente-de-arquitectura-→-adr) | Tiempo | activo |
| TR-tiempo-003 | Registro de órdenes sellado por paso y cola de órdenes en pausa, con número de secuencia (ver TR-trazado-006) | [partida/tiempo, Pendiente](../10-sistemas/partida/tiempo/especificacion.md#pendiente-de-arquitectura-→-adr) | Tiempo / comandos | activo |
| TR-tiempo-004 | Paso diario pesado no partible: presupuesto, hilo propio con estado doble u otra opción | [partida/tiempo, Pendiente](../10-sistemas/partida/tiempo/especificacion.md#pendiente-de-arquitectura-→-adr) | Tiempo | [PREGUNTA] |
| TR-tiempo-005 | Tasas de varios días naturales en un paso diario (solución exacta o subpasos), compartidas con hidrología | [partida/tiempo](../10-sistemas/partida/tiempo/especificacion.md#pendiente-de-arquitectura-→-adr), [hidrología](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Tiempo | [PREGUNTA] |
| TR-tiempo-006 | Quién ejecuta los pasos y la pausa (simulación o presentación); el lote de pasos se corta en un aviso crítico | [partida/tiempo, Pendiente](../10-sistemas/partida/tiempo/especificacion.md#pendiente-de-arquitectura-→-adr) | Tiempo | activo |
| TR-tiempo-007 | Velocidades 1x, 5x y 50x y su relación con el paso (la descripción D18 las lista así) | [descripción §5 Tiempo](../00-vision/descripcion-del-juego.md) | Tiempo | activo (verificado: `partida/tiempo`, parámetro `velocidades` = 1 · 5 · 50) |
| TR-agua-001 | Agua simulada en todo el mapa; método, orden fijo y nivel de detalle (red 1D global + 2D local, o rejilla única) | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | [PREGUNTA] |
| TR-agua-002 | Resolución del agua frente a la del terreno, con área de celda para las conversiones | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | activo |
| TR-agua-003 | Agua en CPU o GPU, con referencia en CPU para tests y soak | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | [PREGUNTA] |
| TR-agua-004 | Activación dispersa por zonas, coherente con lo que leen otros sistemas | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | activo |
| TR-agua-005 | Publicación del estado: instantánea, orden de fases y cadencia de lo que lee caminos (bandas con histéresis) | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | activo |
| TR-agua-006 | Contrato con la vista: resolución, versión por trozo, interpolación entre pasos | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua / render | activo |
| TR-agua-007 | Determinismo del agua: suma en orden estable, cantidades discretas, flujo aleatorio propio | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | activo |
| TR-agua-008 | Guardado del estado del agua (días sin lámina, nivel de crecida) | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua / guardado | activo |
| TR-agua-009 | Presupuesto de coste por tick del agua, la humedad y el acuífero | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua | activo |
| TR-agua-010 | Asentamiento y nivel de crecida inicial dentro de los 60 s de generación | [hidrología, Pendiente](../10-sistemas/agua/hidrologia/especificacion.md#pendiente-de-arquitectura-→-adr) | Agua / generación | activo |
| TR-mapa-001 | Rejilla compartida agua/terreno; resolución vertical; **tamaño de mapa de 4 a 8 km**, con doble precisión por encima de unos 8 km | [generación, Pendiente](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr), [descripción §5](../00-vision/descripcion-del-juego.md) | Terreno | activo |
| TR-mapa-002 | Generación ≤ 60 s medidos por fases en un equipo de referencia, para 4 km; **para 8 km no hay requisito** | [generación, Pendiente](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr) | Generación | [PREGUNTA] (8 km) |
| TR-mapa-003 | Determinismo: ruido en C# puro, hash de semilla con normalización Unicode, subsemillas por fase, independiente del orden de generación | [generación, Pendiente](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr) | Generación | activo |
| TR-mapa-004 | Generación en segundo plano con progreso y cancelación | [generación, Pendiente](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr) | Generación | activo |
| TR-mapa-005 | Guardado del mapa: semilla más ediciones (compartido con terraformación) | [generación, Pendiente](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr) | Guardado | activo |
| TR-mapa-006 | Mods de datos para sustratos y rasgos del valle | [generación, Pendiente](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr) | Mods | [PREGUNTA] |
| TR-render-001 | Terreno: Terrain3D o sistema propio; LOD por trozos sin costuras con la inclinación de F7; instanciado de plantas; LOD del valle entero hasta `distancia_max_m` sin saltos, con planos de recorte y niebla | [generación, Pendiente (R-06)](../10-sistemas/mundo/generacion-del-mapa/especificacion.md#pendiente-de-arquitectura-→-adr), [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Render | [PREGUNTA] |
| TR-render-002 | El estado de la colonia y del ecosistema se ve en el mundo; la presentación lee la simulación y nunca la modifica | [descripción §5 Procedural y legible](../00-vision/descripcion-del-juego.md), [pilares](../00-vision/pilares.md) | Render / arquitectura | activo |
| TR-terra-001 | Coste de enviar al render cada tramo terminado (datos, malla, colisión); agrupar ediciones por zona y fotograma; tope de ediciones por fotograma | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Terreno / render | activo |
| TR-terra-002 | Entidades (muros, paredes de roca, escalones abiertos, acopios, marcas) con guardado e invalidación | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Terreno / guardado | activo |
| TR-terra-003 | Unidades de volumen que hagan exacto el balance de tierra | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Terreno | activo |
| TR-terra-004 | Clave canónica de los comandos de un mismo paso | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Comandos | activo |
| TR-terra-005 | Rango y precisión de la altura (la roca no tiene fondo) | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Terreno | activo |
| TR-terra-006 | Invalidación de plantas, colisión y rutas al cambiar un tramo | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Terreno | activo |
| TR-terra-007 | Frontera con `agua/obras-hidraulicas` para canales más finos que la celda | [terraformación, Pendiente](../10-sistemas/mundo/terraformacion/especificacion.md#pendiente-de-arquitectura-→-adr) | Terreno / agua | [PREGUNTA] |
| TR-cam-001 | Rutas con cientos de colonos: algoritmo, vecindad, coste por sentido, campo a través | [caminos, Pendiente](../10-sistemas/logistica/caminos/especificacion.md#pendiente-de-arquitectura-→-adr) | Rutas | activo |
| TR-cam-002 | Invalidación de rutas: replanificar ya o en la siguiente planificación | [caminos, Pendiente](../10-sistemas/logistica/caminos/especificacion.md#pendiente-de-arquitectura-→-adr) | Rutas | activo |
| TR-cam-003 | Contrato «no hay ruta»: componentes conexas y caché negativa | [caminos, Pendiente](../10-sistemas/logistica/caminos/especificacion.md#pendiente-de-arquitectura-→-adr) | Rutas | activo |
| TR-cam-004 | Malla del camino: actualización localizada, uniones y LOD (R-06) | [caminos, Pendiente](../10-sistemas/logistica/caminos/especificacion.md#pendiente-de-arquitectura-→-adr) | Render | [PREGUNTA] |
| TR-cam-005 | Dos superficies bajo un tablero y el cruce de vado y pasarela | [caminos, Pendiente](../10-sistemas/logistica/caminos/especificacion.md#pendiente-de-arquitectura-→-adr) | Rutas | activo |
| TR-cam-006 | Prioridad entre reservas de existencias cuando varias obras piden lo mismo | [caminos, Pendiente](../10-sistemas/logistica/caminos/especificacion.md#pendiente-de-arquitectura-→-adr) | Economía | [PREGUNTA] |
| TR-colonos-001 | Hasta unos cientos de colonos, cada uno simulado como individuo, con viabilidad técnica a decidir por ADR | [descripción §colonos, Escala (D2)](../00-vision/descripcion-del-juego.md) | Rendimiento | activo |
| TR-mods-001 | Mods de datos, de recursos y de código; carga y versionado a través de `TheGrass.ModApi` | [descripción, Transversal técnico](../00-vision/descripcion-del-juego.md) | Mods | activo |
| TR-mods-002 | Los mods de código solo referencian `TheGrass.ModApi`, nunca Godot ni lo interno de `Simulation`; los mods envían comandos, no escriben estado | [CLAUDE.md, Datos y mods](../../CLAUDE.md) | Mods | activo |
| TR-datos-001 | Todo valor de balance y definición de contenido vive en `data/`, con esquema validado al arrancar e IDs de texto estables | [descripción, Transversal técnico (D17)](../00-vision/descripcion-del-juego.md), [CLAUDE.md](../../CLAUDE.md) | Datos | activo |
| TR-guardado-001 | Guardado: semilla más ediciones, mods con sus versiones y hash de `data/`; y los valores deseados de la cámara en la parte de presentación del guardado | [descripción, Transversal técnico](../00-vision/descripcion-del-juego.md), [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Guardado | activo |
| TR-determinismo-001 | Mundo determinista por semilla; RNG con semilla inyectada, sin `DateTime` ni `Random` globales | [CLAUDE.md, Arquitectura](../../CLAUDE.md), [descripción, Transversal técnico](../00-vision/descripcion-del-juego.md) | Determinismo | activo |
| TR-trazado-001 | Geometría del fantasma: servicio síncrono y determinista con el mismo cálculo que la simulación; coste medido en el peor plano | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Trazado | activo |
| TR-trazado-002 | Confirmación atómica: el comando lleva la huella de lo que vio el jugador y la simulación lo rechaza si ya no coincide | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Comandos | activo |
| TR-trazado-003 | Uniones robustas: partición sin solape con cota e identificador estable, en doble precisión, con batería de tests propia | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Geometría | activo |
| TR-trazado-004 | Posiciones de la presentación a la simulación en doble precisión y en una sola dirección | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Geometría | activo |
| TR-trazado-005 | Historial de pasos en la presentación; cancelar un plano confirmado es un comando que la simulación puede rechazar | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Comandos | activo |
| TR-trazado-006 | Cola única de comandos con número de secuencia (unifica con TR-tiempo-003) | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Comandos | activo |
| TR-trazado-007 | Presupuesto de render de la vista previa (malla dinámica o proyección sobre el terreno) | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr) | Render | activo |
| TR-trazado-008 | Lógica de presentación probable sin Godot: estado de la herramienta de trazado, historial, imán, modelo de vista; y, unificado aquí, la lógica de cámara, selección y asignación de acciones (absorbe lo que la cámara pedía como TR propio) | [herramientas de trazado, Pendiente](../10-sistemas/interfaz/herramientas-de-trazado/especificacion.md#pendiente-de-arquitectura-→-adr), [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Presentación | [PREGUNTA] (dónde vive el proyecto de tests: lo decide el usuario) |
| TR-camara-001 | Picking y proyección: se consultan por píxel con la cámara efectiva del fotograma; el picking va contra la rejilla de alturas, no contra la física | [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Presentación | activo |
| TR-camara-002 | Entrada: gestos con tiempo inyectado, contexto modal y captura del gesto hasta soltar | [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Presentación | activo |
| TR-camara-003 | Asignación de acciones en `data/`, validada al arrancar; persistencia propia de las asignaciones (Godot 4.7 no guarda el `InputMap`) | [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Datos / presentación | activo |
| TR-camara-004 | Lo seguido se interpola entre ticks de la simulación, para que no vaya a tirones | [cámara y controles, Pendiente](../10-sistemas/interfaz/camara-y-controles/especificacion.md#pendiente-de-arquitectura-→-adr) | Render / simulación | activo |
| TR-luz-001 | La luz es función de la hora de mundo, nunca de la velocidad; el filtro de primer orden corre en tiempo real y se congela en pausa | [ciclo de luz](../10-sistemas/interfaz/ciclo-de-luz/especificacion.md) | Presentación | activo |
| TR-luz-002 | El sol tiene tope de velocidad angular, con un salto permitido solo de noche | [ciclo de luz](../10-sistemas/interfaz/ciclo-de-luz/especificacion.md) | Presentación | activo |
| TR-luz-003 | Presupuesto de coste de las sombras con luz móvil; sin él no hay ADR de render | [ciclo de luz, Preguntas abiertas 8](../10-sistemas/interfaz/ciclo-de-luz/especificacion.md) | Render | [PREGUNTA] |

## Preguntas abiertas
1. [PREGUNTA] Tiempo de generación para mapas de 8 km (TR-mapa-002): el objetivo de 60 s es para 4 km.
2. ~~Velocidades~~ (TR-tiempo-007). Cerrada el 2026-11-25: `partida/tiempo` define `velocidades` = 1 · 5 · 50, igual que la descripción (D18).
3. [PREGUNTA] Dónde vive la lógica de presentación probable sin Godot (TR-trazado-008).
4. [PREGUNTA] Los TR marcados arriba como [PREGUNTA] (agua, tiempo, render, caminos, mods de datos del valle).
5. [PREGUNTA] Presupuesto de coste de las sombras con luz móvil (TR-luz-003; ciclo de luz, pregunta 8).
