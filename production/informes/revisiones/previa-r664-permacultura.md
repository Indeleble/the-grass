---
titulo: Revisión previa de sesion/r664-permacultura (permacultura y agricultura sintrópica)
sistema: investigacion
estado: borrador
fecha: 2026-12-22
relacionados:
  - docs/30-investigacion/permacultura-y-agricultura-sintropica.md
---

# Previa de `main...sesion/r664-permacultura`

Diff: un documento nuevo (`docs/30-investigacion/permacultura-y-agricultura-sintropica.md`, 128 líneas). Revisor de solo lectura (r666), sin dotnet. Separa bien [DOC], [MOV], [PROYECTO] y [PROPOSAL]; lo de [PROYECTO] se comprobó (`mejora_veg`, `sombra_veg`, `k_desnudo`, `retencion_mm_por_m`, la tabla de hidrología de la línea 146, la poda fuera del MVP en vegetación, regla 5).

## Muestra de 5 fuentes comprobada en la web (2026-12-22)
| Fuente | Resultado |
|---|---|
| F2 Ferguson y Lovell 2014, *Agron. Sustain. Dev.* 34(2) 251-274 | Correcta: autores, DOI, coincide con principios de la agroecología, aislada de la ciencia, quita importancia a las dificultades del productor |
| F7 Jacobi et al. 2025, *Lancet Planet. Health* 9(4) e314-e325 | Cita correcta; resumen sesgado (hallazgo 1) |
| F12 Li et al. 2020, *Nature Plants* | Correcta: 16-29 % de tierra y 19-36 % de abono. El autor principal sí es Li, C. (WUR), la duda del documento sobra |
| F13 Qin, Hu y Oenema 2015, *Sci. Rep.* 5:16210 | Cita correcta; afirmación no sostenida (hallazgo 2) |
| F14 Tefera, Seddaiu y Carletti 2024, *Sustainability* 16(15) 6427 | Cita y «81 publicaciones» correctas; +59 %, −53 % y −59 % no se pudieron ver en los resúmenes (sin texto completo): no es un defecto, pero el documento debería marcarla «(resumen)» con la cifra que da el resumen (+71 % de rendimiento) |

## Hallazgos
1. **Menor — F7 solo cuenta lo negativo** (línea 36): la revisión dice que 62 de 67 estudios (92,5 %) dan efectos positivos, sobre todo ecológicos, con la productividad mixta, y avisa de un posible sesgo de selección. El documento solo dice «escaso» y los obstáculos. Arreglo: añadir esas dos cosas; la etiqueta [DOC] escaso puede quedarse.
2. **Menor — F13 no dice lo que se le atribuye** (línea 40): el metaanálisis mide rendimiento y eficiencia del agua y del nitrógeno (no la humedad del suelo), no da efectos negativos y concluye que el efecto **no** depende de la materia orgánica del suelo; depende del cultivo, del material (plástico > paja) y de la temperatura. Arreglo: reescribir la fila con eso, o buscar otra fuente para «mal aplicado puede restar».

## Repaso (r671, `a2b693bc`)
1. Cerrado: F7 recoge 62 de 67 positivos, productividad mixta y sesgo de selección.
2. Cerrado: F13 reescrita según el metaanálisis; sin fuente de que «mal aplicado reste», y lo dice. De paso F14 marca las cifras no verificadas y da +71 % del resumen, y F12 confirma a Li, C.

Veredicto: APROBADA
Hallazgos abiertos: 0
