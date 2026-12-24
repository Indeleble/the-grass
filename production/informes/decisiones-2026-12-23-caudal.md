# Decisión del usuario: caudal de partida (2026-12-23)

El usuario prefiere bajar el caudal a ensanchar el cauce: al principio el agua debe ser muy poca, la justa para la vegetación mínima. Aprobado aplicar **una quinta parte** de los valores anteriores:

| Parámetro (`data/water/hydrology/hydrology.jsonc`) | Antes | Ahora |
|---|---|---|
| `spring_inflow_m3_per_s` | 0.3 | 0.06 |
| `summer_inflow_m3_per_s` | 0.03 | 0.006 |
| `autumn_inflow_m3_per_s` | 0.1 | 0.02 |
| `winter_inflow_m3_per_s` | 0.15 | 0.03 |

El factor del pico, los factores de año y el cauce no cambian. Valores de partida: se calibran con el spike de ecología viva. Cambia la decisión del 2026-12-01 sobre el desborde de primavera. La línea base del soak cambia: renovarla necesita el OK del usuario.
