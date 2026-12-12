# Informe de sesión: r7-rev-terraformacion (revisión, solo lectura)
Rama: sesion/r7-rev-terraformacion · Commits: 0 · Árbol limpio: sí

He revisado las 24 historias de terraformación, las historias 006 a 021 de render con sus épicas y las dependencias con caminos. Lo he contrastado con la especificación, `pruebas.md`, el registro TR y `src/`. No he escrito nada, ni he compilado ni ejecutado tests.

## Problemas generales (afectan a varias historias)
1. **Alta: varias historias de las que cuelga la épica están bloqueadas.**
   - La 010 de terraformación depende de recursos-013, que está **Bloqueada**. Detrás de ella quedan parados 011, 012, 013, 015, 016, 019, 020, 022 y 023.
   - La 013 depende de generacion-022 («barrido y tiempo»), también **Bloqueada**, y no es la dependencia correcta.
   - La 017 de terraformación y la 021 de render dependen de hidrología-002 y 015, que aún no están hechas: `src/Simulation/Water/` no existe.
   - Corrección: en la 010, inyectar una interfaz de «celda libre más cercana» con un doble de test (`Indexing/NearestSearch` ya existe), o desbloquear antes recursos-013. En la 013, depender de generacion-013 y 020.
2. **Alta: faltan los códecs de los comandos.** Las historias 007, 008, 010, 015, 019 y 020 crean comandos, pero ninguna lista un archivo de códec ni dónde se registra el comando. Caminos 010 sí lo hace (TD-402/408). Corrección: añadir el códec a cada una, contando el límite de 6 archivos.
3. **Media: datos de generación que no son públicos.** `Outcrop` y `StaticWaterMap` son `internal` en `MapGeneration`. Para usarlos, la 013 y la 018 tendrían que tocar archivos de generación, que no tienen reclamados. Corrección: una historia corta de generación que los exponga, o añadir esos archivos y su permiso.
4. **Baja: la épica no lista todos los ADR que citan sus historias.** Faltan ADR-0001, 0002, 0005, 0006, 0007 y 0009. Además, `pruebas.md` de las dos épicas está en **borrador**.

## Por historia — terraformación
- **001 (Alta).**
  - **Contradice una decisión tuya.** Pone `max_batter_angle_deg` en `terraforming.jsonc` con un «[PREGUNTA: aplicada la recomendada: no se añaden a substrates]». Pero el ángulo ya está en `data/world/substrates/substrates.jsonc`, por decisión tuya del 2026-12-10. Corrección: quitarlo de esta historia y leerlo del sustrato.
  - La lista de IDs obligatorios es incompleta: tiene 5 y la tabla de «Parámetros» tiene unos 18.
  - `horas_retirar_planta` tiene otro dueño (recolección): aquí solo se puede leer, porque `ParameterOwnership` exige un dueño por parámetro.
  - **Faltan archivos.** Registrar la tabla obliga a tocar `tools/SimCli/Program.cs`, `DataFolderTests` y `WorldTimeDataTests`. Con ellos son 5 archivos sin contar tests.
  - La dependencia de generacion-002 ya está **Hecha**.
- **002 (Media).** No cubre los criterios del trabajo de la roca: CA-67, CA-80, CA-81, CA-82, CA-83, CA-83b, CA-84, CA-84b y CA-85. La referencia de profundidad ya existe (`TerrainGrid` la lee de `InitialTerrain.ReferenceSurface`). Corrección: añadirlos aquí o crear una historia 002b.
- **003 y 005 (Baja).** Citan TR-terra-005 (rango de altura) como requisito de los taludes. La 003 debería añadir CA-79 (desnivel máximo de F4).
- **004 (Baja).** CA-28 está repetido en la 012, y CA-77 (orden por identificador en el mismo paso) no está en ninguna. Corrección: poner CA-77 en la 008.
- **006 (Media).** Crea la tabla de estados, incluido **Bloqueado**, pero ninguna historia implementa entrar en Bloqueado y volver a validar (CA-65a a 65j). Falta una historia «Bloqueado y revalidación».
- **007 (Media).** Le faltan:
  - CA-29e: la acequia bloquea la columna. El comando no existe hasta obras hidráulicas, así que necesita un doble.
  - CA-78: nodos compartidos entre caminos.
  - CA-87a y 87b: relleno o corte bajo una pasarela.
  - CA-93a: el agua visible no invalida.
- **008 (Media).**
  - Cuando un tramo termina, su altura cambia en el paso siguiente (fase 1 del paso k+1, CA-89); está sin historia.
  - `ValidationModeExecutor` tiene que registrarse como etapa de la fase 1 del bucle: es trabajo de la raíz de composición.
  - El límite de «10 000 celdas, medir» no es un criterio.
- **009 (Baja).** Falta CA-50b (tierra entre encargos del mismo camino).
- **010 (Alta).** El bloqueo del punto 1. Además le faltan CA-29f, CA-69a, 69b, 69c, CA-93b, 93f, 93g y CA-94d a 94j.
- **011 (Media).** Faltan CA-66, CA-70a y 70b, y CA-93j a 93n (acopio con agua).
- **012 (Media).** El último criterio es «un encargo de demolición, entero o por segmentos», y no cita CA-94a, 94b ni 94c. Le falta CA-72. Es la historia más grande, de tamaño L. Corrección: partir la demolición en una 012b.
- **013 (Alta).**
  - Su criterio dice que la superficie inicial «se guarda al empezar», pero en el código es derivada y nunca se guarda (`InitialTerrain.ReferenceSurface`). Corrección: reutilizar la de la rejilla.
  - Faltan CA-68, 68b, 86a y 86b.
  - La dependencia está mal (punto 1).
- **014 (Alta).** Aquí está el ciclo con caminos (ver la sección siguiente). Además le faltan CA-50d, 50g y CA-88a a 88d.
- **016 (Media).** Faltan CA-74, 75, 76a, 76b, 76c, CA-93e, 93i y CA-94h.
- **017 (Media).** Falta CA-90, el momento en que se pasa a Bajo agua. El proceso tiene que entrar en la lista de procesos de la fase 2: es trabajo de la raíz de composición.
- **018 (Media).** Faltan CA-71 y CA-93c, 93d y 93h. Cita TR-terra-011, que no encaja con la conexión con el agua.
- **020 (Baja).** No cita CA-95, que es exactamente su criterio.
- **021 (Media).** El criterio pide «plantas», pero sin vegetación no se puede comprobar; la 024 está bloqueada. Corrección: dejar las plantas fuera de alcance hasta la 024.
- **022 (Alta).**
  - Guarda la «referencia de roca», lo que contradice el código y su propia prohibición de guardar lo derivable. Debe guardar el volumen vivo de los afloramientos, no la referencia.
  - TR-terra-009 queda resuelto como «se recalcula».
- **023 (Baja).** Toca `tools/SimCli/Program.cs`, igual que la 001: no pueden hacerse a la vez.
- **024.** Bloqueada, correctamente.
- **Sin historia y fuera de alcance de la épica:**
  - CA-96: plataforma de una unión de caminos en ladera. **Caminos la necesita.**
  - CA-92c y CA-97: presentación y herramienta.

## Dependencias con caminos: sí hay un ciclo
- Caminos 010 dice: «el encargo de terraformación se aplica antes si existe un puerto; si no, el plano que lo necesite se rechaza». Con tu decisión del 2026-12-12, esa salida de rechazar desaparece: caminos 010 **tiene que depender de terraformación**.
- **Ninguna historia de terraformación define ese puerto**: el encargo creado por un camino, con su grupo, su superficie objetivo, las excepciones de solape y de apoyo del mismo camino o nodo, y la plataforma de unión. Lo más parecido está en la 014: CA-17e y «Prohibido borrar un camino pedido por el propio camino».
- Pero la 014 depende de caminos 011, que depende de caminos 010. El ciclo queda así: caminos 010 → terraformación 014 → caminos 011 → caminos 010.
- **Corrección: partir la 014.**
  - **014a «Encargos de un camino».** Terraformación define una interfaz de solo lectura de huellas y rasantes de caminos, con un doble de test, para no depender del código de `Roads`. Cubre el grupo de camino, CA-17e, CA-50a, 50c, 50e, 50f, CA-78 y CA-96. Depende de 007, 008 y 009.
  - **014b «Respetar caminos y borrar lo pisado».** Cubre CA-17c, 17d, CA-32, CA-87a, 87b, CA-88a a 88d, CA-50d y 50g. Depende de caminos 011, y de caminos 017 y 018 para la pasarela.
- Ajustes en caminos 010: depender de la 014a, quitar la salida «si no, se rechaza» y añadir CA-96. Los muros automáticos (CA-49b de caminos) necesitan la 012 de terraformación.
- [PREGUNTA] ¿Hace falta el balance con acopios (010 y 011) para que caminos 010 «funcione»?
  - Sin ellos, un camino con relleno neto solo se podría construir si su propio corte le da la tierra.
  - Recomendada: el primer hito llega hasta la 014a y deja 010–011 detrás. Un camino con relleno neto que no se cubra queda «esperando tierra» por la regla 4 de la especificación, no rechazado.

## Orden propuesto
1. T-001 (corregida) → T-002, T-003 y T-004 en paralelo.
2. T-005 y T-006 → T-007 → T-008 → T-009. En paralelo: T-021, sin plantas.
3. **T-014a → caminos 010** (con caminos 005 a 009 hechas) → caminos 011.
4. T-010 (con la interfaz inyectada) → T-011 → T-012 → (T-012b) → T-015 → T-016. Después T-019 y T-020. La historia nueva de Bloqueado y revalidación va después de la T-016.
5. T-013, cuando estén expuestos los datos de generación. T-017 y T-018, cuando estén hidrología-002 y 015.
6. T-014b, después de caminos 011 (y de caminos 017 y 018 para la pasarela).
7. T-022 → T-023. La T-024 sigue bloqueada por vegetación.

## Render 006–021
Las dependencias 001 a 005 de render ya están implementadas, y `BindingValidator`, `TerrainHeightSampler`, `UploadScheduler` y `FullSnapshot` existen en el código.
- **006 (Media).** Registra dos tablas nuevas de presentación. Eso obliga a tocar:
  - el conjunto de tablas de presentación de `ContentLoader.cs`;
  - `tools/SimCli/Program.cs`;
  - `DataFolderTests` y `WorldTimeDataTests`.

  Con ellos pasa de 6 archivos sin contar tests. Corrección: juntar las distribuciones de teclado en `controls.jsonc`, o partir la historia.
- **015 (Alta).** Tiene 6 archivos más los mismos registros, y además necesita un validador cruzado de colores contra los sustratos: pasa de 6. Corrección: partirla en 015a (cámara) y 015b (`terrain_view`).
- **016 (Media).** Compara la altura con la de la réplica, pero no depende de render 001 y 002. Su comprobación automática vive en `Presentation.Tests`, que no puede referenciar `Game`: hay que dejar escrito que es una búsqueda de texto sobre archivos.
- **011, 012 y 014 (Baja).** Las tres tocan `CameraRig.cs`: tienen que ir en serie.
- **019 (Media).** Duplica CA-46b con la 020.
- **020 (Baja).** «La niebla no resta legibilidad» no es comprobable. Corrección: captura revisada por el usuario con un criterio concreto, por ejemplo un contraste mínimo en el radio del pivote.
- **021 (Media).**
  - Escribe en `src/Simulation/Water/`, que es de la épica de hidrología y aún no existe.
  - No lista el registro del publicador en `PublisherRegistry` ni la columna en la publicación.

## Qué necesita la raíz de composición (para su ADR)
- Registrar las etapas del bucle: aplicar tramos en la fase 1 (T-008) y el proceso de Bajo agua en la fase 2 (T-017).
- Registrar los manejadores y códecs de comandos de terraformación.
- Registrar las secciones de guardado y de hash (T-022).
- Pasar a terraformación los datos de generación (afloramientos y mapa estático del agua).
- Implementar los puertos entre terraformación y caminos (interfaz de huellas y rasantes).
- Cargar las tablas de presentación en `Game` (controles, cámara, `terrain_view`).
- Montar la cadena del valle: generación → `TerrainGrid` → `TerrainPublisher` → réplica → `UploadScheduler` → `Terrain3DView`.
- Conectar `GodotInputAdapter` con `ActionResolver` y `CameraRig`, y la cámara de `Presentation` con `Camera3D`.
- Registrar el publicador de la cota del agua (`WaterCeilingPublisher`).

## Lo que no he revisado
- Los ADR completos: me he quedado en resúmenes, decisiones citadas y el registro TR.
- Las historias de caminos aparte de sus dependencias y de la 010 y la 011.
- Las historias de render 001 a 005, ya implementadas.
- Los criterios de `pruebas.md` de cámara, contrastados uno a uno.
- La especificación de caminos.
- Los cálculos numéricos de los criterios (116 h, 4,29 m…).

## Para la principal
- **Propagaciones:** corregir el criterio de guardado de la 013 y la 022 frente a TR-terra-009 (la referencia se recalcula). En caminos 010, quitar «si no, se rechaza».
- **Memoria:** que la terraformación va antes que caminos 010 obliga a partir la 014 (014a como puerto, 014b después de caminos 011).
- **Pendiente:**
  - Historias nuevas: Bloqueado y revalidación (CA-65), 012b (demolición), 014a y 014b, y exponer los datos de generación.
  - Repartir los criterios que faltan según las listas de arriba.
  - [PREGUNTA] el alcance mínimo de terraformación para el primer hito de caminos 010.