# Historia 021b: La sección de caminos de la ficha: consultar y mostrar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 015b, 019 y 021a)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-021b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: segunda mitad de la [021](historia-021-secciones-de-la-ficha-que-consultan-la-simulacion.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16: velocidad relativa en cada sentido con el desglose de sus factores, motivo si no se puede pasar, uso frente a `umbral_sendero`. «Todo sale de una consulta de la simulación».
**Requisitos**: TR-trazado-008
**ADR**: ADR-0016 (aprobado) D7, D8 y la nota del 2026-12-14 (D117): funciones de consulta puras de cada dueño sobre la captura, en el hilo de trabajo; ADR-0011 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0027 2026-12-08
**Ensamblado**: Simulation y Presentation · **APIs de Godot**: Ninguna

`[PREGUNTA: aplicada la recomendada: esta historia da la sección de caminos; las de escalón abierto y clima se escriben cuando su dueño tenga qué consultar, y la de superficies bajo una pasarela, con la épica pasarelas]`

## Criterios de aceptación
- [ ] CA-H021b-1: la consulta de un sitio sobre un camino da la velocidad relativa en cada sentido y sus factores, o el código del motivo si no se puede pasar; la sección los muestra como claves con argumentos («×0,6 barro, ×0,7 pendiente 10 %»).
- [ ] CA-H021b-2: da el uso como fracción de `umbral_sendero`, con el umbral leído de `data/`, para pintarlo como barra.
- [ ] CA-H021b-3: la consulta corre sobre la captura con la interfaz de ejecutor de 012 y da lo mismo que contra el estado (test).
- [ ] CA-H021b-4: mientras no llega, la sección muestra `tools.status.calculating`; el resultado de un sitio ya deseleccionado se descarta.
- [ ] CA-H021b-5: consultar no cambia el estado ni el hash.

## Archivos
Producción: 5.
- src/Simulation/Roads/RoadSiteQuery.cs (nuevo: la consulta del dueño sobre los lectores)
- src/Presentation/Tools/RoadSiteSection.cs (nuevo)
- src/Presentation/Tools/CaptureBuilder.cs (de 015b: añade uso y barro de la región de la ficha)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)
- tests/Simulation.Tests/Roads/RoadSiteQueryTests.cs y tests/Presentation.Tests/Tools/RoadSiteSectionTests.cs (nuevos; no cuentan)

Si ofrecer uso y barro a la consulta pide tocar además `IWorldReaders.cs` o los lectores de 015a, se para y esa parte pasa a una historia propia antes.

## Fuera de alcance
Publicar uso y barro (021a); la ficha en pantalla (020).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 015b, 019 y 021a; 017a (crea `tools.po`). Textos en serie con 017b, 018a, 018b y 020.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve con 020)
- [ ] /revisar-codigo aprobado.
