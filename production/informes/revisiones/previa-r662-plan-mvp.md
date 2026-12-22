---
titulo: Revisión previa de sesion/r662-plan-mvp (plan del MVP)
sistema: transversal
estado: borrador
fecha: 2026-12-22
relacionados:
  - production/informes/plan-mvp-2026-12-22.md
  - production/epics/pasarelas.md
---

# Previa de `main...sesion/r662-plan-mvp`

Diff: un documento nuevo (`production/informes/plan-mvp-2026-12-22.md`, 86 líneas). Revisor de solo lectura (r666), sin dotnet (no hay código). Comparado con el código y las fichas de `main` en `c3a47878`.

## Afirmaciones de peso comprobadas (correctas)
- **Obra al instante:** `ValidationModeExecutor` montado en `SessionTerraforming.cs:158`; los caminos usan la misma validación (`SessionTerraforming.cs:80`, `RoadWorkOrders`).
- **Zanja y presa en la simulación, sin herramienta:** `ToolKind.cs:7,18` solo tiene `Terrain`/`Excavate`; la épica de herramientas lo dice (`herramientas-de-trazado.md:191`). Terraformación 018 y 021 `Lista`, épica `Congelada`. Obras hidráulicas, regla de la línea 24 (presas = terraformación) y tabla de la línea 44 (≥ 2 m).
- **Agua del suelo sin montar:** `AbsentCellMoisture` (`AbsentPorts.cs:94`); nadie construye `Infiltration`, `SoilWater`, `Aquifer`, `LateralMoisture` ni `OpenWaterEvaporation` fuera de `Water/` (solo `HydrologyBinding` lee sus parámetros). Hidrología 032a-039c `Lista`; 044 `Hecha`.
- **Caudal estacional:** `hydrology.jsonc:7-10` (0,3 / 0,03 / 0,1 / 0,15 m³/s), `RiverInflow` montado en `SessionWater.cs:104`; año de 60 días: 600 s/día × 60 = 10 h a 1×, 12 min y 120 pasos/s a 50×. `AbsentRain` y `AbsentYearType` ciertos.
- **Pasarela:** `FootbridgeGeometry/Plan/Piers.cs` existen; `ToolKind.cs:16`; épica `pasarelas` con 9 historias.

## Hallazgos
1. **Medio — H7 y §6 no se pueden lanzar como están escritos.** El plan dice que para el MVP bastan 029c, 029d, 029g, 010d y montaje 031, y que 018 y 029e (rutas) no hacen falta. Pero `production/epics/pasarelas.md:27` deja 010d `Bloqueada (024a, 024b, 024c, 018, 010c)` y la fila de montaje 031 (línea 28) bloqueada por 018 y 029e. Escenario: la principal reparte H7 sin las de rutas y la 010d no pasa `/story-readiness`. Arreglo: decir en §6 y en H7 que hay que replantear esas dependencias (o partir 010d y 031 en «sin rutas» / «con rutas») y añadirlo a las Preguntas, o incluir 018 y 029e.
2. **Menor — cita de datos incompleta** (línea 47): `days_per_season` vive en `data/game/time/time.jsonc:14`; `presentation.jsonc` solo da `day_real_s` y las velocidades. Citar los dos.

## Repaso (r671, `68a56567`)
1. Cerrado: §6 avisa de las dependencias de 010d y 031 (`pasarelas.md:27-28`), H7 las marca para replantear y se añade la `[PREGUNTA]` de partirlas.
2. Cerrado: cita `time.jsonc:14` y `presentation.jsonc`.

Veredicto: APROBADA
Hallazgos abiertos: 0
