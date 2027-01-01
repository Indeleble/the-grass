# Revisión previa: `sesion/r1088-pasarela-trazos` (herramientas 110 y 110b)

**Revisión de la principal** (interfaz: `src/Presentation`, `src/Game`, datos de presentación y el enlace que los lee; `sesiones.md`, regla 7), 2026-12-28. Leído el diff; no ejecutado.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Comprobado
- La clase del trazo se fija al empezarlo y la conservan cargar, invertir, cambiar de nivel y deshacer; va en el primer `PlanSpan`, que el historial ya guarda.
- El ensamblado es uno (`PlanCut.AssemblerOf`) para consulta, confirmación y piezas; el corte de piezas, que va en otro hilo, no pide la altura del terreno. La vista fantasma corre en el hilo de la vista.
- `RoadFootbridgeRules` en la lista de `ArchitectureTests`: valores inmutables de `data/`, mismo caso que `RoadTypeLimits`.
- `default_footbridge_end_height_m` está en `drawing.jsonc` (presentación, fuera del hash).

## No solucionable ahora, con destino
- Un punto intermedio en una pasarela quedaría a ras del suelo: criterio añadido en herramientas 111 (dos puntos en línea recta).
- Verlo en el valle: captura de la 111.
