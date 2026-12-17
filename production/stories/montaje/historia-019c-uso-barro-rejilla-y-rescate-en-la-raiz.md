# Historia 019c: Uso, barro, rejilla de rutas, agua de sitio y rescate en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Partida (2026-12-17) en 019c-1 y 019c-2
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: — (partida)
> **Sesión**: —
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Por qué se partió
`RouteGridProcess.cs:24-25` declara aristas con cuatro procesos que no existen (`roads.underwater`, `logistics.posts`, `worksites.posts`, `settler_transport.step`) y `ProcessSchedule.cs:84` lanza al registrarlo: hay que tocarlo, y no constaba. Con él salían 6 archivos de producción. El rescate, además, es lo único que espera a caminos 020.

## En qué se partió
- [019c-1](historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md): uso, barro, agua de sitio y rejilla de rutas, con el arreglo de las aristas. Espera a caminos 021b.
- [019c-2](historia-019c-2-rescate-en-la-raiz.md): `roads.rescue`. Espera a la 019c-1 y a caminos 020.

No se implementa nada desde esta ficha.
