# Revisión previa: r794-herramientas-055 (`main...sesion/r794-herramientas-055`, `cae0cade`)

> **Fecha**: 2026-12-25 · **Sesión**: r798 (solo lectura, sin `dotnet` ni subagentes) · **Alcance**: diff de la 055 y todo lo que lee teclas o abre diálogos en `src/Game`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1

El arreglo del código cumple CA-H055-1 y CA-H055-2. Lo abierto es Enter con el diálogo de descartar y una frase de la ficha.

## Hallazgos
1. **Medio** (el hueco ya estaba en `main`; la rama lo fija) · **con el diálogo de descartar abierto, Enter no acepta**. La especificación aprobada (`camara-y-controles/especificacion.md:138`, regla 15) dice «solo actúan los suyos: Intro acepta, Esc […] cierra».
   - Escenario: con un plano, clic en «Descartar» y Enter. El foco sigue en el «Descartar» del panel (`ToolPanel.cs:135` no lo mueve). La rama lo suelta, `DialogInputGuard.Confirm` devuelve falso y no pasa nada. En `main` tampoco aceptaba: el botón volvía a abrir el diálogo ya abierto.
   - La rama quita además la única vía que había: un botón del diálogo con el foco (pulsar, arrastrar fuera y soltar) ya no responde a Enter.
   - La ficha (líneas 17 y 48) pide al usuario dar por bueno que Enter «no confirme nada». Eso solo es correcto para el trazo de debajo.
   - No he encontrado historia, deuda ni decisión que lo recoja; la 081a solo exigió que no confirmara el trazo.
   - Arreglo: que Enter con el diálogo abierto ejecute su «Descartar» (`IModalDialog`, `DialogInputGuard` con test, `ToolPanel`) y consuma la tecla, para que no confirme también el trazo. Corregir la línea 48. Si no cabe en la 055, historia `Lista` en esta rama. Si se prefiere que Enter no acepte un descarte, lo decide el usuario y se cambia la regla 15.
2. **Menor** · ficha 055, línea 17: «el botón enfocado lo usa y la herramienta no lo recibe» contradice la sonda de la línea 44 (el botón se activaba **y** el evento seguía). Corregir la frase.

## Deuda solucionable
- La del hallazgo 1. TD-333 (misma carpeta): su disparador no se cumple.

## Comprobado y conforme (por lectura)
- **Doble efecto de Enter**: la sonda es coherente con el código. `GodotInputAdapter._Input` corre antes que la interfaz, suelta el foco y no marca el evento, así que llega una sola vez a `_UnhandledInput`. Con «Confirmar» enfocado había dos peticiones por pulsación; ahora hay una.
- **Quién recibe Enter**: solo `RoadToolNode.cs:243` y `TerrainToolNode.cs:151`; los dos pasan por `DialogGuard` e ignoran el eco.
- **Campos de texto**: `LineEdit` y `TextEdit` conservan todas las teclas, como antes. Hoy no hay ninguno en `src/Game`, así que CA-H055-2 solo se puede probar en el predicado.
- **Misma clase**: Espacio, Tab y flechas se consumen igual que antes. Los nombres del predicado coinciden con `KeyCodeMap` (`Enter`, `NumpadEnter`, `Space`, `Tab`, `Arrow*`). Todos los controles enfocables de hoy son `Button`.
- **Pantallas futuras** (partida, guardado, listas con foco): la regla 15 les da Tab e Intro propios y el adaptador no distingue contexto. Con Tab ya pasaba y esas pantallas no existen: no es hallazgo; quien las haga tendrá que pasar el contexto al predicado.
- **Filtro sin modelo**: `comprobar-premisas` y `comprobar-historia` sin hallazgos; test (`e5dfd2d0`) antes que implementación (`bae0aca0`); 2 archivos de producción. No he ejecutado tests: el verde es el que declara la ficha.

## Pendiente que no es hallazgo
- CA-H055-3: captura del usuario. La sonda se hizo en una escena mínima, no en el juego, y la ficha lo dice.
