# Revisión previa: sesion/r1187-pasos-acequia (obras 015a, pasos de los botones de la acequia)

> **Fecha**: 2026-12-30 · **Revisor**: sesión r1190-revisar-015a (solo lectura, Opus) · **Diff**: `main...sesion/r1187-pasos-acequia` (`876bc9dea` test → `203387318` feat → `7a2db5bdd` docs)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, commit `c49bdd8d3`): sección de revisión y cita de la regla 32, hechas. Lo que sigue es la primera revisión.

El código y los datos están bien. Los dos hallazgos son menores, de texto, y caben en la vía corta (repaso de la principal).

## Filtro sin modelo
- `comprobar-antes-de-revisar.ps1`: un aviso, el hallazgo 1. Premisas, using sin uso y documentos, limpios. `git diff --check`, limpio.
- `comprobar-deuda.ps1 -Rama`: 18 entradas, todas CARPETA; ninguna es de los archivos tocados.
- `DrawingToolDataTests` repetidos por el revisor: 72 pasan, 0 fallan. El resto de la batería lo cita la ficha; no se ha repetido.

## Hallazgos
1. **[MENOR] La ficha pasa a `Implementada` sin la sección `## Revisión de código`.**
   - **Dónde**: `production/stories/obras-hidraulicas/historia-015a-paso-de-pendiente-de-la-acequia.md:4`.
   - **Escenario**: `comprobar-historia.ps1` falla y `integrar.ps1` para la rama sin integrar.
   - **Arreglo**: añadir la sección, con el resultado de esta revisión.
2. **[MENOR] El comentario de los datos cita una regla de más.**
   - **Dónde**: `data/game/tools/drawing.jsonc:59` («rules 31 and 32 of extension.md»).
   - **Escenario**: la regla 31 trata de las subherramientas y de lo que se recuerda entre trazos; los pasos solo salen en la 32, que es la que cita la tabla de parámetros (`extension.md:347-350`). Quien busque el origen del valor va a la regla equivocada.
   - **Arreglo**: dejar «rule 32». La línea «Épica» de la ficha (`:3`) dice también «regla 31»: corregirla a la vez.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| 1. Cuatro claves, esquema, binding, fuera del hash, rangos | Cumple. Valores y rangos iguales a los de `extension.md:347-350`; claves iguales a las del glosario. Hay test de los dos extremos, de fuera de rango por arriba, del 0 y de clave ausente. |
| 2. Centímetros enteros | Cumple. La regla usa `decimal`, sin error de coma flotante; 0,015 se rechaza en las tres claves, nombrándolas. |
| 3. El valor sale de los datos | Cumple. El test usa cuatro valores distintos, así que también vería dos campos cruzados. |

## Observaciones descartadas
- **Tiempo de los tests**: `Load_ValueAtTheEndOfItsRange_Loads` pasa de 18 a 26 casos y suma 10,7 s en una sola medida en Debug, justo en el umbral de «unos 10 s» de la etiqueta `Slow`. No se pide etiquetarlo: la medida no se hizo en reposo y no lo supera con claridad. Si vuelve a crecer, toca etiquetarlo o partirlo.
- **La pendiente sin regla de múltiplo**: correcto; ni la especificación ni la ficha la piden, y CE-15 usa 0,0001.
- **Los pasos aún no los lee nadie**: previsto; los consume la 015 (criterio «Ancho, hondo, toma y pendiente»).
