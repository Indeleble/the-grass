---
tipo: revision-previa
rama: sesion/r685-fichas-acequia
revisor: r687-previa-acequia
fecha: 2026-12-23
alcance: 17 fichas de la acequia (001-017), propuesta para la épica y ficha del prototipo aspecto-acequia; solo documentos, sin dotnet ni Godot
---

# Previa r685: fichas de la acequia (lo jugable mínimo)

**Repaso (2026-12-23, commit `5706069b`):** los 12 hallazgos de abajo están corregidos salvo los indicados; ver «Estado tras el repaso».

Filtro sin modelo: no aplica (solo `production/` y `prototypes/`). Contrastado con `agua/obras-hidraulicas` (especificación, pruebas CA-05/07/10/17/25/27/40/41), ADR-0020 y el estado del código citado por las fichas. Rutas relativas a `production/stories/obras-hidraulicas/`.

Lo bueno: cadena sin ciclos (002 → 007/008 → 009 → 010 → 012 → 016 → 017); ≤ 5 archivos de producción declarados en todas salvo la 017 (que lo reconoce y se parte); fallos iniciales con aserción; las decisiones no cerradas llevan `[PREGUNTA: aplicada la recomendada …]`; lo mínimo jugable (trazar, instantáneo, entra agua, se ve) está cubierto de extremo a extremo; compuerta, conducto, uniones y tierra excavada quedan fuera con motivo.

## Hallazgos

| # | Gravedad | Dónde | Hallazgo y escenario |
|---|---|---|---|
| 1 | medio | historia-015:…«Archivos» y criterio 3 | `ditch_slope_step_m_m` va a `data/game/tools/drawing.jsonc` + su esquema + `DrawingToolBinding`: son 3 archivos más sobre los 5 ya contados (8 reales). La ficha dice «Producción: 5» y delega el reparto a la sesión. Escenario: la sesión para a mitad y la 016 queda bloqueada. Arreglo: partir ahora (historia de datos 015a con el paso de pendiente) o sacar el paso del criterio. |
| 2 | medio | historia-009 «Fuera de alcance» y criterio 5; historia-010 | 009 excluye el planificador (010) y dice que sus tests usan casos «donde el río es el agua más honda», pero el criterio 5 exige los escenarios S-7c (aporte constante en cabecera, sin río) con «Courant del canal ≤ 1». Sin 010, N no cubre la acequia y ese test puede fallar por inestabilidad. 009 no depende de 010. Arreglo: mover el criterio de Courant/escenarios sin río a la 010 (que ya lo menciona), o hacer que 009 dependa de ella. |
| 3 | medio | historia-013 «Archivos» y «Dependencias» | 013 dice que **crea** `SessionDitches.cs`, pero la 006 (de la que depende) ya lo crea. Dos historias «nuevo» para el mismo archivo; además 013 está `Lista` mientras depende del veredicto del prototipo (que es PENDIENTE y sin construir). Arreglo: «modifica»; estado `Lista` solo si la publicación mínima (trazo y ancho) no depende del veredicto, y la cadena de celdas (solo B2) a una fila aparte o a la 017. |
| 4 | medio | historias 003, 004 (estado); propuesta, tabla | 003 y 004 figuran `Lista` y dependen de la 001, que está `Bloqueada` (carpeta nueva de `data/` y de `src/` sin respuesta del usuario). Por transitividad 005, 006, 014 y 015 tampoco están listas. Contradice la práctica 1 de épica y engaña a `/repartir`. Arreglo: `Bloqueada (001)` en las dependientes directas o una nota «Lista tras 001» consistente en la tabla. |
| 5 | medio | historia-012 «Archivos» y criterio 3 | «El planificador recibe el mismo N con los dos solvers» exige que `GpuWaterSolver`/`WaterProcesses` pasen el largo de cara más corto y lean `MaxChannelDepth`; solo se listan 4 archivos (3 glsl + `GpuWaterSummary.cs`). Probable 5.º-6.º archivo oculto. Contar de verdad antes de `Lista` (práctica 1). |
| 6 | menor | historia-009 criterio 2 | «Bit a bit igual al de la rama `main`»: un test no puede comparar con otra rama. Usar un hash dorado fijado (como el `b8dd4e089ab7259d`). |
| 7 | menor | historia-010 estado y criterio 3 | Estado «tras 007; mejor tras 009», pero el criterio 3 usa el escenario de la 009 sin río: la dependencia es firme, no opcional. |
| 8 | menor | historia-011 criterio 4; historia-014 «Archivos» | 011: «cifra por fijar» no es decidible (solo se anota; correcto como dato, pero que no figure como criterio). 014: el 4.º archivo («el que llena la captura… se confirma al empezar») no está identificado; confirmar en `src/` ahora (grep) para contar. |
| 9 | menor | historia-005 + `pruebas.md` CA-05 | Se rechaza el trazo entero, mientras CA-05 aprobado dice «el tramo se rechaza y los anteriores se conservan». Está marcado `[PREGUNTA: aplicada…]` con razón válida, pero cambia un criterio aprobado: pasar a la principal para `/propagate-design-change` (pruebas.md CA-05). Igual el nombre de carpeta de `data/` frente a la especificación (`data/agua/…`). |
| 10 | menor | prototipo `aspecto-acequia/README.md`, «Casos» y V1-V6 | Los criterios son decidibles en lo esencial (V1-V5 con umbral y quién; V3 automático; veredicto y PIVOT definidos). Faltan: (a) V2 se mide solo a 10 m y la hipótesis habla de 10/40/150; (b) V3 «comparación de máscaras» sin decir cómo (qué captura aísla la zanja); (c) el caso 4 incluye un empalme, que queda fuera de lo jugable mínimo (OH11/014). Aclarar (a)-(c); no bloquea. |
| 11 | menor | historia-004 (soleras fijadas), 013 (cadena) | Campos previstos para después de lo mínimo (soleras fijadas, cadena en la publicación) añaden superficie sin consumidor en el MVP. Aceptable por ser baratos, pero anotarlo como no exigidos o recortar. |
| 12 | menor | `prototypes/indice.md`, épica | La propuesta no pide la fila del prototipo en `prototypes/indice.md` (spikes.md, regla 4) ni la fila pendiente de la épica citando el spike. Para la principal al integrar. |

## Resumen de cobertura
- Trazar desde el río: 005, 014-016. Instantáneo: 005. Entra agua: 002, 007-009 (gemela), 011-012 (GPU, necesaria porque el juego usa GPU). Se ve: 013, 016, 017 (bloqueada por el prototipo, bien declarado).
- Dependencias externas sin integrar (r323, 088b/088c): señaladas correctamente en 006, 015, 016.

## Estado tras el repaso (`16fc4a43..5706069b`, solo documentos)
| # | Estado |
|---|---|
| 1 | Cerrado: 015a (datos, 3 archivos) separa el paso de pendiente; 015 queda en 5. En el código `DrawingToolBinding.cs` y `drawing.jsonc` existen; no hay archivo de esquema aparte (la ficha lo deja «se localiza al empezar»): a lo sumo 2 archivos, sin problema. |
| 2 | Cerrado: 009 fija los subpasos a mano; el Courant garantizado pasa a la 010. |
| 3 | Cerrado: 013 «modifica», cadena de celdas no exigida, estado Bloqueada. |
| 4 | Cerrado: 003-006, 009, 010, 012-016 `Bloqueada (001)` en fichas y tabla coherentes. |
| 5 | Parcial: 012 se parte en 012 + 012a (con `GpuWaterSolver`/`GpuWaterSummary`), bien. Pero ver #13. |
| 6 | Cerrado: hash dorado fijado. |
| 7 | Cerrado: 010 depende firmemente de 009. |
| 8 | Cerrado: 011 como dato; 014 nombra `CaptureBuilder.cs` (confirmado por la ficha con Grep). |
| 9 | Cerrado en la rama: `[PREGUNTA]` visible en 005 y nota «Para la principal» (CA-05, carpeta `data/agua/`); la decisión queda para la principal, no es defecto de la rama. |
| 10 | Cerrado: V2 a 10/40/150 m, V3 con método de capturas, empalme fuera. |
| 11 | Cerrado: soleras fijadas «no exigidas»; cadena de 013 no exigida. |
| 12 | Cerrado: sección «Para la principal al integrar» (índice de prototipos, fila AA de la épica). |

## Hallazgo nuevo
| # | Gravedad | Dónde | Hallazgo |
|---|---|---|---|
| 13 (cerrado, ver segundo repaso) | menor | historia-012 «Archivos» (Producción: 2) | El recuento omite los enlaces de búferes: el conjunto de uniformes del paso se arma en `src/WaterGpu/GpuWaterCore.cs:191` (`_stepSet`) y el de la lámina en `GpuWaterSurface.cs`; para que `water_step.glsl`/`water_surface.glsl` lean los registros hay que tocarlos (salvo que la 011 ya los enlace, cosa que su ficha no dice). Real probable: 4, dentro del tope. Arreglo: listar `GpuWaterCore.cs` y `GpuWaterSurface.cs` (o decir en 011 que enlaza los búferes) y corregir «Producción: 2». No bloquea. |

## Segundo repaso (`5706069b..de7ab4b1`)
| # | Estado |
|---|---|
| 13 | Cerrado: 012 pasa a «Producción: 3» y añade `GpuWaterSurface.cs` (la lámina se arma ahí, `UniformSetCreate` línea 121). Los enlaces de `_stepSet` (`GpuWaterCore.cs:191`) los asume la 011, cuya ficha lista `GpuWaterCore.cs` (línea 36). Deuda de la 012 ajustada a tres archivos. |

Sin hallazgos nuevos. Los 13 quedan cerrados (el 9 pasa a la principal como nota ya escrita en la 005, no es defecto de la rama).

Veredicto: APROBADA
Hallazgos abiertos: 0
