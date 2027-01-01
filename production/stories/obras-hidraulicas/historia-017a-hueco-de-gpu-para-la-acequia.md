# Historia 017a: Hacer sitio en la GPU del terreno antes de tallar acequias

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Visual (rendimiento)
> **Estimación**: M
> **Rama**: sesion/r1118-hueco-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: ninguna propia; ADR-0017, criterio de validación 3 (terreno ≤ 2,5 ms de GPU desde el 2026-12-29).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game (sombreadores)

### Qué hay hoy (leído en el código, `5ab0ee280`)
- Presupuesto: 2 ms. El **spike** midió 1,95 ms en su peor encuadre; en el **valle** el máximo es **1,57 ms** (suavizado 007: 150 m sin zanjas 1,31; con dos, 1,36; en el cruce 1,57; rasante 1,51).
- El prototipo suma hasta **0,48 ms** (lámina de prueba incluida, sin Terrain3D). Sobre 1,57 son 2,05 ms: no cabe con seguridad.
- `terrain_surface.gdshader` escribe `DEPTH` en todos los píxeles, aunque no haya nada excavado, y pinta hierba y caminos antes de saber si el píxel está tallado.
- No queda medidor en el repositorio: el de la 007 era temporal. `DugTrial` es la escena de prueba.

## Criterios de aceptación
- [x] **Medida antes, en un commit propio**: medidor repetible en `DugTrial` (`--dug-gpu`), con cuatro vistas (150 m sin y con zanjas, cerca del cruce y rasante), 1920 × 1080 efectivos, sin vsync, sin otra sesión compilando; mediana y p95 de 300 fotogramas en 3 pasadas, menos el fotograma sin nada en 3D. Se anota también cuánto cuesta cada parte (hierba, caminos, tallado, escribir la profundidad), apagándolas de una en una. Las mismas vistas se miden en el valle.
- [x] **Objetivo** (cambiado por el usuario el 2026-12-29): ≤ 2,02 ms en la peor vista, para que 0,48 ms más queden bajo 2,5 ms. Medido: 1,95 ms.
- [x] Solo se optimiza lo que la medida señale. Candidatos: no pintar hierba ni camino donde el tallado los tapa del todo; dos variantes del sombreador, con y sin tallado, que cambian al aparecer la primera tesela (prevista en suavizado 006; no mejora las vistas con zanja); menos lecturas de hierba.
- [x] Antes y después, las capturas de `DugTrial` tienen 0 píxeles distintos. Si una mejora cambia la imagen, no se aplica: se propone al usuario con las dos capturas.
- [x] Si no se llega a 1,45 ms, la sesión para e informa con la tabla: la 017e no empieza y el usuario decide (reserva: opción A, pintada).
- [x] Revisión de `godot-shaders-specialist` antes de `Implementada`. — sin defectos (`previa-r1118-hueco-gpu.md`, 2026-12-29)

## Archivos
Producción: 4 (≤ 5). Reales: los de abajo; `dug_field.gdshaderinc` no se ha tocado.
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Terrain3DView.cs (acceso al material para el medidor)
- src/Game/Terrain/Trial/DugTrial.cs y DugTrial.Gpu.cs (medidor)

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
**Verde final** (2026-12-29): `dotnet build TheGrass.sln -m:1` sin warnings y `dotnet format --verify-no-changes` limpio. Rápidas: 11531 de simulación pasan (1 omitida) y 3677 de presentación; la primera pasada dio un fallo de `Terrain3DIsolationTests` (el medidor nombraba Terrain3D), arreglado. Sin cambios en `src/Simulation`, `data/` ni SimCli: sin lentas, soak ni hash.

### Qué se ha cambiado
En la pasada de sombras, el sombreador ya no lee alturas ni pinta donde no hay nada tallado bajo el píxel. Como escribe `DEPTH`, esa pasada ejecuta el sombreador de píxel en todos los mapas de sombra, y era el coste mayor.

### Medidas (ms de GPU del fotograma menos el vacío; mediana de 3 pasadas de 300 fotogramas; 1920 × 1080, sin vsync, RTX 4070 portátil, sin otra compilación)
Las pasadas varían menos de 0,02 ms, salvo alguna de 0,1 en una parte suelta.

**Valle** (semilla 1, centro del mapa, con dos zanjas de 2 × 1 m en cruz y los caminos de muestra):

| Antes → después | 150 m sin zanjas | 150 m con zanjas | Junto al cruce | Rasante |
|---|---|---|---|---|
| Todo | 1,455 → 1,367 | 1,524 → 1,424 | 2,181 → **1,950** | 1,729 → 1,537 |
| Sin hierba | 1,336 → 1,173 | 1,395 → 1,299 | 2,033 → 1,847 | 1,612 → 1,420 |
| Sin caminos | 1,424 → 1,330 | 1,477 → 1,391 | 2,126 → 1,902 | 1,698 → 1,515 |
| Sin tallado | 1,461 → 1,364 | 1,453 → 1,364 | 1,658 → 1,324 | 1,511 → 1,238 |
| Sin escribir `DEPTH` | 1,385 → 1,404 | 1,433 → 1,453 | 1,372 → 1,373 | 1,168 → 1,184 |
| Sin sombras del sol | 1,154 → 1,098 | 1,188 → 1,128 | 1,065 → 0,976 | 1,011 → 0,957 |

Las vistas no son las de la 007 (allí el máximo fue 1,57): la de «junto al cruce» está más cerca y la zanja llena más pantalla.

**`DugTrial`** (`-- --dug-gpu`; sin hierba ni caminos):

| Antes → después | 150 m sin zanjas | 150 m con zanjas | Junto al cruce | Rasante |
|---|---|---|---|---|
| Todo | 0,809 → 0,729 | 1,048 → 0,945 | 2,107 → 1,852 | 1,382 → 1,277 |
| Sin tallado | — | 0,815 → 0,730 | 1,442 → 1,030 | 0,938 → 0,710 |
| Sin escribir `DEPTH` | — | 0,887 → 0,879 | 1,181 → 1,147 | 0,745 → 0,751 |

El medidor del valle fue un nodo temporal cargado con `override.cfg` (copia en `evidencias/obras-hidraulicas-017a/medidor-valle.cs.txt`, en su última versión, la de «el suelo no proyecta sombra»): `run_script` del MCP pide una confirmación que sin usuario se cancela.

### Propuesta al usuario
El objetivo (≤ 1,45 ms en la peor vista) **no se cumple**: 1,95 ms junto al cruce. La 017e no empieza.

| Opción | Peor vista del valle | Con 0,48 más | Qué cambia |
|---|---|---|---|
| El suelo no proyecta sombra (`cast_shadows` de Terrain3D apagado) | 1,36 ms | 1,84 ms | Junto al cruce cambian 11 752 píxeles (0,6 %) en más de 8 niveles; a 150 m, ninguno. **Los montes dejarían de dar sombra**: no medido ni capturado en una ladera |
| Acequia pintada (opción A, la reserva de la historia) | 1,95 ms | no suma el tallado | Se ve plana |

Capturas: `evidencias/obras-hidraulicas-017a/suelo-sin-proyectar-sombra.png` (izquierda hoy, derecha sin proyectar; arriba junto al cruce, abajo rasante).

`[PREGUNTA: aplicada la recomendada: no se aplica ninguna; antes de elegir la primera, mirarla en una ladera con sol bajo]`
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas): 0 píxeles distintos antes y después en las 11 de `DugTrial`, con sol normal, con `--dug-low-sun` y con `--dug-gaps`, y en las 4 vistas del valle (`evidencias/obras-hidraulicas-017a/valle-cuatro-vistas.png`). Comparadas por la sesión; no vistas por el usuario.

## Decisiones propias
- Vistas del valle: centro del mapa; a 150 m, ojo a (0, 106, 106) m; junto al cruce, (0, 12, 17); rasante, (−70, 6, 2). [PREGUNTA: aplicada la recomendada]
- Las zanjas del valle se escriben directamente como teselas del campo, sin excavar en la simulación. [PREGUNTA: aplicada la recomendada]

## Revisión de código
**Sesión r1249-fichas-listas (2026-12-31), solo lectura, sobre `main` en `6811c21cb`: sin defectos serios ni medios; 2 menores.** Sin compilar ni medir de nuevo. Antes: revisión de la principal y del especialista (`previa-r1118-hueco-gpu.md`, aprobada).

- **Sombreadores: no falta ninguna revisión.** `godot-shaders-specialist` revisó este cambio antes de integrar. La 017e amplió después la misma condición a las acequias, con dos pasadas suyas (`previa-r1132-tallar.md`).
- **Correcto:** `terrain_surface.gdshader:967` usa la misma condición que `dug_paint`, así que lo que se salta en sombras no está tallado; `DEPTH` se escribe en todos los caminos; el pase de cámara no cambia. El medidor y `SurfaceMaterial` (`Terrain3DView.cs:126`) están bajo `#if TOOLS`.

| Hallazgo (sin arreglar) | Dónde | Gravedad |
|---|---|---|
| El medidor quita la escritura de `DEPTH` buscando dos líneas literales del sombreador. Si cambia su texto, `Replace` no hace nada y «sin escribir `DEPTH`» sale igual que «todo», sin aviso. Hoy coinciden. Debería fallar si no las encuentra | `src/Game/Terrain/Trial/DugTrial.Gpu.cs:156` | Menor |
| Los comentarios dicen que las derivadas se toman «before any branch, for every pixel», pero desde esta historia `paint_grass` y `paint_road` están dentro de `if (is_needed)`. No se ve: solo ocurre en sombras, donde el color no cuenta | `src/Game/Terrain/terrain_surface.gdshader:567` y `:680` | Menor (comentario) |

**Pendiente:** el usuario no ha visto las capturas.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
