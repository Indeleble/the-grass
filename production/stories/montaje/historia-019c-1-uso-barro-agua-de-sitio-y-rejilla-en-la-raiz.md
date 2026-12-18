# Historia 019c-1: Uso, barro, agua de sitio y rejilla de rutas en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Partida (2026-12-18) en 019c-1a y 019c-1b; no se ejecuta, este archivo queda como índice
> **Última actualización**: 2026-12-18

## Por qué se parte
/story-readiness del 2026-12-18 contra `main` en 10f30d6c. El recuento real de archivos de producción pasaba de 5: seis puertos sin implementación (`IWaterDepthPort`, `IRouteCellSource`, `IRouteDirtyCells`, `IWearWater`, `IMudGround`, `IDayExcess`), las reglas de uso, barro, vadeo, rejilla y coste de paso sin constructor desde `data/` (solo existen en tests), la cadencia de la lámina sin dato (`cadencia_lamina_caminos_pasos` no está en `data/`), `RouteGridProcess.cs` con aristas a procesos que no existen, y `roads.site_water` con una arista a `roads.route_grid` que impide registrarlo sin la rejilla.

## Historias resultantes
1. [035](historia-035-cadencia-de-la-lamina-de-caminos-en-datos.md): la cadencia en `data/` (4 archivos). Lista.
2. [019c-1a](historia-019c-1a-uso-y-barro-en-la-raiz.md): uso y barro en la raíz (5). Espera a caminos 021b y a la 019a-2.
3. [019c-1b](historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md): agua de sitio, rejilla, pasabilidad y `roads.daily` (5, provisional). Espera a 019c-1a, 019b y 035.

Los criterios de la 019c-1 original (CA-MON019c1-1 a 6) se reparten así: 1, 2, 3 (agua de sitio y rejilla), 5 y la lectura del agua del 4 pasan a 019c-1b; el uso y el barro del 3, el agua del uso del 4 y el neutro de `IDayExcess` (CA-6) pasan a 019c-1a.

Desbloquea: [019c-2](historia-019c-2-rescate-en-la-raiz.md) (depende de 019c-1b).
