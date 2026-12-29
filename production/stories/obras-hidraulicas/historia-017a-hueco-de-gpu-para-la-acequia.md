# Historia 017a: Hacer sitio en la GPU del terreno antes de tallar acequias

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Visual (rendimiento)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: ninguna propia; ADR-0017, criterio de validación 3 (terreno ≤ 2 ms de GPU).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game (sombreadores)

### Qué hay hoy (leído en el código, `5ab0ee280`)
- Presupuesto: 2 ms. El **spike** midió 1,95 ms en su peor encuadre; en el **valle** el máximo es **1,57 ms** (suavizado 007: 150 m sin zanjas 1,31; con dos, 1,36; en el cruce 1,57; rasante 1,51).
- El prototipo suma hasta **0,48 ms** (lámina de prueba incluida, sin Terrain3D). Sobre 1,57 son 2,05 ms: no cabe con seguridad.
- `terrain_surface.gdshader` escribe `DEPTH` en todos los píxeles, aunque no haya nada excavado, y pinta hierba y caminos antes de saber si el píxel está tallado.
- No queda medidor en el repositorio: el de la 007 era temporal. `DugTrial` es la escena de prueba.

## Criterios de aceptación
- [ ] **Medida antes, en un commit propio**: medidor repetible en `DugTrial` (`--dug-gpu`), con cuatro vistas (150 m sin y con zanjas, cerca del cruce y rasante), 1920 × 1080 efectivos, sin vsync, sin otra sesión compilando; mediana y p95 de 300 fotogramas en 3 pasadas, menos el fotograma sin nada en 3D. Se anota también cuánto cuesta cada parte (hierba, caminos, tallado, escribir la profundidad), apagándolas de una en una. Las mismas vistas se miden en el valle.
- [ ] **Objetivo**: ≤ 1,45 ms en la peor vista del valle, para que 0,48 ms más queden bajo 2 ms.
- [ ] Solo se optimiza lo que la medida señale. Candidatos: no pintar hierba ni camino donde el tallado los tapa del todo; dos variantes del sombreador, con y sin tallado, que cambian al aparecer la primera tesela (prevista en suavizado 006; no mejora las vistas con zanja); menos lecturas de hierba.
- [ ] Antes y después, las capturas de `DugTrial` tienen 0 píxeles distintos. Si una mejora cambia la imagen, no se aplica: se propone al usuario con las dos capturas.
- [ ] Si no se llega a 1,45 ms, la sesión para e informa con la tabla: la 017e no empieza y el usuario decide (reserva: opción A, pintada).
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 4 (≤ 5).
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/dug_field.gdshaderinc
- src/Game/Terrain/Terrain3DView.cs (solo si hay dos variantes)
- src/Game/Terrain/Trial/DugTrial.cs (medidor)

## Fuera de alcance
- Dibujar acequias (017e). La GPU mínima (R10) sigue sin medir.

## Dependencias
- Depende de: nada.
- Desbloquea: 017e. En serie con cualquier historia que toque el sombreador del terreno.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: medidas antes y después en la ficha, capturas iguales y revisión de sombreadores.
**Fallo inicial**: N/A (sombreador y medida); la medida de partida hace de «antes».
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
