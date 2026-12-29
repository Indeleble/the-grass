# Suavizado 012: en el cruce manda el suelo más bajo

Escena `src/Game/Terrain/Trial/DugTrial.tscn`, 1600×900, 2026-12-29. **Pendientes de que las revise el usuario.** El «antes» está en `../suavizado-011/`, con los mismos nombres.

| Captura | Qué mirar |
|---|---|
| `bottoms` | Zanja de 2 m sobre una de 4 m un metro más honda, cavada **después**: la menos honda se abre en el talud de la honda, sin escalón ni borde de casilla |
| `bottoms-reversed` | Lo mismo con la honda cavada **antes** |

Repetidas tras los arreglos de la revisión de `godot-shaders-specialist`: cambian 6 y 9 píxeles.

`bottoms` repetida tras R1 y R2 de la previa: cambian 342 píxeles, como mucho 21 niveles de 255. `bottoms-reversed` sale idéntica. La escena no tiene una zanja a medio cavar ni un cruce muy oblicuo: eso lo cubren los tests.

Queda un dentado leve donde el talud oscuro de la zanja menos honda llega al cruce: es la muestra de 0,5 m del campo, como en los demás bordes en diagonal.
