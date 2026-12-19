# Rendimiento de la subida con mipmaps repartidos (037-2) — 2026-12-19

Sonda `--valley-probe`, Debug, 1920×1080, Forward+ / Vulkan, región de 4096 trozos sucios. **Máquina con carga** (otras sesiones compilaban; la principal debe remedir en reposo). Código: `db28382d` + ajuste de la sonda.

## CA-H037-2-6

| Serie | Fotogramas | p50 | p99 | máx |
|---|---|---|---|---|
| Todos (con color y mips) | 144 | 0,69 ms | 1,09 ms | 4,7–4,8 ms (solo el primero) |
| Trozos | 128 | 0,68 ms | 1,00 ms | 4,7–4,8 ms (solo el primero) |
| Mipmaps (1 región) | 16 | 0,89–0,95 ms | 1,08 ms | 1,09 ms |
| Solo relieve (`--valley-probe-relief-only`) | 128 | 0,34 ms | 0,50 ms | 4,0 ms (el primero) |

Dos ejecuciones completas (la tercera no llegó a imprimirse por el tiempo máximo). Antes (028b-2): p99 ≈ 7,0 ms. **p99 ≤ 2 ms: cumple**. El primer fotograma de la tanda (≈ 4,7 ms) es de arranque en frío y solo cuenta en el máximo; con 144 muestras el p99 es la 143.ª.

**Limitación de la medida.** En la sonda hay dos bombas sobre el mismo `Terrain3DView`: la viva de `ValleyView` (sin trozos sucios) refresca los mips en cuanto quedan pendientes, así que la bomba de la sonda casi nunca gasta un fotograma en ellos. La sonda mide el **coste** de un fotograma de mips llamando ella misma a `RefreshColourMipmaps(1)` tras cada 8 fotogramas de trozos; **no mide la cadencia real** (esa la cubren los tests de la bomba, CA-H037-2-2/3). Para medir la cadencia con la bomba de la sonda hace falta que `ValleyView.cs` no deje correr la bomba viva durante la fase de subidas (propuesta para la principal; no está reclamado en esta sesión).

`HasStaleColourMipmaps` al terminar: `False` (se imprime).
