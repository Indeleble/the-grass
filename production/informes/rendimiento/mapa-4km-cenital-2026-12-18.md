# Mapa de 4 km visto desde arriba (semilla 1) — 2026-12-18

Prototipo desechable: `prototypes/spike-mapa-visto-desde-arriba/` (`.csproj` propio, fuera de `TheGrass.sln`; no toca `src/` ni `data/`).
Genera el valle por la vía pública del juego (`SessionValley.Generate`) y pinta 1 px por celda (celda de 2 m, 2000×2000 px más una barra inferior de 64 px).
El punto de inicio se lee por reflexión (`GeneratedMap.Content.Skeleton.Start`, interno) y el cauce son las celdas de `StaticWater.Channel`.

Imágenes: `production/informes/capturas/2026-12-18-mapa-4km-semilla-1-x1.png` y `...-x3.png` (exageración vertical ×1 y ×3).
Color por sustrato de `terrain_view.jsonc`, hillshade con luz del noroeste a 45°, cauce en azul, inicio en punto rojo (celda 999, 1131), barra de 500 m y alturas.

## Medidas
- Generación (incluye todas las fases): **4,9 s** (una ejecución, máquina con otras sesiones compilando).
- Altura real: **mín 1,00 m, máx 54,33 m** (el máximo está en el borde exterior, no en el valle).
- Celdas por sustrato de la capa superior (4 000 000 en total): roca 1 973 153 (49,3 %), limo 1 460 408 (36,5 %), grava 527 237 (13,2 %), arena 38 533 (1,0 %), arcilla 669 (0,02 %).
- Celdas de cauce: 3 785.

## Lectura honesta
El relieve **se ve plano**, también a ×3: el valle es una banda recta de limo casi lisa, con un cauce fino y sinuoso en el centro, rodeada por dos bordes más claros (laderas estrechas) y, fuera, una meseta de roca con ruido de pequeña escala y casi sin pendiente. No se leen colinas, terrazas ni mesetas escalonadas; lo único con volumen son las laderas del borde del valle y las manchas rugosas de la roca. Causa probable: el generador solo da un perfil transversal (suelo del valle, ladera, meseta) más ruido de baja amplitud; la forma de los datos no produce relieve de ladera larga ni terrazas, y el color por sustrato es casi uniforme por zonas. Los hilos rectos casi verticales y las líneas oscuras/claras paralelas al valle no los he identificado (no verificado qué son); no parecen relieve natural.
Limitación: la barra de texto usa una fuente de 3×5 px propia (sin minúsculas completas).
