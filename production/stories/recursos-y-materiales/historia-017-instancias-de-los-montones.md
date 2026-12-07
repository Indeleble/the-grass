# Historia 017: Instancias de los montones en `Presentation`

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`); pasará a la épica de render de instancias cuando exista
> **Estado**: Bloqueada — recursos 012 y publicacion-a-la-vista 012 no están hechas; el mecanismo de lotes por bloque (ADR-0018 D1) no tiene historia (épica de render de instancias sin crear)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-017-instancias-de-los-montones
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), «Requisitos visuales y sonoros»
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-34; criterios de validación 2 y 5 de ADR-0018
**Requisitos**: TR-recur-007
**ADR**: ADR-0018 — Render de instancias (estado: aprobado), D1, D4 y D9
**Resumen del ADR**: una instancia por recurso en la celda del montón, en el lote de la clave (recurso, escalón de tamaño); desplazamiento y giro por hash del identificador; sin umbral mínimo; solo se ensucian los bloques cuyo escalón cambia.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: las listas de instancias se arman aquí; variación por hash del id; un bloque reconstruido es igual al construido entero.
- Prohibido: generador de azar; retener un span de una publicación.
- Límite: sin presupuesto propio; el de instancias se mide en `Game` (historia 018).

## Criterios de aceptación
- [ ] CA-34: GIVEN escalones de prueba de 1 y 10 m³ WHEN se calcula el escalón de montones de 0,99, 1, 9,99, 10 y 25 m³ THEN son pequeño, mediano, mediano, grande y grande; cualquier cantidad > 0 da instancia y 0 no.
- [ ] CA-REC017-2: GIVEN un montón con varios recursos o con tierra de dos sustratos THEN hay una instancia por recurso y sustrato, desplazadas por hash, hasta tres por celda (las de mayor cantidad; empate por id de recurso).
- [ ] CA-REC017-3: GIVEN dos publicaciones consecutivas THEN solo quedan sucios los bloques con un montón que aparece, desaparece o cambia de escalón o de recursos; la lista de un bloque reconstruido es igual a la de reconstruir todo, y dos ejecuciones dan las mismas listas.

## Notas de implementación
- Los escalones salen del aspecto del recurso (datos de presentación), no de constantes.
- `[PREGUNTA: aplicada la recomendada: se aplica el tope de tres instancias por celda de ADR-0018 D4]` — la especificación dice «una pila por recurso y, en la tierra, por sustrato», sin tope: la sesión principal debe confirmarlo o propagarlo.
- `[PREGUNTA: aplicada la recomendada: la historia vive en esta épica, aunque su cabecera deja el dibujo fuera, hasta que exista la de render de instancias]`

## Fuera de alcance
- Lotes de Godot (018); pilas de almacenamiento y acopios (almacenamiento y terraformación).

## Archivos
- src/Presentation/Instances/PileInstanceSource.cs
- src/Presentation/Instances/PileSizeSteps.cs
- tests/Presentation.Tests/Instances/PileInstancesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Instances/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-012-montones-como-sitios.md; production/stories/publicacion-a-la-vista/historia-012-replica-de-la-vista.md; mecanismo de lotes por bloque (épica de render de instancias, sin crear)
- Desbloquea: historia 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
