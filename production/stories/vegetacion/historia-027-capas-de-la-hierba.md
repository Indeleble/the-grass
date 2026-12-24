# Historia 027: La hierba de cada celda

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera el spike de ecología (`docs/30-investigacion/spike-ecologia-viva.md`), sin medir, la tabla de capas de ADR-0008 D9 y la pregunta 5 de la épica (dónde cabe la hierba seca)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-027-capas-de-la-hierba
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 1 y 15; F8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-40 (rangos de h)
**Requisitos**: TR-veg-001
**ADR**: [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno (estado: aprobado); [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado)
**Resumen del ADR**: 0008: las capas por celda las posee su sistema, con el trozo de 16 × 16; cada capa densa nueva actualiza la tabla de D9 (tope 128 MB a 4 km); 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas.
**Versión del ADR**: 0008 = 2026-12-01, 0002 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Cada celda guarda la cobertura de hierba h, su biomasa seca (regla 15) y su humedad efectiva, con la cuantización que fije el spike.
- [ ] La cuantización no pierde masa: lo que h baja pasa a seca en unidades enteras y lo redondeado cuenta en el paso siguiente. Tras 10 años de subidas y bajadas en una celda, la diferencia entre lo agostado y lo guardado es 0 en la unidad mínima, y la seca no llega al tope de su tipo.
- [ ] Lo que ocupan cabe en lo que queda del tope de 128 MB a 4 km, con la tabla de D9 ya actualizada.
- [ ] El hash incluye las tres capas; un test por capa.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Cuenta previa: tres capas `uint16` son 24 MB a 4 km, justo lo que queda (spike, H8), y falta la del coeficiente de consumo de la 033. `[PREGUNTA]` sin aplicar: épica, pregunta 5. Mientras no se cambie la especificación con `/propagate-design-change`, la hierba seca se guarda.
- La seca se acumula sin pudrirse hasta que haya descomposición (F10), como las plantas muertas (épica, pregunta 4).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousLayer.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousHashing.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousLayerTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 007; pregunta 5 de la épica; spike medido; ADR-0008 D9 actualizado (o el ADR que salga del spike) y aprobado.
- Desbloquea: 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
