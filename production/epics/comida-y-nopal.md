# Épica: La comida se estropea y el nopal de dos caras
> **Capa**: Funcionalidad · **Estado**: Aplazada · **Historias**: 0 (sin escribir)
> **Especificaciones**: `produccion/recursos-y-materiales`, `logistica/almacenamiento`, `colonos/necesidades`, `construccion/edificios`, `produccion/zonas`, `produccion/procesos-y-subproductos`, `produccion/recoleccion`, `agricultura/cultivos`, `ecologia/vegetacion`, `mundo/generacion-del-mapa`, `partida/inicio-y-fin` (cambio admin 2026-12-30)
> Creada el 2026-12-30 (sesión r1149-comida-nopal). Informe: `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`.

## Visión general
Lo que pide el cambio de diseño del 2026-12-30 en datos y código. Vale para cuando entren plantas y colonos: el MVP es solo hierba. Las cifras son de papel (`docs/30-investigacion/auditoria-de-diseno/paso-2-*.md`) y se ajustan al probarlas.

Sin historias todavía. `/create-stories` parte de estas filas. Varias tocan sistemas sin épica (almacenamiento, recolección, cultivos, cocina, edificios): se crean sus épicas o las filas pasan a ellas cuando lleguen.

## Pendiente
| Id | Pendiente | Fuente | Destino (quién lo recoge) | Disparador |
|---|---|---|---|---|
| CN1 | Vida media y deterioro diario por lote o montón, con residuo de la misma masa (fracción no entera: cuenta determinista y redondeo) | recursos, reglas 11 y 14 | recursos-y-materiales | Primera historia que dé existencias de comida a la partida |
| CN2 | IDs `prickly_pear_fruit` y `dried_prickly_pear` y `half_life_days` de los tres alimentos en `data/`, con textos en/es | recursos, regla 12 | recursos-y-materiales | Con CN1 |
| CN3 | Condiciones de guarda con factor, despensa `pantry` y volumen apilado de los alimentos | almacenamiento, reglas 2 y 11; edificios, regla 2 | almacenamiento y edificios (sin épica) | Épica de almacenamiento o de edificios |
| CN4 | Puntos de hambre por alimento, tope en equivalentes de grano y «antes lo de vida media más corta» | necesidades, reglas 14 y 27, F2 | necesidades | Con CN2 |
| CN5 | Especificación mínima de `produccion/cocina` (solo el secadero), subzona `drying_yard` y proceso `dry_prickly_pear` | zonas; procesos, regla 14 | cocina (sin especificación): `/design-system` | Antes de la primera historia de recolección de fruta |
| CN6 | Nopalera de arranque: `min_nopal_patch_plants_world` de 974 a 1.200, repetir la colocación en 100 semillas (V24) y CA-11o; cambia el hash (pide OK y línea base) | generación, regla 8 y V23 | generacion-del-mapa | Al retomar las plantas de arranque |
| CN7 | `recoger_frutos` da `prickly_pear_fruit` | recolección, regla 2 | recolección (sin épica) | Épica de recolección |
| CN8 | Desbroce: zona `clearing`, tipo `clear_plants` | recolección, reglas 2 a 4; zonas, regla 14 | recolección y zonas (sin épica) | Épica de recolección |
| CN9 | Dispersión por la fruta no cosechada y fruta caída como materia orgánica | vegetación, reglas 16 y 28 | vegetacion (aplazadas) | Al retomar las historias 036 y 037 |
| CN10 | Plaga del nopal: regla, datos, estado en el guardado y en el hash, y motas en las palas | vegetación, regla 30 | vegetacion (aplazadas) | Al retomar la vida de las plantas |
| CN11 | Nopal plantado a 5 m | cultivos, parámetros y F10 | cultivos (sin épica) | Épica de cultivos |
| CN12 | Rehacer con deterioro y secado los criterios de recolección (CA-30 a CA-33, CI-01 a CI-03), cultivos (F8, F10) e inicio y fin (CA-20); soak del puente y de la comida inicial | recolección, F4; `pruebas.md` | esta épica | Con CN1, CN5 y CN7 en la partida |

## Definición de hecho de la épica
- Cada fila, con historia cerrada o movida a la épica de su sistema.
