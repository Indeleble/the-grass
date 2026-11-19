# Plantilla de la ficha de spike

```markdown
---
titulo: Spike — <pregunta corta>
sistema: <sistema>/<subsistema> | transversal
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, <especificaciones>, <ADRs vigentes>]
origen: <R-0N del paquete | nuevo>
resultado: pendiente   # pendiente | concluyente | parcial | no-concluyente
---

# Spike: <pregunta corta>

## Pregunta
<Una pregunta técnica comprobable: "¿Puede X con Y cumplir Z en W?">

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|

## Decisiones que alimenta
<ADRs previstos (título) o Dn del paquete>

## Restricciones
- Premisas de CLAUDE.md que aplican: …
- ADRs vigentes: … (o "Ninguno aprobado en este dominio")
- Determinismo exigido: …
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: <SO, CPU, RAM, GPU>
- Arranque: <normal | antes de … por decisión del usuario, fecha>

## Opciones
### A. <nombre>
Qué es · Origen (hallazgo <URL> / análisis propio / nuevo) · Ganaría si… · Se descarta si… · Dependencias (licencia, versión, mantenimiento, compatibilidad)

## Métricas y criterios (fijados el <fecha>, antes de medir)
| Métrica | Unidad | Cómo se mide | Escala | Criterio | Origen del criterio |
|---|---|---|---|---|---|
Cambios posteriores a los criterios: <ninguno | fecha, cambio y porqué>

## Plan
- Se construye: …
- Se corta: …
- Orden: …
- Tiempo máximo (fijado por el usuario): …
- Código: `prototypes/spike-<slug>/` · Salidas: `prototypes/spike-<slug>/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
| Métrica | Escala | A | B | … |
|---|---|---|---|---|
NO MEDIDO: <lista con motivo>

## Hipótesis del análisis propio
| Hipótesis | Estado (CONFIRMADA / REFUTADA / NO PROBADA) | Dato |
|---|---|---|

## Conclusión
Resultado: <CONCLUYENTE | PARCIAL | NO CONCLUYENTE>
Recomendación (la decisión es del usuario): <opciones ordenadas por los datos, costes y riesgos>

## ADR propuesto
- Título: … · Ubicación: … · TR: … · Alternativas: …

## Preguntas nuevas
- [PREGUNTA] …

## Revisión
<Agente o autorrevisión: ¿medición justa? ¿la conclusión se sigue de los datos?>
```
