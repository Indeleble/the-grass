# Lente: la segunda mirada del especialista en Godot y C# (fase 5)

Repasa los ADRs que tocan `src/Game`, rendimiento, hilos o la frontera Simulation/Game:
1. Confirma o rebate cada hallazgo de la auditoría.
2. Busca antipatrones que la auditoría no ha visto: un ADR puede usar APIs correctas y aun así elegir la herramienta equivocada. La lista de abajo es una guía, no un límite.
3. Señala los ADRs que dan por hecho un comportamiento de Godot 4.7 que no está verificado.

Una afirmación sobre una API de Godot se contrasta con Context7 si está configurado. Si no se puede contrastar, se marca `sin verificar`, nunca se afirma de memoria.

## Frontera Simulation / Game
- Tipos de Godot (`Vector3`, `Node`, `Resource`, `GD.`) en Simulation o en ModApi, o tipos que se cuelan por una interfaz pública.
- La vista escribe estado en lugar de enviar comandos. La simulación espera a la vista (dependencia invertida).
- Lectura del estado desde otro hilo sin instantánea o sin sincronización.
- El terreno se toca sin pasar por `ITerrainView`.

## Godot
- Nodos individuales para cientos de mallas iguales (vegetación, edificios): lo que toca es `MultiMeshInstance3D`, partido por celdas y con rango de visibilidad (R-02).
- Generación de mallas o actualización de chunks en el hilo principal sin medir.
- Trabajo por fotograma que podría ir por eventos. `_Process` frente a `_PhysicsProcess` mal elegido.
- Rutas largas de `GetNode()` en lugar de señales o referencias exportadas. Autoloads con estado del juego.
- Muchas instancias de vida corta sin reutilizarlas.
- Compute shaders: solo con Forward+ o Mobile, y siempre con una referencia en CPU para los tests headless (R-04 D2).

## C# y simulación
- Asignaciones en el tick (LINQ, cierres, boxing, `string`).
- Iterar `Dictionary` o `HashSet` cuando el orden cambia el resultado. `Random` global o `DateTime` en la simulación.
- IDs de texto usados en bucles calientes en lugar de enteros asignados al cargar.
- Mods: cargar la DLL antes que su `.pck`, aislar cada llamada y medir su tiempo (R-07), y que un mod no pueda tocar el estado.
- Coste con números: si un ADR afirma un coste, cita cuántas entidades o celdas, qué presupuesto y qué margen queda. Si no hay presupuesto aprobado, dilo.

## Salida
Los hallazgos van bajo `### Motor y C#`, cada uno con el ADR al que se refiere y su fuente (Context7, el spike o `sin verificar`). Pesan lo mismo que los de la auditoría.
