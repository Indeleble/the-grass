---
titulo: Encargo de la auditoría integral del entorno de desarrollo y del proyecto
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/informes/revisiones/medidas-calidad-2027-01-01.md
---
# Misión: auditoría integral del entorno de desarrollo autónomo y del proyecto

Adaptado del encargo del usuario (2027-01-01) a lo que existe en The Grass.

## 1. Objetivo y restricción
Responder con evidencias si el entorno de trabajo con agentes es fiable y si el proyecto (Godot 4.7 + C#) puede crecer durante mucho tiempo, y qué mejoras compensan su coste.

**Solo auditoría.** No se implementa, refactoriza ni corrige nada; no se tocan tests, ADR, documentos ni configuración. Lo único que se escribe son los informes del apartado 8. Nunca `push`, `reset` ni borrados. No compilar ni pasar tests mientras haya otras sesiones compilando; los scripts de `tools/` que solo comprueban sí se pueden ejecutar, y para probar si un bloqueo o un hook funciona se usa un repositorio desechable en la carpeta temporal propia, nunca el del proyecto.

## 2. Principios
- Analizar lo que existe; documentado no es implementado, y que haya código no es que funcione.
- No proponer herramientas, capas ni servicios nuevos si lo que hay basta. El usuario trabaja solo, en un PC con Windows y memoria limitada (máximo dos sesiones compilando), y paga los tokens.
- Distinguir problema real de preferencia; medido de teórico.
- Toda conclusión importante, con evidencia verificable (archivo:línea, commit, salida de una orden). No inventar resultados.
- **No repetir** lo hecho hoy: `auditoria-calidad-2027-01-01-{arquitectura,codigo,tdd-flujo}.md`, `modulo-obras-hidraulicas-2027-01-01.md`, `especialista-godot-acequias-2027-01-01.md`, `medidas-calidad-2027-01-01.md` y `hallazgos-abiertos.md`. Se citan y se amplía solo lo que falte; si se discrepa, se dice por qué.

## 3. El entorno que hay que auditar
No hay LangGraph, Docker, PostgreSQL, Redis, MinIO, FastAPI, Langfuse, OpenTelemetry, Blender MCP, GitHub Actions ni AGENTS.md: no se auditan ni se dan por ausentes como defecto sin explicar qué problema concreto resolvería cada uno y si ya lo resuelve otra cosa.

Lo que sí hay: Claude Code; `CLAUDE.md`, `.claude/rules/`, `.claude/skills/`, 16 agentes en `.claude/agents/`, hooks en `.claude/hooks/` y `.claude/settings.json`, `.mcp.json` (Godot y context7); una sesión principal que reparte e integra y sesiones sin ventana en worktrees de git con reclamos de rutas (`tools/*.ps1`); la memoria del proyecto (`C:\GameDev\.claude-grass\projects\C--GameDev-The-Grass\memory\`); métricas en `production/informes/metricas/uso-de-sesiones.csv`; remoto en GitHub.

Estados reales del trabajo: visión → especificación → ADR → épica → historia (`Bloqueada`, `Lista`, en curso, `Implementada`, `Hecha`) → `/dev-story` → revisión independiente → `integrar.ps1` → `/story-done`.

Clasificar cada capacidad: `IMPLEMENTADA_Y_VERIFICADA`, `IMPLEMENTADA_SIN_VERIFICAR`, `PARCIAL`, `SOLO_DOCUMENTADA`, `FALTA`, `NO_APLICA`.

Revisar:
- **Orquestación:** reparto, dependencias entre historias, concurrencia, reclamos, sesiones duplicadas, interrumpidas o cortadas (memoria, límite de uso), reintentos, tiempos máximos, cancelación y recuperación; si los estados se respetan.
- **Agentes:** solapes, huecos, permisos, qué contexto recibe cada uno, independencia de la revisión, cómo comunican la duda, y cuáles se usan de verdad y cuáles sobran.
- **Contexto y conocimiento:** cuánto hay que leer para hacer una tarea, contradicciones entre reglas, memoria y documentos, decisiones caducadas, fuente única de verdad, tamaño de lo que se carga siempre.
- **Seguridad y continuidad:** permisos con los que corren las sesiones sin ventana (`tools/lanzar-sesion.ps1`), qué pueden escribir o borrar, si lo destructivo pide aprobación de verdad, secretos, **copia de seguridad** (cuánto hay sin subir al remoto y qué se perdería), carga de mods de código (ensamblados C#), reproducibilidad.
- **Control y coste:** quién puede cambiar arquitectura, contratos (`ModApi`), ADR, dependencias, datos guardados y `tools/`, incluida la sesión principal; trazabilidad de quién hizo qué y por qué; gasto de tokens según las métricas. Proponer aprobación según el riesgo.

## 4. Proyecto (solo lo no cubierto hoy)
- Godot y C#: ciclo de vida de nodos, recursos y `Dispose`, señales y eventos, hilos y acceso al motor desde otros hilos, async y cancelación, sombreadores y copia GPU/CPU, en todo `src/Game` y `src/WaterGpu` (las acequias ya están miradas).
- Guardado, versiones y migraciones; determinismo; contratos de `ModApi` y compatibilidad.
- Rendimiento y escala (40 km de mapa, miles de colonos): qué está medido y con qué presupuesto, qué es riesgo teórico, asignaciones por fotograma y por paso. Sin optimizar.
- Arquitectura documental: ADR, especificaciones y `docs/20-arquitectura/` contra el código; decisiones obsoletas.

## 5. Testing (solo lo no cubierto hoy)
Qué tipos de prueba hay (unitarias, integración, Godot, persistencia, simulación, soak, rendimiento, funcionales), dependencias externas, ejecución sin ventana, falta de CI, tiempos, tests frágiles, si un agente puede debilitar un test para ocultar un defecto sin que nada lo detecte, y si hacen falta escenarios reproducibles o de referencia (golden).

## 6. Plan de pruebas del entorno
Diseñar, sin ejecutar: investigación, implementación pequeña, tarea entre módulos, revisión independiente, detección de un error sembrado, recuperación de una sesión cortada, conflicto entre sesiones e integración con regresión. Para cada una: objetivo, precondiciones, pasos, resultado esperado, criterios, evidencias, fallo, coste aproximado y qué falta para poder ejecutarla. Antes de proponer una, comprobar si el historial ya da la evidencia (y entonces citarla).

## 7. Hallazgos
Severidad `CRÍTICO`, `ALTO`, `MEDIO`, `BAJO`, `INFORMATIVO`. Cada uno: id, categoría, descripción, evidencia, archivos, consecuencia, causa probable, recomendación, esfuerzo, dependencias y prioridad.

## 8. Entregables
En `production/informes/revisiones/`, en español, sin duplicar contenido entre ellos:
1. `auditoria-integral-resumen.md` (≤ 100 líneas, lenguaje llano para el usuario): estado, fortalezas, problemas críticos, recomendación y las diez respuestas del apartado 10.
2. `auditoria-integral-detalle.md`: entorno, proyecto, testing y hallazgos.
3. `auditoria-integral-plan.md`: plan de pruebas, registro de riesgos (probabilidad, impacto, mitigación, responsable) y mejoras priorizadas, separadas en imprescindibles, arquitectura, entorno, testing, productividad y opcionales; cuáles puede hacer un agente solo, cuáles piden aprobación, qué historias, spikes o ADR, y coste de hacerlas y mantenerlas. Nada se implementa sin autorización.

## 9. Forma de trabajo
Muestreo por búsquedas, no lectura entera; decir qué se ha mirado y qué no. Se puede usar subagentes de solo lectura para partes independientes (como mucho tres). Commit solo de los tres informes; árbol limpio.

## 10. Preguntas que debe responder
¿Puedo confiar en que el entorno ejecuta bien las tareas? ¿En que los agentes respetan la arquitectura? ¿Detecto cuándo entra deuda? ¿Recupero el estado tras un fallo? ¿Puedo hacer crecer el juego sin que cada vez cueste más? ¿Detecto regresiones antes de integrar? ¿Controlo las decisiones de arquitectura? ¿Sé qué hizo cada agente y por qué? ¿Puedo aumentar el número de agentes sin perder fiabilidad? ¿Está el proyecto preparado para seguir creciendo así?

**La prioridad es la fiabilidad y la calidad, no la velocidad.**
