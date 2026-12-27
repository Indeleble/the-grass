# Historia 149c: De muy lejos, contorno grueso e icono

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Borrador (bloqueada: iconos sin decidir; 149b)
> **Capa**: Presentación · **Tipo**: Visual
> **Origen**: partida de la [149](historia-149-patrones-a-escala-de-pantalla.md)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Requisitos visuales y sonoros», «Patrones a escala de pantalla»
> **Última actualización**: 2026-12-27

## Criterios de aceptación (provisionales)
- [ ] CA-H149c-1: cuando una parte del plano es más estrecha en pantalla que una trama (`pattern_min_tile_px`), su trama se sustituye por un contorno grueso, de un mínimo en píxeles que va a `data/`, y su icono; al acercar, vuelve la trama. Con test de la decisión.
- [ ] CA-H149c-2: las clases se distinguen de lejos en escala de grises. Captura revisada por el usuario.

## Qué la bloquea
- [PREGUNTA: qué icono lleva cada clase de lejos.] La especificación solo nombra el de prohibido (no construible) y el triángulo (con aviso); faltan «ajustada», «desconocida», «en cola» y las marcas de Editar. Recomendada: icono solo en no construible y con aviso; en las demás, el contorno (continuo o discontinuo) y el texto que ya tienen.
- La 149b: toca los mismos archivos y hay que ver primero qué se lee con la trama a escala.
- Archivos sin contar; previsiblemente más de 5, y entonces se parte.

**Decisión del usuario, 2026-12-27:** de muy lejos, icono solo en las marcas «no se puede construir» y «con aviso». Las demás llevan solo el contorno grueso. Pendiente para pasar a `Lista`: la 149b y contar los archivos.
