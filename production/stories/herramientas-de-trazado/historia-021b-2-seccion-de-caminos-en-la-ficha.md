# Historia 021b-2: La sección de caminos en la ficha

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015b-3, 019 y 021b-1)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-021b-2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 2 de 2 de la [021b](historia-021b-seccion-de-caminos-de-la-ficha.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16; `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0016 (aprobado) D7 y nota del 2026-12-14 (D117); ADR-0011 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

`[PREGUNTA: aplicada la recomendada: esta historia da la sección de caminos; las de escalón abierto y clima se escriben cuando su dueño tenga qué consultar, y la de superficies bajo una pasarela, con la épica pasarelas]`

## Criterios de aceptación
- [ ] CA-H021b-1: dado el resultado de `RoadSiteQuery` (021b-1), la sección da la velocidad relativa en cada sentido y sus factores como claves con argumentos («×0,6 barro, ×0,7 pendiente 10 %»), o la clave del motivo si no se puede pasar.
- [ ] CA-H021b-2: da el uso como fracción de `umbral_sendero`, para pintarlo como barra.
- [ ] CA-H021b-3 (parte de presentación): la consulta corre con la interfaz de ejecutor de 012, sobre una captura que incluye las capas de uso y barro de la región.
- [ ] CA-H021b-4: mientras no llega, la sección muestra `tools.status.calculating`; el resultado de un sitio ya deseleccionado se descarta.

## Archivos
Producción: 5, tope.
- src/Presentation/Tools/RoadSiteSection.cs (nuevo)
- src/Presentation/Tools/CaptureBuilder.cs (de 015b-3: añade uso y barro)
- src/Presentation/Tools/RegionMirror.cs (de 015b-3: replica las dos capas)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)
- tests/Presentation.Tests/Tools/RoadSiteSectionTests.cs (nuevo; no cuenta)

## Fuera de alcance
Publicar uso y barro (021a); el lector y la consulta del dueño (021b-1); la ficha en pantalla (020).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 015b-3, 019 y 021b-1; 017a (crea `tools.po`). Textos en serie con 017b, 018a-2, 018b-2 y 020.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve con 020)
- [ ] /revisar-codigo aprobado.
