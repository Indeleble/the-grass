# Previa de `sesion/r752-fichas-errores-2` (r755, solo lectura)

Primera pasada: 16 fichas en `5d9be774`. Repaso 1: `68f73bbf`. **Repaso 2: solo lo cambiado en `c81182d1`** (7 fichas, sin código), contrastado con la especificación de terraformación, las fichas y el registro de deuda. No se ha ejecutado código.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1 (TD-482 sin destino seguro, hallazgo 12)

## Hallazgo abierto (sale del arreglo del hallazgo 10)
12. **Medio: TD-482 se queda sin destino y la 046 remite a un criterio que ya no existe.** La 088d quita el criterio TD-482 y lo deja en «Fuera de alcance» como pregunta. `historia-046-corte-en-roca.md:24` sigue diciendo que lo oblicuo se evita al trazar y que «es criterio de la herramienta de muros, 088d».
    - Escenario: se desarrollan y cierran la 046 y la 088d; ninguna ficha viva lleva TD-482 ni su pregunta, y el muro oblicuo sigue cobrando un trabajo y un material que no son los de la línea.
    - Arreglo: ficha propia en `terraformacion`, `Bloqueada` por la decisión del usuario, con la pregunta, TD-482 y `Walls.cs` (qué hace un muro trazado en oblicuo). La 046 (línea 24) y la 088d enlazan a ella.

## Cerrados en este repaso
- **8** (terraformación 049): CA-H049-1 dice «corte de roca», CA-H049-4 fija roca, muro, tierra, y el parámetro lleva qué cortes dan roca. Cuadra con la regla 3 y sigue en 1 archivo.
- **9** (hidrología): TD-439 sale de la 033b a la 055 (3 archivos, `Bloqueada` por la 033a, anota el reclamo de r323); la montaje 038 enlaza a ella.
- **10** (herramientas 088d): quitado el ajuste del trazo, con sus huecos y el dibujo sin ajustar. Lo que deja suelto es el hallazgo 12.
- **11** (geometría 026): quitada la promesa del aviso; el destino es la fila de la malla en `production/epics/caminos.md`.
- TD-420 (generación 030): pasa de casilla a pregunta pendiente; sigue en el registro.

## Queda apuntado porque no se puede hacer hoy
- TD-486: `Game` no carga partidas. TD-517: ningún sistema lee esos datos. TD-420: decisión del usuario sobre CA-12d. TD-439: espera a la 033a (055). TD-304, TD-306 y TD-441: no existe la malla de caminos (026).
- Para la principal al integrar: filas de épica de las fichas nuevas (montaje 039 y 040, terraformación 049, necesidades 021, hidrología 055) y la de la malla en `production/epics/caminos.md`, que enlaza la geometría 026.
