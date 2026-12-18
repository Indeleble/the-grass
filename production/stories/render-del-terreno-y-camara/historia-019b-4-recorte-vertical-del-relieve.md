# Historia 019b-4: El recorte vertical del relieve con la cámara real

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (019b-3 Implementada e integrada el 2026-12-18; comparte `Terrain3DView.cs` con 028b-1: no en paralelo)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-019b-4-recorte-vertical-del-relieve
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18 (partida de la 019b)

## Contexto
Parte 4 de 4 de la [019b](historia-019b-camara-en-el-valle.md). Cierra la deuda del punto 4 de la revisión de la 016 con la cámara real del valle. Es sobre todo una comprobación: lo normal es no tocar código.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-001
**ADR**: ADR-0017 (estado: aprobado), D1 y D6
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: margen de recorte de Terrain3D (comprobar el nombre en el complemento instalado); solo dentro de `Terrain3DView`
**Reglas del manifiesto (esta capa)**: no nombrar tipos de Terrain3D fuera del adaptador; valores técnicos del adaptador con comentario.

## Criterios de aceptación
- [ ] CA-H019b-5: el relieve no desaparece con la cámara real. Estado de partida: la 027 ya fija `cull_margin` en el adaptador, igual al desplazamiento de media celda (`Terrain3DView.cs:139`), que cubre el desplazamiento **horizontal** del sombreador. Lo que sigue sin comprobar es el punto 4 de la revisión de la 016: que el rango **vertical** con el que Terrain3D recorta no siga a las alturas escritas directamente en la imagen (allí un pico de 200 m no se dibujó; causa UNVERIFIED). Se comprueba primero, sin cambiar nada, con capturas a `distancia_max_m`, a ras de suelo y mirando hacia la ladera más alta del valle:
  - si no falta ningún trozo, se anota con las capturas, se cierra la deuda y `Terrain3DView.cs` no se toca;
  - si falta alguno, se corrige en `Terrain3DView` sin bajar del margen de la 027, se repiten las capturas (antes y después) y se anota la causa si se confirma. `[PREGUNTA: aplicada la recomendada: si hace falta más margen, es un valor técnico del adaptador, con comentario, calculado del rango de alturas de la réplica; no va a data/]`
- [ ] CA-H019b-7b: las capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- Las capturas se toman con la cámara de la 019b-3 (a su `distancia_max_m` de `data/game/camera/`, a ras de suelo con la distancia mínima y la inclinación más baja, y mirando a la ladera más alta).
- Comparte `Terrain3DView.cs` con 027, 028b-1 y 023b: en serie (si otra está abierta, esta espera o se anota solo la comprobación).

## Fuera de alcance
- Medidas de fps y p99 (019c), colores, faldón, niebla.

## Archivos
- src/Game/Terrain/Terrain3DView.cs (solo si CA-H019b-5 encuentra trozos que faltan)

0 o 1 archivo de producción.
**Hash**: no toca simulación; el del día 1 12:00 no cambia. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas con godot-mcp-runtime (antes y después si se corrige) y revisión del usuario.
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md).
- Comparte `Terrain3DView.cs` con 027, 028b-1 y 023b: en serie.
- No bloquea a la 019c, la 020, la 026 ni a herramientas: esas esperan a la 019b-3. `[PREGUNTA: aplicada la recomendada: así lo marca la ficha original (la deuda de recorte no impide ver ni mover la cámara); la 020 (faldón y niebla) conviene que la espere en la práctica, la principal decide]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado (si se toca código).
