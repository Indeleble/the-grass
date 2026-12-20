<!--
PROTOTIPO — NO PARA PRODUCCIÓN
Pregunta: con trucos de tiempo, ¿se disfruta el día de un colono a 1x y avanzan estaciones y generaciones a velocidad alta?
Fecha: 2026-11-24
-->

# Prototipo: duración del día y del año (D18)

Fechas: 2026-11-23 (construcción) y 2026-11-24 (debrief) · Ruta: Godot C# (`prototypes/duracion-del-dia/`) · Tiempo invertido: una sesión de construcción (aprox. 1 h) más la partida del usuario, que no se midió.

## Hipótesis y supuesto arriesgado

**Restricción fijada por el usuario antes de construir:** a velocidad 1 se tiene que poder apreciar el día de un colono (salir de casa, trabajar, comer, ocio, volver a casa), aunque las acciones se acorten o no transcurran de forma realista. Para hacerlo compatible con velocidades altas, se acepta cualquier truco.

**Hipótesis:** con un día de unos minutos a 1x y trucos de tiempo (noche acelerada, trabajo acelerado, pocos días por estación, edad desacoplada, velocidades altas), a 1x se disfruta la rutina de los colonos y a velocidad alta avanzan las estaciones y las generaciones en un tiempo asumible, sin que ningún truco parezca absurdo.

**Lo sabríamos si:**
- a 1x el jugador sigue a un colono durante un día entero y le resulta agradable, no lento;
- a velocidad máxima una estación pasa en un tiempo que deja planificar;
- el tiempo real por generación le parece asumible.

**Supuesto más arriesgado:** que un día largo a 1x y estaciones cortas en días convivan sin romper la credibilidad.

## Qué se construyó (y qué se cortó)

**Construido:**
- Valle en greybox visto desde arriba: 4 casas, comedor, campo, taller, charca, plaza y un árbol que crece.
- 7 adultos y una niña de 4 años, cada uno con un horario de 24 h y un pequeño desfase personal: dormir, salir de casa, trabajar, comer, trabajar, ocio (charca, plaza, sombra o visita), cenar, volver a casa.
- El trabajo cambia con la estación: siembra, riego, cosecha y taller. El campo y el suelo cambian de color con la estación y hay ciclo de luz.
- Controles en vivo:
  - duración del día a 1x;
  - días por estación;
  - velocidades de pausa, 1x, 3x, 10x, 25x y 50x;
  - casillas de noche acelerada, trabajo acelerado y edad desacoplada.
- Cifras en vivo: el reparto del día y el tiempo real de una estación, un año, de niño a adulto, de árbol maduro y de una vida de 55 años.
- Diario del día del colono seleccionado.

**Cortado:** simulación real de agua, suelo y necesidades, construcción, menús, guardado, arte, sonido y arquitectura.

**Mecánica de los trucos:** la duración del día a 1x es fija y los trucos solo reparten ese tiempo. Cada media hora del día tiene un peso: 1 por defecto, 0,06 de noche (22–6 h) con la noche acelerada y 0,3 en los tramos de trabajo con el trabajo acelerado.

## Observaciones (respuestas del debrief, literales)

1. **Hipótesis:** "Bien. Quiero noche acelerada, trabajo algo reducido, días de 4min y estaciones de 15 dias". Ante la repregunta: "Confirmo" (CONFIRMADA), y la edad "Acoplada".
2. **Mejor momento:** "Cuando vi a los colonos ir a trabajar".
3. **Peor momento:** "No se". Ante la repregunta: "Está bien por ahora".
4. **Inesperado:** "No, todo bien".
5. **Veredicto:** "Proceed". Motivo, propuesto y aceptado: la hipótesis queda confirmada; el día a 1x se disfruta y la combinación elegida funciona.

## Veredicto: PROCEED

## Qué se aprende para el diseño

Valores orientativos para la especificación de `partida/tiempo`. Llegan a `data/` a través de esa especificación, nunca copiados de aquí.

**Combinación elegida por el usuario**

| Parámetro | Valor orientativo |
|---|---|
| Duración del día a 1x | 4 min (240 s reales) |
| Días por estación | 15 (año de 60 días) |
| Noche acelerada | Sí. En el prototipo, la noche (22–6 h) se lleva unos 7 s de los 240 |
| Trabajo | "Algo reducido": a medio camino entre sin reducir (unos 117 s de trabajo por día) y el 30 % del prototipo (unos 53 s). [PREGUNTA] cuánto exactamente |
| Edad y crecimiento | Acoplados al calendario: un año de vida por año de calendario |

**Cifras que se derivan** (con la noche acelerada; el reparto exacto depende del trabajo reducido)

| Escala | 1x | 10x | 50x |
|---|---|---|---|
| Día | 4 min | 24 s | 4,8 s |
| Estación (15 días) | 1 h | 6 min | 1 min 12 s |
| Año (60 días) | 4 h | 24 min | 4,8 min |
| Niño a adulto (16 años) | 64 h | 6,4 h | 1,3 h |
| Árbol maduro (20 años) | 80 h | 8 h | 1,6 h |
| Vida de 55 años | 220 h | 22 h | 4,4 h |

**Reglas y criterios que salen del prototipo**
- El tiempo del día no corre igual en todas sus horas: los tramos poco interesantes (la noche, parte del trabajo) pasan más rápido, y la duración total del día a 1x se conserva.
- La rutina se lee a 1x; las velocidades altas sirven para avanzar estaciones y años. Hacen falta velocidades del orden de 50x para que las generaciones (pilar 5) y la sucesión ecológica en años (pilar 1) se vean en una partida.
- El trabajo del campo marca la estación: lo que hacen los colonos cambia con ella.

**Consecuencias para otros documentos**
- **`agua/hidrologia`:** `dias_por_estacion` (provisional en 90) pasa a 15. Sus valores por día están calibrados para estaciones de 90 días, así que hay que recalibrarlos. Los totales por estación se mantienen si cada valor por día se multiplica por unos 6. Se hace con `/propagate-design-change` o `/quick-design` cuando `partida/tiempo` esté especificada.
- **`colonos/ciclo-de-vida` y ecología:** con la edad acoplada, una generación cuesta unas 64 h reales a 1x y 1,3 h a 50x, y un bosque maduro, más. Hay que tenerlo en cuenta al fijar los ritmos de envejecimiento, nacimientos y sucesión.
- **Cocina y nutrición:** con días de 4 min, el caducado de 1–3 días y la dieta de los últimos 7 días (borrador `cooking.md`) siguen teniendo sentido en días de calendario.

**Preguntas para `/design-system partida/tiempo`**
- [PREGUNTA] Cuánto se reduce el trabajo: su peso relativo en el día.
- [PREGUNTA] Qué velocidades ofrece el juego (el prototipo usó 1x, 3x, 10x, 25x y 50x) y si la más alta basta para que las generaciones se vean.
- [PREGUNTA] Si el paso de la simulación del agua coincide con el día de juego o lleva su propio paso (afecta a hidrología y al spike R-04).
- [PREGUNTA] El prototipo no midió lo que puede durar una partida en horas reales; hará falta para fijar el alcance de las generaciones.

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Especificación: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada); ADR-0002. Historias de `production/stories/bucle-y-hash/` salvo que se diga otra cosa.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| T1 | Duración del día a 1x: 4 min en el prototipo; 600 s por decisión del usuario del 2026-11-30 (tras `vida-de-un-colono`) | `partida/tiempo/especificacion.md:83` (regla 6, `duracion_dia_real_s`); `data/game/time/presentation.jsonc` (`day_real_s`) | bucle-y-hash | 014, 015 | A |
| T2 | 15 días por estación, año de 60 | `partida/tiempo/especificacion.md:57` (regla 2); `data/game/time/time.jsonc` (`days_per_season`) | bucle-y-hash | 002, 003 | A |
| T3 | Noche acelerada y trabajo «algo reducido»: el día a 1x se reparte en franjas con peso; solo a 1x. La `[PREGUNTA]` de cuánto se reduce el trabajo la cierran los pesos propuestos de la regla 6 | `partida/tiempo/especificacion.md:82-87` (regla 6, F1); `data/game/time/day_bands.jsonc` | bucle-y-hash | 014, 015 | A |
| T4 | Velocidades: el prototipo probó 1x–50x; quedan pausa, 0,1x, 0,25x, 1x, 5x y 50x | `partida/tiempo/especificacion.md:88` (regla 7); `presentation.jsonc` (`speeds`) | bucle-y-hash | 014, 015 | A |
| T5 | Edad y crecimiento acoplados al calendario (un año de vida por año de calendario) | `partida/tiempo/especificacion.md:81` (regla 5); `colonos/ciclo-de-vida` | ciclo-de-vida | 006 | A |
| T6 | Hidrología pasa de 90 a 15 días por estación sin cambiar los totales por estación (tasas lentas × `factor_calendario`) | `partida/tiempo/especificacion.md:73-79` (reglas 3-4, invariante); `agua/hidrologia/especificacion.md` | bucle-y-hash; hidrologia | bucle-y-hash 003; hidrología 037 (CA-28, Lista) | A |
| T7 | `[PREGUNTA]` del paso del agua frente al día de juego: el agua es un proceso por paso de la fase 2 | ADR-0002 (fases); ADR-0001, nota del 2026-11-30 | bucle-y-hash; hidrologia | bucle-y-hash 007; hidrología 015 | A |
| T8 | `[PREGUNTA]` duración de una partida en horas reales y objetivo de coste de la velocidad máxima: el usuario la aplazó hasta medir rendimiento | `partida/tiempo/especificacion.md:538` (pregunta abierta 3) | bucle-y-hash | ninguna: se responde con un spike de rendimiento, no con una historia | D (motivo: no es una decisión del prototipo, que no la midió; sigue abierta como pregunta 3 de la especificación) |
