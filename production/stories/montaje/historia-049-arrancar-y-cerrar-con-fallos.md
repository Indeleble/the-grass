# Historia 049: El juego avisa o se recupera si falla al arrancar o al cerrar

> **Épica**: montaje (`production/epics/montaje.md`)
> **Arreglo de**: auditoria-integral-detalle.md, AI-10, AI-11 y AI-12
> **Estado**: Partida (2027-01-02) en 049a, 049b y 049c; no se ejecuta, este archivo queda como índice
> **Última actualización**: 2027-01-02

## Por qué se parte
El recuento sobre el código de `main` (2027-01-02) da 10 archivos de producción distintos, más de 5.

## Historias resultantes
1. [049a](historia-049a-aviso-de-fallo-traducido.md): el aviso de fallo, con la frase traducida y el detalle en inglés (5). Lista.
2. [049b](historia-049b-el-agua-pasa-al-procesador-si-falla-la-gpu.md): AI-10, el agua pasa al procesador ante cualquier fallo de la GPU (4). Lista.
3. [049c](historia-049c-fallo-del-valle-y-cierre-durante-la-creacion.md): AI-11 y AI-12, fallo del valle y cierre durante la creación (4). Espera a 049a.

Los criterios originales se reparten así: Q-A7 a 049a, AI-10 a 049b, AI-11 y AI-12 a 049c.
