# Revision previa: sesion/r1118-hueco-gpu (obras-hidraulicas 017a)

> **Fecha**: 2026-12-29 · **Revision de la principal** (dibujo) y `godot-shaders-specialist` sobre `terrain_surface.gdshader`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

- Especialista: sin defectos; la prueba de sombra usa la misma condicion que el pintado y DEPTH se escribe en todos los caminos (leido, no ejecutado).
- El resto del diff: medidor bajo `#if TOOLS` en la escena de prueba y un acceso al material, tambien bajo `#if TOOLS`.
- La historia queda Bloqueada: el objetivo de 1,45 ms no se alcanza (1,95 en la peor vista). Decide el usuario.
