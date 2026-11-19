---
name: gate-check
description: "Puerta entre fases del proyecto (visión → diseño → arquitectura → producción): comprueba los artefactos y la calidad exigidos, pregunta lo que no puede verificar, consulta a los directores y da un veredicto PASS / CONCERNS / NOT ASSESSED / FAIL con los bloqueos y el camino para resolverlos."
argument-hint: "[diseno | arquitectura | produccion]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Agent, AskUserQuestion, Bash(dotnet build *), Bash(dotnet test *), Bash(git log *)
---

# Gate Check

Responde a "¿estamos listos para pasar a la siguiente fase?" con un veredicto formal. Es una pausa deliberada con el usuario y nunca se ejecuta en automático.

## Fases de The Grass (paquete §7b y §15a)
1. **Visión:** el usuario escribe su descripción del juego.
2. **Diseño:** árbol de sistemas, mapa de sistemas, especificaciones y revisiones.
3. **Arquitectura:** requisitos técnicos, spikes, ADRs y manifiesto de control.
4. **Producción:** épicas, historias, `/dev-story`.
Pulido y lanzamiento: **[PREGUNTA]** aún sin definir; el paquete deja fuera release y live-ops.

| Puerta | Archivo |
|---|---|
| Visión → Diseño | `references/puerta-diseno.md` |
| Diseño → Arquitectura | `references/puerta-arquitectura.md` |
| Arquitectura → Producción | `references/puerta-produccion.md` |
**Lee solo el archivo de la puerta que se comprueba.**

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- **No arregles nada para conseguir un PASS.** Si falta un artefacto, el veredicto lo dice y nombra la skill que lo produce. Crear archivos para aprobar la puerta anula su sentido.
- **Nada que no se pueda verificar cuenta como PASS:** se marca VERIFICACIÓN MANUAL y se pregunta al usuario.
- El veredicto es una recomendación: nunca impide trabajar. Solo decide si el informe deja constancia del cambio de fase.
- Antes de escribir: "¿Puedo escribir…?".

## 1. Qué puerta
- Con argumento: esa puerta.
- Sin argumento: deduce la fase actual (el último informe de puerta con PASS en `production/informes/puertas/` y lo que existe en `docs/` y `production/`) y **confírmala con el usuario** antes de seguir.
- No hay archivo de etapa: **la fase vigente es la del último informe de puerta superado** (PASS, o CONCERNS con los riesgos aceptados).

## 2. Comprobar
Aplica la lista del archivo de la puerta.
- **Que exista no basta:** lee por encima los artefactos de los que depende el veredicto para confirmar que tienen contenido real. Si solo hay plantilla, `[Por diseñar]` o una cabecera, cuenta como ausente.
- **Estado de los documentos:** se lee de la cabecera YAML. `aprobado` lo pone solo el usuario, y es lo único que cuenta como aprobado.
- **Veredictos de otras skills:** se leen de sus informes (`revisiones.md`, `revision-cruzada-*`, `revision-arquitectura-*`). Un NOT ASSESSED de otra revisión se propaga como NOT ASSESSED, nunca como aprobado. Un informe parcial (de un solo modo o un solo subsistema) no vale por uno completo.
- **Comprobaciones que se ejecutan** (si existe la solución): `dotnet build` sin warnings y `dotnet test tests/Simulation.Tests`. Si no se pueden ejecutar y la puerta las pide, NOT ASSESSED.

## 3. Lo que no se puede verificar
Pregunta al usuario: "No puedo comprobar que X. ¿Se ha hecho?". Un "no" o "todavía no" es una comprobación fallida (CONCERNS o FAIL, con la skill que lo resuelve). Un "no lo sé" o no contestar deja VERIFICACIÓN MANUAL, que se convierte en NOT ASSESSED.

## 4. Directores
Lanza **a la vez** los que existan en `.claude/agents/` y apliquen a la puerta:
- `producer` siempre: alcance y orden.
- `creative-director` en la puerta de diseño y la de arquitectura: ¿encaja con la descripción y los pilares?
- `technical-director` en la de arquitectura y la de producción.
A cada uno pásale: la puerta, la lista exigida, lo que existe (ruta o valor) y lo que falta. Lo que esa puerta todavía no pide se pasa como "no se espera antes de <fase>", no como "no existe". Que no escriban archivos.
Respuestas: READY, CONCERNS, NOT READY o NOT ASSESSED. Un NOT READY lleva el veredicto a FAIL como mínimo; un CONCERNS, a CONCERNS como mínimo; un NOT ASSESSED nunca cuenta como READY.
Si un agente no existe todavía, dilo ("Panel: 1 de 3; creative-director y technical-director sin instalar"). Un panel incompleto no es una aprobación de quien no ha mirado.

## 5. Veredicto
```
## Puerta: <fase actual> → <fase siguiente>
Fecha
### Artefactos exigidos: X de Y
- [x] <ruta>: existe, con contenido · [ ] <ruta>: FALTA → <skill>
### Calidad: X de Y
- [x] … · [ ] … · [?] VERIFICACIÓN MANUAL
### Directores
### Bloqueos (y camino mínimo a PASS: las 3 cosas que tienen que cambiar)
### Recomendaciones
### Verdict: [PASS / NOT ASSESSED / CONCERNS / FAIL]
### Riesgos aceptados (solo si se avanza con CONCERNS)
Comprobación del veredicto: N preguntas — sin cambios / revisado de X a Y
```
Precedencia (gana la primera que se cumple): **FAIL**, **CONCERNS**, **NOT ASSESSED**, **PASS**.
NOT ASSESSED cuando un artefacto existe pero no se puede evaluar (vacío o de plantilla), cuando una comprobación exigida no se pudo ejecutar, cuando queda una verificación manual sin resolver, cuando un director lanzado no responde, o cuando un veredicto del que se depende es NOT ASSESSED. Una incógnita nunca se resuelve con la lectura más permisiva.

**Comprobación del veredicto:** antes de cerrarlo, hazte 5 preguntas que intenten desmentirlo. Al menos 2 se responden releyendo un archivo o repitiendo una búsqueda, no de memoria:
- Si es **PASS**: ¿qué he comprobado de verdad y qué he supuesto? ¿Hay alguna verificación manual que he dado por buena?
- Si es **CONCERNS**: ¿algún aviso es en realidad un bloqueo? ¿Juntos bloquean?
- Si es **FAIL**: ¿separo bien los bloqueos de las recomendaciones? ¿Cuál es el camino mínimo a PASS?
Si una respuesta revela una comprobación que no se hizo, el PASS pasa a NOT ASSESSED. Un NOT ASSESSED solo se levanta consiguiendo el dato que falta.

## 6. Escribir y cambiar de fase
Pregunta: "¿Puedo escribir `production/informes/puertas/puerta-<fase>-<AAAA-MM-DD>.md`?".
- **PASS:** confirma con el usuario que se avanza. El informe es la constancia del cambio.
- **CONCERNS:** se avanza solo si el usuario acepta **cada** riesgo de forma explícita; se anotan en "Riesgos aceptados" con fecha.
- **FAIL o NOT ASSESSED:** no se avanza de fase. El usuario puede seguir trabajando en los bloqueos.

## 7. Siguiente paso
- Hacia el diseño: `/desglosar-vision`, `/map-systems`, `/design-system`.
- Hacia la arquitectura: `/create-architecture`.
- Hacia la producción: `/create-epics` empezando por la Base, y después `/create-stories`.
- Con bloqueos: la skill que resuelve cada uno.
