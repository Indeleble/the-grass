# Plantilla de ADR

Los títulos de sección son fijos: otras skills los buscan por nombre (`## Decisión`, `## Consecuencias`, `### Pautas de implementación`, `## Dependencias entre ADRs`, `## Requisitos que cubre`).

```markdown
---
titulo: ADR-NNNN — <Título>
sistema: <sistema>/<subsistema> | transversal
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, <especificaciones>, <spike>, <ADRs>]
sustituye: <ruta o nada>
---

# ADR-NNNN — <Título>

## Resumen
<2 frases: qué problema resuelve y qué se decide. Nombra el sistema y el enfoque.>

## Fecha de la decisión
<AAAA-MM-DD>

## Última verificación
<AAAA-MM-DD: cuándo se confirmó por última vez que sigue siendo válido frente al motor y al diseño>

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono / no aplica (solo Simulation) |
| Ensamblado | Simulation / ModApi / Game / tools |
| Capa | Base / Núcleo / Funcionalidad / Presentación |
| APIs de Godot usadas | <lista o "Ninguna"> |
| Verificación | Context7: <qué se comprobó> / sin verificar |
| Qué probar antes de dar por buena la decisión | <comportamientos o "Nada"> |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-… (debe estar aprobado antes de implementar esto) / Ninguno |
| Permite | ADR-… / Ninguno |
| Bloquea | <épicas o historias> / Ninguno |
| Nota de orden | |

## Contexto
### Problema
### Restricciones (técnicas, de rendimiento, de las premisas)
### Spike
<Ruta, conclusión y métricas, o "Sin spike: <por qué no hacía falta>">

## Decisión
<La decisión, con detalle suficiente para implementarla. Si el usuario no ha elegido: [PREGUNTA].>
### Diagrama
### Interfaces
<Contratos en C#. Indica qué es API pública (ModApi, con versión) y qué es interno.>
### Pautas de implementación
<Reglas "debe / no debe nunca". `/create-control-manifest` y `/dev-story` las extraen literalmente.>

## Alternativas consideradas
### Alternativa 1: <nombre>
- Descripción · Pros · Contras · Por qué no se eligió

## Consecuencias
### Positivas
### Negativas (costes aceptados)

## Riesgos
- <riesgo> → <cómo se mitiga>

## Rendimiento
- CPU (coste por tick) · Memoria · Carga · Tamaño del guardado

## Determinismo y mods
<Cómo afecta a la reproducibilidad con semilla y a la API de mods, o "No afecta".>

## Migración
<Si cambia código existente, cómo se pasa de lo actual a lo nuevo.>

## Criterios de validación
<Cómo se sabrá que fue la decisión correcta: métricas, tests, soak.>

## Preguntas abiertas
```
