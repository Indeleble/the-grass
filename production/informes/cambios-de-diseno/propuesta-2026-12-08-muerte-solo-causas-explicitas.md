---
titulo: Propuesta — sin muerte por azar antes de los 30 años, solo causas explícitas
sistema: colonos
estado: aplicada
fecha: 2026-12-08
relacionados:
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/20-arquitectura/glosario-de-identificadores.md
---

# Propuesta de cambio de diseño: muerte solo por causas explícitas antes de los 30

**Aplicada el 2026-12-08** (aprobada por el usuario); ver «Aplicación», al final. Los apartados a a h se conservan como se propusieron; donde difieran, mandan las decisiones de «Preguntas abiertas».

**Decidido por el usuario (2026-12-08):** no hay riesgo base de muerte por debajo de los 30 años. Toda muerte por debajo de esa edad viene de una causa explícita y visible. La tabla `mortality_by_age` solo actúa desde los 30.

## a. Cambio en F2 y F3

Parámetro nuevo en `data/settlers/lifecycle/lifecycle.jsonc`:

| Variable | Tipo | Rango | Unidad | Valor | Descripción |
|---|---|---|---|---|---|
| `mortality_free_until_age_years` | real | 0 a la edad del último punto de `mortality_by_age` | años | 30 | Por debajo de esta edad no hay sorteo de muerte. 0 lo desactiva |

**F2 nueva:**

- `edad < mortality_free_until_age_years`: `riesgo_anual = 0`.
- En otro caso: `riesgo_anual = tabla_riesgo(edad) × factor_salud × factor_condiciones + riesgo_extra_anual` (como hoy).

**F3 no cambia:** con riesgo 0, `p_muerte` = 0.

- **Corte en seco.** A los 29,99 años el riesgo es 0 y a los 30,0 es el de la tabla (0,003). No hay rampa desde 0. Si un dato o un mod pone el umbral entre dos puntos, se usa la interpolación normal de la tabla en esa edad.
- **Los puntos de la tabla por debajo del umbral se conservan** (0, 1, 5 y 14 años). El umbral es un dato que se puede bajar (calibración o mod), y así la tabla sigue completa sin redefinirla. El esquema sigue exigiendo que empiece en 0. Contra: son valores que con el umbral 30 no hacen nada; se dice en un comentario del `.jsonc`.
- **Vida finita:** no cambia. El umbral no puede pasar de la edad del último punto.
- **Carencia ×3:** por debajo de 30 multiplica 0. Un joven con carencia no tiene riesgo extra; solo muere si cumple las horas letales de necesidades.
- [PREGUNTA: aplicada la recomendada — `riesgo_extra_anual` tampoco actúa por debajo del umbral.] Si sumara, un joven moriría con la causa genérica, justo lo que se quiere evitar. Cuando exista `colonos/salud`, una enfermedad o un accidente de un joven emite su propio `morir(colono, causa)` (cambia el requisito 17). Alternativa: que cada riesgo extra traiga su causa y se sortee aparte.

### Efecto en la calibración (F8)

Salud 50, sorteos diarios, valores base. Cálculo propio fuera del motor; con el código lo mide la historia 026.

| | Hoy | Con el umbral 30 |
|---|---|---|
| Vivos a los 14 / 30 años | 93 % / 89 % | 100 % / 100 % |
| Vivos a los 45 / 55 años | 82 % / 70 % | 92 % / 78 % |
| Vivos a los 65 / 75 / 85 años | 43 % / 12 % / 0,7 % | 49 % / 14 % / 0,8 % |
| Edad media al morir | 57,4 | 63,1 |
| Edad media al morir con carencia permanente (×3) | 40,5 | 53,2 |

Más gente llega a la maestría y a tener hijos: la población crece más deprisa. Lo vigila el soak (D2). **No se propone retocar la tabla** antes de medirlo.

## b. La causa `risk`

[PREGUNTA: aplicada la recomendada — renombrar `risk` a `natural_causes`, conservando el código 1.]

- `risk` no explica nada al jugador. `old_age` mentiría: un colono de 30 es adulto y la vejez empieza a los 56.
- Ahora es barato: no hay guardados publicados y el estado guarda el código, no el texto.
- Alternativa: conservar el ID y cambiar solo el texto.

**Texto para el jugador** (ADR-0027: claves en `data/locale/<lang>/`, nada en el código; la forma de la clave se fija en la historia):

| ID de causa | `en` | `es` |
|---|---|---|
| `natural_causes` | Natural causes | Causas naturales |
| `water_deprivation` | Thirst | Sed |
| `food_deprivation` | Hunger | Hambre |
| `heat_deprivation` | Cold | Frío |

El aviso `settler_died` y la ficha del difunto reciben la causa como parámetro, junto al nombre y la edad (ya previsto: historias 022 y 023). `heat_deprivation` es falta de calor: el texto dice «Frío».

[PREGUNTA: aplicada la recomendada — no añadir «con carencia» a la ficha.] Un colono de 30 o más con hambre que muere en el sorteo se mostrará como «Causas naturales», aunque la carencia triplicara su riesgo.

## c. Causas explícitas en las especificaciones aprobadas

| Causa | Dónde está | Estado en el MVP |
|---|---|---|
| Sed | necesidades, regla 19: más de 72 h Agotado | Especificada, sin implementar |
| Hambre | ídem: más de 192 h | Especificada, sin implementar |
| Frío | ídem: más de 72 h | Especificada, sin implementar |
| Causas de mods | ciclo de vida, regla 8; CA-62 | Historia 011, Lista |
| Enfermedad y accidente | ciclo de vida, regla 8 y requisito 17 | **`colonos/salud` no tiene especificación** (solo README) |

**Faltan** (sin especificar): enfermedad, accidente de obra, de mina o de recolección, ahogamiento por crecida, parto. El descanso no es letal. En obras, riego y transporte se menciona que un colono «muere», pero ninguno define por qué.

**Consecuencias de balance:**

- En el MVP un joven solo puede morir de sed, hambre o frío. En una colonia bien abastecida **no muere nadie de menos de 30**, tampoco los recién nacidos.
- La colonia de 12 sin fuente de comida sigue muriendo hacia el día 41: la privación es determinista.
- **Hasta que se implemente necesidades, en el juego no podrá morir nadie de menos de 30**, salvo por un mod.

## d. Quién emite cada causa

| Causa | Emisor | Historia o épica |
|---|---|---|
| `natural_causes` | ciclo de vida (`LifecycleDailyProcess`) | 010 (Hecha); la cambia la historia nueva N2 |
| `water_deprivation`, `food_deprivation`, `heat_deprivation` | necesidades | **Ninguno hoy.** No hay épica de necesidades (N4) |
| De un mod | el mod, por `ModApi` | 011 |
| Enfermedad, accidente | `colonos/salud` u otro sistema | Falta la especificación |

## e. Criterios de prueba

**Nuevos** (CA-95 en adelante):

| ID | Criterio |
|---|---|
| CA-95 | GIVEN el umbral 30, Salud efectiva 1 y una carencia WHEN se calcula el riesgo anual a los 0, 14 y 29,99 años THEN vale exactamente 0; a los 30,0 vale `0,003 × 1,49 × 3` |
| CA-96 | GIVEN un colono de 20 años y `riesgo_extra_anual` 100 WHEN corre el paso diario THEN no se emite `morir` |
| CA-97 | GIVEN el umbral 0 WHEN se calcula el riesgo a los 0 y 3 años THEN vale 0,030 y 0,007; con el umbral 20, a los 20 vale la interpolación entre los puntos de 14 y 30 (0,002375) |
| CA-98 | GIVEN un umbral negativo o mayor que la edad del último punto WHEN se cargan los datos THEN se rechazan con un error que nombra el parámetro |
| CA-99 | GIVEN un colono de 20 años que supera las horas letales de agua, comida o calor WHEN se aplica la muerte THEN muere con la causa de esa necesidad (se cierra con la épica de necesidades) |
| CA-100 | GIVEN una colonia abastecida, semilla fija, 100 años WHEN termina THEN ninguna muerte tiene menos de 30 años (soak) |

**Cambian:**

| ID | Cambio |
|---|---|
| CA-01 | Los datos incluyen el parámetro nuevo |
| CA-07 | A los 0 y 3 años el riesgo es 0; el resto, igual |
| CA-11 | La causa pasa a `natural_causes` |
| CA-51 | 100 % a los 14 y 30; 90–94 % a los 45; 46–52 % a los 65; < 2 % a los 85; edad media al morir 62–64,5 |
| CA-52 | La rebaja por el declive de Salud se vuelve a medir; con carencia permanente, 51–55 años |
| CA-55 | El umbral de hijos y la población se vuelven a medir |
| CA-56 | «O antes, por riesgo con la carencia ×3» vale solo desde los 30 |
| CA-59 | Añade el caso de CA-98 |

CA-08, CA-09, CA-10 y CA-13 no cambian: usan 30 años o más. Los tests de código que fuercen una muerte con un colono joven habrá que ajustarlos.

## f. Archivos afectados

- **Especificación de ciclo de vida:** reglas 10 y 11, F2, F8, casos 13 y 20, requisito 17, tabla y validación de parámetros, requisitos de interfaz (texto de la causa).
- **`pruebas.md`:** apartado e.
- **Glosario:** `mortality_free_until_age_years` y `natural_causes` en lugar de `risk`.
- **Datos:** `data/settlers/lifecycle/lifecycle.jsonc` y `lifecycle.schema.json`. `schema_version` **no sube** (decisión anterior del usuario: no hay archivos publicados).
- **Código:** `DeathRisk.cs`, `LifecycleDefinition.cs`, `src/Content/LifecycleBinding.cs`, `DieCommand.cs` y `LifecycleDailyProcess.cs`. Con los datos son 7 archivos: se parte en N1 y N2.
- **Historias:** 001, 003, 008, 009 y 010 están Hechas y no se reabren (las cambian N1 y N2). 011, 022, 023 y 026 se actualizan antes de ejecutarse.
- **ADR:** ninguno.
- **Descripción del juego (§6, «muerte probabilística»):** sigue siendo cierta desde los 30. No se propone tocarla.

## g. Revisión de balance (pendiente)

`.claude/rules/data.md` exige la revisión del **systems-designer** (o economy-designer) antes de cambiar un valor de balance. **No se ha hecho.** Debe mirar el umbral, el corte en seco (de 0 a 0,003 por año), la subida de la esperanza de vida, el crecimiento de la población y si la tabla desde los 30 necesita retoque.

## h. Propagación e historias

**Orden:**

1. El usuario responde las tres `[PREGUNTA]`.
2. Revisión del systems-designer (apartado g).
3. `/propagate-design-change` en la sesión principal, modo admin: especificación → `pruebas.md` → dependientes (necesidades: nota de que es la única causa de muerte joven del MVP; atributos: sin cambio de reglas) → glosario → índices.
4. `/create-stories` para N1 a N3; actualizar 011, 022, 023 y 026.
5. Implementación; el soak de 026 cuando exista SimCli.

**Historias propuestas (sin crear):**

| | Historia | Depende de |
|---|---|---|
| N1 | Umbral de edad sin riesgo: datos, esquema, definición, validación y `DeathRisk` | propagación |
| N2 | Causa `natural_causes` en el comando y en el sorteo | propagación |
| N3 | Textos de las causas en `en` y `es` | N2, 023 |
| N4 | Épica de necesidades, con la muerte por privación (CA-99) | `/create-epics` |
| N5 | Especificación de `colonos/salud` (enfermedad y accidentes) | `/design-system`, cuando toque |

## Preguntas abiertas

Decididas por el usuario el 2026-12-08 (todas, la recomendada):

1. Decidido (2026-12-08): `riesgo_extra_anual` tampoco actúa por debajo del umbral (apartado a); cada enfermedad o accidente emitirá su propia causa cuando exista `colonos/salud`.
2. Decidido (2026-12-08): la causa `risk` se renombra a `natural_causes`, conservando el código 1 (apartado b).
3. Decidido (2026-12-08): la ficha de una muerte por sorteo muestra solo «Causas naturales», sin «con carencia», por ahora (apartado b).

**Revisión del systems-designer (apartado g), hecha el 2026-12-08:** APPROVE WITH CHANGES, en `production/informes/cambios-de-diseno/revision-systems-designer-2026-12-08-muerte.md` (cifras calculadas a mano; las confirma el soak de la historia 026). Decididas por el usuario (2026-12-08, todas la recomendada):

- P1: se acepta la esperanza de vida de unos 63 años; el soak la confirma.
- P2: se mide antes de decidir la distancia entre vivir bien y con carencia; `deprivation_risk_factor` sigue en 3.
- P3: sin rampa; corte en seco a los 30.
- P4: cuando exista `colonos/salud`, cada enfermedad o accidente se sortea aparte con su propia causa a cualquier edad y desaparece `riesgo_extra_anual`. **Cambia la decisión 1 de arriba** para el futuro: en el MVP `riesgo_extra_anual` vale 0, así que no cambia nada ahora; el parámetro se retira cuando se especifique `colonos/salud` (N5).

**Cambios pedidos por la revisión (se incorporan a la propagación):** CA-52 con rango de 0,3 a 1,5 años; CA-55 con suelo de 30 hijos; CA-100 con el arranque de CA-55 (12 fundadores, semilla 7) y la comprobación de causas; CA-96 con su caso complementario a los 30 años; CA-95 con el valor 0,01341; CA-99 en la lista de pendientes y el caso de un mod con un colono joven (CA-62); reescribir los casos 13 y 20 y F8; comentario en el `.jsonc` sobre los puntos de la tabla bajo el umbral; la historia 026 mide la distancia de edad media al morir entre colonia abastecida y con carencia permanente y no se cierra sin la épica de necesidades (N4).

## Aplicación (2026-12-08)

- Ciclo de vida: `especificacion.md` y `pruebas.md` (CA-95 a CA-100 y los cambios pedidos por la revisión).
- Necesidades: nota en la regla 19 y pregunta abierta 26. Atributos: sin cambio (no cita el riesgo de muerte de jóvenes).
- Glosario: `mortality_free_until_age_years` y `natural_causes`.
- Historias nuevas: ciclo-de-vida 027 (N1), 028 (N2) y 029 (N3). Actualizadas: 011, 022, 023 y 026.
- Épica, índice de épicas y estado al día. Deuda: TD-249, TD-250 y TD-251.
- Manifiesto de control: sin cambio (no recoge nada de la mortalidad).
- **Sin hacer:** datos y código (027 a 029). **Pendientes sin crear:** N4, la épica de necesidades (`/create-epics`), y N5, la especificación de `colonos/salud` (`/design-system`), que además retira `riesgo_extra_anual`.
