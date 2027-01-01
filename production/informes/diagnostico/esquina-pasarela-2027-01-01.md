---
tipo: diagnostico
fecha: 2027-01-01
rama: main
commit-medido: 68fa953e5
estado: borrador
---

# Diagnóstico: la tierra tapa una esquina del tablero de la pasarela (caminos 045)

## Respuesta corta
Junto al extremo, la tierra y la cara superior del tablero están **en el mismo plano, con 0 mm de separación**. La tarjeta gráfica decide cuál se ve por el redondeo de la profundidad, que cambia con la cámara. No es el detalle por distancia, ni la interpolación del terreno, ni un error de forma de la malla. Arreglo: dibujar el tablero 10 mm más alto, solo en la presentación.
El escalón del extremo alto es otro defecto: la tierra llega al tablero en el eje, pero no en los bordes de su ancho.

## Causa de la esquina tapada
- **La tierra se pone a la cota del tablero a propósito.** `src/Simulation/Roads/AccessRamp.cs:112-124` (extremo alto) y `:131-153` (extremo bajo) llevan las celdas de apoyo a la cota del extremo o a la línea del tablero. La regla es «llega y nunca pasa», y admite el contacto exacto.
- **La malla usa esa misma cota.** `src/Presentation/View/FootbridgeMesh.cs:52-60` y `:145`: la cara superior va de nodo a nodo, sin margen.
- **El suelo dibujado también.** `src/Game/Terrain/terrain_surface.gdshader:301` lee la cota de cada celda y `:1172` escribe la profundidad sin sesgo. El tablero es un `StandardMaterial3D` corriente (`FootbridgeView.cs:17`).
- **Por qué es una esquina con borde recto:** el redondeo inclina cada triángulo entero una fracción de milímetro, así que uno gana en bloque. Al mover la cámara cambia el redondeo y gana otro.

## Comprobado con cuentas
Sondas en Python fuera del repositorio, con las fórmulas de `AccessRamp` copiadas a mano y los triángulos de Terrain3D 1.1.0.

| Hipótesis | Cuenta | Resultado |
|---|---|---|
| Interpolación (triángulos frente a bilineal) | Extremo bajo: 4 posiciones, 24 direcciones, 2 alturas, pendiente 0-26 %, caída lateral 0-10 %. Extremo alto: 4 posiciones, 5 direcciones, 0-20 % | La tierra pasa del tablero 0,000 m en todos. En el extremo bajo, los 192 casos de cada pendiente lo tocan a menos de 1 mm |
| Mismo plano | Profundidad de 32 bits, 24 cámaras a 15, 40 y 90 m, extremo en esquina de celda, llano y 10 % | La tierra tapa algo en 14-20 de 24 cámaras; solo una parte en 6-11 |
| Cambia con la cámara | Misma pasarela, a 15 m, girando la cámara | A 90° tapa el lado izquierdo; a 315°, parte del derecho; a 45°, nada |
| Tablero más alto | Mismas cámaras con 2, 5, 10 y 20 mm | 0 de 24 tapadas en todos los casos |

**Detalle por distancia, descartado de cerca** (leído en el código): con celdas de 2 m y malla de 48, el cambio de nivel empieza a 104 m (`terrain_surface.gdshader:259`) y hasta ahí las diagonales son fijas (`terrain_3d_mesher.cpp` 1.1.0, `STANDARD_TILE`). En llano tampoco lo explica de lejos: ninguna celda pasa del tablero, y mezclar cotas más bajas no puede pasarlo.

## Sin comprobar
- En el juego: no se ha lanzado Godot. La cuenta imita la tarjeta; no predice qué esquina sale en cada captura.
- La distancia de cámara de las capturas 07 y 11. En ladera, a más de 104 m, el detalle podría sumar un defecto propio en el extremo bajo.
- Las sondas no incluyen la franja del camino, su talud ni `DeckUnderside`, que solo baja tierra.

## El escalón del extremo alto (11-a)
- **Causa probable:** solo se rellenan las celdas a menos de una celda del nodo; las de al lado solo se excavan (`AccessRamp.cs:104-107`). Con el nodo en centro o lado de celda, el borde del tablero (a 0,75 m del eje) se apoya en parte en celdas sin rellenar.
- **Cuenta:** 0,00 m en el eje y hasta 0,19 m en el borde con la pasarela alineada con la rejilla; hasta 0,34 m en oblicuo con 10 % de caída lateral. Son máximos: la franja del camino rellena parte. Encaja con 11-a, donde el hueco crece de una esquina a la otra.
- **Por qué no lo ven los tests:** `tests/Simulation.Tests/Roads/FootbridgeAsDrawnTests.cs:157` y `:168` miden solo el eje.
- Los 10 mm no lo arreglan. Es un cambio de simulación y necesita historia aparte.

## Arreglo recomendado (historia 045)
Parámetro nuevo en `data/`, por ejemplo `footbridge_deck_lift_mm` = 10, sumado a las dos cotas de `DeckAxis`, para que suban a la vez tablero y cabeza de pilares. No cambia la simulación ni el hash. 2 mm ya bastan en la cuenta; 10 dejan margen y apenas se ven.
Descartado: bajar la tierra (cambia la simulación), sesgo de profundidad en el sombreador (más frágil) y fijar `mesh_size` (no toca la causa y cuesta GPU).

Archivos de producción (5; la ficha actual no lista los dos primeros y sobra `Terrain3DView.cs`):
- `src/Presentation/View/FootbridgeMesh.cs` y `src/Game/Valley/ValleyStructures.cs`
- `src/Content/TerrainViewBinding.cs`
- `data/game/terrain_view/terrain_view.jsonc` y `terrain_view.schema.json` (sube la versión de esquema)

## Cómo probarlo
1. **Test antes**, en `FootbridgeAsDrawnTests`: en todo el ancho del tablero y su primera celda, con la altura por los dos triángulos de cada celda (diagonal de (0,0) a (1,1)), la cara superior queda al menos 9 mm por encima del suelo. Hoy debe fallar con 0 mm.
2. **En `FootbridgeMeshTests`:** la cara superior está a la cota del nodo más el parámetro, y el pilar llega al tablero.
3. **Ojo:** `FootbridgeAsDrawnTests` lee la malla con tolerancias de 0,05 y 0,08 m. Al 26 % hay 0,076 m, y 10 mm más lo harían fallar: el escalón se mide descontando el parámetro.
4. **Captura:** la misma esquina de 11-d y 11-f girando la cámara 360° a unos 15 y 40 m, y la 07 a su distancia.
5. **Para la historia del escalón:** medirlo también en los dos bordes del ancho.
