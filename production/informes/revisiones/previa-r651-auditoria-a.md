---
titulo: Revisión previa de sesion/r651-auditoria-a (auditoría de diseño, sesión A)
sistema: revisiones
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/README.md
---

# Previa de `sesion/r651-auditoria-a`

Sesión r654, solo lectura, sin dotnet. Diff `main...sesion/r651-auditoria-a`: 5 documentos (781 líneas), solo en `docs/30-investigacion/auditoria-de-diseno/`. Dentro de las reglas del README (carpeta, cabeceras, etiquetas).

## Lo que resiste la refutación
- «Hoy no se puede jugar a nada»: confirmado. `src/Game` no tiene vista de agua (`WaterCeilingMirror` solo sirve a la cámara, `src/Presentation/View/WaterCeilingMirror.cs:8-9`), ni de plantas ni de colonos; las herramientas son solo de caminos (`src/Game/Tools/`); Terreno tiene botones sin sesión (`ToolPanel.cs:66-71`). Sin lluvia: `SessionPorts.cs:40-42`, `AbsentPorts.cs:66,90`.
- Líneas: 140.524 de Markdown, 93.171 de `src`, 155.401 de tests. Fichas: 789 y el reparto por épica, exactos. 6.317 commits, 29 ADR aprobados.
- Sin especificación tecnología, energía, reforestación, fauna, estado ecológico: confirmado (carpetas solo con `README.md`).
- Contradicciones C3, C4, C5, C6, D1, D4, D5, D11: reales en las líneas citadas.

## Hallazgos

| # | Gravedad | Dónde | Hallazgo |
|---|---|---|---|
| H1 | Medio | `analisis-del-juego-actual.md` §4.1 (colonos), §5 (ciclo de vida, necesidades), C2 | En una partida **no hay ningún colono**: el paso de fundadores es neutro (`src/Simulation/Session/SessionCreation.cs:75-76`, `AbsentCreationSteps.cs:21`). Los procesos corren sobre una población vacía. C2 («monta colonos que nunca se ven») no es una contradicción con D129: es coherente con «MVP sin colonos». Corregir el texto y retirar o reformular C2. |
| H2 | Medio | `auditoria-de-jugabilidad.md` §1 | «Unas 3 a 6 horas de decisiones» va como [ANALYSIS] sin cálculo. El único cálculo del párrafo es el de la sucesión. Además no cuadra con «el primer año y medio»: según §5 de la descripción, año y medio son ~18 min a 50x o ~15 h a 1x. Hay que dar la velocidad supuesta y la cuenta, o etiquetarlo [HYPOTHESIS] y quitar la cifra. |
| H3 | Medio | `ecologia-en-el-proyecto.md` §2 (cierre), `interacciones-entre-sistemas.md` §4 y §8.3, `riesgos-y-problemas.md` R5 | «Casi no sabe romperse» / «no se puede romper de forma visible» va contra la propia especificación. La tala repetida agota cepas y «el soto se convierte en tocones» (`ecologia/vegetacion/especificacion.md:58`, regla 14 en `:103`). Secar la orilla las agota (`:58`). Retirar la planta con la obra la quita con su raíz (`:126`). Y no llegan semillas de fuera (`:109`): **extinguir una especie del valle es irreversible**. Eso es degradación fuerte y visible. Lo que sí falta es la degradación **fuera del sitio** (erosión, sedimento): reformular R5 y las conclusiones en esos términos y citar estas reglas. |
| H4 | Medio | `riesgos-y-problemas.md` R7, `interacciones-entre-sistemas.md` §6.2, `auditoria-de-jugabilidad.md` §7 | Se apoya solo en SP-6c (negativo). Omite SP-6d, posterior y con resultado **parcial**: el ocio cercano cabe; falla el criterio 4 de ADR-0014 en la jornada entera (`docs/30-investigacion/spike-rutas-d.md:8,161`). SP-6c era negativo para una pieza concreta (el campo local de la casa, `spike-rutas-c.md:163`), no para «colonos en movimiento». Además, el «factor de 6 a 22» no sale de las cifras citadas (`:166`: 60-67 ms con 4 hilos, 42 con 16 y 150 con 1, frente a 3 ms: de 14 a 50). Citar SP-6d, ADR-0028 y la cifra exacta. |
| H5 | Menor | `analisis-del-juego-actual.md` §1.2, §3; `auditoria-de-jugabilidad.md` intro | Hay **35** `especificacion.md` aprobadas y 1 borrador, y **15** subsistemas sin especificación (51 carpetas), no 37 de 50 y 12. El 37 es el recuento de `mapa-de-sistemas.md:23-24`, que suma documentos que no son `especificacion.md` (pantallas, panel). La propia tabla del §5 ya lista 15 sin especificación. Poner la cifra comprobada y la del mapa como [PROJECT]. |
| H6 | Menor | `analisis-del-juego-actual.md` §5, cifras | «En desarrollo 13»: la tabla tiene 11 filas con ese estado. |
| H7 | Menor | `analisis-del-juego-actual.md` D10; `riesgos-y-problemas.md` R15 | `vegetacion/especificacion.md:81` cita el borrador del usuario («B: ecology»), no dice que suelo sea borrador. La mención desfasada está en `:520` («mundo/suelo (borrador)»). Corregir la línea. |
| H8 | Menor | `ecologia-en-el-proyecto.md` §2 (erosión, sedimentación) | «Sin plan posterior»: suelo dice «sigue siendo deseable para más adelante y no se descarta» (`mundo/suelo/especificacion.md:96`). Es «aplazada sin fase», no descartada. |
| H9 | Menor | `ecologia-en-el-proyecto.md` §3.3; `riesgos-y-problemas.md` §3 | «Llevar agua» como única estrategia, «las demás son variantes lentas de ella»: dejar de talar, enmendar y dar sombra no son variantes del agua. Que sea la dominante es una hipótesis sin medir: etiquetarlo [HYPOTHESIS]. Falta además que, en el MVP diseñado, plantar se manda desde SimCli y no desde el juego (regla 29, `vegetacion/especificacion.md:149`): «plantar a mano» no es una estrategia del jugador. |
| H10 | Menor | `analisis-del-juego-actual.md` §6.3; `riesgos-y-problemas.md` R11 | Las afirmaciones sobre el encargo (seis pilares, steampunk, vehículos) no citan línea de `encargo.md`. Añadirla. |

## Supuestos no demostrados, bien etiquetados (sin hallazgo)
R14 (legibilidad a distancia) y R8 (coste a 50x) llevan [HYPOTHESIS] y la señal temprana. Es correcto.

## Repaso r658 (commit `2a759bb8`)
H1-H10 cerrados, comprobados contra el repositorio: `SessionCreation.cs:75-76` (fundadores neutros); C2 retirada; `spike-rutas-d.md:8,161` (parcial, criterio 4) y `spike-rutas-c.md:163,166` (60-67 ms, 150 con 1 hilo); `vegetacion/especificacion.md:58,103,109,126,520`; `encargo.md:53,55,57-64`. Cifras 35/15/11 y la velocidad (18 min a 50x, 15 h a 1x) etiquetadas [HYPOTHESIS]/[PROJECT]. Sin regresiones: el commit solo toca los 5 documentos de la carpeta.

Veredicto: APROBADA
Hallazgos abiertos: 0
