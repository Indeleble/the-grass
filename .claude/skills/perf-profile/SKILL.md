---
name: perf-profile
description: "Perfil de rendimiento: mide la simulación con SimCli (coste por tick por sistema, memoria) y revisa el código en busca de puntos calientes; compara con los presupuestos aprobados y ordena recomendaciones."
argument-hint: "[sistema | full] [--seed <n>] [--days <n>]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Bash(dotnet run --project tools/SimCli *), Bash(dotnet build *), Bash(git rev-parse *)
model: sonnet
---

# Performance Profile

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".
- Esta skill mide y recomienda; no optimiza. Una optimización es una historia.

## Si faltan datos, no hay informe
Marca ENCONTRADO o AUSENTE: presupuestos, SimCli, código del sistema. **Una métrica sin presupuesto aprobado es `NOT ASSESSED`, no un aprobado.** No se mide contra números de plantilla como 16,67 ms. Si falta todo: `NOT ASSESSED — SIN DATOS`.

## Fase 1: Alcance
Un sistema concreto o `full`.

## Fase 2: Presupuestos
Fuente: documentos aprobados, nunca la memoria del agente.
- `docs/20-arquitectura/` (rendimiento) y los ADRs de `docs/40-decisiones/`.
- Parámetros técnicos en `data/` (pasos de tiempo, resolución de celda, presupuesto de tiempo por tick del agua: R-04 D3).
**[PREGUNTA]** a día de hoy no hay hardware mínimo ni FPS objetivo (pregunta abierta de R-04). Hasta que existan, todo es `NOT ASSESSED` frente a presupuesto, aunque se informe de lo medido.

## Fase 3: Medir (simulación)
Si existe `tools/SimCli`: `dotnet build` y `dotnet run --project tools/SimCli -- --seed <n> --days <n>` con las opciones de métricas que exponga (léelas de `--help`). Anota el coste por tick total y por sistema, la memoria, las entidades y las celdas de agua activas. Anota también el commit y el hash de `data/`.
Si no existe, solo hay análisis estático (fase 4) y todo lo medido es `NOT ASSESSED`.

## Fase 4: Análisis estático
**Simulación (`src/Simulation`):**
- Bucles anidados sobre colecciones grandes (rejilla del terreno, ciudadanos, tramos de agua).
- Asignaciones en el tick (`new`, LINQ, cierres, boxing, `string` en bucles).
- Búsquedas lineales donde haría falta un índice; IDs de texto usados en bucles en lugar de los enteros que se asignan al cargar (`.claude/rules/data.md`).
- Trabajo por tick que podría ir por eventos o a paso diario (humedad del suelo, R-05) o a zonas dormidas (agua, R-04).
- Invalidación por chunk: ¿se recalcula solo lo sucio?

**Presentación (`src/Game`):**
- `_Process` y `_PhysicsProcess`: coste y asignaciones.
- Draw calls: MultiMesh partido por celdas con rango de visibilidad (R-02), LOD.
- Generación de mallas fuera del hilo principal y con caché.
- Coste de las actualizaciones de Terrain3D por chunk (R-06).
- Shaders: muestras de textura, ramas y overdraw.

**E/S:** guardado y carga (semilla más ediciones, R-01), carga de `data/` y de mods.

## Fase 5: Informe
Pregunta: "¿Puedo escribir `production/informes/rendimiento/<alcance>-<AAAA-MM-DD>.md`?". Las secciones NOT ASSESSED se conservan en el archivo.

```markdown
## Perfil de rendimiento: [sistema o full]
Fecha · Commit · Hash de data/ · Semilla y días
### Presupuestos
| Métrica | Presupuesto (fuente) | Medido | Estado OK/AVISO/SUPERADO/NOT ASSESSED |
### Puntos calientes
| # | Ubicación (archivo:línea) | Problema | Impacto (medido o estimado, dilo) | Esfuerzo |
### Recomendaciones por prioridad
1. **[Título]**: ubicación, ganancia esperada, riesgo, enfoque
### Mejoras rápidas (< 1 h)
### A investigar con medición real (spike)
```
Resumen: los 3 puntos más calientes, el margen frente a cada presupuesto que exista y el siguiente paso.

## Fase 6: Decisión (si hay puntos de esfuerzo M o L)
Para cada uno, pregunta: A) historia de optimización; B) reducir alcance (`/scope-check`); C) aceptar y aplazar (`/tech-debt add`); D) decisión de arquitectura (`/architecture-decision`).

### Reglas
- No optimizar sin medir primero.
- Toda recomendación lleva impacto estimado y dice si está medido o estimado.
- En bucles calientes se admite código menos elegante con comentario del porqué y una medición (`CLAUDE.md`, §15c).

Verdict: **COMPLETE** — perfil generado, o **NOT ASSESSED — SIN DATOS**.
