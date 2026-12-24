# Historia 001: Condiciones y crecimiento de cada especie en datos

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/vegetacion-001-datos-de-las-especies
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Parámetros», «Esquema de especie» y catálogo; regla 2
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-30 (la parte de rangos)
**Requisitos**: TR-veg-001
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado)
**Resumen del ADR**: 0007: un esquema por tabla, validación al arrancar y estructuras tipadas.
**Versión del ADR**: 0007 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Las 8 especies de `species.jsonc` ganan, con los valores del catálogo aprobado: rango de humedad y margen, memoria (`tau_humedad_dias`), alcance de raíz, fertilidad mínima y óptima, tolerancia a la sombra, altura, copa y densidad, caducifolia y cobertura en invierno, `kc`, años a adulta y edad máxima, daño por anegamiento, `germina_en_agua`, dispersión (estación, propágulos, radio, probabilidad, distancia mínima).
- [ ] `data/ecology/vegetation/vegetation.jsonc` (002) gana los globales de las plantas, con los valores aprobados: `s_plantula` 0,02, `s_joven` 0,3, `s_madurez` 0,9, `v_estres` 0,15, `v_pleno` 0,8, `v_germinacion` 0,2, `recuperacion_vigor_dia` 0,02, `dano_estres_dia` 0,01 y `variacion_edad_max_frac` 0,2. Al retomarla se recuentan los archivos; si pasan de 5, se parte.
- [ ] El esquema rechaza, nombrando el campo y la especie, un valor fuera del rango de la tabla «Esquema de especie», un campo ausente y una estación desconocida. No hay valores por defecto: todo campo es obligatorio.
- [ ] `PlantSpecies` lleva los campos tipados y `WriteCanonical` los escribe todos: cambiar uno solo cambia el hash de datos.
- [ ] Los ids (`poplar`, `willow`, `tamarisk`, `broom`, `rosemary`, `thyme`, `prickly_pear`, `rush`) y los campos que usa la generación no cambian: la misma semilla da el mismo mapa que antes.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Claves en inglés con su unidad (ADR-0026); la historia fija los nombres y los propone para el glosario, que edita la principal.
- Los valores de sequía (`tau`, daño) entran como en la especificación aprobada, con un comentario que diga que son provisionales hasta la 025. Los de `sequia-por-especie.md` no se aplican aquí.
- Se amplía la tabla que ya existe; una segunda tabla de especies duplicaría los ids.

## Fuera de alcance
- Heladas, calor, rebrote, fijadoras, hojarasca y fruta (después del MVP): sus campos se añaden con la historia que los lea.
- Reglas entre campos y entre tablas (003).

## Archivos
- data/ecology/vegetation/species.jsonc
- data/ecology/vegetation/species.schema.json
- src/Content/SpeciesBinding.cs
- src/Simulation/MapGeneration/PlantSpecies.cs
- Test: tests/Simulation.Tests/Content/ (caso nuevo de especies)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 002.
- Desbloquea: 003, 004b, 005, 006, 010b, 026, 036.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
