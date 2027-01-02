# Historia 030: Coma decimal en español

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`) · **Estado**: Lista · **Capa**: Presentación · **Tipo**: Datos · **Estimación**: S
> **Arreglo de**: decisión del usuario, 2027-01-02 · **ADR**: ADR-0027 (aprobado) · **Cambia la simulación**: no (`data/locale/`)

## Contexto
El juego en español muestra los decimales con punto (2.5). El usuario quiere coma (2,5).

## Archivos
- data/locale/es/language.po (`language.decimal_separator` = «,» y `language.group_separator` = «.»: hoy el de millares es la coma y los dos no pueden coincidir)

## Criterios de aceptación
- [ ] CA-H030-1: con los datos reales, en español 2,5 y 12.500 (test); en inglés no cambia nada.
- [ ] CA-H030-2: un campo de texto del juego en español admite escribir el decimal con coma (se comprueba con un test o se anota que no hay campos).

## Definición de hecho
Build sin warnings y tests en verde; test antes que implementación. Soak: N/A.
