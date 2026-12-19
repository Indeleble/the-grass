# Historia 019b-4: El recorte vertical del relieve con la cámara real

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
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
- [x] CA-H019b-5 (comprobado: no falta ningún trozo; `Terrain3DView.cs` sin tocar; capturas 01-04): el relieve no desaparece con la cámara real. Estado de partida: la 027 ya fija `cull_margin` en el adaptador, igual al desplazamiento de media celda (`Terrain3DView.cs:139`), que cubre el desplazamiento **horizontal** del sombreador. Lo que sigue sin comprobar es el punto 4 de la revisión de la 016: que el rango **vertical** con el que Terrain3D recorta no siga a las alturas escritas directamente en la imagen (allí un pico de 200 m no se dibujó; causa UNVERIFIED). Se comprueba primero, sin cambiar nada, con capturas a `distancia_max_m`, a ras de suelo y mirando hacia la ladera más alta del valle:
  - si no falta ningún trozo, se anota con las capturas, se cierra la deuda y `Terrain3DView.cs` no se toca;
  - si falta alguno, se corrige en `Terrain3DView` sin bajar del margen de la 027, se repiten las capturas (antes y después) y se anota la causa si se confirma. `[PREGUNTA: aplicada la recomendada: si hace falta más margen, es un valor técnico del adaptador, con comentario, calculado del rango de alturas de la réplica; no va a data/]`
- [ ] CA-H019b-7b: las capturas en `production/informes/capturas/` revisadas por el usuario. (Hechas; falta la revisión del usuario.)

## Notas de implementación
- Las capturas se toman con la cámara de la 019b-3 (a su `distancia_max_m` de `data/game/camera/`, a ras de suelo con la distancia mínima y la inclinación más baja, y mirando a la ladera más alta).
- Comparte `Terrain3DView.cs` con 027, 028b-1 y 023b: en serie (si otra está abierta, esta espera o se anota solo la comprobación).

## Fuera de alcance
- Medidas de fps y p99 (019c), colores, faldón, niebla.

## Archivos
- src/Game/Terrain/Terrain3DView.cs (solo si CA-H019b-5 encuentra trozos que faltan)

Real: 0 archivos de producción (más las 4 capturas de `production/informes/capturas/`).
**Hash**: no toca simulación; el del día 1 12:00 no cambia. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas con godot-mcp-runtime (antes y después si se corrige) y revisión del usuario.
**Fallo inicial**: N/A (presentación pura)
**Verde final**: sin código de producción: `git diff main -- src` vacío; no se pasó `dotnet test` (nada que probar); `tools/comprobar-premisas.ps1`: sin hallazgos.

**Verificación en Godot** (proyecto `src/Game` de este worktree, 1280×720, semilla `development`, Godot lanzado con `--path` y enganchado en modo `attach`). Relieve de la réplica leído con una sonda temporal (no commiteada, revertida): máximo 52,8 m en (3300; 2440), mínimo 0,97 m en (2520; 3560); es decir, el pico más alto del valle ronda 53 m sobre el cauce. Las vistas se colocaron con la misma sonda (cámara del motor con `LookingAt`, o la cámara real con `FlyTo` y zoom al mínimo).
- Qué debe mirar el usuario en cada captura (todas en `production/informes/capturas/`):
  1. `2026-12-18-render-019b-4-01-distancia-maxima.png`: cámara a su `distancia_max_m`, vista cenital-oblicua del mapa entero. Debe verse el rectángulo del valle completo, con sus dos riberas y las líneas del cauce, sin huecos ni trozos que falten en los bordes.
  2. `…-02-a-ras-de-suelo-hacia-la-ladera.png`: a 1,5 m del suelo, a ~560 m, mirando al punto más alto (hacia el norte). La línea del horizonte debe ser una cresta continua, sin escalones ni tramos cortados.
  3. `…-03-vista-alta-hacia-la-ladera.png`: a ~300 m sobre el suelo mirando la ladera más alta. La cresta y la ladera deben dibujarse enteras (la cresta llega hasta el fondo de la imagen sin recortes).
  4. `…-04-camara-real-a-ras-ante-la-ladera.png`: la cámara real (`CameraNode`), a su distancia mínima (5 m) y cabeceo mínimo, con el pivote a 60 m al sur del pico. El suelo debe llenar la imagen hasta una cresta continua con cielo arriba; ningún trozo de suelo ausente.
- Resultado: en las cuatro, el relieve se dibuja completo; el pico de 52,8 m aparece (la deuda de la 016 era un pico de 200 m que no se dibujaba). Causa de la 016 sigue UNVERIFIED y no se reproduce: la 027 (`cull_margin`) o el rango de Terrain3D tras `update_maps` cubren el rango vertical actual.
- Aviso para quien vuelva a probar con sonda: una cámara puesta a mano conserva el plano cercano (`near`) de su distancia real; a 1,5 m del suelo con `near` de la vista de 150 m el suelo cercano se recorta y se ve cielo. Es un artefacto de la sonda, no del terreno (la captura 04 con la cámara real no lo muestra).
- Límite de la comprobación: el relieve de esta semilla tiene un máximo de ~53 m, lejos de los 200 m de la 016; un relieve más alto no se ha probado.
- Notas de entorno: Godot lanzado con `Start-Process` desde una shell en segundo plano no sobrevive; lanzar con Bash en segundo plano y `sleep` previo mientras `run_project attach` espera.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED (revisión breve de la comprobación; no hubo código) · Archivos: ninguno de producción
1. El método es sólido en lo que cubre: vistas a `distancia_max_m`, a ras de suelo y de cara a la cresta, con la cámara real en la 04; `comprobar-premisas.ps1` sin hallazgos y `git diff main -- src` vacío.
2. Límite — el máximo de la semilla `development` es ~53 m; el caso de la 016 era un pico de 200 m. Consecuencia: la deuda se cierra para el relieve actual, no para uno mucho más alto. Propuesta: si un mapa futuro supera ese rango, repetir la captura 03 con él; sin acción ahora.
3. Las capturas 02 y 03 se tomaron con la cámara del motor puesta a mano (sonda), no con `CameraNode`; la 04 sí usa la cámara real. Sin acción.

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md).
- Comparte `Terrain3DView.cs` con 027, 028b-1 y 023b: en serie.
- No bloquea a la 019c, la 020, la 026 ni a herramientas: esas esperan a la 019b-3. `[PREGUNTA: aplicada la recomendada: así lo marca la ficha original (la deuda de recorte no impide ver ni mover la cámara); la 020 (faldón y niebla) conviene que la espere en la práctica, la principal decide]`

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado (si se toca código).

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
