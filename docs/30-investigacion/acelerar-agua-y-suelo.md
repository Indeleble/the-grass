---
titulo: Acelerar el agua de las tormentas y el repaso del suelo
sistema: investigacion
estado: borrador
fecha: 2027-01-02
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/plan-de-medida-tanda-1.md
  - docs/30-investigacion/spike-agua-fotogramas-optimizacion.md
  - docs/30-investigacion/spike-agua-cfl-local-acequias.md
  - docs/30-investigacion/spike-agua-gpu-multirresolucion.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
---
# Acelerar el agua de las tormentas y el repaso del suelo

Solo lectura: no se ha ejecutado nada. Las medidas de partida son las del spike del sellado, en la rama `sesion/r1379-spike-sellado`, aún sin integrar. Etiquetas: **[medido]** en un spike del proyecto, **[código]** leído hoy, **[cálculo]** cuenta hecha aquí, **[suposición]** sin comprobar.

## Respuesta corta
- **La tormenta tiene que costar la mitad.** Hoy son 199 ms de gráfica por paso **[medido]**. Para 240 pasos en 40 s, con 10 ms por fotograma a 60 fps, caben 100 **[cálculo]**.
- **Hay un buen candidato sin cambiar la física.** El agua del juego no usa la versión rápida de los prototipos: recorre los 4 millones de casillas dos veces por subpaso, aunque estén secas **[código]**. Arreglarlo podría dejarla en 120–140 ms **[suposición]**. Solo, no llega a 40 s.
- **Para llegar hace falta algo más:** pasos de agua más finos solo donde hay agua honda, o menos agua corriendo.
- **El barrido del suelo cabe de sobra:** unos 0,02 ms por paso **[cálculo]**. Lo difícil son el guardado y una regla aprobada que hoy lo prohíbe.
- **Las tormentas pequeñas solo ayudan si el suelo se las bebe.** Con 3 mm corriendo por todo el valle todavía son 125 s **[medido]**.

## Por qué tarda
1. **Muchos subpasos:** unos 170 por paso con 3 mm y 194 con 16 **[cálculo, subpasos por fotograma × fotogramas]**. Los fija el agua más honda del mapa. En el valle de prueba bastaban unas pocas pozas **[medido]**; en el del juego no se ha mirado.
2. **Cada subpaso cuesta 1,0 ms,** casi igual con 3 mm que con 16. El prototipo daba unos 0,6 **[cálculo]**. La comparación no es limpia: tenía otro valle, sin acequias y sin el ajuste que calma el agua.
3. **El código del juego** (`GpuWaterCore.Run`, `water_step.glsl`) lanza una tarea por casilla del mapa en cada pasada, en filas largas, y cada una calcula a qué trozo pertenece **[código]**. En una crecida del prototipo, lanzar todo en dos pasadas costaba 9,1 ms; lanzar solo lo mojado, 4,2; y además en una pasada, 3,1 **[medido]**. En una tormenta con todo mojado, lo primero no ahorra.
4. **Los parones de unos 420 ms** suman cerca de 58 de los 144 s **[cálculo]**. Salen también sin agua **[medido]**: no se arreglan en el solver.

## Agua: opciones, de más a menos prometedoras
Las ganancias son sobre 199 ms y no se suman sin más.

| | Qué | Ganancia estimada | Riesgo | Probado | Suposición | Cómo se mide |
|---|---|---|---|---|---|---|
| A1 | Trabajar por trozos de 16 × 16 (el trozo seco sale enseguida) y juntar las dos pasadas en una | −30 a −40 % (120–140 ms); más en tormentas parciales y a diario | Medio: mismo resultado, pero rehace el núcleo, con acequias | En la crecida del prototipo, −26 % al juntar pasadas | La ganancia en tormenta y con acequias | Mismo hash; ms por paso con 3 y 16 mm y con el río solo |
| A2 | Pasos finos solo en las caras con agua honda, y solo en tormenta | −39 a −42 % (unos 115 ms; con A1, 70–80) | Alto: cambia el resultado, retiene agua al bajar la crecida y hay que hacerlo también en la versión de CPU | −42 % con todo el mapa y −39 % con el 25 %; la crecida normal no cambia | Que funcione con las acequias y con el ajuste que calma el agua, que son posteriores | Fidelidad en la CPU antes que tiempo en la gráfica |
| A3 | Bajar a 30 fps en tormenta y dar 25 ms de agua por fotograma | 20 % menos de segundos | Bajo en código; se nota al mover la cámara | El reparto da el mismo resultado con 4 y 10 ms | Que el resto del juego quepa en 8 ms | Segundos y fotogramas con el valle dibujado |
| A4 | Guardar caudal y resto juntos (`pack`) | −7 % | Bajo | −6,7 % en tormenta, mismo hash | Que se mantenga sobre A1 | Junto con A1 |
| A5 | No mover láminas de menos de 0,5 mm (hoy 0,1) | Desconocida; sobre todo al final de la tormenta | Medio: deja más agua quieta | Nada | Todo | Trozos activos, ms e inundación frente a hoy |

**No lo repetiría** (ya medido): grupos de 8 × 8 con todo mojado, activar cada 16 subpasos, varios subpasos por lanzamiento (9–11 % más lento), memoria compartida, constantes fijas y quitar del cálculo el agua quieta. Calcular la tormenta a 8 m es unas 100 veces más barato, pero no cumplió la fidelidad y rompe la rejilla única de 2 m. El lanzamiento indirecto de Godot perdió agua.

**No propongo alargar el subpaso** (`cfl_surface_factor` de 0,7 a 0,8, −12 % **[cálculo]**): ese margen se bajó a propósito para que el agua no oscile.

**Dos avisos**
- El reparto entre fotogramas (hidrología 046b) no está programado, y su ficha deja la tormenta con el presupuesto normal, no con 10 ms. Con 4 ms, la tormenta de 16 mm iría a unos 200 s.
- El «0,65x» de ADR-0001 D14 cuenta 6 pasos por segundo como velocidad normal; el plan actual cuenta 2,4. No se pueden comparar tal cual.

## Tormentas pequeñas al principio
- **El ahorro llega cuando no corre agua.** Si el suelo desnudo admite 10 mm, una tormenta de 10 o menos no deja lámina, salvo donde el suelo ya esté lleno, y costaría como un día normal **[suposición]**.
- **Con los valores de hoy no pasa:** la mayor de un año normal es de 20 mm en primavera e invierno, 12 en verano y 26 en otoño **[cálculo, clima F2]**.
- **Hacerlas pequeñas quita lluvia.** Caben como mucho 7 tormentas por estación de 15 días. Con 10 mm de tope son 70 mm por estación si todas son iguales, y 46 con la variación actual; hoy el otoño tiene 120 **[cálculo]**.
- **Es un cambio de diseño:** `mundo/clima` está aprobado y dice que el año 1 siempre es normal. Esto no acelera las tormentas grandes de años posteriores.

## Suelo: el barrido continuo (ya decidido por el usuario)
- **Cómo:** 15.625 trozos entre 1.440 pasos al día. Con 11 trozos por paso, en orden fijo, el mapa se completa en 1.421 pasos. El trozo sale del número de paso: ni reloj ni azar.
- **Coste:** unos 33 ms en un hilo para todo el mapa **[medido]**; por paso, 0,023 ms y unos 11 KB de subida **[cálculo]**. Ir por trozos sueltos puede costar algo más que por filas **[suposición]**.
- **Ojo:** los 5,6 ms no incluyen gastar la materia orgánica, que el banco hace fuera del cronómetro **[código]**, ni el segundo dato de agua por casilla. Hay que medirlo todo junto.

| | Riesgo | Propuesta |
|---|---|---|
| S1 | **ADR-0002 (D5, D6) prohíbe repartir un cierre diario entre pasos** | Cambiarlo por su vía, con permiso del usuario, antes de programar |
| S2 | Al cargar, recalcular todo daría valores de hoy a trozos que aún tenían los de ayer | Que cada trozo actualice su materia orgánica y su retención en el mismo turno, o guardar lo calculado (16 MB) |
| S3 | Si baja lo que cabe en el suelo, sobra agua | El exceso pasa a la lámina en ese turno; balance 0 |
| S4 | Una obra no puede esperar un día | Lo editado se recalcula al momento, como hoy, aparte del barrido |

**Para apurar más:** redondear los valores a 0,1 mm (hoy 0,025) para subir menos trozos, y tablas enteras en vez de decimales. Las dos son **[suposición]** y, con 0,02 ms, quizá no hagan falta.

## Plan del spike (umbrales fijados antes de medir)
Carpeta propuesta: `prototypes/spike-acelerar-agua-y-suelo/`. Valle del juego, semilla 1, 4 km, en reposo, tres pasadas intercaladas. Al terminar lleva su sección `## Destino`.

| Orden | Qué se mide | Umbral | Si no cumple |
|---|---|---|---|
| E0 | Control: 16 mm en 3 h. Y qué casillas fijan los subpasos | 199 ms ± 10 % y hash `3b4f12c0bdcc21a2` | No se sigue |
| E1 | A1, y después A1 con A4; también con 200 acequias | Hash idéntico en todo; **≤ 140 ms por paso**; el río solo no empeora | Cada parte se queda solo si gana ≥ 5 % |
| E2 | Tormenta con el 5, 25 y 100 % del valle desnudo, sobre E1 | 25 %: **≤ 40 s**; 100 %: se anota | Se pasa a E3 |
| E3 | A2 en la versión de CPU, a 1 km: tormentas de 1 y 3 h y crecida con su bajada | Pico ≤ 5 %, extensión coincidente ≥ 0,9 y volumen final ± 5 % frente a hoy; balance 0 | Se descarta A2 sin llevarla a la gráfica |
| E4 | A2 en la gráfica, solo si E3 cumple | **≤ 100 ms por paso y ≤ 40 s** con 16 mm en todo el valle; ≤ 75 s con 26 | Decide el usuario: A3, menos agua o más espera |
| E5 | Barrido completo: materia orgánica, dos datos de agua y tope | **≤ 0,1 ms por paso en un hilo (p99)**; subida ≤ 0,1 ms; mismo hash con 1 y 8 hilos y al guardar y cargar a mitad del barrido; balance 0 | Menos trozos por paso y vuelta al mapa en más de un día |
| E6 | Tormentas de 5, 8 y 10 mm con infiltración y sellado, suelo seco y suelo lleno | Suelo seco: sin lámina y **≤ 10 % más que un día sin lluvia** | Se revisa la idea de tormentas pequeñas |

- **En todos los casos de tiempo:** fotograma mediano ≤ 16,9 ms y p95 ≤ 20, con el valle dibujado. Se anotan los segundos medidos y sin parones; **el umbral se juzga con los medidos**. Antes, una pasada vacía con Steam y LM Studio cerrados, para ver si desaparecen los parones.
- **E6 no se puede medir aún en la gráfica del juego,** que rechaza el trabajo del suelo (historias 039 bloqueadas). En el spike, la infiltración se calcula en la CPU y se sube solo el agua que sobra.
- **Después:** repetir P2, P3 y el sellado con las tormentas nuevas, como decidió el usuario.

## Preguntas abiertas
1. [PREGUNTA] ¿Se hace el spike en este orden? **Recomendado:** sí, primero lo que no cambia el agua (E0 a E2) y el barrido (E5), que no dependen entre sí.
2. [PREGUNTA] Si E1 no basta, ¿se acepta que el agua cambie un poco (A2)? **Recomendado:** decidirlo con los resultados de E3.
3. [PREGUNTA] ¿Puede bajar el juego a 30 fps durante una tormenta grande (A3)? **Recomendado:** dejarlo como último recurso.
4. [PREGUNTA] ¿Las tormentas pequeñas traen menos lluvia al año, o se permiten más tormentas por estación? Es diseño: sin recomendación hasta medir E6.
5. [PREGUNTA] ¿Se abre el cambio de ADR-0002 para permitir el barrido? **Recomendado:** sí, tras E5.

## Decisiones del usuario (2027-01-02)
- Primero las mejoras que dan el mismo resultado; si no llega, se vuelve a preguntar antes de que el agua cambie.
- No se baja a 30 fps en las tormentas: hay que buscar otra forma.
