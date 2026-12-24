# Historia 027: La hierba de cada celda

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — falta la fila de la hierba en la tabla de capas de ADR-0008 D9 (documento aprobado: la escribe la principal con el sí del usuario)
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
**Requisitos**: —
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
- [ ] Cada celda guarda la cobertura de hierba h, su biomasa seca (regla 15) y su humedad efectiva: tres capas densas `uint16`, 24 MB a 4 km.
- [ ] h y la seca se guardan en la misma unidad entera, 1/3.000 de una cobertura plena (0,1 g/m² con `biomasa_herb_kg_m2` 0,3): lo que h baja es exactamente lo que la seca sube. Tras 10 años de subidas y bajadas en una celda, la diferencia entre lo agostado y lo guardado es 0.
- [ ] La seca admite unos 21 agostamientos completos. Lo que ya no cabe se devuelve para entregarlo como materia orgánica (028): nunca se pierde ni da la vuelta.
- [ ] Con 104 MB ya contados, la rejilla queda en 128 MB a 4 km, justo el tope, y la tabla de D9 lo dice.
- [ ] El hash incluye las tres capas; un test por capa.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada]` La unidad 1/3.000 es una constante técnica comentada: da un error de h de 0,0002 por día y no depende de la biomasa de `data/`.
- No espera al spike de ecología: el reparto del trabajo diario es de la 028 y no cambia qué se guarda.
- La capa del coeficiente de consumo ya no compite por la memoria: es de la 033, después del MVP. Quien la retome no tiene sitio libre bajo el tope, salvo los 4 MB reservados a las copas.
- La seca se acumula sin pudrirse hasta que haya descomposición (F10, después del MVP).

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
- Depende de: 007; ADR-0008 D9 actualizado y aprobado.
- Desbloquea: 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
