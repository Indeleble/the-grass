---
titulo: Impacto del cambio de diseño, la comida se estropea y el nopal de dos caras
sistema: produccion
estado: borrador
fecha: 2026-12-30
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/paso-2-comida-que-se-estropea.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-nopal.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-numeros-del-primer-ano.md
  - production/epics/comida-y-nopal.md
---
# Impacto: la comida se estropea y el nopal de dos caras

Sesión `r1149-comida-nopal` (modo admin, con permiso del usuario del 2026-12-30). Origen: respuestas 7 y 8 de `preguntas-abiertas.md` y las decisiones anotadas en los dos documentos del paso 2. No se ha tocado `src/`, `tests/`, `data/`, la visión ni ningún ADR.

## Aplicado
Los «Antes» de las dos propuestas estaban en el texto actual. Cada especificación lleva una nota «Cambio admin 2026-12-30».

| Especificación | Cambio |
|---|---|
| `produccion/recursos-y-materiales` | Vida media y fracción diaria; dos alimentos nuevos; tabla de estados |
| `logistica/almacenamiento` | Despensa, condición «cubierto» (factor 3), parámetros |
| `colonos/necesidades` | Valor por kilo por alimento, orden de consumo, F2 |
| `construccion/edificios` | `pantry` como único almacén cubierto |
| `produccion/zonas` | `drying_yard` y zona `clearing` |
| `produccion/procesos-y-subproductos` | Secar fruta es de cocina |
| `produccion/recoleccion` | `prickly_pear_fruit`, desbroce, decisión 9 pasa a (b), 1.200, cuentas con pérdidas |
| `agricultura/cultivos` | 5 m, F10 con 1.590, plaga del nopal como excepción |
| `ecologia/vegetacion` | Dispersión por la fruta y regla 30 (plaga) |
| `mundo/generacion-del-mapa` | 1.200 en regla 8, V23 y parámetros |
| `partida/inicio-y-fin` | La comida inicial dura casi 30 días; 1.200 |

Las `pruebas.md` de esos subsistemas (menos edificios, zonas y procesos) se han puesto de acuerdo, con criterios nuevos `CA-DET`, `CA-GUA`, `CA-ALI`, `CA-DES` y `CA-NOP`.

Ajustes que las propuestas no traían: el rango de `comida_pts_por_kg` sube a 5–200 (la tuna seca vale 128) y la tabla de estados de recursos quita «fuera del MVP» en las cinco filas de «Caduca».

## Lo que cambia respecto a la propuesta de papel
- Las propuestas dicen «después del MVP» en general: se ha escrito así en cada sitio, porque el MVP es solo hierba.
- `clearing_hours_per_plant` no se crea: se reutiliza `horas_retirar_planta` (pregunta abierta).

## Sin efecto o sin cambio
- **ADR:** ninguno queda contradicho. ADR-0002 D5 y ADR-0003 D6 ya cubren el deterioro diario y su llegada como comando. No se propone sustituir ninguno.
- **Fichas `Lista`:** ninguna contradice el texto nuevo. Solo `necesidades` 017 habla de comida («comen donde está la comida») y sigue valiendo.
- **Historias cerradas:** generación 016 y 017, recursos 003 y 004 y necesidades 006 quedan como están; los datos y los tests siguen con 974 y sin deterioro hasta las filas pendientes. Vegetación 001, 036 y 037 están aplazadas.

## Pendiente en código y datos
En `production/epics/comida-y-nopal.md` (aplazada, filas CN1 a CN12), con un puntero en las épicas de recursos, necesidades, generación y vegetación.

## Para la sesión principal (propuestas, no aplicadas)
1. **Requisitos técnicos:** TR-recur-002 y TR-recur-003 siguen valiendo, pero el deterioro ya no es «fuera del MVP» para el diseño. Faltan requisitos para: la fracción `1 − 0,5^x` determinista y su redondeo, y el estado de la plaga en el guardado y el hash.
2. **Glosario de identificadores:** `half_life_days`, `storage_life_factor`, `prickly_pear_fruit`, `dried_prickly_pear`, `dry_prickly_pear`, `pantry`, `drying_yard`, `clearing`, `clear_plants`, `fruit_kg_per_far_seed`, `far_dispersal_radius_m`, `far_establishment_probability`, `pest_*`, `vegetation.far_dispersal`, `vegetation.prickly_pear_pest`.
3. **Mapa de sistemas:** `produccion/cocina` está en Vertical slice y ahora hace falta para que la fruta pase el invierno.
4. **`/indexar-docs`** si se quiere refrescar fechas.

## Preguntas abiertas
Todas con la recomendada aplicada y marcadas en su especificación.

| Dónde | Aplicado |
|---|---|
| recursos | En tránsito y en obra se estropea como al aire libre |
| recursos, zonas | Falta la especificación mínima de `produccion/cocina`; hasta entonces la tuna seca no tiene origen |
| almacenamiento | La huella de la despensa es un almacenamiento, `altura_pila_m` 1,5, sin preparación aparte |
| edificios | Función nueva `almacen`; reparto por componentes al escribir la historia |
| necesidades | «Antes lo que antes se estropea» vale dentro del almacenamiento elegido; una ración, un alimento |
| recoleccion | Desbroce como la recolección y la tala (dominio, categoría, 300 m²), con `horas_retirar_planta` |
| recoleccion | La decisión 9 (b) solo afecta a las semillas de la fruta, no a la dispersión cercana |
| vegetacion | Qué es un nopalar, cuándo se sortea, ritmo del contagio y de la muerte, umbral de germinación |
| generacion | V23 sin pérdidas; el puente con pérdidas se comprueba en el soak |
| cultivos | F10 toma las 1.590 del papel, sin conocer su `g_medio` |
| inicio y fin | `dias_comida_inicial` sigue en 30 |

**A mirar primero:** con la fruta que se estropea, el puente del primer año solo se cumple secando y con despensa pronto (hambre el día 130 en el mejor caso sin campo; el 72 sin despensa). Y secar depende de una especificación de cocina que no existe.
